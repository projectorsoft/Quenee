using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using System;
using System.Numerics;

namespace Queene.Core.Engine.Search.Evaluation
{
    public static class PawnStructureEvaluation
    {
        private static readonly ulong[] FileMasks = CreateFileMasks();
        private static readonly ulong QueenSideMask = FileMasks[0] | FileMasks[1] | FileMasks[2] | FileMasks[3];
        private static readonly ulong KingSideMask = FileMasks[4] | FileMasks[5] | FileMasks[6] | FileMasks[7];
        private static readonly ulong[][] PassedPawnMasks = CreateSquareMasks(CreatePassedPawnMask);
        private static readonly ulong[][] ConnectedPawnMasks = CreateSquareMasks(CreateConnectedPawnMask);
        private static readonly ulong[][] BackwardSupportMasks = CreateSquareMasks(CreateBackwardSupportMask);
        private static readonly ulong[][] ForwardPawnMasks = CreateSquareMasks(CreateForwardPawnMask);
        public static int Evaluate(BoardContext context, bool endgame)
        {
            int score = 0;
            var doubledPenalty = endgame ? 35 : 25;
            var isolatedPenalty = doubledPenalty;
            var backwardPenalty = endgame ? 25 : 18;
            var connectedBonus = endgame ? 12 : 8;
            var islandPenalty = endgame ? 8 : 10;
            var majorityBonus = endgame ? 12 : 8;

            for (byte player = Player.Black; player <= Player.White; player++)
            {
                var sign = player == Player.White ? 1 : -1;
                var ownPawns = context.Pieces[player][(byte)PieceTypeEnum.Pawn];
                var opponentPawns = context.Pieces[player ^ 1][(byte)PieceTypeEnum.Pawn];
                var pawns = ownPawns;
                var islands = 0;
                var inIsland = false;
                byte doubledFiles = 0;
                byte isolatedFiles = 0;

                for (var file = 0; file < 8; file++)
                {
                    var hasPawn = (ownPawns & FileMasks[file]) != 0;
                    if (hasPawn && !inIsland)
                        islands++;
                    inIsland = hasPawn;

                    if (BitOperations.PopCount(ownPawns & FileMasks[file]) > 1)
                        doubledFiles |= (byte)(1 << file);
                    var hasAdjacentPawn = (file > 0 && (ownPawns & FileMasks[file - 1]) != 0)
                        || (file < 7 && (ownPawns & FileMasks[file + 1]) != 0);
                    if (hasPawn && !hasAdjacentPawn)
                        isolatedFiles |= (byte)(1 << file);
                }

                while (pawns != 0)
                {
                    var square = (byte)BitOperations.TrailingZeroCount(pawns);
                    var rank = GetPawnRank(player, square);
                    var file = BoardConsts.FILE_FROM_SQUARE[square];

                    if ((doubledFiles & (1 << file)) != 0)
                        score -= sign * doubledPenalty;
                    if ((isolatedFiles & (1 << file)) != 0)
                        score -= sign * isolatedPenalty;
                    if ((opponentPawns & PassedPawnMasks[player][square]) == 0)
                    {
                        var bonus = endgame ? 20 + rank * rank * 8 : 10 + rank * rank * 4;
                        score += sign * bonus;
                    }
                    if ((ownPawns & ConnectedPawnMasks[player][square]) != 0)
                        score += sign * connectedBonus;
                    if ((ownPawns & BackwardSupportMasks[player][square]) == 0
                        && (opponentPawns & ForwardPawnMasks[player][square]) != 0)
                        score -= sign * backwardPenalty;

                    pawns &= pawns - 1;
                }

                score -= sign * islands * islandPenalty;
                score += sign * GetPawnMajority(player, ownPawns, opponentPawns) * majorityBonus;
            }

            return score;
        }

        public static byte[] GetSquares(ulong pawns)
        {
            var squares = new byte[BitOperations.PopCount(pawns)];
            var index = 0;
            while (pawns != 0)
            {
                squares[index++] = (byte)BitOperations.TrailingZeroCount(pawns);
                pawns &= pawns - 1;
            }
            return squares;
        }

        public static int GetPawnRank(byte player, byte square)
        {
            var rank = BoardConsts.RANK_FROM_SQUARE[square];
            return player == Player.White ? rank : 7 - rank;
        }

        public static bool IsDoubledPawn(byte player, byte square, ulong ownPawns)
        {
            var file = BoardConsts.FILE_FROM_SQUARE[square];
            return BitOperations.PopCount(ownPawns & FileMasks[file]) > 1;
        }

        public static bool IsIsolatedPawn(byte player, byte square, ulong ownPawns)
        {
            var file = BoardConsts.FILE_FROM_SQUARE[square];
            var adjacentFiles = (file > 0 ? FileMasks[file - 1] : 0)
                | (file < 7 ? FileMasks[file + 1] : 0);
            return (ownPawns & adjacentFiles) == 0;
        }

        public static bool IsPassedPawn(byte player, byte square, ulong ownPawns, ulong opponentPawns)
        {
            return (opponentPawns & PassedPawnMasks[player][square]) == 0;
        }

        public static bool IsConnectedPawn(byte player, byte square, ulong ownPawns)
        {
            return (ownPawns & ConnectedPawnMasks[player][square]) != 0;
        }

        public static bool IsBackwardPawn(byte player, byte square, ulong ownPawns, ulong opponentPawns)
        {
            return (ownPawns & BackwardSupportMasks[player][square]) == 0
                && (opponentPawns & ForwardPawnMasks[player][square]) != 0;
        }

        public static int GetPawnIslandCount(bool[] pawnFiles)
        {
            var islands = 0;
            var inIsland = false;
            for (var file = 0; file < 8; file++)
            {
                if (pawnFiles[file] && !inIsland)
                {
                    islands++;
                    inIsland = true;
                }
                else if (!pawnFiles[file])
                {
                    inIsland = false;
                }
            }
            return islands;
        }

        public static int GetPawnMajority(byte player, ulong ownPawns, ulong opponentPawns)
        {
            var queensideMajority = BitOperations.PopCount(ownPawns & QueenSideMask)
                - BitOperations.PopCount(opponentPawns & QueenSideMask);
            var kingsideMajority = BitOperations.PopCount(ownPawns & KingSideMask)
                - BitOperations.PopCount(opponentPawns & KingSideMask);

            return Math.Max(0, queensideMajority) + Math.Max(0, kingsideMajority);
        }

        private static ulong[] CreateFileMasks()
        {
            var masks = new ulong[8];
            for (var file = 0; file < 8; file++)
                for (var rank = 0; rank < 8; rank++)
                    masks[file] |= 1UL << (rank * 8 + 7 - file);
            return masks;
        }

        private static ulong[][] CreateSquareMasks(Func<byte, byte, ulong> createMask)
        {
            var masks = new[] { new ulong[64], new ulong[64] };
            for (byte player = Player.Black; player <= Player.White; player++)
                for (byte square = 0; square < 64; square++)
                    masks[player][square] = createMask(player, square);
            return masks;
        }

        private static ulong CreatePassedPawnMask(byte player, byte square)
        {
            var file = BoardConsts.FILE_FROM_SQUARE[square];
            var rank = BoardConsts.RANK_FROM_SQUARE[square];
            var direction = player == Player.White ? 1 : -1;
            ulong mask = 0;

            for (var checkRank = rank + direction; checkRank >= 0 && checkRank <= 7; checkRank += direction)
                for (var checkFile = Math.Max(0, file - 1); checkFile <= Math.Min(7, file + 1); checkFile++)
                    mask |= 1UL << (checkRank * 8 + 7 - checkFile);

            return mask;
        }

        private static ulong CreateConnectedPawnMask(byte player, byte square)
        {
            var file = BoardConsts.FILE_FROM_SQUARE[square];
            var rank = BoardConsts.RANK_FROM_SQUARE[square];
            ulong mask = 0;

            for (var checkFile = Math.Max(0, file - 1); checkFile <= Math.Min(7, file + 1); checkFile++)
            {
                if (checkFile == file)
                    continue;
                for (var checkRank = Math.Max(0, rank - 1); checkRank <= Math.Min(7, rank + 1); checkRank++)
                    mask |= 1UL << (checkRank * 8 + 7 - checkFile);
            }

            return mask;
        }

        private static ulong CreateBackwardSupportMask(byte player, byte square)
        {
            var file = BoardConsts.FILE_FROM_SQUARE[square];
            var rank = BoardConsts.RANK_FROM_SQUARE[square];
            ulong mask = 0;

            for (var checkFile = Math.Max(0, file - 1); checkFile <= Math.Min(7, file + 1); checkFile++)
            {
                if (checkFile == file)
                    continue;
                for (var checkRank = 0; checkRank < 8; checkRank++)
                {
                    if ((player == Player.White && checkRank < rank)
                        || (player == Player.Black && checkRank > rank))
                        mask |= 1UL << (checkRank * 8 + 7 - checkFile);
                }
            }

            return mask;
        }

        private static ulong CreateForwardPawnMask(byte player, byte square)
        {
            var file = BoardConsts.FILE_FROM_SQUARE[square];
            var rank = BoardConsts.RANK_FROM_SQUARE[square] + (player == Player.White ? 1 : -1);
            if (rank < 0 || rank > 7)
                return 0;

            ulong mask = 0;
            for (var checkFile = Math.Max(0, file - 1); checkFile <= Math.Min(7, file + 1); checkFile++)
                mask |= 1UL << (rank * 8 + 7 - checkFile);
            return mask;
        }
    }
}
