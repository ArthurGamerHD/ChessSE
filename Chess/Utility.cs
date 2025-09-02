using Sandbox.ModAPI.Ingame;
using VRageMath;

namespace IngameScript
{
    public partial class Program : MyGridProgram
    {
        static PieceType GetPieceType(byte? cell) => cell == null ? PieceType.Empty : (PieceType)(cell.Value & 0xF7);

        static byte PointToIndex(Point point) => (byte)((point.Y << 3) | point.X);

        RectangleF GetGridCell(int index) => _playingAsBlack ? _gridCells[_gridCells.Length - index - 1] : _gridCells[index];

        static string ToChessMove(Point point) => $"{(char)('a' + point.X)}{8 - point.Y}";
        static string ToChessMove(byte index) => $"{(char)('a' + (index & 7))}{8 - (index >> 3)}";

        Point? FromChessMove(string point) => point.Length == 2 && char.IsLetter(point[0]) && char.IsNumber(point[1]) ? 
            (Point?)new Point(point[0] - 'a',
                    8 - // reverse-indexing (chess "y" starts at 8 ends at 1 (indexes 7-0))
                    (point[1] - 48)) // magic number to convert chars 0-9 to ints 0-9
                : 
                null;

        byte? GetCell(Point origin)
        {
            if (origin.X >= 0 && origin.X < 8 && origin.Y >= 0 && origin.Y < 8)
                return  _chessBoard.RawBoard[PointToIndex(origin)];
            return null;
        }

        static byte? GetCell(Point origin, byte[] board)
        {
            if (origin.X >= 0 && origin.X < 8 && origin.Y >= 0 && origin.Y < 8)
                return board[PointToIndex(origin)];
            return null;
        }
        
        static PieceColor GetColor(byte cell) =>
            cell == 0 ? PieceColor.None : (cell & 0x8) == 0x8 ? PieceColor.White : PieceColor.Black;
    }
}