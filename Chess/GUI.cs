using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace IngameScript
{
    public partial class Program
    {
        const string TEXTURE_ATLAS =
            "ጦ耀耀耀耀ᾀ耀耀櫠耀耆⫘耀耆⭘耀耀歠耀耀櫠耀耆⫘耀耚⫖耀耞畾耀耀浠耀耆⭘耀耆⫘耀z⪶怀ƪ⪬堀ƪ⪪㠀ڪ⪪⸀ڪ⪪⸀߾翾縀ጦ耀耀耀xᾞ怀Ʈ櫺㠀Ʈ櫺堀ƪ櫪堀ƪ⪬堀z翮怀耞㕞耀耚⭖耀耚⫖耀耚⪶耀j⪬怀j⪬怀j⪬怀~翾怀Ǫ⪪砀ڴ啔⸀ݔ啔嘀߾翾縀ጦ耀怀耀耆㠀耀耆⿠耀耚⪸耀j檮耀n檬怀ƪ⪪堀ڪ⴪嘀ڪ㼪嘀᫔憪嘀᫞ܬ嘀ߠᲬ嘀耀檴嘀耆⫔堀~翾怀Ǫ⪪砀ڴ啔⸀ݔ啔嘀߾翾縀ጦ耀؀耀耀ᮀ耀耀歠耀耀ᮀ耀耀殀耀耆⸘耀耚㙮耀j塪怀j妪怀j庪怀j⪬怀耚⪶耀耚⫖耀耆⭘耀~翾怀Ǫ⪪砀ڴ啔⸀ݔ啔嘀߾翾縀ጦ耞懾耀j㦪怀j妬怀j妬怀耚恮耀ᾚ秮ᾀ櫺㾮櫠櫺㾮歠櫺⺮浠Ế⺾㞀Ʈ⪼堀j⪴怀j⫔怀耚⫖耀~翾怀Ǫ⪪砀ڴ啔⸀ݔ啔嘀߾翾縀ጦ耀؀耀耀ᮀ耀耀歠耀Ǹᮆ砀ڮᮚ⸀᪪櫪⮀檪⪪⫠櫺⪮歠殆⪸᭠殀櫠᭠᫠櫠殀᪾櫾ⶀڪ⪪㘀ƪ⪪堀~翾怀Ǫ⪪砀ڴ啔⸀ݔ啔嘀߾翾縀";

        readonly Dictionary<ActionResult, string> _actionsLoc = new Dictionary<ActionResult, string>()
        {
            { ActionResult.Success, "Moved Successfully" },
            { ActionResult.Check, "CHECK!" },
            { ActionResult.Selected, "Selected Successfully!" },
            { ActionResult.FailToParse, "Invalid Input" },
            { ActionResult.EmptySelection, "Cell is Empty" },
            { ActionResult.Unselected, "Selection Cleared" },
        };

        RectangleF _viewBox;

        RectangleF _boardViewBox;

        readonly Color[] _boardColors =
        {
            new Color(115, 149, 82),
            new Color(235, 236, 208),
            new Color(255, 255, 51, 127),
            new Color(0, 0, 0, 64),
            new Color(200, 32, 32, 64),
        };

        readonly Dictionary<byte, string> _textureCache = new Dictionary<byte, string>();
        readonly List<MySprite> _boardVisualCache = new List<MySprite>();

        static string UnpackTexture(string packed)
        {
            if (string.IsNullOrEmpty(packed))
                return string.Empty;

            char headerChar = packed[0];
            int headerBits = headerChar;
            int width = (headerBits >> 8) & 0x7F; // width (7 bits)
            int height = (headerBits >> 1) & 0x7F; // height (7 bits)

            StringBuilder sb = new StringBuilder(width * height + height);

            int index = 1; // skip header
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x += 7)
                {
                    if (index >= packed.Length)
                        throw new ArgumentException("Packed string is too short for expected pixels.");

                    int bits = packed[index++];
                    bits >>= 1; // skip first bit (not used)

                    for (int i = 6; i >= 0; i--) // 7 pixels
                    {
                        int pos = x + (6 - i);
                        if (pos < width)
                        {
                            int colorIndex = (bits >> (i * 2)) & 0x3; // 2 bits per pixel
                            sb.Append((char)colorIndex);
                        }
                    }

                    // last bit is ignored (used by the encoder only to avoid reserved char space)
                }

                sb.AppendLine();
            }

            return sb.ToString();
        }


        string ApplyTextureTint(string texture, int tint)
        {
            var sb = new StringBuilder();
            sb.Append(texture);
            sb.Replace($"{'\0'}", ""); // empty spaces

            switch (tint)
            {
                case 0x0:
                {
                    sb.Replace('\u0001', TEXTURE_ATLAS[3]);
                    sb.Replace('\u0002', TEXTURE_ATLAS[4]);
                    sb.Replace('\u0003', TEXTURE_ATLAS[5]);
                    return sb.ToString();
                }
                case 0x8:
                    sb.Replace('\u0001', TEXTURE_ATLAS[0]);
                    sb.Replace('\u0002', TEXTURE_ATLAS[1]);
                    sb.Replace('\u0003', TEXTURE_ATLAS[2]);
                    return sb.ToString();
                default: throw new Exception("Argument was Out of Range");
            }
        }

        string GetTextureFromId(byte textureId)
        {
            var textureIndex = (byte)(textureId & 0xF7);
            if (textureIndex == 0)
                return string.Empty;

            string data;
            if (_textureCache.TryGetValue(textureId, out data))
                return data;

            string texture;
            if (!_textureCache.TryGetValue((byte)(textureIndex + 128), out texture))
            {
                try
                {
                    var seeker = 0; // 4 colors (-1 transparent) 2 teams, meaning 6 chars for colors)
                    var textureSize = 6;
                    for (int i = 0; i < textureIndex; i++)
                    {
                        seeker += textureSize;
                        //search for the texture of "textureIndex"
                        textureSize = (int)(((TEXTURE_ATLAS[seeker] >> 8) & 0x7F) / 7f + .5f) *
                            ((TEXTURE_ATLAS[seeker] >> 1) & 0x7F) + 1;
                    }

                    texture = UnpackTexture(TEXTURE_ATLAS.Substring(seeker, textureSize));
                    _textureCache[(byte)(textureIndex + 128)] = texture;
                }
                catch
                {
                    return string.Empty;
                }
            }

            data = ApplyTextureTint(texture, textureId & 0x8);
            _textureCache[textureId] = data;

            return data;
        }

        void RenderPieces(MySpriteDrawFrame frame)
        {
            for (var index = 0; index < _gridCells.Length; index++)
            {
                var grid = GetGridCell(index);
                
                var cell = _chessBoard.RawBoard[index];
                
                if (cell == 0)
                    continue;

                var data = GetTextureFromId(cell);

                frame.Add(new MySprite(SpriteType.TEXT, data,
                    new Vector2(grid.Center.X, grid.Position.Y + _padding),
                    fontId: "Monospace", rotation: _scale));
            }
        }

        void RenderBoardOverlays(MySpriteDrawFrame frame)
        {
            var color = _boardColors[2];

            if (_history.Any())
            {
                var last = _history.Last();
                frame.Add(DrawRectangle(GetGridCell(PointToIndex(last.Item1)), color));
                frame.Add(DrawRectangle(GetGridCell(PointToIndex(last.Item2)), color));
            }

            if (_chessBoard.SelectedTile != null)
            {
                frame.Add(DrawRectangle(GetGridCell(_chessBoard.SelectedTile.Value), color));
            }

            if (_chessBoard.SelectedTile != null && _chessBoard.AvailableMoves[_chessBoard.SelectedTile.Value] != null)
            {
                foreach (var move in _chessBoard.AvailableMoves[_chessBoard.SelectedTile.Value])
                {
                    color = _showDangers && _chessBoard.Pathfind.IsPositionInCheck(move, GetColor(_chessBoard.RawBoard[_chessBoard.SelectedTile.Value]), _chessBoard.RawBoard)
                        ? _boardColors[4]
                        : _boardColors[3];
                    var gridCell = GetGridCell(move);
                    frame.Add(_chessBoard.RawBoard[move] != 0
                        ? DrawCircleHollow(gridCell, _boardColors[3])
                        : DrawCircle(gridCell, color));
                }
            }
            
            if (_chessBoard.CheckPosition != null)
            {
                color = _boardColors[4];
                frame.Add(DrawRectangle(GetGridCell(_chessBoard.CheckPosition.Value),
                    color));
            }
        }

        void BakeBoardVisual()
        {
            var size = _panel.TextureSize;
            var realSize = _panel.SurfaceSize;
            _viewBox = new RectangleF((size - realSize) / 2, realSize);

            var gridSize = Math.Min(_viewBox.Width, _viewBox.Height) * .9f;

            _boardViewBox = new RectangleF((_viewBox.Width - gridSize) / 2, (_viewBox.Height - gridSize) / 2, gridSize,
                gridSize);

            _gridCells = GetGridCells(_boardViewBox, 8);

            float cellSize = _gridCells[0].Width;
            var sb = new StringBuilder(GetTextureFromId(0x01));
            Vector2 measuredSize = _panel.MeasureStringInPixels(sb, "Monospace", 1);
            _scale = cellSize * .8f / measuredSize.X;
            _padding = cellSize * .1f;

            _boardVisualCache.Clear();

            var row = 0;

            for (var index = 0; index < _gridCells.Length; index++)
            {
                var gridCell = _gridCells[index];
                if (index % 8 == 0)
                    row++;

                _boardVisualCache.Add(DrawRectangle(gridCell, _boardColors[(index + row) % 2]));
            }

            var step = _playingAsBlack ? 1 : -1;
            var colorOffset = _playingAsBlack ? 1 : 0;

            row = _playingAsBlack ? 1 : 8;
            for (var index = 0; index < _gridCells.Length; index += 8)
            {
                _boardVisualCache.Add(new MySprite(SpriteType.TEXT, row.ToString(),
                    _gridCells[index].Position + new Vector2(_padding, 0), null,
                    _boardColors[(row + colorOffset) % 2], rotation: _scale * 8));
                row += step;
            }

            var column = _playingAsBlack ? (char)('a' + 8 - 1) : 'a';

            for (var index = 8 * (8 - 1); index < _gridCells.Length; index++)
            {
                _boardVisualCache.Add(new MySprite(SpriteType.TEXT, column.ToString(),
                    new Vector2(_gridCells[index].Right - _padding, _gridCells[index].Bottom - 3 * _padding) -
                    _padding / 2, null,
                    _boardColors[(column + colorOffset) % 2], rotation: _scale * 8));
                column -= (char)step;
            }
        }

        static MySprite DrawRectangle(RectangleF grid, Color color, float scale = 1f)
        {
            var sprite = MySprite.CreateSprite("SquareSimple", grid.Center, grid.Size * scale);
            sprite.Color = color;
            return sprite;
        }

        static MySprite DrawCircle(RectangleF grid, Color color, float scale = .3f)
        {
            var sprite = MySprite.CreateSprite("Circle", grid.Center, grid.Size * scale);
            sprite.Color = color;
            return sprite;
        }

        static MySprite DrawCircleHollow(RectangleF grid, Color color, float scale = .75f)
        {
            var sprite = MySprite.CreateSprite("CircleHollow", grid.Center, grid.Size * scale);
            sprite.Color = color;
            return sprite;
        }

        static MySprite DrawCross(RectangleF grid, Color color, float scale = .5f)
        {
            var sprite = MySprite.CreateSprite("Cross", grid.Center, grid.Size * scale);
            sprite.Color = color;
            return sprite;
        }
        
        static MySprite DrawLine(Vector2 start, Vector2 finish, float width, Color color)
        {
            Vector2 position = 0.5f * (start + finish);
            Vector2 dif = (start - finish);
            var length = Math.Max(dif.Length(), width);
            dif /= length;
            var angle = (float)(Math.Sign(Vector2.Dot(dif, Vector2.UnitY)) * Math.Acos(Vector2.Dot(dif, Vector2.UnitX)));
            return new MySprite(SpriteType.TEXTURE, "SquareSimple", position, new Vector2(length, width),  color, rotation: angle);
        }
        
        static MySprite[] DrawArrow(Vector2 start, Vector2 finish, float width, Color color)
        {
            Vector2 position = 0.5f * (start + finish);
            Vector2 dif = (start - finish);
            var length = Math.Max(dif.Length(), width);
            dif /= length;
            var angle = (float)(Math.Sign(Vector2.Dot(dif, Vector2.UnitY)) * Math.Acos(Vector2.Dot(dif, Vector2.UnitX)));
            return new[]
            {
                new MySprite(SpriteType.TEXTURE, "SquareSimple", position, new Vector2(length-(4*width), width), color,
                    rotation: angle),
                new MySprite(SpriteType.TEXTURE, "Arrow", finish, 8 * new Vector2(width, width), color,
                    rotation: (float)(angle - (.5f * Math.PI))),
            };
        }

        void RenderCursor(MySpriteDrawFrame frame)
        {
            frame.Add(new MySprite(SpriteType.TEXTURE, "Textures\\FactionLogo\\Builders\\BuilderIcon_6.dds",
                new Vector2(_cursor.X - 5, _cursor.Y + 7), new Vector2(22, 32),
                Color.Gray, null, TextAlignment.LEFT, -.6f));
        }

        static RectangleF[] GetGridCells(RectangleF frame, int gridSize)
        {
            RectangleF[] rectangles = new RectangleF[gridSize * gridSize];

            if (Math.Abs(frame.Width - frame.Height) > 0.01)
                throw new Exception("Grid size must be equal to grid size.");

            float cellWidth = frame.Width / gridSize;
            float cellHeight = frame.Height / gridSize;

            int index = 0;
            for (int row = 0; row < gridSize; row++)
            {
                for (int col = 0; col < gridSize; col++)
                {
                    float x = frame.X + col * cellWidth;
                    float y = frame.Y + row * cellHeight;

                    rectangles[index++] = new RectangleF(x, y, cellWidth, cellHeight);
                }
            }

            return rectangles;
        }

        void RenderBoard(MySpriteDrawFrame frame) => frame.AddRange(_boardVisualCache);

#if DEBUG
        private void RenderDebug(MySpriteDrawFrame frame)
        {
            frame.Add(new MySprite(SpriteType.TEXT, _tracker.WriteCompact(), new Vector2(_viewBox.Center.X, _viewBox.Y),
                null,
                Color.Red, "Monospace", TextAlignment.CENTER, .4f));
            
            frame.AddRange(DebugSprites);
        }
#endif
    }
}