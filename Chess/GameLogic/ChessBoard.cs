using System;
using System.Collections.Generic;
using System.Linq;
using VRageMath;

namespace IngameScript
{
    public partial class Program
    {
        readonly ChessBoard _chessBoard = new ChessBoard();

        public class ChessBoard
        {
            int _currentMove;
            
            public readonly byte[] RawBoard = new byte[64];
            public List<short> History = new List<short>();
            public Dictionary<byte, List<byte>> AvailableMoves = new Dictionary<byte, List<byte>>();

            Castling _availableCastling = Castling.Full;
            
            public Queue<IEnumerator<bool>> Queue = new Queue<IEnumerator<bool>>();

            public byte? SelectedTile { get; private set; }
            public string HistoryText { get; private set; }
            
            public BoardPathfind Pathfind {get;}
            static byte PointToIndex(byte x, byte y) => (byte)((y << 3) | x);
            
            static byte IndexToX(byte index) => (byte)(index & 7);
            static byte IndexToY(byte index) => (byte)(index >> 3);
            

            public event Action<byte, byte> OnPromotion;
            public event Action OnGameOver;

            public ChessBoard()
            {
                Pathfind = new BoardPathfind(this);
                Reset();
                for (byte index = 0; index < RawBoard.Length; index++) 
                    AvailableMoves[index] = new List<byte>();
                
                Queue.Enqueue(Pathfind.GeneratePathFind(_currentMove, RawBoard, AvailableMoves));
            }

            public void Tick()
            {

                if (Queue.Count != 0)
                {
                    if (!Queue.Peek().MoveNext()) 
                        Queue.Dequeue().Dispose();
                }
                else if (!AvailableMoves.Any(a => a.Value.Any()))
                {
                    OnGameOver?.Invoke();
                }

            }

            public Castling AvailableCastling { get; set; } = Castling.Full;
            public byte? CheckPosition { get; private set; }

            void Reset()
            {
                new byte[] { 2, 3, 4, 5, 6, 4, 3, 2 }.CopyTo(RawBoard, 56);
                for (int i = 48; i < 56; i++) RawBoard[i] = 1;
                for (int i = 16; i < 48; i++) RawBoard[i] = 0;
                for (int i = 8; i < 16; i++) RawBoard[i] = 9;
                for (int x = 0; x < 8; x++) RawBoard[x] = (byte)(RawBoard[56 + x] | (1 << 3));
            }


            public ActionResult TryExecuteActionAt(byte target)
            {
#if DEBUG
                DebugSprites.Clear();
#endif
                
                if (SelectedTile == null)
                {
                    SelectedTile = TrySelect(target);
                    return SelectedTile.HasValue ? ActionResult.Selected : ActionResult.EmptySelection;
                }

                if (SelectedTile.Value == target)
                {
                    SelectedTile = null;
                    return ActionResult.Unselected;
                }

                return TryMove(SelectedTile.Value, target, RawBoard);
            }

            public byte? TrySelect(byte selection)
            {
                var cellData = RawBoard[selection];
                SelectedTile =  cellData != 0 && (PieceColor)(_currentMove % 2) == GetColor(cellData) ? selection : (byte?)null;

                Queue.Enqueue(Pathfind.GeneratePathFind(_currentMove, RawBoard, AvailableMoves));

                return SelectedTile;
            }

            ActionResult TryMove(byte origin, byte target, byte[] board, bool checkValidity = true)
            {
                if (checkValidity && !AvailableMoves.ContainsKey(origin))
                    return ActionResult.FailToMove;

                if (checkValidity && !AvailableMoves[origin].Contains(target))
                    return ActionResult.FailToMove;

                SelectedTile = null;

                var cellToMove = board[origin];
                if (cellToMove == 0)
                    return ActionResult.FailToMove;

                var type = GetPieceType(cellToMove);
                var specialMove = GetSpecialMove(origin, target, board, type);

                var color = GetColor(cellToMove);
                if (type == PieceType.Pawn && ((IndexToY(target) == 0 && color == PieceColor.White) ||
                                               (IndexToY(target) == 7 && color == PieceColor.Black)))
                {
                    OnPromotion?.Invoke(origin, target);
                }
                else
                {
                    ExecuteMove(origin, target, board, specialMove);
                }
                
                return ActionResult.Success;
            }

            public void ExecuteMove(byte origin, byte target, byte[] board, SpecialMoves specialMove = SpecialMoves.None)
            {
                Move(origin, target, board, specialMove);

                if (_availableCastling != Castling.None)
                    UpdateCastling(origin);

                _currentMove++;
                History.Add((short)((origin << 8) | target)); // history stores origin << 8 | target
                var text = $"{_currentMove}. {ToChessMove(origin)} > {ToChessMove(target)}";

                switch (specialMove)
                {
                    case SpecialMoves.Promotion:
                        text += $" {GetPieceType(board[target])}";
                        break;
                    case SpecialMoves.EnPassant:
                        text += " En Passant";
                        break;
                    case SpecialMoves.Castling:
                        text += " Castling";
                        break;
                }

                HistoryText = text + "\n" + HistoryText;
                
                Queue.Enqueue(Pathfind.GeneratePathFind(_currentMove, RawBoard, AvailableMoves));
            }

            public static SpecialMoves GetSpecialMove(byte origin, byte target, byte[] board, PieceType type) =>
                type == PieceType.Pawn && Math.Abs(IndexToX(origin) - IndexToX(target)) == 1 && board[target] == 0
                    ? SpecialMoves.EnPassant
                    : type == PieceType.King && Math.Abs(IndexToX(origin) - IndexToX(target)) == 2
                        ? SpecialMoves.Castling
                        : 0;

            public static void Move(byte origin, byte target, byte[] board, SpecialMoves specialMove = SpecialMoves.None)
            {
                var cellToMove = board[origin];

                switch (specialMove)
                {
                    case SpecialMoves.EnPassant:
                        board[PointToIndex(IndexToX(target), IndexToY(origin))] = 0;
                        break;
                    case SpecialMoves.Castling:
                    {
                        int direction = IndexToX(origin) - IndexToX(target) < 0 ? 1 : -1;
                        int distance = direction > 0 ? 3 : 4;
                        byte rookPos = PointToIndex((byte)(IndexToX(origin) + (distance * direction)),
                            IndexToY(origin));
                        byte rook = board[rookPos];
                        board[rookPos] = 0;
                        board[PointToIndex((byte)(IndexToX(rookPos) + (distance - 1) * -direction), IndexToY(origin))] =
                            rook;
                        break;
                    }
                }

                board[origin] = 0;
                board[target] = cellToMove;
            }

            void UpdateCastling(byte origin)
            {
                byte y = IndexToY(origin);
                byte x = IndexToX(origin);

                if (y != 0 && y != 7) return;

                if (x == 0)
                    _availableCastling &= y == 0 ? ~Castling.BlackRookRight : ~Castling.WhiteRookLeft;
                else if (x == 7)
                    _availableCastling &= y == 0 ? ~Castling.BlackRookLeft : ~Castling.WhiteRookRight;
                else if (x == 4)
                    _availableCastling &= y == 0 ? ~Castling.BlackKing : ~Castling.WhiteKing;
            }

            public void NewBoard()
            {
                Reset();
            }

            public object Unselect() => SelectedTile = null;

            public byte? FindKing(PieceColor color) => Pathfind.FindKing(color, RawBoard);
            public bool IsPositionInCheck(byte pos, PieceColor color) => Pathfind.IsPositionInCheck(pos, color, RawBoard);
        }
    }
}