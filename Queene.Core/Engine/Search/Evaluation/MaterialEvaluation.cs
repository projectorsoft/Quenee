using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using System;
using System.Numerics;

namespace Queene.Core.Engine.Search.Evaluation
{
    public static class MaterialEvaluation
    {
        public const int BishopPairBonus = 50;

        private static readonly int[] PieceValues = [300, 350, 500, 900, 100, 0];
        private static readonly ulong LightSquaresMask = CreateLightSquaresMask();

        public static int GetPieceValue(PieceTypeEnum pieceType)
        {
            var index = (int)pieceType;
            if ((uint)index >= PieceValues.Length)
                throw new ArgumentOutOfRangeException(nameof(pieceType));

            return PieceValues[index];
        }

        public static int EvaluateBishopPair(BoardContext context)
        {
            var whiteHasPair = HasBishopPair(context.Pieces[Player.White][(byte)PieceTypeEnum.Bishop]);
            var blackHasPair = HasBishopPair(context.Pieces[Player.Black][(byte)PieceTypeEnum.Bishop]);
            return (whiteHasPair ? BishopPairBonus : 0)
                - (blackHasPair ? BishopPairBonus : 0);
        }

        private static bool HasBishopPair(ulong bishops)
        {
            return (bishops & LightSquaresMask) != 0
                && (bishops & ~LightSquaresMask) != 0;
        }

        private static ulong CreateLightSquaresMask()
        {
            ulong mask = 0;
            for (var rank = 0; rank < 8; rank++)
                for (var file = 0; file < 8; file++)
                    if ((rank + file) % 2 == 0)
                        mask |= 1UL << (rank * 8 + 7 - file);
            return mask;
        }

        public static bool IsInsufficientMaterial(BoardContext context)
        {
            for (byte player = Player.Black; player <= Player.White; player++)
            {
                var pieces = context.Pieces[player];
                if (pieces[(byte)PieceTypeEnum.Pawn] != 0
                    || pieces[(byte)PieceTypeEnum.Rook] != 0
                    || pieces[(byte)PieceTypeEnum.Queen] != 0)
                    return false;
            }

            var whiteKnights = BitOperations.PopCount(context.Pieces[Player.White][(byte)PieceTypeEnum.Knight]);
            var whiteBishops = BitOperations.PopCount(context.Pieces[Player.White][(byte)PieceTypeEnum.Bishop]);
            var blackKnights = BitOperations.PopCount(context.Pieces[Player.Black][(byte)PieceTypeEnum.Knight]);
            var blackBishops = BitOperations.PopCount(context.Pieces[Player.Black][(byte)PieceTypeEnum.Bishop]);
            var whiteMinorPieces = whiteKnights + whiteBishops;
            var blackMinorPieces = blackKnights + blackBishops;

            if (whiteMinorPieces + blackMinorPieces <= 1)
                return true;

            return (whiteMinorPieces == 2 && whiteKnights == 2 && blackMinorPieces == 0)
                || (blackMinorPieces == 2 && blackKnights == 2 && whiteMinorPieces == 0);
        }
    }
}
