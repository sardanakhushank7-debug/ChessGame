
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Group3FinalRAD
{
    public partial class Form1 : Form
    {
        private ListBox historyList;
        private int moveNumber = 1;

        private System.Windows.Forms.Timer chessTimer;
        private int whiteTime = 300;
        private int blackTime = 300;

        private Label whiteClockLabel;
        private Label blackClockLabel;

        // Track repeated board positions.
        private Dictionary<string, int> positionCounts =
            new Dictionary<string, int>();

        // Count half-moves without a pawn move or capture.
        private int halfmoveClock = 0;

        // Track captured pieces.
        private List<string> whiteCaptured = new List<string>();
        private List<string> blackCaptured = new List<string>();

        // UI controls.
        private Label capturedLabel;
        private Button newGameButton;

        // Main chess game objects
        private Board board = new Board();

        // Computer opponent
        private AIPlayer computer = new AIPlayer();
        private bool playAgainstComputer = true;

        // Buttons representing the 64 chess squares
        private Button[,] squareButtons = new Button[8, 8];

        // Currently selected piece
        private int selectedRow = -1;
        private int selectedCol = -1;

        // Legal moves for the selected piece
        private List<Move> legalMoves = new List<Move>();

        private Label statusLabel;
        private bool gameOver = false;

        public Form1()
        {
            InitializeComponent();

            // Let players choose their game mode.
            DialogResult choice = MessageBox.Show(
                "YES = Player vs Computer\nNO = Two Players",
                "Choose Game Mode",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            playAgainstComputer = choice == DialogResult.Yes;

            Text = playAgainstComputer
                ? "Chess - Player vs Computer"
                : "Chess - Two Players";

            // Set up the game
            board.SetupStartPosition();
            ResetDrawTracking();

            // Configure the window
            Text = "Chess Game";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(720, 780);
            MinimumSize = new Size(600, 650);

            CreateChessInterface();
            RefreshBoard();
            UpdateStatus();
        }



        // Create the chessboard and status area
        private void CreateChessInterface()
        {
            TableLayoutPanel mainLayout = new TableLayoutPanel();

            mainLayout.Dock = DockStyle.Fill;
            mainLayout.RowCount = 3;
            mainLayout.ColumnCount = 1;

            mainLayout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 12));

            mainLayout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 80));

            mainLayout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 8));

            Controls.Add(mainLayout);

            // Create the 8 x 8 chessboard
            TableLayoutPanel chessGrid = new TableLayoutPanel();

            chessGrid.Dock = DockStyle.Fill;
            chessGrid.Padding = new Padding(10);
            chessGrid.RowCount = 8;
            chessGrid.ColumnCount = 8;
            chessGrid.Margin = new Padding(0);

            for (int i = 0; i < 8; i++)
            {
                chessGrid.RowStyles.Add(
                    new RowStyle(SizeType.Percent, 12.5f));

                chessGrid.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 12.5f));
            }

            // Create all 64 square buttons
            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    Button square = new Button();

                    square.Dock = DockStyle.Fill;
                    square.Margin = new Padding(0);
                    square.FlatStyle = FlatStyle.Flat;
                    square.FlatAppearance.BorderSize = 0;

                    square.Font = new Font(
                        "Segoe UI Symbol",
                        28,
                        FontStyle.Regular);

                    square.UseVisualStyleBackColor = false;

                    // Store the square's position
                    square.Tag = new Point(col, row);

                    // Handle clicks
                    square.Click += Square_Click;

                    squareButtons[row, col] = square;

                    chessGrid.Controls.Add(square, col, row);
                }
            }

            // Display whose turn it is
            statusLabel = new Label();

            statusLabel.Dock = DockStyle.Fill;
            statusLabel.TextAlign = ContentAlignment.MiddleCenter;
            statusLabel.Font = new Font(
                "Segoe UI",
                14,
                FontStyle.Bold);

            statusLabel.Text = "White to move";

            // Top toolbar with restart and captured pieces.
            FlowLayoutPanel topPanel = new FlowLayoutPanel();
            topPanel.Dock = DockStyle.Fill;
            topPanel.Padding = new Padding(10);

            newGameButton = new Button();
            newGameButton.Text = "New Game";
            newGameButton.Width = 110;
            newGameButton.Height = 35;
           
            // Connect the button to the restart method.
            newGameButton.Click += NewGameButton_Click;


            capturedLabel = new Label();
            capturedLabel.AutoSize = true;
            capturedLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            capturedLabel.Text = "White captured: None\nBlack captured: None";
            capturedLabel.Margin = new Padding(20, 0, 0, 0);

            // Display each player's remaining time.
            whiteClockLabel = new Label();
            whiteClockLabel.AutoSize = true;
            whiteClockLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            whiteClockLabel.Text = "White: 05:00";

            blackClockLabel = new Label();
            blackClockLabel.AutoSize = true;
            blackClockLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            blackClockLabel.Text = "Black: 05:00";

            topPanel.Controls.Add(whiteClockLabel);
            topPanel.Controls.Add(blackClockLabel);

            // Display the history of moves.
            historyList = new ListBox();
            historyList.Width = 260;
            historyList.Height = 65;
            historyList.Font = new Font("Segoe UI", 9);
            historyList.HorizontalScrollbar = true;

            // Start the chess clock.
            chessTimer = new System.Windows.Forms.Timer();
            chessTimer.Interval = 1000;
            chessTimer.Tick += ChessTimer_Tick;
            chessTimer.Start();

            topPanel.Controls.Add(newGameButton);
            topPanel.Controls.Add(capturedLabel);
            topPanel.Controls.Add(historyList);

            mainLayout.Controls.Add(topPanel, 0, 0);
            mainLayout.Controls.Add(chessGrid, 0, 1);
            mainLayout.Controls.Add(statusLabel, 0, 2);

           
        }

        private void NewGameButton_Click(object sender, EventArgs e)
        {
            StartNewGame();

            MessageBox.Show("New game started!");
        }
        // Refresh the pieces and square colours

        private void ChessTimer_Tick(object sender, EventArgs e)
        {
            if (gameOver)
            {
                chessTimer.Stop();
                return;
            }

            // Reduce the time for the player whose turn it is.
            if (board.Turn == PieceColor.White)
                whiteTime--;
            else
                blackTime--;

            // Update the clock display.
            whiteClockLabel.Text = $"White: {whiteTime / 60:D2}:{whiteTime % 60:D2}";
            blackClockLabel.Text = $"Black: {blackTime / 60:D2}:{blackTime % 60:D2}";

            // Check whether a player has run out of time.
            if (whiteTime <= 0 || blackTime <= 0)
            {
                gameOver = true;
                chessTimer.Stop();

                string winner = whiteTime <= 0 ? "Black" : "White";

                statusLabel.Text = $"{winner} wins on time!";
                MessageBox.Show($"{winner} wins on time!", "Time's Up!");
            }
        }
        private void RefreshBoard()
        {
            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    Button square = squareButtons[row, col];
                    Piece piece = board.Squares[row, col];

                    // Display the chess piece.
                    square.Text = piece == null ? "" : piece.Symbol;

                    // Alternate light and dark squares.
                    square.BackColor = (row + col) % 2 == 0
                        ? Color.FromArgb(240, 217, 181)
                        : Color.FromArgb(181, 136, 99);

                    // Highlight the selected piece.
                    if (row == selectedRow && col == selectedCol)
                    {
                        square.BackColor = Color.Gold;
                    }

                    // Highlight legal moves and capture opportunities.
                    foreach (Move move in legalMoves)
                    {
                        if (move.ToRow == row && move.ToCol == col)
                        {
                            Piece target = board.Squares[row, col];

                            square.BackColor = target == null
                                ? Color.LightGreen
                                : Color.IndianRed;

                            break;
                        }
                    }
                    // Highlight the king when it is in check.
                    if (piece != null &&
                        piece.Type == PieceType.King &&
                        board.IsInCheck(piece.Color))
                    {
                        square.BackColor = Color.OrangeRed;
                    }
                }
            }
        }

        // Reset draw tracking for a new game.
        private void ResetDrawTracking()
        {
            halfmoveClock = 0;
            positionCounts.Clear();

            RecordCurrentPosition();
        }

        // Count the current board position.
        private void RecordCurrentPosition()
        {
            string key = board.GetPositionKey();

            if (!positionCounts.ContainsKey(key))
                positionCounts[key] = 0;

            positionCounts[key]++;
        }

        // Update the 50-move counter before executing a move.
        private void TrackDrawMove(Move move)
        {
            Piece movingPiece = board.Squares[move.FromRow, move.FromCol];
            Piece target = board.Squares[move.ToRow, move.ToCol];

            bool enPassantCapture =
                movingPiece.Type == PieceType.Pawn &&
                move.FromCol != move.ToCol &&
                move.ToRow == board.EnPassantTargetRow &&
                move.ToCol == board.EnPassantTargetCol;

            if (movingPiece.Type == PieceType.Pawn ||
                target != null ||
                enPassantCapture)
            {
                halfmoveClock = 0;
            }
            else
            {
                halfmoveClock++;
            }
        }

        // Handle a click on any chess square
        private void Square_Click(object sender, EventArgs e)
        {
            if (gameOver)
                return;

            Button clickedButton = sender as Button;
            Point position = (Point)clickedButton.Tag;

            int row = position.Y;
            int col = position.X;

            Piece clickedPiece = board.Squares[row, col];

            // If a piece is already selected, check for a legal move
            if (selectedRow != -1)
            {
                List<Move> destinationMoves = legalMoves
    .Where(m => m.ToRow == row && m.ToCol == col)
    .ToList();

                Move selectedMove = destinationMoves.FirstOrDefault();

                if (destinationMoves.Any(m => m.Promotion.HasValue))
                {
                    PieceType promotion = ChoosePromotion();

                    selectedMove = destinationMoves.FirstOrDefault(
                        m => m.Promotion == promotion);
                }

                if (selectedMove != null)
                {
                    // Execute the human player's move.
                    TrackDrawMove(selectedMove);
                    RecordMove(selectedMove);
                    RecordCapture(selectedMove, board.Turn);
                    board.MakeMove(selectedMove);
                    RecordCurrentPosition();

                    selectedRow = -1;
                    selectedCol = -1;
                    legalMoves.Clear();

                    RefreshBoard();
                    UpdateStatus();

                    // Let the computer play as Black.
                    if (playAgainstComputer && !gameOver && board.Turn == PieceColor.Black)
                    {
                        Move computerMove = computer.ChooseMove(board);

                        if (computerMove != null)
                        {
                            TrackDrawMove(computerMove);
                            RecordMove(computerMove);
                            RecordCapture(computerMove, board.Turn);
                            board.MakeMove(computerMove);
                            RecordCurrentPosition();
                        }

                        RefreshBoard();
                        UpdateStatus();
                    }

                    return;
                }
            }

            // Select a piece belonging to the current player
            if (clickedPiece != null &&
                clickedPiece.Color == board.Turn)
            {
                selectedRow = row;
                selectedCol = col;

                legalMoves = board.GetLegalMoves(row, col);

                RefreshBoard();
            }
            else
            {
                // Clear the selection if an invalid square is clicked
                selectedRow = -1;
                selectedCol = -1;

                legalMoves.Clear();

                RefreshBoard();
            }
        }

        // Update the game status after every move
        private void UpdateStatus()
        {
            string message = board.GetGameStatus();

            // Checkmate and stalemate take priority.
            if (message.StartsWith("Checkmate") ||
                message.StartsWith("Draw"))
            {
                gameOver = true;
            }
            else if (halfmoveClock >= 100)
            {
                message = "Draw! 50-move rule.";
                gameOver = true;
            }
            else if (positionCounts.Values.Any(count => count >= 3))
            {
                message = "Draw! Threefold repetition.";
                gameOver = true;
            }
            else if (board.IsInsufficientMaterial())
            {
                message = "Draw! Insufficient material.";
                gameOver = true;
            }

            statusLabel.Text = message;

            if (gameOver)
            {
                if (chessTimer != null)
                    chessTimer.Stop();

                MessageBox.Show(message, "Game Over");
            }
        }

        // Start a fresh chess game.
        private void StartNewGame()
        {
            board = new Board();
            board.SetupStartPosition();

            selectedRow = -1;
            selectedCol = -1;
            legalMoves.Clear();

            whiteCaptured.Clear();
            blackCaptured.Clear();

            gameOver = false;

            capturedLabel.Text =
                "White captured: None\nBlack captured: None";

            historyList.Items.Clear();
            moveNumber = 1;

            whiteTime = 300;
            blackTime = 300;

            whiteClockLabel.Text = "White: 05:00";
            blackClockLabel.Text = "Black: 05:00";

            chessTimer.Start();

            ResetDrawTracking();
            RefreshBoard();
            UpdateStatus();
        }


        private PieceType ChoosePromotion()
        {
            using (Form dialog = new Form())
            {
                dialog.Text = "Pawn Promotion";
                dialog.Width = 250;
                dialog.Height = 150;
                dialog.StartPosition = FormStartPosition.CenterParent;

                ComboBox choices = new ComboBox();
                choices.Items.AddRange(new object[]
                {
            "Queen", "Rook", "Bishop", "Knight"
                });

                choices.SelectedIndex = 0;
                choices.Dock = DockStyle.Top;

                Button confirm = new Button();
                confirm.Text = "Promote";
                confirm.Dock = DockStyle.Bottom;
                confirm.DialogResult = DialogResult.OK;

                dialog.Controls.Add(choices);
                dialog.Controls.Add(confirm);
                dialog.AcceptButton = confirm;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    return (PieceType)Enum.Parse(
                        typeof(PieceType),
                        choices.SelectedItem.ToString());
                }
            }

            return PieceType.Queen;
        }

        // Record a captured piece before executing a move.

        private void RecordCapture(Move move, PieceColor capturer)
        {
            Piece movingPiece = board.Squares[move.FromRow, move.FromCol];
            Piece target = board.Squares[move.ToRow, move.ToCol];

            // Handle en passant captures.
            if (target == null &&
                movingPiece.Type == PieceType.Pawn &&
                move.FromCol != move.ToCol &&
                move.ToRow == board.EnPassantTargetRow &&
                move.ToCol == board.EnPassantTargetCol)
            {
                target = board.Squares[move.FromRow, move.ToCol];
            }

            if (target == null)
                return;

            if (capturer == PieceColor.White)
                whiteCaptured.Add(target.Symbol);
            else
                blackCaptured.Add(target.Symbol);

            capturedLabel.Text =
                "White captured: " +
                (whiteCaptured.Count == 0 ? "None" :
                string.Join(" ", whiteCaptured)) +
                "\nBlack captured: " +
                (blackCaptured.Count == 0 ? "None" :
                string.Join(" ", blackCaptured));
        }


        private void RecordMove(Move move)
        {
            // Convert board positions into chess coordinates.
            string from = $"{(char)('a' + move.FromCol)}{8 - move.FromRow}";
            string to = $"{(char)('a' + move.ToCol)}{8 - move.ToRow}";

            string notation;

            if (board.Turn == PieceColor.White)
            {
                notation = $"{moveNumber}. {from} → {to}";
            }
            else
            {
                notation = $"{moveNumber}... {from} → {to}";
                moveNumber++;
            }

            if (move.Promotion.HasValue)
                notation += $" = {move.Promotion.Value}";

            historyList.Items.Add(notation);
            historyList.TopIndex = historyList.Items.Count - 1;
        }

    }
}
