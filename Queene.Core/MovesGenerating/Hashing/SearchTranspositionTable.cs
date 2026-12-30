using Queene.Core.Engine.Search;
using Queene.Core.Models;
using System;
using System.Threading;

namespace Queene.Core.MovesGenerating.Hashing
{
    public static class SearchTranspositionTable
    {
        private static readonly object InitializationLock = new object();
        private static TableState state;

        public const byte FlagExact = 0;
        public const byte FlagLower = 1;
        public const byte FlagUpper = 2;

        public static void Init(int sizePowerOfTwo = 20)
        {
            if (sizePowerOfTwo < 1 || sizePowerOfTwo > 30)
                throw new ArgumentOutOfRangeException(nameof(sizePowerOfTwo), "sizePowerOfTwo must be between 1 and 30.");

            ulong size = 1UL << sizePowerOfTwo;
            if (size > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(sizePowerOfTwo), "Requested table size is too large to allocate.");

            lock (InitializationLock)
            {
                Volatile.Write(ref state, new TableState(new TTEntry[(int)size], size - 1UL));
            }
        }

        public static bool TryProbe(
            ulong key,
            int depth,
            int alpha,
            int beta,
            int ply,
            out int score,
            out Move bestMove,
            out bool canCutoff)
        {
            score = 0;
            bestMove = default;
            canCutoff = false;

            var currentState = GetState();
            var entry = Volatile.Read(ref currentState.Entries[(int)(key & currentState.Mask)]);
            if (entry == null || entry.Hash != key)
                return false;

            bestMove = entry.BestMove;
            score = DecodeMateScore(entry.Score, ply);

            if (entry.Depth < depth)
                return true;

            canCutoff = entry.Flag == FlagExact
                || (entry.Flag == FlagLower && score >= beta)
                || (entry.Flag == FlagUpper && score <= alpha);
            return true;
        }

        public static bool TryGet(ulong key, int depth, int alpha, int beta, out int score, out Move bestMove)
        {
            return TryProbe(key, depth, alpha, beta, 0, out score, out bestMove, out var canCutoff)
                && canCutoff;
        }

        public static void Store(ulong key, int depth, int score, byte flag, Move bestMove)
        {
            Store(key, depth, score, flag, bestMove, 0);
        }

        public static void Store(ulong key, int depth, int score, byte flag, Move bestMove, int ply)
        {
            var currentState = GetState();
            var index = (int)(key & currentState.Mask);
            var entry = new TTEntry(key, depth, EncodeMateScore(score, ply), flag, bestMove);

            while (true)
            {
                var existing = Volatile.Read(ref currentState.Entries[index]);
                if (existing != null && existing.Depth > depth)
                    return;

                if (ReferenceEquals(Interlocked.CompareExchange(
                    ref currentState.Entries[index], entry, existing), existing))
                    return;
            }
        }

        public static bool TryGetBestMove(ulong key, out Move bestMove)
        {
            bestMove = default;
            var currentState = GetState();
            var entry = Volatile.Read(ref currentState.Entries[(int)(key & currentState.Mask)]);
            if (entry == null || entry.Hash != key)
                return false;

            bestMove = entry.BestMove;
            return true;
        }

        private static TableState GetState()
        {
            var currentState = Volatile.Read(ref state);
            if (currentState != null)
                return currentState;

            lock (InitializationLock)
            {
                currentState = state;
                if (currentState == null)
                {
                    const int defaultSizePowerOfTwo = 20;
                    currentState = new TableState(
                        new TTEntry[1 << defaultSizePowerOfTwo],
                        (1UL << defaultSizePowerOfTwo) - 1UL);
                    Volatile.Write(ref state, currentState);
                }
            }

            return currentState;
        }

        private static int EncodeMateScore(int score, int ply)
        {
            if (score >= SearchEngine.Infinity - SearchEngine.MaxDepth)
                return score + ply;
            if (score <= -SearchEngine.Infinity + SearchEngine.MaxDepth)
                return score - ply;
            return score;
        }

        private static int DecodeMateScore(int score, int ply)
        {
            if (score >= SearchEngine.Infinity - SearchEngine.MaxDepth)
                return score - ply;
            if (score <= -SearchEngine.Infinity + SearchEngine.MaxDepth)
                return score + ply;
            return score;
        }

        private sealed class TableState
        {
            public TTEntry[] Entries { get; }
            public ulong Mask { get; }

            public TableState(TTEntry[] entries, ulong mask)
            {
                Entries = entries;
                Mask = mask;
            }
        }

        private sealed class TTEntry
        {
            public ulong Hash { get; }
            public int Depth { get; }
            public int Score { get; }
            public byte Flag { get; }
            public Move BestMove { get; }

            public TTEntry(ulong hash, int depth, int score, byte flag, Move bestMove)
            {
                Hash = hash;
                Depth = depth;
                Score = score;
                Flag = flag;
                BestMove = bestMove;
            }
        }
    }
}
