using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;

namespace Group3FinalRAD
{
    public enum PieceColor { White, Black }
    public enum PieceType { Pawn, Knight, Bishop, Rook, Queen, King }

    public class Piece
    {
        public PieceColor Color { get; set; }
        public PieceType Type { get; set; }

        public Piece(PieceType type, PieceColor color)
        {
            Type = type;
            Color = color;
        }

        // Unicode chess glyphs (to be displayed with a font like Segoe UI Symbol)
        public string Symbol
        {
            get
            {
                if (Color == PieceColor.White)
                {
                    switch (Type)
                    {
                        // white pieces
                        case PieceType.King: return "♔";
                        case PieceType.Queen: return "♕";
                        case PieceType.Rook: return "♖";
                        case PieceType.Bishop: return "♗";
                        case PieceType.Knight: return "♘";
                        default: return "♙";    // pawn
                    }
                }
                switch (Type) {
                    // black pieces
                    case PieceType.King: return "♚";
                    case PieceType.Queen: return "♛";
                    case PieceType.Rook: return "♜";
                    case PieceType.Bishop: return "♝";
                    case PieceType.Knight: return "♞";
                    default: return "♟";    // pawn
                }
            }
        }
    }

    public class Move
    {
        public int FromRow { get; set; }
        public int FromCol { get; set; }
        public int ToRow { get; set; }
        public int ToCol { get; set; }
        public PieceType? Promotion { get; set; }

        public Move(int fromRow, int fromCol, int toRow, int toCol)
        {
            FromRow = fromRow;
            FromCol = fromCol;
            ToRow = toRow;
            ToCol = toCol;
        }
    }
}
