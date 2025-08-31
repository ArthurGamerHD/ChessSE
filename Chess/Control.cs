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
        Vector2 _cursor = Vector2.Zero;

        private bool _wasCursorPressed;

        public void HandleInput()
        {
            if (_controller == null)
                return;

            if (!_controller.IsUnderControl)
            {
                Runtime.UpdateFrequency &= ~UpdateFrequency.Update10;
                return;
            }

            Runtime.UpdateFrequency |= UpdateFrequency.Once | UpdateFrequency.Update10;

            _cursor = new Vector2(
                MathHelper.Clamp(_controller.RotationIndicator.Y + _cursor.X, _viewBox.X, _viewBox.X + _viewBox.Width),
                MathHelper.Clamp(_controller.RotationIndicator.X + _cursor.Y, _viewBox.Y, _viewBox.Y + _viewBox.Height));
            
            if (_wasCursorPressed && !_tool.IsActivated)
                HandleClick();

            _wasCursorPressed = _tool.IsActivated;

            //_tool != null;
        }

        private void HandleClick()
        {
            var hitbox = new RectangleF(_cursor - 1f, new Vector2(2f));

            if (_controlOverlay != null)
            {

                for (var index = 0; index < _controlOverlay.Boxes.Count; index++)
                {
                    
                    var cell = _controlOverlay.Boxes[index];
                    if (hitbox.Intersects(cell)) 
                        _controlOverlay.ClickBox(index);
                }
                
                _controlOverlay.Dispose();

                return;
            }

            for (var index = 0; index < _gridCells.Length; index++)
            {
                var cell = _gridCells[index];
                if (hitbox.Intersects(cell))
                {

                    var point = new Point(index % _boardSide, index / _boardSide);

                    if (_playingAsBlack)
                    {
                        point = new Point(_boardSide - point.X - 1, _boardSide - point.Y - 1);
                    }
                    
                    TryExecuteActionAt(point);
                    
                    SelectedTile = TrySelect(point);
                }
            }
        }
    }

    public static class RectangleExtension
    {
        public static bool Intersects(this RectangleF reference, RectangleF value)
        {
            return value.X < reference.X + reference.Width && reference.X < value.X + value.Width &&
                   value.Y < reference.Y + reference.Height && reference.Y < value.Y + value.Height;
        }
    }
}