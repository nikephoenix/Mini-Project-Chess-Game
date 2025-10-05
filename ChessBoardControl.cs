using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;        
using System.Threading.Tasks;     
using System.Windows.Forms;

namespace Mini_Project_Chess_Game

{
    public class ChessBoardControl : Control
    {
        private readonly Board _board = new Board();
        private Point? _selected;

        public event EventHandler? TurnChanged;
        public event EventHandler<string>? BoardMessage;

        // Who does the computer play?
        public bool ComputerPlaysBlack = true;         // true: human = White; false: computer = White (computer moves first)
        public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Medium;

        private bool _aiThinking = false;

        public ChessBoardControl()
        {
            DoubleBuffered = true;
            MinimumSize = new Size(320, 320);
            _board.Reset();
            MouseClick += OnMouseClick;
        }

        // Helpers for the form
        public bool WhiteTurn => _board.WhiteToMove;
        public bool IsCheckOnSideToMove() => _board.IsInCheck(_board.WhiteToMove);
        public bool IsCheckmate() => _board.IsCheckmate();
        public bool IsStalemate() => _board.IsStalemate();
        public IEnumerable<Piece> GetWhiteCaptures() => _board.WhiteCaptures;
        public IEnumerable<Piece> GetBlackCaptures() => _board.BlackCaptures;

        public void NewGame()
        {
            _selected = null;
            _board.Reset();
            Invalidate();

            TurnChanged?.Invoke(this, EventArgs.Empty);
            BoardMessage?.Invoke(this, _board.WhiteToMove ? "White to move" : "Black to move");

            // If computer should move first, trigger it 
            TryComputerTurn();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            int n = 8;
            float cell = Math.Min(ClientSize.Width, ClientSize.Height) / (float)n;
            float offX = (ClientSize.Width - n * cell) / 2f;
            float offY = (ClientSize.Height - n * cell) / 2f;

            // 1) Squares
            for (int r = 0; r < n; r++)
            {
                for (int f = 0; f < n; f++)
                {
                    bool dark = ((r + f) % 2 == 1);
                    using var b = new SolidBrush(dark ? Color.SaddleBrown : Color.BurlyWood);
                    g.FillRectangle(b, offX + f * cell, offY + r * cell, cell, cell);
                }
            }

            // 2) Selection + legal moves
            if (_selected.HasValue)
            {
                var sq = _selected.Value;
                using var pen = new Pen(Color.FromArgb(210, 50, 150, 255), 3f);
                g.DrawRectangle(pen, offX + sq.X * cell, offY + sq.Y * cell, cell, cell);

                foreach (var m in _board.GenerateLegalMovesForSquare(sq.X, sq.Y))
                {
                    using var dot = new SolidBrush(Color.FromArgb(110, 30, 144, 255));
                    float cx = offX + (m.Tx + 0.5f) * cell;
                    float cy = offY + (m.Ty + 0.5f) * cell;
                    float r = cell * 0.16f;
                    g.FillEllipse(dot, cx - r, cy - r, 2 * r, 2 * r);
                }
            }

            // 3) Pieces (Unicode centered)
            using var font = new Font("Segoe UI Symbol", cell * 0.62f, FontStyle.Bold, GraphicsUnit.Pixel);
            var center = new StringFormat(StringFormatFlags.NoWrap)
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            for (int r = 0; r < n; r++)
            {
                for (int f = 0; f < n; f++)
                {
                    var p = _board.Pieces[f, r];
                    if (p == Piece.None) continue;

                    string glyph = PieceGlyphs.Get(p);
                    var fill = _board.IsWhite(p) ? Color.White : Color.Black;

                    var rect = new RectangleF(offX + f * cell, offY + r * cell, cell, cell);

                    g.DrawString(glyph, font, Brushes.Black,
                        new RectangleF(rect.X + 1, rect.Y + 1, rect.Width, rect.Height), center);

                    using var brush = new SolidBrush(fill);
                    g.DrawString(glyph, font, brush, rect, center);
                }
            }
        }

        // Only allow user clicks on the human's turn
        private bool IsHumansTurn()
        {
            // If computer plays Black => human plays White (and vice versa)
            bool humanPlaysWhite = ComputerPlaysBlack; // FIXED mapping
            return (humanPlaysWhite && _board.WhiteToMove) ||
                   (!humanPlaysWhite && !_board.WhiteToMove);
        }

        private void OnMouseClick(object? sender, MouseEventArgs e)
        {
            if (_aiThinking) return;           // block while computer is thinking
            if (!IsHumansTurn())               // block clicks on computer's turn
            {
                BoardMessage?.Invoke(this, "Computer's turn...");
                return;
            }

            int n = 8;
            float cell = Math.Min(ClientSize.Width, ClientSize.Height) / (float)n;
            float offX = (ClientSize.Width - n * cell) / 2f;
            float offY = (ClientSize.Height - n * cell) / 2f;

            int file = (int)Math.Floor((e.X - offX) / cell);
            int rank = (int)Math.Floor((e.Y - offY) / cell);
            if (file < 0 || file >= 8 || rank < 0 || rank >= 8) return;

            if (_selected == null)
            {
                var piece = _board.Pieces[file, rank];
                if (piece != Piece.None && _board.IsWhite(piece) == _board.WhiteToMove)
                {
                    _selected = new Point(file, rank);
                }
            }
            else
            {
                var src = _selected.Value;

                if (src.X == file && src.Y == rank)
                {
                    _selected = null;
                    Invalidate();
                    return;
                }

                bool moved = _board.TryMove(src.X, src.Y, file, rank);

                _selected = null;
                Invalidate();

                if (moved)
                {
                    TurnChanged?.Invoke(this, EventArgs.Empty);

                    if (_board.IsCheckmate())
                        BoardMessage?.Invoke(this, _board.WhiteToMove ? "Checkmate! Black wins." : "Checkmate! White wins.");
                    else if (_board.IsStalemate())
                        BoardMessage?.Invoke(this, "Stalemate. Draw.");
                    else if (_board.IsInCheck(_board.WhiteToMove))
                        BoardMessage?.Invoke(this, _board.WhiteToMove ? "White to move — CHECK!" : "Black to move — CHECK!");
                    else
                        BoardMessage?.Invoke(this, _board.WhiteToMove ? "White to move" : "Black to move");

                    // Let the computer reply 
                    TryComputerTurn();
                }
            }

            Invalidate();
        }

        // Run the AI in the background and then apply the move on the UI thread.
        private async void TryComputerTurn()
        {
            bool aiTurn = (ComputerPlaysBlack && !_board.WhiteToMove) ||
                          (!ComputerPlaysBlack && _board.WhiteToMove);

            if (!aiTurn || _aiThinking) return;

            // Clear any stale user selection before AI starts
            _selected = null;
            Invalidate();

            _aiThinking = true;
            BoardMessage?.Invoke(this, "Computer thinking...");

            // Clone for search so we don't touch the live board while thinking
            var snapshot = ChessAI.CloneForSearch(_board);

            var settings = AISettings.FromDifficulty(Difficulty);

            Move? best = await Task.Run(() =>
                ChessAI.FindBestMove(snapshot, settings)
            );

            if (best.HasValue)
            {
                _board.TryMove(best.Value.Fx, best.Value.Fy, best.Value.Tx, best.Value.Ty);
                Invalidate();
                TurnChanged?.Invoke(this, EventArgs.Empty);

                if (_board.IsCheckmate())
                    BoardMessage?.Invoke(this, _board.WhiteToMove ? "Checkmate! Black wins." : "Checkmate! White wins.");
                else if (_board.IsStalemate())
                    BoardMessage?.Invoke(this, "Stalemate. Draw.");
                else if (_board.IsInCheck(_board.WhiteToMove))
                    BoardMessage?.Invoke(this, _board.WhiteToMove ? "White to move — CHECK!" : "Black to move — CHECK!");
                else
                    BoardMessage?.Invoke(this, _board.WhiteToMove ? "White to move" : "Black to move");
            }

            _aiThinking = false;

            // If still computer's turn 
            aiTurn = (ComputerPlaysBlack && !_board.WhiteToMove) ||
                     (!ComputerPlaysBlack && _board.WhiteToMove);
            if (aiTurn) TryComputerTurn();
        }
    }
}
