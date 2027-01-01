using Microsoft.Xna.Framework;
using System;

namespace Queene.Gui.Chessboard
{
    /// <summary>
    /// Where the squares and the frame around them are in the window. White is at the bottom, black when flipped. Square 0 is h1.
    /// </summary>
    /// <param name="Left">Of the squares, inside of the frame</param>
    /// <param name="Top">Of the squares, inside of the frame</param>
    public readonly record struct BoardLayout(int Left, int Top, int SquareSize, bool IsFlipped = false)
    {
        public const int Margin = 24;

        public int Size => 8 * SquareSize;

        /// <summary>
        /// Width of the frame, which has the names of the ranks and files
        /// </summary>
        public int FrameWidth => FrameFor(SquareSize);

        public Rectangle Frame => new(Left - FrameWidth, Top - FrameWidth, Size + 2 * FrameWidth, Size + 2 * FrameWidth);

        /// <summary>
        /// Button in the top left corner of the frame
        /// </summary>
        public Rectangle FlipButton => Corner(Frame.Left);

        /// <summary>
        /// Shows who is on turn, in the top right corner of the frame
        /// </summary>
        public Rectangle TurnIndicator => Corner(Frame.Right - FrameWidth);

        //in the middle of the corner which begins at the left edge
        private Rectangle Corner(int left)
        {
            var size = FrameWidth * 3 / 4;
            var space = (FrameWidth - size) / 2;

            return new Rectangle(left + space, Frame.Top + space, size, size);
        }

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

        public Rectangle Square(int square)
        {
            var place = Turn(square);

            return new(Left + (7 - place % 8) * SquareSize, Top + (7 - place / 8) * SquareSize, SquareSize, SquareSize);
        }

        //turned by half a circle, h1 and a8 change places
        private int Turn(int square) => IsFlipped ? 63 - square : square;

        /// <returns>Square under the point, null outside of the board</returns>
        public int? SquareAt(Point point)
        {
            var x = point.X - Left;
            var y = point.Y - Top;

            if (x < 0 || y < 0 || x >= Size || y >= Size)
                return null;

            return Turn((7 - y / SquareSize) * 8 + (7 - x / SquareSize));
        }
    }
}
