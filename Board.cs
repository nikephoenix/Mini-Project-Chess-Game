
using System.Collections.Generic;

namespace Mini_Project_Chess_Game
{
    // I put piece type and color together in this enum.
    public enum Piece : byte
    {
        None = 0,
        // White
        WhitePawn, WhiteRook, WhiteKnight, WhiteBishop, WhiteQueen, WhiteKing,
        // Black
        BlackPawn, BlackRook, BlackKnight, BlackBishop, BlackQueen, BlackKing
    }

    // This is a simple struct so I can store coordinates.
    public struct P
    {
        public int X, Y;
        public P(int x, int y) { X = x; Y = y; }
    }

    // I use this to remember a move. I record capture and promotion too.
    public struct Move
    {
        public int Fx, Fy, Tx, Ty;
        public Piece Captured;
        public Piece Promotion; // I only promote to queen in this simple version
    }

    public class Board
    {
        public Piece[,] Pieces = new Piece[8, 8];

        // These lists keep track of what was captured (for the User Interface).
        public List<Piece> WhiteCaptures = new List<Piece>(); // white captured black pieces
        public List<Piece> BlackCaptures = new List<Piece>(); // black captured white pieces

        public bool WhiteToMove = true;

        private Stack<Move> _history = new Stack<Move>();

        public Board()
        {
            Reset();
        }

        // I set up the starting position here.
        public void Reset()
        {
            for (int x = 0; x < 8; x++)
                for (int y = 0; y < 8; y++)
                    Pieces[x, y] = Piece.None;

            for (int x = 0; x < 8; x++)
                Pieces[x, 1] = Piece.WhitePawn;
            for (int x = 0; x < 8; x++)
                Pieces[x, 6] = Piece.BlackPawn;

            Pieces[0, 0] = Pieces[7, 0] = Piece.WhiteRook;
            Pieces[1, 0] = Pieces[6, 0] = Piece.WhiteKnight;
            Pieces[2, 0] = Pieces[5, 0] = Piece.WhiteBishop;
            Pieces[3, 0] = Piece.WhiteQueen;
            Pieces[4, 0] = Piece.WhiteKing;

            Pieces[0, 7] = Pieces[7, 7] = Piece.BlackRook;
            Pieces[1, 7] = Pieces[6, 7] = Piece.BlackKnight;
            Pieces[2, 7] = Pieces[5, 7] = Piece.BlackBishop;
            Pieces[3, 7] = Piece.BlackQueen;
            Pieces[4, 7] = Piece.BlackKing;

            WhiteToMove = true;
            _history.Clear();
            WhiteCaptures.Clear();
            BlackCaptures.Clear();
        }

        // Little helpers so I can check colors easily.
        public bool IsWhite(Piece p) { return p >= Piece.WhitePawn && p <= Piece.WhiteKing; }
        public bool IsBlack(Piece p) { return p >= Piece.BlackPawn && p <= Piece.BlackKing; }

        private bool Inside(int x, int y) { return (uint)x < 8 && (uint)y < 8; }
        private bool Empty(int x, int y) { return Pieces[x, y] == Piece.None; }

        private bool OccupiedByOpponent(int x, int y, bool whiteSide)
        {
            Piece p = Pieces[x, y];
            if (p == Piece.None) return false;
            return IsWhite(p) != whiteSide;
        }

        // The UI calls this one. I only move if the move is legal.
        public bool TryMove(int fx, int fy, int tx, int ty)
        {
            foreach (Move m in GenerateLegalMoves())
            {
                if (m.Fx == fx && m.Fy == fy && m.Tx == tx && m.Ty == ty)
                {
                    MakeMove(m, true); // recordCapture = true because this is a real move
                    return true;
                }
            }
            return false;
        }

        // I use this when drawing dots for the selected square.
        public IEnumerable<Move> GenerateLegalMovesForSquare(int fx, int fy)
        {
            foreach (Move m in GenerateLegalMoves())
            {
                if (m.Fx == fx && m.Fy == fy) yield return m;
            }
        }

        // This creates all legal moves for the side to move.
        // I first make pseudo moves, then I simulate them,
        // and only keep moves that do NOT leave my king in check.
        public IEnumerable<Move> GenerateLegalMoves()
        {
            bool white = WhiteToMove;

            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    Piece p = Pieces[x, y];
                    if (p == Piece.None) continue;
                    if (IsWhite(p) != white) continue;

                    foreach (Move pm in GeneratePseudoMovesFrom(x, y))
                    {
                        MakeMove(pm, false);             // simulate (no capture list changes)
                        bool safe = !IsInCheck(white);   // is my king safe after the move?
                        UnmakeMove(false);               // undo simulate
                        if (safe) yield return pm;
                    }
                }
            }
        }

        // I check if a side is in check by seeing if its king square is attacked.
        public bool IsInCheck(bool white)
        {
            P king = FindKing(white);
            if (king.X < 0) return false; // should not happen
            return IsSquareAttacked(king.X, king.Y, !white);
        }

        // If I'm in check and I have no legal moves, it's checkmate.
        public bool IsCheckmate()
        {
            bool white = WhiteToMove;
            if (!IsInCheck(white)) return false;
            foreach (Move _ in GenerateLegalMoves()) return false; // if I have any move, not mate
            return true;
        }

        // If I'm NOT in check and I have no legal moves, it's a stalemate.
        public bool IsStalemate()
        {
            bool white = WhiteToMove;
            if (IsInCheck(white)) return false;
            foreach (Move _ in GenerateLegalMoves()) return false;
            return true;
        }

        private P FindKing(bool white)
        {
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    Piece p = Pieces[x, y];
                    if (white && p == Piece.WhiteKing) return new P(x, y);
                    if (!white && p == Piece.BlackKing) return new P(x, y);
                }
            }
            return new P(-1, -1);
        }

        // Here I check if a square is attacked by a color.
        // I handle pawns, knights, bishops/rooks/queens (rays), and kings.
        private bool IsSquareAttacked(int x, int y, bool byWhite)
        {
            // Pawns (white attacks up, black attacks down)
            int pawnDir = byWhite ? +1 : -1;
            int px1 = x - 1, py1 = y - pawnDir;
            int px2 = x + 1, py2 = y - pawnDir;

            if (Inside(px1, py1))
            {
                Piece p1 = Pieces[px1, py1];
                if (byWhite && p1 == Piece.WhitePawn) return true;
                if (!byWhite && p1 == Piece.BlackPawn) return true;
            }
            if (Inside(px2, py2))
            {
                Piece p2 = Pieces[px2, py2];
                if (byWhite && p2 == Piece.WhitePawn) return true;
                if (!byWhite && p2 == Piece.BlackPawn) return true;
            }

            // Knights
            int[] kdx = { -2, -2, -1, -1, 1, 1, 2, 2 };
            int[] kdy = { -1, 1, -2, 2, -2, 2, -1, 1 };
            for (int i = 0; i < 8; i++)
            {
                int nx = x + kdx[i], ny = y + kdy[i];
                if (!Inside(nx, ny)) continue;
                Piece pk = Pieces[nx, ny];
                if (byWhite && pk == Piece.WhiteKnight) return true;
                if (!byWhite && pk == Piece.BlackKnight) return true;
            }

            // Bishop/Queen diagonals
            if (RayAttacks(x, y, +1, +1, byWhite, true, false)) return true;
            if (RayAttacks(x, y, +1, -1, byWhite, true, false)) return true;
            if (RayAttacks(x, y, -1, +1, byWhite, true, false)) return true;
            if (RayAttacks(x, y, -1, -1, byWhite, true, false)) return true;

            // Rook/Queen lines
            if (RayAttacks(x, y, +1, 0, byWhite, false, true)) return true;
            if (RayAttacks(x, y, -1, 0, byWhite, false, true)) return true;
            if (RayAttacks(x, y, 0, +1, byWhite, false, true)) return true;
            if (RayAttacks(x, y, 0, -1, byWhite, false, true)) return true;

            // King (adjacent squares)
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = x + dx, ny = y + dy;
                    if (!Inside(nx, ny)) continue;
                    Piece pk = Pieces[nx, ny];
                    if (byWhite && pk == Piece.WhiteKing) return true;
                    if (!byWhite && pk == Piece.BlackKing) return true;
                }
            }

            return false;
        }

        // This checks along a direction to see if a bishop/rook/queen attacks.
        private bool RayAttacks(int x, int y, int dx, int dy, bool byWhite, bool bishopLike, bool rookLike)
        {
            int nx = x + dx, ny = y + dy;
            while (Inside(nx, ny))
            {
                Piece p = Pieces[nx, ny];
                if (p != Piece.None)
                {
                    if (byWhite && IsWhite(p))
                    {
                        if (bishopLike && (p == Piece.WhiteBishop || p == Piece.WhiteQueen)) return true;
                        if (rookLike && (p == Piece.WhiteRook || p == Piece.WhiteQueen)) return true;
                    }
                    else if (!byWhite && IsBlack(p))
                    {
                        if (bishopLike && (p == Piece.BlackBishop || p == Piece.BlackQueen)) return true;
                        if (rookLike && (p == Piece.BlackRook || p == Piece.BlackQueen)) return true;
                    }
                    return false; // a piece blocks further travel
                }
                nx += dx; ny += dy;
            }
            return false;
        }

        // I make a move here. The flag tells me if I should record captures for the UI.
        private void MakeMove(Move m, bool recordCapture)
        {
            Piece moving = Pieces[m.Fx, m.Fy];

            m.Captured = Pieces[m.Tx, m.Ty]; // remember what was on the target square

            Pieces[m.Tx, m.Ty] = moving;
            Pieces[m.Fx, m.Fy] = Piece.None;

            // Simple promotion: always to queen
            if (moving == Piece.WhitePawn && m.Ty == 7)
            {
                Pieces[m.Tx, m.Ty] = Piece.WhiteQueen;
                m.Promotion = Piece.WhiteQueen;
            }
            else if (moving == Piece.BlackPawn && m.Ty == 0)
            {
                Pieces[m.Tx, m.Ty] = Piece.BlackQueen;
                m.Promotion = Piece.BlackQueen;
            }
            else
            {
                m.Promotion = Piece.None;
            }

            // If this is a real move (not simulation), add to capture lists for the UI.
            if (recordCapture && m.Captured != Piece.None)
            {
                if (IsWhite(m.Captured)) BlackCaptures.Add(m.Captured);
                else WhiteCaptures.Add(m.Captured);
            }

            _history.Push(m);
            WhiteToMove = !WhiteToMove; // switch turns
        }

        // I undo the last move. The flag tells me if I should undo capture lists.
        private void UnmakeMove(bool recordedCapture)
        {
            Move m = _history.Pop();

            WhiteToMove = !WhiteToMove; // switch turn back

            // If there was a promotion, I turn it back into a pawn.
            Piece pieceNow = Pieces[m.Tx, m.Ty];
            if (m.Promotion == Piece.WhiteQueen) pieceNow = Piece.WhitePawn;
            else if (m.Promotion == Piece.BlackQueen) pieceNow = Piece.BlackPawn;

            // Put the moving piece back and restore the captured piece.
            Pieces[m.Fx, m.Fy] = pieceNow;
            Pieces[m.Tx, m.Ty] = m.Captured;

            // If this was a real move (not simulation), remove from capture lists.
            if (recordedCapture && m.Captured != Piece.None)
            {
                if (IsWhite(m.Captured))
                {
                    if (BlackCaptures.Count > 0) BlackCaptures.RemoveAt(BlackCaptures.Count - 1);
                }
                else
                {
                    if (WhiteCaptures.Count > 0) WhiteCaptures.RemoveAt(WhiteCaptures.Count - 1);
                }
            }
        }

        private IEnumerable<Move> GeneratePseudoMovesFrom(int fx, int fy)
        {
            Piece p = Pieces[fx, fy];
            if (p == Piece.None) yield break;

            bool white = IsWhite(p);

            // ---------------- Pawns (now with 2-square start move) ----------------
            if (p == Piece.WhitePawn || p == Piece.BlackPawn)
            {
                int dir = white ? +1 : -1;   // white moves "up" (y+1), black moves "down" (y-1)
                int ny1 = fy + dir;          // one step ahead

                // 1-square forward (must be empty)
                if (Inside(fx, ny1) && Empty(fx, ny1))
                {
                    yield return new Move { Fx = fx, Fy = fy, Tx = fx, Ty = ny1 };

                    // 2-square forward from the starting rank (both squares must be empty)
                    bool onStart = white ? (fy == 1) : (fy == 6);
                    if (onStart)
                    {
                        int ny2 = fy + 2 * dir;
                        if (Inside(fx, ny2) && Empty(fx, ny2))
                        {
                            yield return new Move { Fx = fx, Fy = fy, Tx = fx, Ty = ny2 };
                        }
                    }
                }

                // Diagonal captures (one square forward-left/right if an opponent is there)
                int nxL = fx - 1, nxR = fx + 1;
                if (Inside(nxL, ny1) && OccupiedByOpponent(nxL, ny1, white))
                    yield return new Move { Fx = fx, Fy = fy, Tx = nxL, Ty = ny1 };
                if (Inside(nxR, ny1) && OccupiedByOpponent(nxR, ny1, white))
                    yield return new Move { Fx = fx, Fy = fy, Tx = nxR, Ty = ny1 };
            }
            // ---------------- Knights ----------------
            else if (p == Piece.WhiteKnight || p == Piece.BlackKnight)
            {
                int[] dx = { -2, -2, -1, -1, 1, 1, 2, 2 };
                int[] dy = { -1, 1, -2, 2, -2, 2, -1, 1 };
                for (int i = 0; i < 8; i++)
                {
                    int nx = fx + dx[i], ny = fy + dy[i];
                    if (!Inside(nx, ny)) continue;
                    if (Pieces[nx, ny] == Piece.None || OccupiedByOpponent(nx, ny, white))
                        yield return new Move { Fx = fx, Fy = fy, Tx = nx, Ty = ny };
                }
            }
            // ---------------- Bishops / Rooks / Queens (sliding) ----------------
            else if (p == Piece.WhiteBishop || p == Piece.BlackBishop ||
                     p == Piece.WhiteRook || p == Piece.BlackRook ||
                     p == Piece.WhiteQueen || p == Piece.BlackQueen)
            {
                bool bishopLike = p == Piece.WhiteBishop || p == Piece.BlackBishop || p == Piece.WhiteQueen || p == Piece.BlackQueen;
                bool rookLike = p == Piece.WhiteRook || p == Piece.BlackRook || p == Piece.WhiteQueen || p == Piece.BlackQueen;

                if (bishopLike)
                {
                    foreach (Move m in RayMoves(fx, fy, +1, +1, white)) yield return m;
                    foreach (Move m in RayMoves(fx, fy, +1, -1, white)) yield return m;
                    foreach (Move m in RayMoves(fx, fy, -1, +1, white)) yield return m;
                    foreach (Move m in RayMoves(fx, fy, -1, -1, white)) yield return m;
                }
                if (rookLike)
                {
                    foreach (Move m in RayMoves(fx, fy, +1, 0, white)) yield return m;
                    foreach (Move m in RayMoves(fx, fy, -1, 0, white)) yield return m;
                    foreach (Move m in RayMoves(fx, fy, 0, +1, white)) yield return m;
                    foreach (Move m in RayMoves(fx, fy, 0, -1, white)) yield return m;
                }
            }
            // ---------------- King (no castling in this simple version) ----------------
            else if (p == Piece.WhiteKing || p == Piece.BlackKing)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = fx + dx, ny = fy + dy;
                        if (!Inside(nx, ny)) continue;
                        if (Pieces[nx, ny] == Piece.None || OccupiedByOpponent(nx, ny, white))
                            yield return new Move { Fx = fx, Fy = fy, Tx = nx, Ty = ny };
                    }
                }
            }
        }
        

        // Sliding moves for bishop/rook/queen
        private IEnumerable<Move> RayMoves(int fx, int fy, int dx, int dy, bool white)
        {
            int x = fx + dx, y = fy + dy;
            while (Inside(x, y))
            {
                if (Pieces[x, y] == Piece.None)
                {
                    yield return new Move { Fx = fx, Fy = fy, Tx = x, Ty = y };
                }
                else
                {
                    if (OccupiedByOpponent(x, y, white))
                        yield return new Move { Fx = fx, Fy = fy, Tx = x, Ty = y };
                    yield break; // blocked
                }
                x += dx; y += dy;
            }
        }
    }

    // I use Unicode characters to draw the pieces on screen.
    public static class PieceGlyphs
    {
        public static string Get(Piece p)
        {
            switch (p)
            {
                case Piece.WhitePawn: return "♙";
                case Piece.WhiteRook: return "♖";
                case Piece.WhiteKnight: return "♘";
                case Piece.WhiteBishop: return "♗";
                case Piece.WhiteQueen: return "♕";
                case Piece.WhiteKing: return "♔";

                case Piece.BlackPawn: return "♟";
                case Piece.BlackRook: return "♜";
                case Piece.BlackKnight: return "♞";
                case Piece.BlackBishop: return "♝";
                case Piece.BlackQueen: return "♛";
                case Piece.BlackKing: return "♚";
                default: return "";
            }
        }
    }
}