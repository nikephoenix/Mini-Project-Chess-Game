using System.Windows.Forms;


namespace Mini_Project_Chess_Game
{
    partial class MainForm
    {
        private ChessBoardControl chessBoard;
        private Label lblStatus;
        private Button btnNewGame;
        private Label lblWhiteCaptures;
        private Label lblBlackCaptures;
        private ComboBox cmbDifficulty;      
        private Label lblDifficulty;

        private void InitializeComponent()
        {
            chessBoard = new ChessBoardControl();
            lblStatus = new Label();
            btnNewGame = new Button();
            lblWhiteCaptures = new Label();
            lblBlackCaptures = new Label();
            cmbDifficulty = new ComboBox();
            lblDifficulty = new Label();
            SuspendLayout();
            // 
            // chessBoard
            // 
            chessBoard.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            chessBoard.Difficulty = DifficultyLevel.Medium;
            chessBoard.Location = new Point(12, 12);
            chessBoard.MinimumSize = new Size(320, 320);
            chessBoard.Name = "chessBoard";
            chessBoard.Size = new Size(934, 854);
            chessBoard.TabIndex = 0;
            // 
            // lblStatus
            // 
            lblStatus.Anchor = AnchorStyles.Bottom;
            lblStatus.AutoSize = true;
            lblStatus.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblStatus.Location = new Point(327, 880);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(182, 32);
            lblStatus.TabIndex = 1;
            lblStatus.Text = "White to move";
            // 
            // btnNewGame
            // 
            btnNewGame.Anchor = AnchorStyles.Bottom;
            btnNewGame.Location = new Point(620, 881);
            btnNewGame.Name = "btnNewGame";
            btnNewGame.Size = new Size(122, 35);
            btnNewGame.TabIndex = 2;
            btnNewGame.Text = "New Game";
            btnNewGame.UseVisualStyleBackColor = true;
            btnNewGame.Click += btnNewGame_Click;
            // 
            // lblWhiteCaptures
            // 
            lblWhiteCaptures.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblWhiteCaptures.AutoSize = true;
            lblWhiteCaptures.Location = new Point(12, 879);
            lblWhiteCaptures.Name = "lblWhiteCaptures";
            lblWhiteCaptures.Size = new Size(192, 25);
            lblWhiteCaptures.TabIndex = 3;
            lblWhiteCaptures.Text = "White Captures: (none)";
            // 
            // lblBlackCaptures
            // 
            lblBlackCaptures.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblBlackCaptures.AutoSize = true;
            lblBlackCaptures.Location = new Point(12, 899);
            lblBlackCaptures.Name = "lblBlackCaptures";
            lblBlackCaptures.Size = new Size(186, 25);
            lblBlackCaptures.TabIndex = 4;
            lblBlackCaptures.Text = "Black Captures: (none)";
            // 
            // cmbDifficulty
            // 
            cmbDifficulty.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            cmbDifficulty.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDifficulty.FormattingEnabled = true;
            cmbDifficulty.Items.AddRange(new object[] { "Easy", "Medium", "Hard" });
            cmbDifficulty.Location = new Point(839, 881);
            cmbDifficulty.Name = "cmbDifficulty";
            cmbDifficulty.Size = new Size(80, 33);
            cmbDifficulty.TabIndex = 6;
            cmbDifficulty.SelectedIndexChanged += cmbDifficulty_SelectedIndexChanged;
            // 
            // lblDifficulty
            // 
            lblDifficulty.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblDifficulty.AutoSize = true;
            lblDifficulty.Location = new Point(758, 886);
            lblDifficulty.Name = "lblDifficulty";
            lblDifficulty.Size = new Size(86, 25);
            lblDifficulty.TabIndex = 5;
            lblDifficulty.Text = "Difficulty:";
            // 
            // MainForm
            // 
            ClientSize = new Size(974, 924);
            Controls.Add(cmbDifficulty);
            Controls.Add(lblDifficulty);
            Controls.Add(lblBlackCaptures);
            Controls.Add(lblWhiteCaptures);
            Controls.Add(btnNewGame);
            Controls.Add(lblStatus);
            Controls.Add(chessBoard);
            Name = "MainForm";
            Text = "Simple Chess: User Plays White, Computer Plays Black, White Moves First, Queen Promotion Only";
            ResumeLayout(false);
            PerformLayout();
        }
    }
}