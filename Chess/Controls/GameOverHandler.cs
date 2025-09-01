using System.Collections.Generic;
using System.Text;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace IngameScript
{
    
    public partial class Program
    {
        public class GameOverHandler : Control
        {
            readonly Program _program;
            readonly List<MySprite> _sprites = new List<MySprite>();

            const string CHECKMATE = "Checkmate";
            const string WINNER = "Winner";
            const string DRAW = "Draw";
            
            readonly Color[] _colors =
            {
                new Color(224, 40, 40),
                new Color(131, 184, 79),
                new Color(128, 128, 128)
            };

            public GameOverHandler(Program program)
            {
                _program = program;
                BakeControls();
            }

            public override void ClickBox(int index)
            {
            }

            void BakeControls()
            {
                var bk = _program.FindKing(PieceColor.Black);
                var wk = _program.FindKing(PieceColor.White);
                
                if(bk == null || wk == null)
                    return;
                
                var blackKingCell = _program.GetGridCell(_program.PointToIndex(bk.Value));
                var whiteKingCell = _program.GetGridCell(_program.PointToIndex(wk.Value));

                var bkDead = _program.IsPositionInDanger(bk.Value, PieceColor.Black, _program._board);
                var wkDead = _program.IsPositionInDanger(wk.Value, PieceColor.White, _program._board);
                
                if (!bkDead && !wkDead)
                {
                    _sprites.AddRange(DrawTextBox(blackKingCell, DRAW, _colors[2], Color.White));
                    _sprites.AddRange(DrawTextBox(whiteKingCell, DRAW, _colors[2], Color.White));
                }
                else
                {
                    var winner = bkDead ? whiteKingCell : blackKingCell;
                    var loser = wkDead ? whiteKingCell : blackKingCell;
                    
                    _sprites.AddRange(DrawTextBox(loser, CHECKMATE, _colors[0], Color.White));
                    _sprites.AddRange(DrawTextBox(winner, WINNER, _colors[1], Color.White));
                }
                
            }

            public override void Render(MySpriteDrawFrame frame) => frame.AddRange(_sprites);
            
            public override void HandleCommand(string command)
            {
            }

            public override void Dispose()
            {
                if (Disposed)
                    return;

                Disposed = true;
                _sprites.Clear();
                base.Dispose();
            }

            readonly StringBuilder _tempSb = new StringBuilder();

            MySprite[] DrawTextBox(RectangleF rectangle, string text, Color color, Color background)
            {
                _tempSb.Clear();
                _tempSb.Append(text);
                var size = _program._panel.MeasureStringInPixels(_tempSb, "White", 7 * _program._scale) + 2;
                
                return new[]
                {
                    DrawRectangle(rectangle, new Color(color.R, color.G, color.B, 210)),
                    
                    new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(rectangle.Right + size.X/2, rectangle.Y)+1,  new Vector2(size.Y),
                        color: Color.Black),
                    
                    new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(rectangle.Right - size.X/2, rectangle.Y)+1, new Vector2(size.Y),
                        color: Color.Black),
                    
                    new MySprite(SpriteType.TEXTURE, "SquareSimple", new Vector2(rectangle.Right, rectangle.Y)+1, size,
                        color: Color.Black),

                    new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(rectangle.Right + size.X/2, rectangle.Y),  new Vector2(size.Y),
                        color: background),
                    
                    new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(rectangle.Right - size.X/2, rectangle.Y), new Vector2(size.Y),
                        color: background),
                    
                    new MySprite(SpriteType.TEXTURE, "SquareSimple", new Vector2(rectangle.Right, rectangle.Y), size,
                        color: background),
                    
                                        
                    new MySprite(SpriteType.TEXT, text, new Vector2(rectangle.Right, rectangle.Y - size.Y/2)+1,
                        color: Color.Black, fontId: "White", rotation: 7 * _program._scale),
                    
                    new MySprite(SpriteType.TEXT, text, new Vector2(rectangle.Right, rectangle.Y - size.Y/2),
                        color: color, fontId: "White", rotation: 7 * _program._scale),
                };
            }
        }
    }
}
