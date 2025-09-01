using Sandbox.Game.EntityComponents;
using Sandbox.ModAPI.Ingame;
using Sandbox.ModAPI.Interfaces;
using SpaceEngineers.Game.ModAPI.Ingame;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using VRage;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ModAPI.Ingame.Utilities;
using VRage.Game.ObjectBuilders.Definitions;
using VRageMath;

namespace IngameScript
{
    public partial class Program : MyGridProgram
    {
        private static PieceType GetPieceType(byte? cell)
        {
            if (cell == null)
                return PieceType.Empty;
            return (PieceType)(cell.Value & 0xEF);
        }

        public int PointToIndex(Point point) => point.X + point.Y * _boardSide;

        private RectangleF GetGridCell(int index) =>
            _playingAsBlack ? _gridCells[_gridCells.Length - index - 1] : _gridCells[index];


        private string ToChessMove(Point point) => $"{(char)('a' + point.X)}{_boardSide - point.Y}";

        private Point? FromChessMove(string point) => point.Length == 2 && char.IsLetter(point[0]) && char.IsNumber(point[1]) ? 
            (Point?)new Point(point[0] - 'a',
                    _boardSide - // reverse-indexing (chess "y" starts at 8 ends at 1 (indexes 7-0))
                    (point[1] - 48))
                : // magic number to convert chars 0-9 to ints 0-9
                null;

        private byte? GetCell(Point origin)
        {
            if (origin.X >= 0 && origin.X < _boardSide && origin.Y >= 0 && origin.Y < _boardSide)
                return _board[PointToIndex(origin)];
            return null;
        }

        private byte? GetCell(Point origin, byte[] board)
        {
            if (origin.X >= 0 && origin.X < _boardSide && origin.Y >= 0 && origin.Y < _boardSide)
                return board[PointToIndex(origin)];
            return null;
        }
        
        static PieceColor GetColor(byte cell) =>
            cell == 0 ? PieceColor.None : (cell & 0x10) == 0x10 ? PieceColor.White : PieceColor.Black;
    }
}