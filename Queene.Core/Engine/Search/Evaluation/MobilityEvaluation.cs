using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Pieces;
using System;
using System.Numerics;
using QueeneEngine.Engine.Magics;

namespace Queene.Core.Engine.Search.Evaluation
{
    public static class MobilityEvaluation
    {
        private const int MaxGamePhase = 24;
        private static readonly int[] OpeningMobilityWeights = [2, 2, 1, 1, 0, 0];
        private static readonly int[] EndgameMobilityWeights = [2, 2, 2, 1, 0, 0];

        public static int Evaluate(BoardContext context, int phase)
        {
            Span<ulong> attacksBySquare = stackalloc ulong[64];
            return Evaluate(context, EvaluationData.Create(context, attacksBySquare), phase);
        }

        internal static int Evaluate(BoardContext context, EvaluationData data, int phase)
        {
            phase = System.Math.Clamp(phase, 0, MaxGamePhase);
            var phaseScore = 0;

            for (byte player = Player.Black; player <= Player.White; player++)
            {
                var sign = player == Player.White ? 1 : -1;
                var ownPieces = context.Pieces[player][(byte)PieceTypeEnum.All];
                var enemyKing = context.Pieces[1 - player][(byte)PieceTypeEnum.King];

                for (PieceTypeEnum pieceType = PieceTypeEnum.Knight;
                    pieceType <= PieceTypeEnum.Queen; pieceType++)
                {
                    var mobilityWeight = OpeningMobilityWeights[(byte)pieceType] * phase
                        + EndgameMobilityWeights[(byte)pieceType] * (MaxGamePhase - phase);
                    var pieces = context.Pieces[player][(byte)pieceType];
                    while (pieces != 0)
                    {
                        var square = BitOperations.TrailingZeroCount(pieces);
                        pieces &= pieces - 1;

                        var mobility = BitOperations.PopCount(data.AttacksBySquare[square] & ~ownPieces & ~enemyKing);
                        phaseScore += sign * mobility * mobilityWeight;
                    }
                }
            }

            return phaseScore / MaxGamePhase;
        }
    }
}
