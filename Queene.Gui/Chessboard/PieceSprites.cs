using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Queene.Core.Enums;
using System;
using System.IO;
using System.Linq;

namespace Queene.Gui.Chessboard
{
    /// <summary>
    /// The pictures of the pieces from Assets/chess_pieces.jpg: white ones above black ones,
    /// from left to right king, queen, bishop, knight, rook and pawn.
    /// </summary>
    public sealed class PieceSprites : IDisposable
    {
        //the part of a square the biggest piece takes
        private const float Fill = 0.86f;

        private static readonly PieceTypeEnum[] Columns =
        [
            PieceTypeEnum.King, PieceTypeEnum.Queen, PieceTypeEnum.Bishop,
            PieceTypeEnum.Knight, PieceTypeEnum.Rook, PieceTypeEnum.Pawn
        ];

        private readonly Texture2D _texture;
        private readonly Rectangle[][] _pieces;
        private readonly int _biggest;

        private PieceSprites(Texture2D texture, Rectangle[][] pieces)
        {
            _texture = texture;
            _pieces = pieces;
            _biggest = pieces.SelectMany(row => row).Max(r => Math.Max(r.Width, r.Height));
        }

        public static PieceSprites Load(GraphicsDevice device)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "chess_pieces.jpg");
            using var stream = File.OpenRead(path);
            var texture = Texture2D.FromStream(device, stream);
            var pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);

            SpriteSheet.RemoveBackground(pixels, texture.Width, texture.Height);
            var pieces = SpriteSheet.FindPieces(pixels, texture.Width, texture.Height);

            if (pieces.Length != 2 || pieces.Any(row => row.Length != Columns.Length))
                throw new InvalidDataException($"'{path}' should have two rows of {Columns.Length} pieces");

            texture.SetData(pixels);

            return new PieceSprites(texture, pieces);
        }

        /// <summary>
        /// Draws the piece standing on the bottom of the square, all pieces in the same scale
        /// </summary>
        public void Draw(SpriteBatch spriteBatch, Piece piece, Vector2 position, int squareSize)
        {
            var source = _pieces[piece.IsWhite ? 0 : 1][Array.IndexOf(Columns, piece.Type)];
            var scale = Fill * squareSize / _biggest;
            var offset = new Vector2(
                (squareSize - source.Width * scale) / 2,
                squareSize * (1 + Fill) / 2 - source.Height * scale);

            spriteBatch.Draw(_texture, position + offset, source, Color.White, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
        }

        public void Dispose() => _texture.Dispose();
    }
}
