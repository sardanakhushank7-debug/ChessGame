using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Group3FinalRAD
{
    public class Board
    {

        // Tracks the number of half-moves without
        // a pawn movement or a capture.
        private int halfmoveClock = 0;

        // Stores how many times each board position
        // has appeared during the game.
        private Dictionary<string, int> positionCounts =
            new Dictionary<string, int>();
        // Track whether each king and rook has moved.
        public bool WhiteKingMoved { get; set; }
        public bool BlackKingMoved { get; set; }

        public bool WhiteLeftRookMoved { get; set; }
        public bool WhiteRightRookMoved { get; set; }

        public bool BlackLeftRookMoved { get; set; }
        public bool BlackRightRookMoved { get; set; }
        public Piece[,] Squares { get; } = new Piece[8, 8];
        public PieceColor Turn { get; set; } = PieceColor.White;

        // Track the square available for an en passant capture.
        public int EnPassantTargetRow { get; set; } = -1;
        public int EnPassantTargetCol { get; set; } = -1;

        private static readonly int[][] RookDirs =
        {
            new[] {1, 0}, new[] {-1, 0}, new[] {0, 1}, new[] {0, -1}
        };
        private static readonly int[][] BishopDirs =
        {
            new[] {1, 1}, new[] {-1, 1}, new[] {1, -1}, new[] {-1, -1}
        };
        private static readonly int[][] KnightOffsets =
        {
            new[] {2, 1}, new[] {2, -1}, new[] {-2, 1}, new[] {-2, -1},
            new[] {1, 2}, new[] {1, -2}, new[] {-1, 2}, new[] {-1, -2}
        };
        private static readonly int[][] KingOffsets =
        {
            new[] {1, 0}, new[] {-1, 0}, new[] {0, 1}, new[] {0, -1},
            new[] {1, 1}, new[] {1, -1}, new[] {-1, 1}, new[] {-1, -1}
        };

        public void SetupStartPosition()
        {
            PieceType[] backRank =
            {
                PieceType.Rook, PieceType.Knight, PieceType.Bishop, PieceType.Queen, PieceType.King, PieceType.Bishop, PieceType.Knight, PieceType.Rook
            };

            for (int c = 0; c < 8; c++)
            {
                Squares[0, c] = new Piece(backRank[c], PieceColor.Black);
                Squares[1, c] = new Piece(PieceType.Pawn, PieceColor.Black);
                Squares[6, c] = new Piece(PieceType.Pawn, PieceColor.White);
                Squares[7, c] = new Piece(backRank[c], PieceColor.White);
            }
            ResetDrawTracking();
        }

        public Board Clone()
        {
            var copy = new Board { Turn = Turn };
            copy.WhiteKingMoved = WhiteKingMoved;
            copy.BlackKingMoved = BlackKingMoved;
            copy.WhiteLeftRookMoved = WhiteLeftRookMoved;
            copy.WhiteRightRookMoved = WhiteRightRookMoved;
            copy.BlackLeftRookMoved = BlackLeftRookMoved;
            copy.BlackRightRookMoved = BlackRightRookMoved;
            copy.EnPassantTargetRow = EnPassantTargetRow;
            copy.EnPassantTargetCol = EnPassantTargetCol;

            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                    if (Squares[r, c] != null)
                        copy.Squares[r, c] = new Piece(Squares[r, c].Type, Squares[r, c].Color);
            copy.halfmoveClock = halfmoveClock;

            copy.positionCounts =
                new Dictionary<string, int>(positionCounts);
            return copy;
        }

        public bool IsSquareUnderAttack(int row, int col, PieceColor attacker)
        {
            return IsSquareAttacked(row, col, attacker);
        }
        public void MakeMove(Move move)
        {
            Piece piece = Squares[move.FromRow, move.FromCol];
            TrackDrawMove(move);

            // Check whether this move captures en passant.
            bool enPassantCapture =
                piece.Type == PieceType.Pawn &&
                move.ToCol != move.FromCol &&
                Squares[move.ToRow, move.ToCol] == null &&
                move.ToRow == EnPassantTargetRow &&
                move.ToCol == EnPassantTargetCol;

            // Remove the captured pawn.
            if (enPassantCapture)
            {
                Squares[move.FromRow, move.ToCol] = null;
            }

            // Clear the previous en passant opportunity.
            EnPassantTargetRow = -1;
            EnPassantTargetCol = -1;

            // Set a new opportunity after a two-square pawn move.
            if (piece.Type == PieceType.Pawn &&
                Math.Abs(move.ToRow - move.FromRow) == 2)
            {
                EnPassantTargetRow = (move.FromRow + move.ToRow) / 2;
                EnPassantTargetCol = move.FromCol;
            }

            // Track king movement.
            if (piece.Type == PieceType.King)
            {
                if (piece.Color == PieceColor.White)
                    WhiteKingMoved = true;
                else
                    BlackKingMoved = true;
            }

            // Track rook movement from its original square.
            if (piece.Type == PieceType.Rook)
            {
                if (move.FromRow == 7 && move.FromCol == 0)
                    WhiteLeftRookMoved = true;

                if (move.FromRow == 7 && move.FromCol == 7)
                    WhiteRightRookMoved = true;

                if (move.FromRow == 0 && move.FromCol == 0)
                    BlackLeftRookMoved = true;

                if (move.FromRow == 0 && move.FromCol == 7)
                    BlackRightRookMoved = true;
            }

            // Move the piece.
            Squares[move.ToRow, move.ToCol] = piece;
            Squares[move.FromRow, move.FromCol] = null;

            // Move the rook when castling.
            if (piece.Type == PieceType.King &&
                Math.Abs(move.ToCol - move.FromCol) == 2)
            {
                if (move.ToCol == 6) // Kingside
                {
                    Squares[move.FromRow, 5] = Squares[move.FromRow, 7];
                    Squares[move.FromRow, 7] = null;
                }
                else if (move.ToCol == 2) // Queenside
                {
                    Squares[move.FromRow, 3] = Squares[move.FromRow, 0];
                    Squares[move.FromRow, 0] = null;
                }
            }

            // Apply pawn promotion.
            if (move.Promotion.HasValue)
                piece.Type = move.Promotion.Value;

            // Switch turns.
            Turn = Turn == PieceColor.White
                ? PieceColor.Black
                : PieceColor.White;

            RecordCurrentPosition();
        }

        // Legal moves for the piece on (row, col), regardless of turn

        public List<Move> GetLegalMoves(int row, int col)
        {
            var legal = new List<Move>();
            Piece piece = Squares[row, col];

            if (piece == null)
                return legal;

            foreach (Move move in GetPseudoLegalMoves(row, col))
            {
                Piece target = Squares[move.ToRow, move.ToCol];

                if (target != null && target.Type == PieceType.King)
                    continue;

                Board test = Clone();
                test.MakeMove(move);

                if (!test.IsInCheck(piece.Color))
                    legal.Add(move);
            }

            // Check whether castling is possible.
            if (piece.Type == PieceType.King && col == 4)
            {
                int homeRow = piece.Color == PieceColor.White ? 7 : 0;

                if (row == homeRow && !IsInCheck(piece.Color))
                {
                    PieceColor enemy = piece.Color == PieceColor.White
                        ? PieceColor.Black : PieceColor.White;

                    bool kingMoved = piece.Color == PieceColor.White
                        ? WhiteKingMoved : BlackKingMoved;

                    // Kingside castling.
                    bool rightRookMoved = piece.Color == PieceColor.White
                        ? WhiteRightRookMoved : BlackRightRookMoved;

                    Piece rightRook = Squares[homeRow, 7];

                    if (!kingMoved && !rightRookMoved &&
                        rightRook != null &&
                        rightRook.Type == PieceType.Rook &&
                        rightRook.Color == piece.Color &&
                        Squares[homeRow, 5] == null &&
                        Squares[homeRow, 6] == null &&
                        !IsSquareAttacked(homeRow, 5, enemy) &&
                        !IsSquareAttacked(homeRow, 6, enemy))
                    {
                        legal.Add(new Move(homeRow, 4, homeRow, 6));
                    }

                    // Queenside castling.
                    bool leftRookMoved = piece.Color == PieceColor.White
                        ? WhiteLeftRookMoved : BlackLeftRookMoved;

                    Piece leftRook = Squares[homeRow, 0];

                    if (!kingMoved && !leftRookMoved &&
                        leftRook != null &&
                        leftRook.Type == PieceType.Rook &&
                        leftRook.Color == piece.Color &&
                        Squares[homeRow, 1] == null &&
                        Squares[homeRow, 2] == null &&
                        Squares[homeRow, 3] == null &&
                        !IsSquareAttacked(homeRow, 3, enemy) &&
                        !IsSquareAttacked(homeRow, 2, enemy))
                    {
                        legal.Add(new Move(homeRow, 4, homeRow, 2));
                    }
                }
            }

            return legal;
        }

        // Creates a unique key for the current chess position.
        public string GetPositionKey()
        {
            StringBuilder key = new StringBuilder();

            key.Append(Turn).Append("|");

            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    Piece piece = Squares[row, col];

                    if (piece == null)
                        key.Append("-");

                    else
                        key.Append((int)piece.Type)
                            .Append((int)piece.Color);
                }
            }

            // Include castling rights.
            key.Append("|")
                .Append(WhiteKingMoved)
                .Append(BlackKingMoved)
                .Append(WhiteLeftRookMoved)
                .Append(WhiteRightRookMoved)
                .Append(BlackLeftRookMoved)
                .Append(BlackRightRookMoved);

            // Include en passant availability.
            key.Append("|")
                .Append(EnPassantTargetRow)
                .Append(",")
                .Append(EnPassantTargetCol);

            return key.ToString();
        }
        private bool IsSquareAttacked(int row, int col, PieceColor attacker)
        {
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    Piece piece = Squares[r, c];

                    if (piece == null || piece.Color != attacker)
                        continue;

                    // Check pawn attacks, including empty squares.
                    if (piece.Type == PieceType.Pawn)
                    {
                        int direction = attacker == PieceColor.White ? -1 : 1;

                        if (r + direction == row && Math.Abs(c - col) == 1)
                            return true;

                        continue;
                    }

                    if (GetPseudoLegalMoves(r, c).Any(
                        m => m.ToRow == row && m.ToCol == col))
                        return true;
                }
            }

            return false;
        }

        public bool HasAnyLegalMoves(PieceColor color)
        {
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                    if (Squares[r, c] != null && Squares[r, c].Color == color
                        && GetLegalMoves(r, c).Count > 0)
                        return true;
            return false;
        }

        public bool IsThreefoldRepetition()
        {
            string key = GetPositionKey();

            return positionCounts.ContainsKey(key) &&
                   positionCounts[key] >= 3;
        }

        public bool IsFiftyMoveRule()
        {
            return halfmoveClock >= 100;
        }
        // Checks whether the current player has won or the game is a draw.
        public string GetGameStatus()
        {
            bool inCheck = IsInCheck(Turn);
            bool hasMoves = HasAnyLegalMoves(Turn);

            if (!hasMoves && inCheck)
            {
                return Turn == PieceColor.White
                    ? "Checkmate! Black wins!"
                    : "Checkmate! White wins!";
            }

            if (!hasMoves && !inCheck)
            {
                return "Draw! Stalemate!";
            }

            if (IsInsufficientMaterial())
            {
                return "Draw! Insufficient material!";
            }

            if (IsThreefoldRepetition())
            {
                return "Draw available! Threefold repetition!";
            }

            if (IsFiftyMoveRule())
            {
                return "Draw available! 50-move rule!";
            }

            if (inCheck)
            {
                return Turn == PieceColor.White
                    ? "White is in check!"
                    : "Black is in check!";
            }

            return Turn == PieceColor.White
                ? "White to move"
                : "Black to move";
        }

        public bool IsInsufficientMaterial()
        {
            List<Tuple<PieceType, int>> remainingPieces =
                new List<Tuple<PieceType, int>>();

            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    Piece piece = Squares[row, col];

                    if (piece != null && piece.Type != PieceType.King)
                    {
                        remainingPieces.Add(
                            Tuple.Create(piece.Type, (row + col) % 2));
                    }
                }
            }

            // Only two kings remain.
            if (remainingPieces.Count == 0)
                return true;

            // King versus king and one bishop or knight.
            if (remainingPieces.Count == 1)
            {
                PieceType type = remainingPieces[0].Item1;

                return type == PieceType.Bishop ||
                       type == PieceType.Knight;
            }

            // Only bishops remain, and all are on the same square colour.
            if (remainingPieces.All(p => p.Item1 == PieceType.Bishop))
            {
                return remainingPieces
                    .Select(p => p.Item2)
                    .Distinct()
                    .Count() == 1;
            }

            return false;
        }
        public bool IsInCheck(PieceColor color)
        {
            int kingRow = -1;
            int kingCol = -1;

            // Find the king belonging to the requested player.
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    Piece piece = Squares[r, c];

                    if (piece != null &&
                        piece.Type == PieceType.King &&
                        piece.Color == color)
                    {
                        kingRow = r;
                        kingCol = c;
                        break;
                    }
                }

                if (kingRow != -1)
                    break;
            }

            if (kingRow == -1)
                return false;

            // Only the opponent can put this king in check.
            PieceColor enemy = color == PieceColor.White
                ? PieceColor.Black
                : PieceColor.White;

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    Piece piece = Squares[r, c];

                    if (piece != null && piece.Color == enemy)
                    {
                        if (GetPseudoLegalMoves(r, c).Any(
                            m => m.ToRow == kingRow && m.ToCol == kingCol))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }


        private IEnumerable<Move> GetPseudoLegalMoves(int row, int col)
        {
            var moves = new List<Move>();
            Piece piece = Squares[row, col];

            // Empty squares cannot generate moves.
            if (piece == null)
                return moves;

            switch (piece.Type)
            {
                case PieceType.Pawn:
                    AddPawnMoves(moves, row, col);
                    break;

                case PieceType.Knight:
                    AddStepMoves(moves, row, col, KnightOffsets);
                    break;

                case PieceType.Bishop:
                    AddSlidingMoves(moves, row, col, BishopDirs);
                    break;

                case PieceType.Rook:
                    AddSlidingMoves(moves, row, col, RookDirs);
                    break;

                case PieceType.Queen:
                    AddSlidingMoves(moves, row, col, RookDirs);
                    AddSlidingMoves(moves, row, col, BishopDirs);
                    break;

                case PieceType.King:
                    AddStepMoves(moves, row, col, KingOffsets);
                    break;
            }

            return moves;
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
            string key = GetPositionKey();

            if (!positionCounts.ContainsKey(key))
                positionCounts[key] = 0;

            positionCounts[key]++;
        }

        // Update the 50-move counter before executing a move.
        private void TrackDrawMove(Move move)
        {
            Piece movingPiece = Squares[move.FromRow, move.FromCol];
            Piece target = Squares[move.ToRow, move.ToCol];

            bool enPassantCapture =
                movingPiece.Type == PieceType.Pawn &&
                move.FromCol != move.ToCol &&
                move.ToRow == EnPassantTargetRow &&
                move.ToCol == EnPassantTargetCol;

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
        private void AddPawnMoves(List<Move> moves, int row, int col)
        {
            Piece pawn = Squares[row, col];
            int dir = pawn.Color == PieceColor.White ? -1 : 1;
            int startRow = pawn.Color == PieceColor.White ? 6 : 1;
            int promoRow = pawn.Color == PieceColor.White ? 0 : 7;

            // Foward one square
            int r1 = row + dir;
            if (InBounds(r1, col) && Squares[r1, col] == null)
            {
                AddPawnMove(moves, row, col, r1, col, r1 == promoRow);

                // Foward two squares from starting rank
                int r2 = row + 2 * dir;
                if (row == startRow && Squares[r2, col] == null)
                    moves.Add(new Move(row, col, r2, col));
            }

            // Normal diagonal captures and en passant.
            foreach (int dc in new[] { -1, 1 })
            {
                int nr = row + dir;
                int nc = col + dc;

                if (!InBounds(nr, nc))
                    continue;

                // Normal capture.
                if (Squares[nr, nc] != null &&
                    Squares[nr, nc].Color != pawn.Color)
                {
                    AddPawnMove(moves, row, col, nr, nc, nr == promoRow);
                }

                // En passant capture.
                else if (nr == EnPassantTargetRow &&
                         nc == EnPassantTargetCol)
                {
                    Piece adjacentPawn = Squares[row, nc];

                    if (adjacentPawn != null &&
                        adjacentPawn.Type == PieceType.Pawn &&
                        adjacentPawn.Color != pawn.Color)
                    {
                        moves.Add(new Move(row, col, nr, nc));
                    }
                }
            }
        }

        private void AddPawnMove(List<Move> moves, int fr, int fc, int tr, int tc, bool promo)
        {
            if (promo)
            {
                // Queen first so FirstOrDefault packs it by default
                foreach (PieceType t in new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight })
                    moves.Add(new Move(fr, fc, tr, tc) { Promotion = t });
            }
            else
            {
                moves.Add(new Move(fr, fc, tr, tc));
            }
        }

        private void AddStepMoves(List<Move> moves, int row, int col, int[][] offsets)
        {
            PieceColor color = Squares[row, col].Color;
            foreach (var o in offsets)
            {
                int nr = row + o[0], nc = col + o[1];
                if (InBounds(nr, nc) && (Squares[nr, nc] == null || Squares[nr, nc].Color != color))
                    moves.Add(new Move(row, col, nr, nc));
            }
        }

        private void AddSlidingMoves(List<Move> moves, int row, int col, int[][] dirs)
        {
            PieceColor color = Squares[row, col].Color;
            foreach (var d in dirs)
            {
                int nr = row + d[0], nc = col + d[1];
                while (InBounds(nr, nc))
                {
                    if (Squares[nr, nc] == null)
                        moves.Add(new Move(row, col, nr, nc));
                    else
                    {
                        if (Squares[nr, nc].Color != color)
                            moves.Add(new Move(row, col, nr, nc));
                        break;
                    }
                    nr += d[0];
                    nc += d[1];
                }
            }
        }

        private static bool InBounds(int r, int c) => r >= 0 && r < 8 && c >= 0 && c < 8;
    }
}
