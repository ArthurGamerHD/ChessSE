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
    public partial class Program
    {
        Control _controlOverlay;
        Castling _availableCastling = Castling.Full;

        private void NewGame()
        {
            for (int i = 16; i < 48; i++)
                _board[i] = 0;

            // Black
            _board[0] = 0x02;
            _board[1] = 0x03;
            _board[2] = 0x04;
            _board[3] = 0x05;
            _board[4] = 0x06;
            _board[5] = 0x04;
            _board[6] = 0x03;
            _board[7] = 0x02;
            for (int i = 8; i < 16; i++)
                _board[i] = 0x01;

            // White
            _board[56] = 0x12;
            _board[57] = 0x13;
            _board[58] = 0x14;
            _board[59] = 0x15;
            _board[60] = 0x16;
            _board[61] = 0x14;
            _board[62] = 0x13;
            _board[63] = 0x12;
            for (int i = 48; i < 56; i++)
                _board[i] = 0x11;

            _history.Clear();
            _historyText = string.Empty;

            _currentMove = 0;

            SelectedTile = null;
            _checkPosition = null;
            _availableCastling = Castling.Full;

            _coroutine?.Dispose();
            _coroutine = GeneratePathFind();
        }

        private ActionResult TryExecuteActionAt(Point point)
        {
            if (SelectedTile == null)
            {
                SelectedTile = TrySelect(point);
                return SelectedTile != null ? ActionResult.Selected : ActionResult.EmptySelection;
            }

            if (SelectedTile.Equals(point))
            {
                SelectedTile = null;
                return ActionResult.Unselected;
            }

            return TryMove(SelectedTile.Value, point, !_override);
        }

        private Point? TrySelect(Point selection)
        {
            var originIndex = PointToIndex(selection);
            var cellData = _board[originIndex];
            if (cellData == 0)
                return null;

            if (_override || (PieceColor)(_currentMove % 2) == GetColor(cellData))
                return selection;

            return null;
        }

        private ActionResult TryMove(Point origin, Point target, bool checkValidity = true)
        {
            var targetIndex = PointToIndex(target);
            if (checkValidity && !_availableMoves.ContainsKey(origin))
                return ActionResult.FailToMove;

            var type = _selectedPieceType;
            var color = _selectedColor;

            if (checkValidity && !_availableMoves[origin].Any(a => a.X == target.X && a.Y == target.Y))
                return ActionResult.FailToMove;

            SelectedTile = null;

            var cellToMove = GetCell(origin);

            if (cellToMove == 0 || cellToMove == null)
                return ActionResult.FailToMove;

            var isEnPassant = type == PieceType.Pawn && target.X != origin.X && _board[targetIndex] == 0
                ? SpecialMoves.EnPassant
                : 0;

            if (type == PieceType.Pawn && ((target.Y == 0 && color == PieceColor.White) ||
                                           (target.Y == 7 && color == PieceColor.Black)))
                _controlOverlay = new PromotionHandler(target, origin, this);
            else
                Move(origin, target, !_override, isEnPassant);


            return ActionResult.Success;
        }

        private void Move(Point origin, Point target, bool addToHistory = true,
            SpecialMoves specialMove = SpecialMoves.None)
        {
            var originIndex = PointToIndex(origin);
            var targetIndex = PointToIndex(target);
            var cellToMove = GetCell(origin) ?? 0;

            if (specialMove == SpecialMoves.EnPassant)
                _board[PointToIndex(new Point(target.X, origin.Y))] = 0;

            if (_availableCastling != Castling.None)
                UpdateCastling(origin);
            
            _board[originIndex] = 0;
            _board[targetIndex] = cellToMove;

            if (addToHistory)
            {
                _history.Add(new MyTuple<Point, Point>(origin, target));
                _currentMove++;
                var text = $"{_currentMove}. {ToChessMove(origin)} > {ToChessMove(target)}";

                if (specialMove == SpecialMoves.Promotion)
                    text += $" {GetPieceType(_board[targetIndex])}";

                _historyText = text + "\n" + _historyText;
            }

            _coroutine = GeneratePathFind();
            Runtime.UpdateFrequency |= UpdateFrequency.Once;
        }

        void UpdateCastling(Point origin)
        {
            if (origin.Y != 0 && origin.Y != _boardSide - 1) 
                return;
            
            if (origin.X == 0)
                _availableCastling &= origin.Y == 0 ? ~Castling.BlackRookRight : ~Castling.WhiteRookLeft;
            else if (origin.X == _boardSide - 1) 
                _availableCastling &= origin.Y == 0 ? ~Castling.BlackRookLeft : ~Castling.WhiteRookRight;
            else if (GetPieceType(GetCell(origin)) == PieceType.King) 
                _availableCastling &= origin.Y == 0 ? ~Castling.BlackKing : ~Castling.WhiteKing;
        }
    }
}