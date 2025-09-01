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
        private Point? _checkPosition;

        private readonly Dictionary<Point, List<Point>> _availableMoves = new Dictionary<Point, List<Point>>();
        private readonly Point[] _rookSteps = { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) };

        private readonly Point[] _bishopSteps =
            { new Point(1, 1), new Point(-1, -1), new Point(-1, 1), new Point(1, -1) };

        private readonly Point[] _knightSteps =
        {
            new Point(2, 1), new Point(2, -1), new Point(-2, 1), new Point(-2, -1),
            new Point(1, 2), new Point(-1, 2), new Point(1, -2), new Point(-1, -2),
        };

        private readonly Point[] _queenSteps =
        {
            new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1),
            new Point(1, 1), new Point(-1, -1), new Point(-1, 1), new Point(1, -1)
        };

        private IEnumerator<bool> _coroutine;
        byte[] _simulatedBoard = new byte[64];
        
        private IEnumerator<bool> GeneratePathFind()
        {
            Me.CustomData = string.Empty;
            var currentColor = (PieceColor)(_currentMove % 2);
            var kingPosition = FindKing(currentColor);
            if(kingPosition == null)
                yield break; // something went wrong, this board should not be without a king

            _checkPosition = IsPositionInDanger(kingPosition.Value, currentColor, _board) ? kingPosition.Value : (Point?)null;

            foreach (var pair in _availableMoves)
            {
                var point = pair.Key;
                List<Point> possibleMoves = pair.Value;
                possibleMoves.Clear();

                var cell = GetCell(point) ?? 0;
                if (cell == 0) // empty cell doesn't move
                    continue;

                var color = GetColor(cell);
                if (currentColor != color) // enemy cell doesn't move
                    continue;

                var type = GetPieceType(cell);
                switch (type)
                {
                    case PieceType.Pawn:
                        PawnPathFinder(possibleMoves, point, color);
                        break;
                    case PieceType.Rook:
                        RookPathFinder(possibleMoves, point, color);
                        break;
                    case PieceType.Knight:
                        KnightPathFinder(possibleMoves, point, color);
                        break;
                    case PieceType.Bishop:
                        BishopPathFinder(possibleMoves, point, color);
                        break;
                    case PieceType.Queen:
                        QueenPathFinder(possibleMoves, point, color);
                        break;
                    case PieceType.King:
                        KingPathFinder(possibleMoves, point, color);
                        break;
                    default: // empty cell should never move
                        throw new Exception();
                }
                
                for (int i = 0; i < possibleMoves.Count; i++)
                {
                    if (IsMoveValid(point, possibleMoves[i], kingPosition.Value, color, type)) 
                        continue;
                    possibleMoves.RemoveAtFast(i);
                    i--;
                }
                yield return true;
            }

            if (!_availableMoves.Any(a => a.Value.Any()))
            {
                _controlOverlay = new GameOverHandler(this);
            }
        }
        
        private bool IsMoveValid(Point origin, Point destination, Point king, PieceColor color, PieceType type)
        {
            _board.CopyTo(_simulatedBoard, 0);
            
            Move(origin, destination, _simulatedBoard, GetSpecialMove(origin, destination, _simulatedBoard, type));

            if (origin == king) 
                king = destination;

            return !IsPositionInDanger(king, color, _simulatedBoard);
        }
        
        public Point? FindKing(PieceColor color)
        {
            var pattern = color == PieceColor.Black ? 0x06 : 0x16;
            
            for (var x = 0; x < _boardSide; x++)
            for (var y = 0; y < _boardSide; y++)
            {
                var piece = _board[x + y * _boardSide];
                if (piece == pattern)
                {
                    return new Point(x, y);
                }
            }
            return null;
        }

        private void PawnPathFinder(List<Point> possibleMoves, Point point, PieceColor color)
        {
            var step = color == PieceColor.White ? -1 : 1;

            var y1 = new Point(point.X, point.Y + step);
            if (GetCell(y1) == 0)
                possibleMoves.Add(y1);

            if ((color == PieceColor.White && point.Y == 6) ||
                (color == PieceColor.Black && point.Y == 1))
            {
                var y2 = new Point(point.X, point.Y + step + step);
                if (GetCell(y2) == 0)
                    possibleMoves.Add(y2);
            }

            var x1 = new Point(point.X - 1, point.Y + step);
            var x2 = new Point(point.X + 1, point.Y + step);

            var x1Cell = GetCell(x1);
            var x2Cell = GetCell(x2);

            if (x1Cell != null && x1Cell != 0 && GetColor(x1Cell.Value) != color)
                possibleMoves.Add(x1);

            if (x2Cell != null && x2Cell != 0 && GetColor(x2Cell.Value) != color)
                possibleMoves.Add(x2);

            if (!_history.Any() ||
                ((color != PieceColor.White || point.Y != 3) &&
                 (color != PieceColor.Black || point.Y != 4)))
                return;


            var lastMove = _history.Last();
            var pieceType = GetPieceType(GetCell(lastMove.Item2));

            if (pieceType != PieceType.Pawn)
                return;

            if ((color == PieceColor.White && _history.Last().Item1.Y == 1 && _history.Last().Item2.Y == 3) ||
                (color == PieceColor.Black && _history.Last().Item1.Y == 6 && _history.Last().Item2.Y == 4))
            {
                possibleMoves.Add(new Point(lastMove.Item1.X, lastMove.Item1.Y - step));
            }
        }

        private void RookPathFinder(List<Point> possibleMoves, Point point, PieceColor color)
        {
            foreach (var step in _rookSteps)
            {
                var current = point;
                while (true)
                {
                    current = new Point(current.X + step.X, current.Y + step.Y);
                    var cell = GetCell(current);
                    if (cell == null || GetColor(cell.Value) == color)
                        break;
                    possibleMoves.Add(current);

                    if (cell != 0)
                        break;
                }
            }
        }

        private void KnightPathFinder(List<Point> possibleMoves, Point point, PieceColor color)
        {
            foreach (var step in _knightSteps)
            {
                var current = new Point(point.X + step.X, point.Y + step.Y);
                var cell = GetCell(current);
                if (cell == null || GetColor(cell.Value) == color)
                    continue;
                possibleMoves.Add(current);
            }
        }

        private void BishopPathFinder(List<Point> possibleMoves, Point point, PieceColor color)
        {
            foreach (var step in _bishopSteps)
            {
                var current = point;
                while (true)
                {
                    current = new Point(current.X + step.X, current.Y + step.Y);
                    var cell = GetCell(current);
                    if (cell == null || GetColor(cell.Value) == color)
                        break;
                    possibleMoves.Add(current);

                    if (cell != 0)
                        break;
                }
            }
        }

        private void QueenPathFinder(List<Point> possibleMoves, Point point, PieceColor color)
        {
            foreach (var step in _queenSteps)
            {
                var target = point;
                while (true)
                {
                    target = new Point(target.X + step.X, target.Y + step.Y);

                    var cell = GetCell(target);
                    if (cell == null || GetColor(cell.Value) == color)
                        break;
                    possibleMoves.Add(target);

                    if (cell != 0)
                        break;
                }
            }
        }

        private void KingPathFinder(List<Point> possibleMoves, Point point, PieceColor color)
        {
            foreach (var step in _queenSteps) // king is just a queen who doesn't practice cardio
            {
                var current = new Point(point.X + step.X, point.Y + step.Y);
                var cell = GetCell(current);
                if (cell == null || GetColor(cell.Value) == color)
                    continue;

                //if (!IsPositionInDanger(current, color, _board)) //(think this is not needed since the simulation already takes care of that)
                possibleMoves.Add(current);
            }
            
            if (color == PieceColor.White && _availableCastling.HasFlag(Castling.WhiteKing) || _availableCastling.HasFlag(Castling.BlackKing))
            {
                if ((_availableCastling & (Castling)10) != 0 && GetCell(new Point(point.X + 1, point.Y)) + GetCell(new Point(point.X + 2, point.Y)) == 0)
                    possibleMoves.Add(new Point(point.X + 2, point.Y));
                
                if ((_availableCastling & (Castling)5) != 0 && GetCell(new Point(point.X - 1, point.Y)) + GetCell(new Point(point.X - 2, point.Y)) + GetCell(new Point(point.X - 3, point.Y)) == 0)
                    possibleMoves.Add(new Point(point.X - 2, point.Y));
            }
        }

        private bool IsPositionInDanger(Point pos, PieceColor color, byte[] board)
        {
            if (IsPositionInDangerFromPaw(pos, color, board) ||
                IsPositionInDangerFromRook(pos, color, board) ||
                IsPositionInDangerFromBishop(pos, color, board) ||
                IsPositionInDangerFromKnight(pos, color, board))
                return true;

            return false;
        }

        public bool IsPositionInDangerFromPaw(Point pos, PieceColor color, byte[] board)
        {
            var pawnAttackVector = color == PieceColor.Black
                ? new[] { new Point(pos.X - 1, pos.Y + 1), new Point(pos.X + 1, pos.Y + 1) }
                : new[] { new Point(pos.X - 1, pos.Y - 1), new Point(pos.X + 1, pos.Y - 1) };

            foreach (var vector in pawnAttackVector)
            {
                var cell = GetCell(vector, board);
                if (cell > 0 && GetColor(cell.Value) != color && GetPieceType(cell) == PieceType.Pawn)
                    return true;
            }

            return false;
        }

        public bool IsPositionInDangerFromRook(Point pos, PieceColor color, byte[] board)
        {
            foreach (var step in _rookSteps)
            {
                var distance = 0;
                var targetCell = pos;
                while (true)
                {
                    targetCell = new Point(targetCell.X + step.X, targetCell.Y + step.Y);
                    if (_selectedTile != null && targetCell.Equals(_selectedTile.Value))
                        continue;

                    var cell = GetCell(targetCell, board);
                    if (cell == null || GetColor(cell.Value) == color)
                        break;

                    var cellType = GetPieceType(cell);

                    if (cellType == PieceType.Rook || cellType == PieceType.Queen ||
                        (cellType == PieceType.King && distance == 0))
                        return true;

                    distance++;
                    if (cell != 0)
                        break;
                }
            }

            return false;
        }

        public bool IsPositionInDangerFromBishop(Point pos, PieceColor color, byte[] board)
        {
            foreach (var step in _bishopSteps)
            {
                var distance = 0;
                var targetCell = pos;
                while (true)
                {
                    targetCell = new Point(targetCell.X + step.X, targetCell.Y + step.Y);
                    if (_selectedTile != null && targetCell.Equals(_selectedTile.Value))
                        continue;

                    var cell = GetCell(targetCell, board);
                    if (cell == null || GetColor(cell.Value) == color)
                        break;

                    var cellType = GetPieceType(cell);

                    if (cellType == PieceType.Bishop || cellType == PieceType.Queen ||
                        (cellType == PieceType.King && distance == 0))
                        return true;

                    distance++;

                    if (cell != 0)
                        break;
                }
            }

            return false;
        }

        public bool IsPositionInDangerFromKnight(Point pos, PieceColor color, byte[] board)
        {
            foreach (var step in _knightSteps)
            {
                var targetCell = new Point(pos.X + step.X, pos.Y + step.Y);
                if (_selectedTile != null && targetCell.Equals(_selectedTile.Value))
                    continue;

                var cell = GetCell(targetCell, board);
                if (cell == null || GetColor(cell.Value) == color)
                    break;

                var cellType = GetPieceType(cell);

                if (cellType == PieceType.Knight)
                    return true;

                if (cell != 0)
                    break;
            }

            return false;
        }
    }
}