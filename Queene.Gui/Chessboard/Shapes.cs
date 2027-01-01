using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace Queene.Gui.Chessboard
{
    /// <summary>
    /// A plain pixel for rectangles and circles, which the sprite batch can not draw without pictures
    /// </summary>
    public sealed class Shapes : IDisposable
    {
        private const int CircleSize = 128;

        private readonly GraphicsDevice _device;

        public Shapes(GraphicsDevice device)
        {
            _device = device;
            Pixel = new Texture2D(device, 1, 1);
            Pixel.SetData([Color.White]);
        }

        public Texture2D Pixel { get; }

        /// <returns>A white disc or ring with smooth edges, radii as parts of half of the size</returns>
        public Texture2D CreateCircle(float inner, float outer)
        {
            const float half = CircleSize / 2f;
            var pixels = new Color[CircleSize * CircleSize];

            for (var y = 0; y < CircleSize; y++)
                for (var x = 0; x < CircleSize; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half));
                    var alpha = Math.Clamp(outer * half - distance, 0, 1) * (inner > 0 ? Math.Clamp(distance - inner * half, 0, 1) : 1);
                    pixels[y * CircleSize + x] = Color.White * alpha;
                }

            var texture = new Texture2D(_device, CircleSize, CircleSize);
            texture.SetData(pixels);

            return texture;
        }

        public void Dispose()
        {
            Pixel.Dispose();
        }
    }
}
