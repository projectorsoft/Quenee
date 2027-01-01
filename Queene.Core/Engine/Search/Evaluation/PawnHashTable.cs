namespace Queene.Core.Engine.Search.Evaluation
{
    /// <summary>
    /// Remembers the scores of PawnStructure, as the pawns rarely change during a search,
    /// see https://www.chessprogramming.org/Pawn_Hash_Table
    /// Not thread safe, every thread needs its own table.
    /// </summary>
    /// <param name="bits">The table has two to the power of bits entries</param>
    public sealed class PawnHashTable(int bits = 14)
    {
        //both bitboards are kept, so another position is never taken for a stored one.
        //An empty entry is the right one for a board without pawns.
        private readonly record struct Entry(ulong White, ulong Black, PawnStructure.Score Score);

        private readonly Entry[] _entries = new Entry[1 << bits];
        private readonly int _shift = 64 - bits;

        /// <returns>The same as PawnStructure.Evaluate</returns>
        public PawnStructure.Score Evaluate(ulong whitePawns, ulong blackPawns)
        {
            //the highest bits of a product depend on all bits of the bitboard
            var index = (whitePawns * 0x9E3779B97F4A7C15 ^ blackPawns * 0xC2B2AE3D27D4EB4F) >> _shift;
            ref var entry = ref _entries[index];

            if (entry.White != whitePawns || entry.Black != blackPawns)
                entry = new Entry(whitePawns, blackPawns, PawnStructure.Evaluate(whitePawns, blackPawns));

            return entry.Score;
        }
    }
}
