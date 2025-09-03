using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Linq;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace IngameScript
{
    public partial class Program
    {
        public partial class BoardPathfind
        {
            readonly ChessBoard _parentBoard;

            public BoardPathfind(ChessBoard parentBoard)
            {
                _parentBoard = parentBoard;
            }

            sbyte[] _rookSteps = { 1, 8 };
            sbyte[] _bishopSteps = { 9, 7 };
            sbyte[] _queenSteps = { 1, 8, 9, 7 };
            sbyte[] _knightSteps = { 17, 15, 10, 6 };
            sbyte[] _pawnSteps = { 7, 9 };
            sbyte[] _directions = { -1, 1 };

            const int BREAKS_RIGHT_MASK = 33554946; // 1, 9, -7
            const int BREAKS_LEFT_MASK = -2139094912; // -1, -9, 7

            byte[] _simulatedBoard = new byte[64];


            public byte? FindKing(PieceColor color, byte[] board)
            {
                var pattern = color == PieceColor.Black ? (byte)0x0E : (byte)0x06;

                for (byte y = 0; y < 8; y++)
                {
                    for (byte x = 0; x < 8; x++)
                    {
                        byte piece = board[(y << 3) | x]; // y*8 + x
                        if (piece == pattern)
                            return (byte)((y << 3) | x);
                    }
                }

                return null;
            }

            public IEnumerator<bool> GeneratePathFind(int currentMove, byte[] board, Dictionary<byte, List<byte>> moves)
            {
                var currentColor = (PieceColor)(currentMove % 2);
                var kingPosition = FindKing(currentColor, board);

                if (kingPosition == null)
                    yield break; // board should not be without a king

                foreach (var pair in moves)
                {
                    byte pos = pair.Key;
                    List<byte> possibleMoves = pair.Value;
                    possibleMoves.Clear();

                    var cell = board[pos];
                    if (cell == 0) // empty cell doesn't move
                        continue;

                    var color = GetColor(cell);
                    if (currentColor != color) // enemy cell doesn't move
                        continue;

                    var type = GetPieceType(cell);
                    switch (type)
                    {
                        case PieceType.Pawn:
                            PawnPathFinder(possibleMoves, pos, color, board);
                            break;
                        case PieceType.Rook:
                            RookPathFinder(possibleMoves, pos, color, board);
                            break;
                        case PieceType.Knight:
                            KnightPathFinder(possibleMoves, pos, color, board);
                            break;
                        case PieceType.Bishop:
                            BishopPathFinder(possibleMoves, pos, color, board);
                            break;
                        case PieceType.Queen:
                            QueenPathFinder(possibleMoves, pos, color, board);
                            break;
                        case PieceType.King:
                            KingPathFinder(possibleMoves, pos, color, board);
                            break;
                        default: // empty cell should never move
                            throw new Exception();
                    }


                    for (int i = 0; i < possibleMoves.Count; i++)
                    {
                        if (IsMoveValid(pos, possibleMoves[i], kingPosition.Value, color, type, board))
                            continue;

                        possibleMoves.RemoveAtFast(i);
                        i--;
                    }

                    yield return true;
                }
            }

            bool IsMoveValid(byte origin, byte destination, byte king, PieceColor color, PieceType type,
                byte[] referenceBoard)
            {
                Array.Copy(referenceBoard, _simulatedBoard, 64);

                // Perform the actual move on the simulation to check for results
                ChessBoard.Move(origin, destination, _simulatedBoard,
                    ChessBoard.GetSpecialMove(origin, destination, _simulatedBoard, type));

                if (origin == king)
                    king = destination;

                // if the king is in check after the move, this move is invalid
                return !IsPositionInCheck(king, color, _simulatedBoard);
            }

            static void GenericPathFinder(List<byte> moves, sbyte[] steps, byte origin, PieceColor color, byte[] board,
                bool singleStep = false)
            {
                foreach (var step in steps)
                {
                    ExploreDirection(moves, origin, color, step, board, singleStep);
                    ExploreDirection(moves, origin, color, (sbyte)(-step), board, singleStep);
                }
            }

            static void ExploreDirection(List<byte> moves, byte origin, PieceColor color, sbyte step, byte[] board,
                bool singleStep = false)
            {
                while (true)
                {
                    int next = origin + step;
                    if (next < 0 || next >= 64) break; // Off the board

                    int file = origin & 7;
                    int stepIndex = step + 64; // Shift negative to positive index

                    if ((file == 7 && ((BREAKS_RIGHT_MASK >> stepIndex) & 1) != 0) ||
                        (file == 0 && ((BREAKS_LEFT_MASK >> stepIndex) & 1) != 0))
                        break;

                    byte nextPos = (byte)next;
                    byte cell = board[next];

                    if (GetColor(cell) == color)
                        break; // Blocked by a piece of the same team

                    moves.Add(nextPos);

                    if (cell != 0)
                        break; // Blocked by a piece of the enemy team

                    if (singleStep)
                        break; // Only one step (Probably the King)

                    origin = nextPos;
                }
            }

            void BishopPathFinder(List<byte> moves, byte origin, PieceColor color, byte[] board) =>
                GenericPathFinder(moves, _bishopSteps, origin, color, board);

            void RookPathFinder(List<byte> moves, byte origin, PieceColor color, byte[] board) =>
                GenericPathFinder(moves, _rookSteps, origin, color, board);

            void QueenPathFinder(List<byte> moves, byte origin, PieceColor color, byte[] board) =>
                GenericPathFinder(moves, _queenSteps, origin, color, board);

            void KnightPathFinder(List<byte> moves, byte origin, PieceColor color, byte[] board) =>
                moves.AddRange(from step in _knightSteps
                    from direction in _directions
                    select origin + step * direction
                    into next
                    where next >= 0 && next < 64
                    let fileCurrent = origin & 7
                    let rankCurrent = origin >> 3
                    let fileNext = next & 7
                    let rankNext = next >> 3
                    where Math.Abs(fileNext - fileCurrent) <= 2 && Math.Abs(rankNext - rankCurrent) <= 2
                    let piece = board[next]
                    where piece == 0 || GetColor(piece) != color
                    select (byte)next);

            void KingPathFinder(List<byte> moves, byte origin, PieceColor color, byte[] board)
            {
                GenericPathFinder(moves, _queenSteps, origin, color, board, true);

                var castling = _parentBoard.AvailableCastling;
                if ((color != PieceColor.White || !castling.HasFlag(Castling.WhiteKing)) &&
                    !castling.HasFlag(Castling.BlackKing)) return; // no Castling available
                if ((castling & (Castling)10) != 0 &&
                    (board[origin + 1] | board[origin + 2]) == 0)
                    moves.Add((byte)(origin + 2));
                if ((castling & (Castling)5) != 0 && (board[origin + 1] | board[origin + 2] | board[origin + 2]) == 0)
                    moves.Add((byte)(origin - 2));
            }


            void PawnPathFinder(List<byte> moves, byte origin, PieceColor color, byte[] board)
            {
                sbyte step = color == PieceColor.White ? (sbyte)-8 : (sbyte)8;
                int rank = origin >> 3;
                int file = origin & 7;

                int forward = origin + step;

                // single forward
                if (forward >= 0 && forward < 64 && board[forward] == 0)
                {
                    moves.Add((byte)forward);

                    // double forward from start rank
                    bool isStartRank = (color == PieceColor.White && rank == 6) ||
                                       (color == PieceColor.Black && rank == 1);
                    int doubleForward = origin + step * 2;
                    if (isStartRank && doubleForward >= 0 && doubleForward < 64 && board[doubleForward] == 0)
                        moves.Add((byte)doubleForward);
                }

                // captures
                int leftCapture = origin + step - 1;
                int rightCapture = origin + step + 1;

                // left capture
                if (file > 0 && leftCapture >= 0 && leftCapture < 64)
                {
                    byte piece = board[leftCapture];
                    if (piece != 0 && GetColor(piece) != color)
                        moves.Add((byte)leftCapture);
                }

                // right capture
                if (file < 7 && rightCapture >= 0 && rightCapture < 64)
                {
                    byte piece = board[rightCapture];
                    if (piece != 0 && GetColor(piece) != color)
                        moves.Add((byte)rightCapture);
                }

                // en passant
                if (_parentBoard?.History != null &&
                    _parentBoard.History.Count > 0 &&
                    ((color == PieceColor.White && rank == 3) || (color == PieceColor.Black && rank == 4)))
                {
                    var lastMove = _parentBoard.History.Last();
                    byte from = (byte)(lastMove >> 8);
                    byte to = (byte)(lastMove & 0xFF);

                    if (GetPieceType(board[to]) == PieceType.Pawn &&
                        Math.Abs((from >> 3) - (to >> 3)) == 2 &&
                        Math.Abs((from & 7) - file) == 1 &&
                        (to >> 3) == rank)
                    {
                        int captureSquare = to + (color == PieceColor.White ? -8 : 8);
                        if (captureSquare >= 0 && captureSquare < 64)
                            moves.Add((byte)captureSquare);
                    }
                }
            }


            public bool IsPositionInCheck(byte pos, PieceColor color, byte[] board)
            {
                if (color == PieceColor.None)
                    throw new Exception("Empty would never be in check");

                return IsPositionInDangerFromPawn(pos, color, board) ||
                       IsDangerFromSliding(pos, color, _rookSteps, PieceType.Rook, board) ||
                       IsDangerFromSliding(pos, color, _bishopSteps, PieceType.Bishop, board) ||
                       IsPositionInDangerFromKnight(pos, color, board);
            }

            static bool DangerFromDirection(byte origin, PieceColor color, int step, byte[] board, PieceType pieceType)
            {
                int distance = 0;
#if DEBUG
                var start = origin;
#endif
                while (true)
                {
                    int next = origin + step;
                    if (next < 0 || next >= 64) break; // Off the board

                    int file = origin & 7;
                    int stepIndex = step + 64; // Shift negative to positive index

                    if ((file == 7 && ((BREAKS_RIGHT_MASK >> stepIndex) & 1) != 0) ||
                        (file == 0 && ((BREAKS_LEFT_MASK >> stepIndex) & 1) != 0))
                        break;

                    byte nextPos = (byte)next;
                    byte cell = board[next];

                    if (GetColor(cell) == color)
                        break; // Blocked by a piece of the same team


                    if (GetPieceType(cell) == pieceType || GetPieceType(cell) == PieceType.Queen ||
                        (distance == 0 && pieceType == PieceType.King))
                    {
#if DEBUG
                        DebugSprites.AddRange(DrawArrow(
                            Instance.GetGridCell(nextPos).Center,
                            Instance.GetGridCell(start).Center,
                            2, Color.Black
                        ));
#endif
                        return true; // Danger from an Enemy Piece
                    }

                    if (cell != 0)
                        break; // Is an Enemy, but he can't hurt you (allegedly)

                    distance++;
                    origin = nextPos;
                }

                return false;
            }

            bool IsPositionInDangerFromPawn(byte pos, PieceColor color, byte[] board)
            {
                int file = pos & 7;
                int dir = color == PieceColor.White ? -1 : 1;

                foreach (var step in _pawnSteps)
                {
                    int next = pos + step * dir;
                    if (next < 0 || next >= 64) continue;

                    // prevent wrap-around
                    int fileNext = next & 7;
                    if (Math.Abs(fileNext - file) != 1) continue;

                    byte piece = board[next];
                    if (piece == 0) continue;

                    if (GetPieceType(piece) == PieceType.Pawn && GetColor(piece) != color)
                    {
#if DEBUG
                        DebugSprites.AddRange(DrawArrow(
                            Instance.GetGridCell(next).Center,
                            Instance.GetGridCell(pos).Center,
                            2, Color.Black
                        ));
#endif
                        return true;
                    }
                }

                return false;
            }


            bool IsDangerFromSliding(byte pos, PieceColor color, sbyte[] steps, PieceType baseType, byte[] board)
            {
                foreach (var direction in _directions)
                foreach (var step in steps)
                {
                    if (DangerFromDirection(pos, color, step * direction, board, baseType))
                        return true;
                }

                return false;
            }

            bool IsPositionInDangerFromKnight(byte pos, PieceColor color, byte[] board)
            {
                int file = pos & 7;
                int rank = pos >> 3;
                sbyte[] directions = { 1, -1 };

                return _knightSteps.Any(step =>
                    directions.Any(dir =>
                    {
                        int next = pos + step * dir;
                        if (next < 0 || next >= 64) return false;

                        int nextFile = next & 7;
                        int nextRank = next >> 3;

                        if (Math.Abs(nextFile - file) > 2 || Math.Abs(nextRank - rank) > 2)
                            return false;

                        byte piece = board[next];
                        if (piece != 0 && GetColor(piece) != color && GetPieceType(piece) == PieceType.Knight)
                        {
#if DEBUG
                            DebugSprites.AddRange(DrawArrow(
                                Instance.GetGridCell(next).Center,
                                Instance.GetGridCell(pos).Center,
                                2, Color.Black
                            ));
#endif
                            return true;
                        }

                        return false;
                    })
                );
            }
        }
    }
}