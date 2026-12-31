using System;

namespace Queene.Core.MovesGenerating.Hashing
{
    /// <summary>
    /// Node counts of already searched positions. Can be shared between threads without locks:
    /// the key is stored xored with the data, so an entry written by two threads at once is not found.
    /// </summary>
    public sealed class PerftTranspositionTable
    {
        //16 bytes per entry, 64 MB by default
        public const int DefaultSizePowerOfTwo = 22;

        private const int DepthBits = 8;

        private readonly (ulong Check, ulong Data)[] _entries;
        private readonly ulong _mask;

        public PerftTranspositionTable(int sizePowerOfTwo = DefaultSizePowerOfTwo)
        {
            if (sizePowerOfTwo < 1 || sizePowerOfTwo > 26)
                throw new ArgumentOutOfRangeException(nameof(sizePowerOfTwo), "sizePowerOfTwo must be between 1 and 26");

            _entries = new (ulong, ulong)[1 << sizePowerOfTwo];
            _mask = (ulong)_entries.Length - 1;
        }

        public bool TryGet(ulong key, int depth, out ulong nodes)
        {
            var (check, data) = _entries[key & _mask];
            nodes = data >> DepthBits;

            return (check ^ data) == key && (byte)data == depth;
        }

        /// <summary>
        /// Always replaces the previous entry
        /// </summary>
        public void Store(ulong key, int depth, ulong nodes)
        {
            var data = (nodes << DepthBits) | (byte)depth;

            _entries[key & _mask] = (key ^ data, data);
        }
    }
}
