using Microsoft.Xna.Framework;
using System;

namespace Queene.Gui.Chessboard
{
    /// <summary>
    /// Where the squares are in the window, white at the bottom. Square 0 is h1.
    /// </summary>
    public readonly record struct BoardLayout(int Left, int Top, int SquareSize)
    {
        public const int Margin = 24;

        public int Size => 8 * SquareSize;

        /// <returns>The biggest board which leaves the panel on the right side</returns>
        public static BoardLayout Fit(int width, int height, int panelWidth)
        {
            var available = Math.Min(height - 2 * Margin, width - panelWidth - 3 * Margin);

            return new BoardLayout(Margin, Margin, Math.Max(1, available / 8));
        }

        public Rectangle Square(int square) =>
            new(Left + (7 - square % 8) * SquareSize, Top + (7 - square / 8) * SquareSize, SquareSize, SquareSize);

        /// <returns>Square under the point, null outside of the board</returns>
        public int? SquareAt(Point point)
        {
            var x = point.X - Left;
            var y = point.Y - Top;

            if (x < 0 || y < 0 || x >= Size || y >= Size)
                return null;

            return (7 - y / SquareSize) * 8 + (7 - x / SquareSize);
        }
    }
}
