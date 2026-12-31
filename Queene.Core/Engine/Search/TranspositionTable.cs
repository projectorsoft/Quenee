using Queene.Core.Enums;
using Queene.Core.Models;
using System;

namespace Queene.Core.Engine.Search
{
    /// <summary>
    /// What the stored score says about the real one
    /// </summary>
    public enum BoundType : byte
    {
        Exact,
        Lower, //the search failed high
        Upper  //the search failed low
    }

    public readonly record struct TranspositionEntry(int Score, int Depth, BoundType Bound, Move BestMove);

    /// <summary>
    /// Results of already searched positions, see https://www.chessprogramming.org/Transposition_Table
    /// The newest entry always replaces the older one. Can be shared between threads without locks:
    /// the key is stored xored with the data, so an entry written by two threads at once is not found.
    /// </summary>
    public sealed class TranspositionTable
    {
        //16 bytes per entry, 16 MB by default
        public const int DefaultSizePowerOfTwo = 20;

        private readonly (ulong Check, ulong Data)[] _entries;
        private readonly ulong _mask;

        public TranspositionTable(int sizePowerOfTwo = DefaultSizePowerOfTwo)
        {
            if (sizePowerOfTwo < 1 || sizePowerOfTwo > 26)
                throw new ArgumentOutOfRangeException(nameof(sizePowerOfTwo), "sizePowerOfTwo must be between 1 and 26");

            _entries = new (ulong, ulong)[1 << sizePowerOfTwo];
            _mask = (ulong)_entries.Length - 1;
        }

        public bool TryGet(ulong key, out TranspositionEntry entry)
        {
            var (check, data) = _entries[key & _mask];

            //an empty slot has no data, a stored entry always has a depth of at least one
            if (data == 0 || (check ^ data) != key)
            {
                entry = default;
                return false;
            }

            entry = new TranspositionEntry((int)(data >> 32), (byte)(data >> 16), (BoundType)(byte)(data >> 24), UnpackMove((ushort)data));
            return true;
        }

        public void Store(ulong key, TranspositionEntry entry)
        {
            var data = ((ulong)(uint)entry.Score << 32)
                | ((ulong)entry.Bound << 24)
                | ((ulong)(byte)entry.Depth << 16)
                | PackMove(entry.BestMove);

            _entries[key & _mask] = (key ^ data, data);
        }

        private static ushort PackMove(Move move) =>
            move.IsNullMove()
                ? (ushort)0
                : (ushort)(move.GetToSquare() | (move.GetFromSquare() << 6) | ((int)move.GetMoveType() << 12) | ((int)move.GetPromotionPieceType() << 14));

        private static Move UnpackMove(ushort data) =>
            data == 0
                ? default
                : new Move((byte)((data >> 6) & 0x3F), (byte)(data & 0x3F), (MoveTypeEnum)((data >> 12) & 3), (PieceTypeEnum)(data >> 14));
    }
}
