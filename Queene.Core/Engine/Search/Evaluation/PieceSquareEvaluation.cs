using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using System;
using System.Numerics;

namespace Queene.Core.Engine.Search.Evaluation
{
    public static class PieceSquareEvaluation
    {
        private const int MaxGamePhase = 24;
        private const int OpenRookFileBonus = 12;
        private const int SemiOpenRookFileBonus = 6;
        private const int OpeningRookSeventhRankBonus = 8;
        private const int EndgameRookSeventhRankBonus = 16;
        private static readonly int[][][] PieceSquareTables = CreatePieceSquareTables();

        public static int GetValue(byte player, PieceTypeEnum pieceType, byte square, bool endgame)
        {
            var orientedSquare = player == Player.White ? square : 63 - square;
            return PieceSquareTables[endgame ? 1 : 0][(byte)pieceType][orientedSquare];
        }

        public static int EvaluateRookBonuses(BoardContext context, int phase)
        {
            Span<ulong> attacksBySquare = stackalloc ulong[64];
            return EvaluateRookBonuses(context, EvaluationData.Create(context, attacksBySquare), phase);
        }

        internal static int EvaluateRookBonuses(BoardContext context, EvaluationData data, int phase)
        {
            phase = Math.Clamp(phase, 0, MaxGamePhase);
            var seventhRankBonus = (OpeningRookSeventhRankBonus * phase
                + EndgameRookSeventhRankBonus * (MaxGamePhase - phase)) / MaxGamePhase;
            var whiteScore = EvaluateRooks(context, data, Player.White, seventhRankBonus);
            var blackScore = EvaluateRooks(context, data, Player.Black, seventhRankBonus);
            return whiteScore - blackScore;
        }

        private static int EvaluateRooks(
            BoardContext context, EvaluationData data, byte player, int seventhRankBonus)
        {
            var score = 0;
            var ownPawnFiles = data.GetPawnFiles(player);
            var enemyPawnFiles = data.GetPawnFiles((byte)(1 - player));
            var rooks = context.Pieces[player][(byte)PieceTypeEnum.Rook];

            while (rooks != 0)
            {
                var square = BitOperations.TrailingZeroCount(rooks);
                rooks &= rooks - 1;
                var file = BoardConsts.FILE_FROM_SQUARE[square];
                var fileBit = (byte)(1 << file);
                if ((ownPawnFiles & fileBit) == 0)
                    score += (enemyPawnFiles & fileBit) == 0
                        ? OpenRookFileBonus
                        : SemiOpenRookFileBonus;

                var rank = BoardConsts.RANK_FROM_SQUARE[square];
                if ((player == Player.White && rank == 6)
                    || (player == Player.Black && rank == 1))
                    score += seventhRankBonus;
            }

            return score;
        }

        private static int[][][] CreatePieceSquareTables()
        {
            var tables = new int[2][][];
            for (var phase = 0; phase < tables.Length; phase++)
            {
                tables[phase] = new int[6][];
                var endgame = phase == 1;
                for (var pieceType = 0; pieceType < tables[phase].Length; pieceType++)
                {
                    tables[phase][pieceType] = new int[64];
                    for (var square = 0; square < 64; square++)
                        tables[phase][pieceType][square] = CalculateValue(
                            (PieceTypeEnum)pieceType, square, endgame);
                }
            }

            return tables;
        }

        private static int CalculateValue(PieceTypeEnum pieceType, int square, bool endgame)
        {
            var rank = square / 8;
            var file = 7 - square % 8;
            var centerFile = Math.Min(file, 7 - file);
            var centerRank = Math.Min(rank, 7 - rank);
            var center = 3 - Math.Abs(3 - centerFile) + 3 - Math.Abs(3 - centerRank);

            return pieceType switch
            {
                PieceTypeEnum.Pawn => endgame ? rank * 12 + center * 6 : rank * 8 + center * 12,
                PieceTypeEnum.Knight => center * (endgame ? 6 : 8) - 24,
                PieceTypeEnum.Bishop => center * (endgame ? 4 : 5) - 10,
                PieceTypeEnum.Rook => rank * (endgame ? 3 : 2) + (file == 0 || file == 7 ? -4 : 0),
                PieceTypeEnum.Queen => center * (endgame ? 2 : 4) - 8,
                PieceTypeEnum.King => endgame ? center * 6 - 12 : -center * 5,
                _ => 0
            };
        }
    }
}
