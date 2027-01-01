using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Queene.Gui.Chessboard
{
    /// <summary>
    /// Prepares the picture of the pieces: removes the background painted into it and finds the pieces.
    /// </summary>
    public static class SpriteSheet
    {
        //the background is white with light gray squares, the outlines of the pieces are black
        private const int BackgroundBrightness = 200;

        //parts of a piece are closer to each other than this, pieces are further apart
        private const int MaxGapInPiece = 8;

        /// <summary>
        /// Makes the background connected with the border transparent, and everything else as light as it white
        /// </summary>
        public static void RemoveBackground(Color[] pixels, int width, int height)
        {
            var isBackground = new bool[pixels.Length];
            var queue = new Queue<int>();

            void Visit(int x, int y)
            {
                if (x < 0 || y < 0 || x >= width || y >= height)
                    return;

                var index = y * width + x;

                if (isBackground[index] || Brightness(pixels[index]) < BackgroundBrightness)
                    return;

                isBackground[index] = true;
                queue.Enqueue(index);
            }

            for (var x = 0; x < width; x++)
            {
                Visit(x, 0);
                Visit(x, height - 1);
            }

            for (var y = 0; y < height; y++)
            {
                Visit(0, y);
                Visit(width - 1, y);
            }

            while (queue.TryDequeue(out var index))
            {
                var x = index % width;
                var y = index / width;

                Visit(x - 1, y);
                Visit(x + 1, y);
                Visit(x, y - 1);
                Visit(x, y + 1);
            }

            bool IsNextToBackground(int x, int y) =>
                (x > 0 && isBackground[y * width + x - 1]) || (x < width - 1 && isBackground[y * width + x + 1])
                || (y > 0 && isBackground[(y - 1) * width + x]) || (y < height - 1 && isBackground[(y + 1) * width + x]);

            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var index = y * width + x;
                    var brightness = Brightness(pixels[index]);

                    if (isBackground[index])
                        pixels[index] = Color.Transparent;
                    else if (brightness >= BackgroundBrightness)
                        pixels[index] = Color.White;
                    //the smooth edge of an outline becomes partly transparent black
                    else if (IsNextToBackground(x, y))
                        pixels[index] = new Color(0, 0, 0, 255 * (BackgroundBrightness - brightness) / BackgroundBrightness);
                }
        }

        /// <returns>Bounds of the pieces of a picture without background, row by row from left to right</returns>
        public static Rectangle[][] FindPieces(Color[] pixels, int width, int height)
        {
            bool IsUsed(int x, int y) => pixels[y * width + x].A > 0;

            var rows = Runs(height, y =>
            {
                for (var x = 0; x < width; x++)
                    if (IsUsed(x, y))
                        return true;

                return false;
            });

            var result = new Rectangle[rows.Count][];

            for (var row = 0; row < rows.Count; row++)
            {
                var (top, bottom) = rows[row];
                var columns = Runs(width, x =>
                {
                    for (var y = top; y < bottom; y++)
                        if (IsUsed(x, y))
                            return true;

                    return false;
                });

                result[row] = columns.ConvertAll(c => new Rectangle(c.Start, top, c.End - c.Start, bottom - top)).ToArray();
            }

            return result;
        }

        //ranges of used lines, small gaps do not end a range
        private static List<(int Start, int End)> Runs(int length, Func<int, bool> isUsed)
        {
            var runs = new List<(int Start, int End)>();

            for (var i = 0; i < length; i++)
            {
                if (!isUsed(i))
                    continue;

                if (runs.Count > 0 && i - runs[^1].End <= MaxGapInPiece)
                    runs[^1] = (runs[^1].Start, i + 1);
                else
                    runs.Add((i, i + 1));
            }

            return runs;
        }

        private static int Brightness(Color color) => (color.R + color.G + color.B) / 3;
    }
}
