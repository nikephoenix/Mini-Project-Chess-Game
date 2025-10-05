
using System;
using System.Collections.Generic;
using System.Diagnostics;  
using System.Linq;

namespace Mini_Project_Chess_Game
{
    // Difficulty options for the computer.
    public enum DifficultyLevel
    {
        Easy,
        Medium,
        Hard
    }

    // Settings the computer will use for a move search.
    public struct AISettings
    {
        public int Depth;            // search depth (plies)
        public int TimeLimitMs;      // hard time cap
        public int RandomTopK;       // pick randomly among top K moves (>=1; 1 means best-only)
        public int BlunderPercent;   // chance (0..100) to deliberately pick a suboptimal move (Easy)

        public static AISettings FromDifficulty(DifficultyLevel d)
        {
            switch (d)
            {
                case DifficultyLevel.Easy:
                    return new AISettings
                    {
                        Depth = 1,
                        TimeLimitMs = 200,
                        RandomTopK = 4,     // choose among top 4 randomly
                        BlunderPercent = 20 // sometimes pick a not-best move
                    };
                case DifficultyLevel.Medium:
                    return new AISettings
                    {
                        Depth = 2,
                        TimeLimitMs = 350,
                        RandomTopK = 2,     // small randomness
                        BlunderPercent = 5
                    };
                default: // Hard
                    return new AISettings
                    {
                        Depth = 3,
                        TimeLimitMs = 700,
                        RandomTopK = 1,     // always best
                        BlunderPercent = 0
                    };
            }
        }
    }

    // Simple AI
    public static class ChessAI
    {
        private const int V_Pawn = 100;
        private const int V_Knight = 320;
        private const int V_Bishop = 330;
        private const int V_Rook = 500;
        private const int V_Queen = 900;
        private const int V_King = 20000;

        private const int MATE = 1_000_000;

        private static readonly Random _rng = new Random();

        
        public static Move? FindBestMove(Board position, int depth = 2, int timeLimitMs = 300)
        {
            var settings = new AISettings
            {
                Depth = depth,
                TimeLimitMs = timeLimitMs,
                RandomTopK = 1,
                BlunderPercent = 0
            };
            return FindBestMove(position, settings);
        }

        // New shape: use difficulty-derived AI settings.
        public static Move? FindBestMove(Board position, AISettings settings)
        {
            // Work on a clone so search never touches live board
            var root = CloneForSearch(position);
            var sw = Stopwatch.StartNew();

            var moves = root.GenerateLegalMoves().ToList();
            if (moves.Count == 0) return null;

            // Evaluate all root moves (so we can do "random among top K" or blunders)
            var scored = new List<(Move move, int score)>(moves.Count);

            int alpha = int.MinValue + 1;
            int beta = int.MaxValue - 1;

            foreach (var m in moves)
            {
                if (sw.ElapsedMilliseconds > settings.TimeLimitMs) break;

                var child = CloneForSearch(root);
                ApplyMoveInPlace(child, m);

                int score = Minimax(child, settings.Depth - 1, alpha, beta, sw, settings.TimeLimitMs);

                scored.Add((m, score));

                if (root.WhiteToMove)
                {
                    if (score > alpha) alpha = score;
                }
                else
                {
                    if (score < beta) beta = score;
                }
                if (alpha >= beta) break;
            }

            if (scored.Count == 0) return moves.First(); // time ran out instantly, fallback

            // Sort from White's POV
            if (root.WhiteToMove)
                scored.Sort((a, b) => b.score.CompareTo(a.score)); // high->low
            else
                scored.Sort((a, b) => a.score.CompareTo(b.score)); // low->high

            // Blunder chance: sometimes pick a worse move on purpose (Easy/Medium)
            if (settings.BlunderPercent > 0 && _rng.Next(100) < settings.BlunderPercent)
            {
                // pick from the worse half (but still legal)
                int start = scored.Count / 2;
                int idx = _rng.Next(start, scored.Count);
                return scored[idx].move;
            }

            // Otherwise: pick among top K randomly (K=1 => best only)
            int k = Math.Max(1, Math.Min(settings.RandomTopK, scored.Count));
            int pick = _rng.Next(k);
            return scored[pick].move;
        }

        private static int Minimax(Board pos, int depth, int alpha, int beta, Stopwatch sw, int timeLimitMs)
        {
            if (sw.ElapsedMilliseconds > timeLimitMs) return Evaluate(pos);
            if (depth <= 0) return Evaluate(pos);

            var moves = pos.GenerateLegalMoves().ToList();

            if (moves.Count == 0)
            {
                if (pos.IsInCheck(pos.WhiteToMove))
                    return pos.WhiteToMove ? -MATE : +MATE; // side to move is mated
                return 0; // stalemate
            }

            if (pos.WhiteToMove)
            {
                int best = int.MinValue;
                foreach (var m in moves)
                {
                    if (sw.ElapsedMilliseconds > timeLimitMs) break;

                    var child = CloneForSearch(pos);
                    ApplyMoveInPlace(child, m);

                    int score = Minimax(child, depth - 1, alpha, beta, sw, timeLimitMs);
                    if (score > best) best = score;
                    if (score > alpha) alpha = score;
                    if (alpha >= beta) break;
                }
                return best;
            }
            else
            {
                int best = int.MaxValue;
                foreach (var m in moves)
                {
                    if (sw.ElapsedMilliseconds > timeLimitMs) break;

                    var child = CloneForSearch(pos);
                    ApplyMoveInPlace(child, m);

                    int score = Minimax(child, depth - 1, alpha, beta, sw, timeLimitMs);
                    if (score < best) best = score;
                    if (score < beta) beta = score;
                    if (alpha >= beta) break;
                }
                return best;
            }
        }

        // Material-only evaluation: white - black
        private static int Evaluate(Board b)
        {
            int score = 0;
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    var p = b.Pieces[x, y];
                    if (p == Piece.None) continue;

                    int val = PieceValue(p);
                    if (IsWhite(p)) score += val; else score -= val;
                }
            }
            return score;
        }

        private static int PieceValue(Piece p)
        {
            switch (p)
            {
                case Piece.WhitePawn:
                case Piece.BlackPawn: return V_Pawn;
                case Piece.WhiteKnight:
                case Piece.BlackKnight: return V_Knight;
                case Piece.WhiteBishop:
                case Piece.BlackBishop: return V_Bishop;
                case Piece.WhiteRook:
                case Piece.BlackRook: return V_Rook;
                case Piece.WhiteQueen:
                case Piece.BlackQueen: return V_Queen;
                case Piece.WhiteKing:
                case Piece.BlackKing: return V_King;
                default: return 0;
            }
        }

        private static bool IsWhite(Piece p) => p >= Piece.WhitePawn && p <= Piece.WhiteKing;

        
        public static Board CloneForSearch(Board src)
        {
            var c = new Board();

            // copy pieces
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    c.Pieces[x, y] = src.Pieces[x, y];

            // side to move
            c.WhiteToMove = src.WhiteToMove;

            // AI doesn't need capture lists/history
            c.WhiteCaptures.Clear();
            c.BlackCaptures.Clear();

            return c;
        }

        // Minimal "make move" for the cloned search board
        private static void ApplyMoveInPlace(Board b, Move m)
        {
            var moving = b.Pieces[m.Fx, m.Fy];

            b.Pieces[m.Tx, m.Ty] = moving;
            b.Pieces[m.Fx, m.Fy] = Piece.None;

            // Simple promotion to queen (same rule as Board)
            if (moving == Piece.WhitePawn && m.Ty == 7)
                b.Pieces[m.Tx, m.Ty] = Piece.WhiteQueen;
            else if (moving == Piece.BlackPawn && m.Ty == 0)
                b.Pieces[m.Tx, m.Ty] = Piece.BlackQueen;

            b.WhiteToMove = !b.WhiteToMove;
        }
    }
}