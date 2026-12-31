using Queene.Core.Models;
using System;

namespace Queene.Core.Engine.Search
{
    /// <summary>
    /// Triangular table of the best lines found, one for every ply, see https://www.chessprogramming.org/Triangular_PV-Table
    /// A line starting at a ply is never longer than the plies left, so the lines fit in a triangle of one array.
    /// Not thread safe.
    /// </summary>
    public sealed class PrincipalVariationTable
    {
        //depth of the search and all captures which can follow it
        public const int MaxPly = 128;

        private readonly Move[] _moves = new Move[MaxPly * (MaxPly + 1) / 2];
        private readonly int[] _lengths = new int[MaxPly];

        /// <summary>
        /// Has to be called when a position is entered, before anything is searched from it
        /// </summary>
        public void Clear(int ply)
        {
            if (ply < MaxPly)
                _lengths[ply] = 0;
        }

        /// <summary>
        /// The line of the ply becomes the move followed by the line of the next ply
        /// </summary>
        public void Update(int ply, Move move)
        {
            if (ply >= MaxPly)
                return;

            var start = Start(ply);
            var length = ply + 1 < MaxPly ? _lengths[ply + 1] : 0;

            _moves[start] = move;

            if (length > 0)
                Array.Copy(_moves, Start(ply + 1), _moves, start + 1, length);

            _lengths[ply] = length + 1;
        }

        /// <returns>Best line from the ply, valid until the ply is searched again</returns>
        public ReadOnlySpan<Move> Line(int ply) => _moves.AsSpan(Start(ply), _lengths[ply]);

        private static int Start(int ply) => ply * (2 * MaxPly + 1 - ply) / 2;
    }
}
