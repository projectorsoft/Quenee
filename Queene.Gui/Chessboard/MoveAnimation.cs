using Queene.Core.Enums;
using System;
using System.Collections.Generic;

namespace Queene.Gui.Chessboard
{
    public readonly record struct Piece(PieceTypeEnum Type, bool IsWhite);

    /// <summary>
    /// A piece on its way between two squares
    /// </summary>
    public readonly record struct Slide(Piece Piece, int From, int To);

    /// <summary>
    /// A piece which is shown until the moving one arrives
    /// </summary>
    public readonly record struct CapturedPiece(Piece Piece, int Square);

    public sealed class MoveAnimation(IReadOnlyList<Slide> slides, CapturedPiece? captured)
    {
        public static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(200);

        private TimeSpan _elapsed;

        /// <summary>
        /// Castling moves two pieces
        /// </summary>
        public IReadOnlyList<Slide> Slides { get; } = slides;

        public CapturedPiece? Captured { get; } = captured;

        public bool IsFinished => _elapsed >= Duration;

        /// <summary>
        /// Part of the way done, from 0 to 1, slower at both ends
        /// </summary>
        public float Progress
        {
            get
            {
                var time = (float)Math.Min(1, _elapsed / Duration);

                return time * time * (3 - 2 * time);
            }
        }

        public void Update(TimeSpan elapsed) => _elapsed += elapsed;
    }
}
