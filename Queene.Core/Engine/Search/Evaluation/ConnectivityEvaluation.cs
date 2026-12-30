using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Pieces;
using System;
using System.Numerics;
using QueeneEngine.Engine.Magics;

namespace Queene.Core.Engine.Search.Evaluation
{
    public static class ConnectivityEvaluation
    {
        private static readonly int[] PieceWeights = [4, 3, 2, 1, 5, 0];
        private static readonly int[] DefenderWeights = [0, 4, 7, 9];

        public static int Evaluate(BoardContext context)
        {
            Span<ulong> attacksBySquare = stackalloc ulong[64];
            return Evaluate(context, EvaluationData.Create(context, attacksBySquare));
        }

        internal static int Evaluate(BoardContext context, EvaluationData data)
        {
            var score = 0;
            Span<byte> defenders = stackalloc byte[64];

            for (byte player = Player.Black; player <= Player.White; player++)
            {
                defenders.Clear();
                AccumulateDefenders(context, data, player, defenders);
                score += EvaluateProtectedPieces(context, player, defenders)
                    * (player == Player.White ? 1 : -1);
            }

            return score;
        }

        private static void AccumulateDefenders(
            BoardContext context, EvaluationData data, byte player, Span<byte> defenders)
        {
            for (PieceTypeEnum pieceType = PieceTypeEnum.Knight;
                pieceType <= PieceTypeEnum.King; pieceType++)
            {
                var pieces = context.Pieces[player][(byte)pieceType];
                while (pieces != 0)
                {
                    var square = BitOperations.TrailingZeroCount(pieces);
                    pieces &= pieces - 1;
                    AddDefenders(data.AttacksBySquare[square], defenders);
                }
            }
        }

        private static void AddDefenders(ulong attacks, Span<byte> defenders)
        {
            while (attacks != 0)
            {
                var square = BitOperations.TrailingZeroCount(attacks);
                attacks &= attacks - 1;
                if (defenders[square] < DefenderWeights.Length - 1)
                    defenders[square]++;
            }
        }

        private static int EvaluateProtectedPieces(BoardContext context, byte player, Span<byte> defenders)
        {
            var score = 0;
            for (PieceTypeEnum pieceType = PieceTypeEnum.Knight;
                pieceType <= PieceTypeEnum.Queen; pieceType++)
            {
                var pieces = context.Pieces[player][(byte)pieceType];
                while (pieces != 0)
                {
                    var square = BitOperations.TrailingZeroCount(pieces);
                    pieces &= pieces - 1;
                    score += PieceWeights[(byte)pieceType] * DefenderWeights[defenders[square]];
                }
            }

            var pawns = context.Pieces[player][(byte)PieceTypeEnum.Pawn];
            while (pawns != 0)
            {
                var square = BitOperations.TrailingZeroCount(pawns);
                pawns &= pawns - 1;
                score += PieceWeights[(byte)PieceTypeEnum.Pawn] * DefenderWeights[defenders[square]];
            }

            return score;
        }
    }
}
