
using System;
using System.Collections.Generic;

namespace Group3FinalRAD
{
    public class AIPlayer
    {
        private Random random = new Random();

        // Assign a value to each chess piece.
        private int GetPieceValue(PieceType type)
        {
            switch (type)
            {
                case PieceType.Pawn: return 1;
                case PieceType.Knight: return 3;
                case PieceType.Bishop: return 3;
                case PieceType.Rook: return 5;
                case PieceType.Queen: return 9;
                case PieceType.King: return 100;
                default: return 0;
            }
        }

        // Choose the best available move.

        public Move ChooseMove(Board board)
        {
            List<Move> availableMoves = new List<Move>();

            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    Piece piece = board.Squares[row, col];

                    if (piece != null && piece.Color == board.Turn)
                    {
                        availableMoves.AddRange(
                            board.GetLegalMoves(row, col));
                    }
                }
            }

            if (availableMoves.Count == 0)
                return null;

            int bestScore = int.MinValue;
            List<Move> bestMoves = new List<Move>();

            foreach (Move move in availableMoves)
            {
                Piece piece = board.Squares[move.FromRow, move.FromCol];
                Piece target = board.Squares[move.ToRow, move.ToCol];

                int score = 0;

                // Prefer capturing valuable opponent pieces.
                if (target != null)
                {
                    score += GetPieceValue(target.Type) * 10;
                }
                // Recognize en passant captures.
                else if (piece.Type == PieceType.Pawn &&
                         move.FromCol != move.ToCol &&
                         move.ToRow == board.EnPassantTargetRow &&
                         move.ToCol == board.EnPassantTargetCol)
                {
                    score += GetPieceValue(PieceType.Pawn) * 10;
                }

                // Prefer promoting a pawn.
                if (move.Promotion.HasValue)
                {
                    score += GetPieceValue(move.Promotion.Value) * 10;
                }
                // Avoid moving a piece onto a square attacked by the opponent.
                Board testBoard = board.Clone();
                testBoard.MakeMove(move);

                PieceColor opponent = board.Turn == PieceColor.White
                    ? PieceColor.Black
                    : PieceColor.White;

                if (testBoard.IsSquareUnderAttack(move.ToRow, move.ToCol, opponent))
                {
                    score -= GetPieceValue(
                        move.Promotion ?? piece.Type) * 5;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMoves.Clear();
                    bestMoves.Add(move);
                }
                else if (score == bestScore)
                {
                    bestMoves.Add(move);
                }
            }

            // Randomly choose between equally scored moves.
            return bestMoves[random.Next(bestMoves.Count)];
        }

    }
}
