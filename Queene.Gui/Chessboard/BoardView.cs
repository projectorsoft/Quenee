using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using FontStashSharp;
using Myra.Graphics2D.UI.Styles;
using Queene.Core.Enums;
using Queene.Gui.Session;
using System;
using System.Globalization;
using System.Linq;

namespace Queene.Gui.Chessboard
{
    /// <summary>
    /// Draws the board with its frame, the highlighted squares and the pieces
    /// </summary>
    public sealed class BoardView : IDisposable
    {
        private static readonly Color LightSquare = new(0xFF, 0xFF, 0xFF);
        private static readonly Color DarkSquare = new(0xBE, 0xBE, 0xBE);
        private static readonly Color FrameColor = new(0x5A, 0x60, 0x6B);
        private static readonly Color Label = Color.White;

        //multiplied by the opacity, as the sprite batch expects premultiplied colors
        private static readonly Color LastMove = new Color(255, 214, 0) * 0.4f;
        private static readonly Color Selection = new Color(40, 130, 230) * 0.5f;
        private static readonly Color Target = new Color(20, 110, 60) * 0.6f;
        private static readonly Color Check = new Color(230, 40, 40) * 0.65f;
        private static readonly Color Shade = Color.Black * 0.45f;

        private readonly PieceSprites _sprites;
        private readonly Shapes _shapes;
        private readonly Texture2D _dot;
        private readonly Texture2D _ring;
        //after MyraEnvironment.Game is set
        private readonly FontSystem _font = ((DynamicSpriteFont)Stylesheet.Current.LabelStyle.Font).FontSystem;

        public BoardView(GraphicsDevice device, Shapes shapes)
        {
            _shapes = shapes;
            _sprites = PieceSprites.Load(device);
            _dot = shapes.CreateCircle(0, 0.32f);
            _ring = shapes.CreateCircle(0.82f, 1);
        }

        public void Draw(SpriteBatch spriteBatch, BoardController board, BoardLayout layout)
        {
            spriteBatch.Begin(samplerState: SamplerState.LinearClamp);

            DrawFrame(spriteBatch, layout);
            DrawSquares(spriteBatch, board, layout);
            DrawPieces(spriteBatch, board, layout);
            DrawTargets(spriteBatch, board, layout);
            DrawPromotionChoices(spriteBatch, board, layout);

            spriteBatch.End();
        }

        public void Dispose()
        {
            _sprites.Dispose();
            _dot.Dispose();
            _ring.Dispose();
        }

        private void DrawFrame(SpriteBatch spriteBatch, BoardLayout layout)
        {
            var frame = layout.Frame;
            var width = layout.FrameWidth;

            spriteBatch.Draw(_shapes.Pixel, frame, FrameColor);

            if (width == 0)
                return;

            var font = _font.GetFont(width * 0.7f);

            //white is at the bottom, so the a file is on the left and the eighth rank on the top
            for (var i = 0; i < 8; i++)
            {
                var middle = i * layout.SquareSize + layout.SquareSize / 2;

                DrawCentered(spriteBatch, font, (8 - i).ToString(CultureInfo.InvariantCulture),
                    new Vector2(frame.Left + width / 2f, layout.Top + middle));
                DrawCentered(spriteBatch, font, ((char)('A' + i)).ToString(),
                    new Vector2(layout.Left + middle, layout.Top + layout.Size + width / 2f));
            }
        }

        private static void DrawCentered(SpriteBatch spriteBatch, SpriteFontBase font, string text, Vector2 center)
        {
            var position = center - font.MeasureString(text) / 2;

            //whole pixels keep the text sharp
            spriteBatch.DrawString(font, text, Vector2.Round(position), Label);
        }

        private void DrawSquares(SpriteBatch spriteBatch, BoardController board, BoardLayout layout)
        {
            var session = board.Session;

            for (var square = 0; square < 64; square++)
            {
                //h1 is a light square
                var isLight = (square / 8 + square % 8) % 2 == 0;
                spriteBatch.Draw(_shapes.Pixel, layout.Square(square), isLight ? LightSquare : DarkSquare);
            }

            if (session.LastMove is { } move)
            {
                spriteBatch.Draw(_shapes.Pixel, layout.Square(move.GetFromSquare()), LastMove);
                spriteBatch.Draw(_shapes.Pixel, layout.Square(move.GetToSquare()), LastMove);
            }

            if (board.Selected is int selected)
                spriteBatch.Draw(_shapes.Pixel, layout.Square(selected), Selection);

            //after the checking piece has arrived
            if (board.Animation == null && session.Status is GameStatus.Check or GameStatus.Checkmate)
            {
                var king = Enumerable.Range(0, 64)
                    .First(x => session.PieceAt(x) == (PieceTypeEnum.King, session.IsWhiteToMove));

                spriteBatch.Draw(_shapes.Pixel, layout.Square(king), Check);
            }
        }

        private void DrawPieces(SpriteBatch spriteBatch, BoardController board, BoardLayout layout)
        {
            var animation = board.Animation;

            if (animation?.Captured is { } captured)
                _sprites.Draw(spriteBatch, captured.Piece, Position(layout, captured.Square), layout.SquareSize);

            for (var square = 0; square < 64; square++)
            {
                //the moving pieces are drawn on their way
                if (animation != null && animation.Slides.Any(s => s.To == square))
                    continue;

                if (board.Session.PieceAt(square) is var (type, isWhite))
                    _sprites.Draw(spriteBatch, new Piece(type, isWhite), Position(layout, square), layout.SquareSize);
            }

            if (animation == null)
                return;

            foreach (var slide in animation.Slides)
            {
                var position = Vector2.Lerp(Position(layout, slide.From), Position(layout, slide.To), animation.Progress);
                _sprites.Draw(spriteBatch, slide.Piece, position, layout.SquareSize);
            }
        }

        private void DrawTargets(SpriteBatch spriteBatch, BoardController board, BoardLayout layout)
        {
            foreach (var target in board.Targets)
                spriteBatch.Draw(board.Session.PieceAt(target) == null ? _dot : _ring, layout.Square(target), Target);
        }

        private void DrawPromotionChoices(SpriteBatch spriteBatch, BoardController board, BoardLayout layout)
        {
            if (board.PromotionChoices.Count == 0)
                return;

            var squares = new Rectangle(layout.Left, layout.Top, layout.Size, layout.Size);
            spriteBatch.Draw(_shapes.Pixel, squares, Shade);

            foreach (var (square, piece) in board.PromotionChoices)
            {
                spriteBatch.Draw(_shapes.Pixel, layout.Square(square), LightSquare);
                _sprites.Draw(spriteBatch, piece, Position(layout, square), layout.SquareSize);
            }
        }

        private static Vector2 Position(BoardLayout layout, int square) => layout.Square(square).Location.ToVector2();

    }
}
