using System;

namespace IngameScript
{
    public enum PieceType
    {
        Empty = 0,
        Pawn = 1,
        Rook = 2,
        Knight = 3,
        Bishop = 4,
        Queen = 5,
        King = 6,
        
        Black = 8 // flag that indicates if the piece is Black 
    }
}