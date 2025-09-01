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
    public static class PointExtensions
    {
        public static char ToChar(this Point point)
        {
            if (point.X < 0 || point.X > 127 || point.Y < 0 || point.Y > 127)
                throw new Exception("X and Y must be between 0 and 127.");
            
            return (char)((point.X << 1) | (point.Y << 8));
        }
        
        public static Point ToPoint(this char value)
        {
            int x = (value & 0x7E) >> 1;
            int y = (value >> 8) & 0x7F;
            return new Point(x, y);
        }
    }
}