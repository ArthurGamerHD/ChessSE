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
        public class PromotionHandler : Control
        {
            private Program _program;
            private readonly List<MySprite> _sprites = new List<MySprite>();

            private Dictionary<char, byte> _promotions = new Dictionary<char, byte>()
            {
                { 'q', 0x05 },
                { 'k', 0x03 },
                { 'r', 0x02 },
                { 'b', 0x04 },
            };

            int _index;
            Point _target;
            Point _origin;

            public PromotionHandler(Point target, Point origin, Program program)
            {
                this._program = program;
                _index = program.PointToIndex(origin);
                _target = target;
                _origin = origin;

                BakeControls();
            }

            public void SelectPromotion(char symbol)
            {
                byte value;
                if (_promotions.TryGetValue(symbol, out value))
                {
                    _program._board[_index] &= 0xF0; // remove the piece type but keep the color
                    _program._board[_index] |= value;
                    _program.ExecuteMove(_origin, _target, _program._board, SpecialMoves.Promotion);
                }

                Dispose();
            }

            public override void ClickBox(int index)
            {
                if (index >= 0 && index < _promotions.Count)
                    SelectPromotion(_promotions.ElementAt(index).Key);
                else
                    Dispose();
            }

            private void BakeControls()
            {
                var anchor = _program.GetGridCell(_program.PointToIndex(_target));
                var direction = Math.Abs(anchor.Y - _program._boardViewBox.Y) < 1 ? 1 : -1;

                var header = new RectangleF(
                    anchor.X,
                    anchor.Y + anchor.Height * 3 * direction + (direction == -1 ? -anchor.Height / 2 : anchor.Height),
                    anchor.Width,
                    anchor.Height / 2);

                for (int i = 0; i < 4; i++)
                {
                    Boxes.Add(new RectangleF(
                        anchor.X,
                        anchor.Y + anchor.Height * i * direction,
                        anchor.Width,
                        anchor.Height
                    ));
                }

                foreach (var box in Boxes)
                    _sprites.Add(DrawRectangle(box, Color.White));

                _sprites.Add(DrawRectangle(header, Color.LightGray));

                var color = (_program._board[_index] & 0xF0);

                for (var i = 0; i < _promotions.Count; i++)
                {
                    var grid = Boxes[i];
                    var data = _program.GetTextureFromId((byte)(color | _promotions.ElementAt(i).Value));

                    _sprites.Add(new MySprite(SpriteType.TEXT, data,
                        new Vector2(grid.Center.X, grid.Position.Y + _program._padding),
                        fontId: "Monospace", rotation: _program._scale));
                }

                _sprites.Add(DrawCross(
                    new RectangleF(header.Center.X - header.Height / 2, header.Y, header.Width / 2, header.Height),
                    Color.Black));
            }

            public override void Render(MySpriteDrawFrame frame) => frame.AddRange(_sprites);
            
            public override void HandleCommand(string command)
            {
                if(command.Length == 1) 
                    SelectPromotion(command[0]);
                if(command.Length == 5) 
                    SelectPromotion(command[4]);

                Dispose();
            }

            public override void Dispose()
            {
                if (Disposed)
                    return;

                Disposed = true;
                _sprites.Clear();
                _promotions.Clear();
                base.Dispose();
            }
        }
    }
}