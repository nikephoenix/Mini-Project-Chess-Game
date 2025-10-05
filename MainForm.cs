using System;
using System.Linq;
using System.Windows.Forms;

namespace Mini_Project_Chess_Game
{
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();

            // Default difficulty
            cmbDifficulty.SelectedIndex = 0; // Easy

            chessBoard.TurnChanged += (s, e) => UpdateStatusFromBoard();
            chessBoard.BoardMessage += (s, message) => { lblStatus.Text = message; };

            UpdateStatusFromBoard();
        }

        private void btnNewGame_Click(object sender, EventArgs e)
        {
            chessBoard.NewGame();
            UpdateStatusFromBoard();
        }

        private void cmbDifficulty_SelectedIndexChanged(object sender, EventArgs e)
        {
            switch (cmbDifficulty.SelectedIndex)
            {
                case 0: chessBoard.Difficulty = DifficultyLevel.Easy; break;
                case 1: chessBoard.Difficulty = DifficultyLevel.Medium; break;
                case 2: chessBoard.Difficulty = DifficultyLevel.Hard; break;
                default: chessBoard.Difficulty = DifficultyLevel.Medium; break;
            }

            // Optional: show a quick message
            lblStatus.Text = $"Difficulty set to {cmbDifficulty.SelectedItem}";
        }

        private void UpdateStatusFromBoard()
        {
            bool whiteToMove = chessBoard.WhiteTurn;

            var whiteCaps = chessBoard.GetWhiteCaptures().Select(PieceGlyphs.Get).ToArray();
            var blackCaps = chessBoard.GetBlackCaptures().Select(PieceGlyphs.Get).ToArray();

            lblWhiteCaptures.Text = "White Captures: " + (whiteCaps.Length == 0 ? "(none)" : string.Join(" ", whiteCaps));
            lblBlackCaptures.Text = "Black Captures: " + (blackCaps.Length == 0 ? "(none)" : string.Join(" ", blackCaps));

            if (chessBoard.IsCheckmate())
                lblStatus.Text = whiteToMove ? "Checkmate! Black wins." : "Checkmate! White wins.";
            else if (chessBoard.IsStalemate())
                lblStatus.Text = "Stalemate. Draw.";
            else if (chessBoard.IsCheckOnSideToMove())
                lblStatus.Text = whiteToMove ? "White to move — CHECK!" : "Black to move — CHECK!";
            else
                lblStatus.Text = whiteToMove ? "White to move" : "Black to move";
        }
    }
}