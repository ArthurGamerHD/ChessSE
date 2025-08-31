using System;

namespace IngameScript
{
    [Flags]
    public enum Castling
    {
        None = 0,
        WhiteRookLeft = 1,
        WhiteKing = 2,
        WhiteRookRight = 4,
        
        BlackRookRight = 8,
        BlackKing = 16,
        BlackRookLeft = 32,
        Full = 63
    }
}