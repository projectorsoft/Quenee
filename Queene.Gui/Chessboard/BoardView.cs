using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Queene.Core.Enums;
using Queene.Gui.Session;
using System;
using System.Linq;

namespace Queene.Gui.Chessboard
{
    /// <summary>
    /// Draws the board, the highlighted squares and the pieces
    /// </summary>
    public sealed class BoardView : IDisposable
    {
        private const int ShapeSize = 128;

        private static readonly Color LightSquare = new(0xFF, 0xFF, 0xFF);
        private static readonly Color DarkSquare = new(0xBE, 0xBE, 0xBE);

        //multiplied by the opacity, as the sprite batch expects premultiplied colors
        private static readonly Color LastMove = new Color(255, 214, 0) * 0.4f;
        private static readonly Color Selection = new Color(40, 130, 230) * 0.5f;
        private static readonly Color Target = new Color(20, 110, 60) * 0.6f;
        private static readonly Color Check = new Color(230, 40, 40) * 0.65f;

        private readonly PieceSprites _sprites;
        private readonly Texture2D _pixel;
        private readonly Texture2D _dot;
        private readonly Texture2D _ring;

        public BoardView(GraphicsDevice device)
        {
            _sprites = PieceSprites.Load(device);
            _pixel = new Texture2D(device, 1, 1);
            _pixel.SetData([Color.White]);
            _dot = CreateCircle(device, 0, 0.32f);
            _ring = CreateCircle(device, 0.82f, 1);
        }

        public void Draw(SpriteBatch spriteBatch, BoardController board, BoardLayout layout)
        {
            spriteBatch.Begin(samplerState: SamplerState.LinearClamp);

            DrawSquares(spriteBatch, board, layout);
            DrawPieces(spriteBatch, board, layout);
            DrawTargets(spriteBatch, board, layout);

            spriteBatch.End();
        }

        public void Dispose()
        {
            _sprites.Dispose();
            _pixel.Dispose();
            _dot.Dispose();
            _ring.Dispose();
        }

        private void DrawSquares(SpriteBatch spriteBatch, BoardController board, BoardLayout layout)
        {
            var session = board.Session;

            for (var square = 0; square < 64; square++)
            {
                //h1 is a light square
                var isLight = (square / 8 + square % 8) % 2 == 0;
                spriteBatch.Draw(_pixel, layout.Square(square), isLight ? LightSquare : DarkSquare);
            }

            if (session.LastMove is { } move)
            {
                spriteBatch.Draw(_pixel, layout.Square(move.GetFromSquare()), LastMove);
                spriteBatch.Draw(_pixel, layout.Square(move.GetToSquare()), LastMove);
            }

            if (board.Selected is int selected)
                spriteBatch.Draw(_pixel, layout.Square(selected), Selection);

            //after the checking piece has arrived
            if (board.Animation == null && session.Status is GameStatus.Check or GameStatus.Checkmate)
            {
                var king = Enumerable.Range(0, 64)
                    .First(x => session.PieceAt(x) == (PieceTypeEnum.King, session.IsWhiteToMove));

                spriteBatch.Draw(_pixel, layout.Square(king), Check);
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

        private static Vector2 Position(BoardLayout layout, int square) => layout.Square(square).Location.ToVector2();

        //a white disc or ring with smooth edges, radii as parts of half of the size
        private static Texture2D CreateCircle(GraphicsDevice device, float inner, float outer)
        {
            const float half = ShapeSize / 2f;
            var pixels = new Color[ShapeSize * ShapeSize];

            for (var y = 0; y < ShapeSize; y++)
                for (var x = 0; x < ShapeSize; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half));
                    var alpha = Math.Clamp(outer * half - distance, 0, 1) * (inner > 0 ? Math.Clamp(distance - inner * half, 0, 1) : 1);
                    pixels[y * ShapeSize + x] = Color.White * alpha;
                }

            var texture = new Texture2D(device, ShapeSize, ShapeSize);
            texture.SetData(pixels);

            return texture;
        }
    }
}
