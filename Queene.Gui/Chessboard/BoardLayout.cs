using Microsoft.Xna.Framework;
using System;

namespace Queene.Gui.Chessboard
{
    /// <summary>
    /// Where the squares and the frame around them are in the window, white at the bottom. Square 0 is h1.
    /// </summary>
    /// <param name="Left">Of the squares, inside of the frame</param>
    /// <param name="Top">Of the squares, inside of the frame</param>
    public readonly record struct BoardLayout(int Left, int Top, int SquareSize)
    {
        public const int Margin = 24;

        public int Size => 8 * SquareSize;

        /// <summary>
        /// Width of the frame, which has the names of the ranks and files
        /// </summary>
        public int FrameWidth => FrameFor(SquareSize);

        public Rectangle Frame => new(Left - FrameWidth, Top - FrameWidth, Size + 2 * FrameWidth, Size + 2 * FrameWidth);

        /// <returns>The panel on the right side of the board, as high as its frame</returns>
        public Rectangle Panel(int width) => new(Frame.Right + Margin, Frame.Top, width, Frame.Height);

        /// <returns>The biggest board which leaves the panel on the right side, both in the middle of the width</returns>
        public static BoardLayout Fit(int width, int height, int panelWidth)
        {
            var available = Math.Min(height - 2 * Margin, width - panelWidth - 3 * Margin);
            //eight squares and two sides of the frame, each two fifths of a square
            var squareSize = Math.Max(1, available * 5 / 44);

            var frame = FrameFor(squareSize);
            //of the board with its frame, the space between and the panel
            var used = 8 * squareSize + 2 * frame + Margin + panelWidth;
            var left = Math.Max(Margin, (width - used) / 2);

            return new BoardLayout(left + frame, Margin + frame, squareSize);
        }

        private static int FrameFor(int squareSize) => squareSize * 2 / 5;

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
