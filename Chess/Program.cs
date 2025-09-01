// ReSharper disable RedundantUsingDirective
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
        bool _playingAsBlack;
        bool _showDangers;

#if DEBUG
        RuntimeTracker _tracker = null;
#endif

        readonly byte[] _board = new byte[64];

        readonly List<MyTuple<Point, Point>> _history = new List<MyTuple<Point, Point>>();

        RectangleF[] _gridCells;

        IMyTextSurface _panel;
        IMyShipController _controller;
        IMyShipToolBase _tool;

        int _currentMove;

        string _historyText = string.Empty;

        float _scale;
        float _padding;

        int _boardSide;

        Point? _selectedTile;

        Point? SelectedTile
        {
            get { return _selectedTile; }
            set
            {
                _selectedTile = value;

                if (value == null)
                {
                    _selectedColor = PieceColor.None;
                    _selectedPieceType = PieceType.Empty;
                }
                else
                {
                    var cell = _board[PointToIndex(value.Value)];
                    _selectedColor = GetColor(cell);
                    _selectedPieceType = (PieceType)(cell & 0xEF);
                }
            }
        }

        PieceType _selectedPieceType = PieceType.Empty;

        PieceColor _selectedColor = PieceColor.None;

        readonly MyIni _ini = new MyIni();

        public Program()
        {
            try
            {
                throw new Exception("hello DNSpy");
            }
            catch
            {
                Echo("hello DNSpy");
            }

            ReloadProgram();
#if DEBUG
            _tracker = new RuntimeTracker(this);
#endif
        }

        void ReloadProgram()
        {
            _panel = GridTerminalSystem.GetBlockWithName("LCD Panel") as IMyTextSurface ?? Me.GetSurface(0);
            _controller = GridTerminalSystem.GetBlockWithName("Helm") as IMyShipController;
            _tool = GridTerminalSystem.GetBlockWithName("Tool") as IMyShipToolBase;

            Load();
            BakeBoardVisual();
            PopulateHistory();

            for (int x = 0; x < _boardSide; x++)
            for (int y = 0; y < _boardSide; y++)
                _availableMoves[new Point(x, y)] = new List<Point>();

            _coroutine = GeneratePathFind();

            Runtime.UpdateFrequency = UpdateFrequency.Update100;
            Runtime.UpdateFrequency |= UpdateFrequency.Once;
        }

        public void Save()
        {
            _ini.Clear();

            char[] result = new char[_board.Length / 2];

            for (int i = 0; i < result.Length; i++)
            {
                byte b1 = _board[i * 2];
                byte b2 = _board[i * 2 + 1];

                result[i] = (char)((b1 << 8) | b2);
            }

            _ini.Set("chess", "board", new string(result));
            _ini.Set("chess", "move", _currentMove);
            _ini.Set("chess", "castling", (char)_availableCastling);

            var history = new StringBuilder();
            foreach (var pointPair in _history)
                history.Append($"{pointPair.Item1.ToChar()}{pointPair.Item2.ToChar()}");

            _ini.Set("chess", "history", history.ToString());

            Storage = _ini.ToString();
        }

        void Load()
        {
            try
            {
                _ini.Clear();

                _ini.TryParse(Storage);

                var boardData = _ini.Get("chess", "board").ToString();

                if (boardData.Length != _board.Length / 2)
                    throw new Exception("Invalid data length.");

                for (int i = 0; i < boardData.Length; i++)
                {
                    char c = boardData[i];
                    _board[i * 2] = (byte)(c >> 8);
                    _board[i * 2 + 1] = (byte)(c & 0xFF);
                }

                _currentMove = _ini.Get("chess", "move").ToInt32();
                _availableCastling = (Castling)_ini.Get("chess", "castling").ToChar((char)Castling.Full);

                var history = _ini.Get("chess", "history").ToString();

                if (history.Length > 4096)
                    throw new Exception("Corrupted History.");

                if (history.Length != 0 && history.Length % 2 == 0)
                {
                    _history.Clear();
                    for (var index = 0; index < history.Length; index += 2)
                        _history.Add(new MyTuple<Point, Point>(history[index].ToPoint(), history[index + 1].ToPoint()));
                }
            }
            catch (Exception e)
            {
                Echo(e.Message);

                NewGame();
            }
        }

        void PopulateHistory()
        {
            _historyText = string.Empty;
            for (var index = 0; index < _history.Count; index++) 
                _historyText = $"{index+1}. {ToChessMove(_history[index].Item1)} > {ToChessMove(_history[index].Item2)}" + "\n" +  _historyText;
        }
        
        public void Main(string argument, UpdateType updateSource)
        {
            try
            {
                SafeMain(argument, updateSource);
            }
            catch (Exception e)
            {
                Me.CustomData = e.ToString();
                throw;
            }
#if DEBUG
            _tracker.AddInstructions();
            _tracker.AddRuntime();
#endif
        }

        void SafeMain(string argument, UpdateType updateSource)
        {
            HandleInput();
            HandleCoroutine();

            if (argument != "")
            {
                argument = argument.ToLower();
                
                switch (argument)
                { // todo: better handle arguments
                    case "clear":
                        NewGame();
                        break;
                    case "flip":
                        _playingAsBlack = !_playingAsBlack;
                        break;
                    case "help":
                        _showDangers = !_showDangers;
                        break;
                    case "reload":
                        ReloadProgram();
                        break;
                }

                switch (argument.Length)
                {
                    case 4:
                    {
                        _selectedTile = null; // ignore previous selected tile if the input is a direct command
                        var result = TryRunArgument(argument.Substring(0, 2));
                        Echo(result == ActionResult.Selected
                            ? _actionsLoc[TryRunArgument(argument.Substring(2, 2))]
                            : _actionsLoc[result]);
                        break;
                    }
                    case 2:
                        Echo(_actionsLoc[TryRunArgument(argument)]);
                        break;
                }

                _controlOverlay?.HandleCommand(argument);
            }

            if (_controlOverlay?.Disposed ?? false)
                _controlOverlay = null;

            if ((updateSource & UpdateType.Update10) == 0 &&
                (updateSource & UpdateType.Update100) == 0 &&
                (updateSource & UpdateType.Terminal) == 0)
                return;

            using (var frame = _panel.DrawFrame())
            {
                RenderBoard(frame);
                RenderBoardOverlays(frame);
                RenderPieces(frame);

                _controlOverlay?.Render(frame);
#if DEBUG
                if (_tracker != null)
                    RenderInfo(frame);
#endif
                if (_controller?.IsUnderControl ?? false)
                    RenderCursor(frame);
            }

            EchoGameStatus();
        }

        void EchoGameStatus()
        {
            if(_coroutine != null)
                Echo("Processing...");
            
            if(_selectedPieceType != PieceType.Empty)
                Echo("Selected Piece: " + _selectedColor + " " + _selectedPieceType);

            List<Point> moves;
            if (_selectedTile != null && _availableMoves.TryGetValue(_selectedTile.Value, out moves))
            {
                var sb = new StringBuilder();
                sb.AppendLine("Available Moves: ");
                foreach (var move in moves)
                    sb.Append(ToChessMove(move) + "  ");

                Echo(sb.ToString());
            }

            Echo("\nHistory:\n" + _historyText);

#if DEBUG
            Echo(_tracker.Write());
#endif
        }

        ActionResult TryRunArgument(string argument)
        {
            var pointNullable = FromChessMove(argument);

            if (pointNullable == null)
                return ActionResult.FailToParse;

            return TryExecuteActionAt(pointNullable.Value);
        }

        void HandleCoroutine()
        {
            if (_coroutine == null)
                return;
            
            Runtime.UpdateFrequency |= UpdateFrequency.Once;

            if (_coroutine.MoveNext())
                return;

            _coroutine.Dispose();
            _coroutine = null;
        }
    }
}