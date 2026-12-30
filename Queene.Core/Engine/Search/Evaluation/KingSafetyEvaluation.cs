using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Pieces;
using System;
using System.Numerics;
using QueeneEngine.Engine.Magics;

namespace Queene.Core.Engine.Search.Evaluation
{
    public static class KingSafetyEvaluation
    {
        private const int MaxGamePhase = 24;
        private const int OpenFilePenalty = 14;
        private const int SemiOpenFilePenalty = 8;
        private static readonly int[] ShieldBonuses = [0, 12, 6];
        private static readonly int[] AttackUnitWeights = [0, 0, 0, 50, 75, 88, 94, 97, 99];

        public static int Evaluate(BoardContext context, int phase)
        {
            Span<ulong> attacksBySquare = stackalloc ulong[64];
            return Evaluate(context, EvaluationData.Create(context, attacksBySquare), phase);
        }

        internal static int Evaluate(BoardContext context, EvaluationData data, int phase)
        {
            phase = System.Math.Clamp(phase, 0, MaxGamePhase);
            var whiteKingSafety = EvaluateKing(context, data, Player.White);
            var blackKingSafety = EvaluateKing(context, data, Player.Black);
            var whiteCentricScore = whiteKingSafety - blackKingSafety;
            return whiteCentricScore * phase / MaxGamePhase;
        }

        private static int EvaluateKing(BoardContext context, EvaluationData data, byte kingPlayer)
        {
            var kingSquare = BitOperations.TrailingZeroCount(context.Pieces[kingPlayer][(byte)PieceTypeEnum.King]);
            var kingRank = (int)BoardConsts.RANK_FROM_SQUARE[kingSquare];
            var kingFile = (int)BoardConsts.FILE_FROM_SQUARE[kingSquare];
            var forward = kingPlayer == Player.White ? 1 : -1;
            var ownPawns = context.Pieces[kingPlayer][(byte)PieceTypeEnum.Pawn];
            var ownPawnFiles = data.GetPawnFiles(kingPlayer);
            var enemyPawnFiles = data.GetPawnFiles((byte)(1 - kingPlayer));
            var score = 0;

            for (var fileOffset = -1; fileOffset <= 1; fileOffset++)
            {
                var file = kingFile + fileOffset;
                if ((uint)file >= 8)
                    continue;

                var fileMask = BoardConsts.FileFullState[file];
                var ownPawnOnFile = ownPawns & fileMask;
                var fileBit = (byte)(1 << file);
                var shieldBonus = GetShieldBonus(ownPawnOnFile, kingRank, forward);
                score += shieldBonus;

                if (ownPawnOnFile == 0)
                    score -= (enemyPawnFiles & fileBit) == 0 ? OpenFilePenalty : SemiOpenFilePenalty;
            }

            score -= EvaluateKingZoneAttack(context, data, kingPlayer, kingSquare, kingRank, kingFile, forward);
            score -= EvaluateKingTropism(context, data, kingPlayer, kingRank, kingFile);
            return score;
        }

        private static int GetShieldBonus(ulong pawnsOnFile, int kingRank, int forward)
        {
            for (var distance = 1; distance <= ShieldBonuses.Length; distance++)
            {
                var rank = kingRank + forward * distance;
                if ((uint)rank >= 8)
                    continue;

                var rankMask = BoardConsts.RankFullState[rank];
                if ((pawnsOnFile & rankMask) != 0)
                    return ShieldBonuses[distance - 1];
            }

            return -12;
        }

        private static int EvaluateKingZoneAttack(
            BoardContext context,
            EvaluationData data,
            byte kingPlayer,
            int kingSquare,
            int kingRank,
            int kingFile,
            int forward)
        {
            var enemy = (byte)(1 - kingPlayer);
            var kingZone = MovesContainer.KingMoves[kingSquare];
            for (var rankDistance = 1; rankDistance <= 2; rankDistance++)
            {
                var rank = kingRank + forward * rankDistance;
                if ((uint)rank >= 8)
                    continue;

                for (var fileOffset = -1; fileOffset <= 1; fileOffset++)
                {
                    var file = kingFile + fileOffset;
                    if ((uint)file < 8)
                        kingZone |= 1UL << (rank * 8 + 7 - file);
                }
            }

            var attackers = 0;
            var attackValue = 0;
            for (PieceTypeEnum pieceType = PieceTypeEnum.Knight;
                pieceType <= PieceTypeEnum.Queen; pieceType++)
            {
                var pieces = context.Pieces[enemy][(byte)pieceType];
                while (pieces != 0)
                {
                    var square = BitOperations.TrailingZeroCount(pieces);
                    pieces &= pieces - 1;
                    var attacks = data.AttacksBySquare[square] & kingZone;
                    if (attacks == 0)
                        continue;

                    attackers++;
                    var attackedSquares = BitOperations.PopCount(attacks);
                    attackValue += attackedSquares * GetAttackValue(pieceType);
                }
            }

            var pawns = context.Pieces[enemy][(byte)PieceTypeEnum.Pawn];
            while (pawns != 0)
            {
                var square = BitOperations.TrailingZeroCount(pawns);
                pawns &= pawns - 1;
                var pawnAttacks = data.AttacksBySquare[square] & kingZone;
                if (pawnAttacks == 0)
                    continue;

                attackers++;
                attackValue += BitOperations.PopCount(pawnAttacks) * 10;
            }

            var enemyMaterial = data.GetNonPawnMaterial(enemy);
            if (attackers < 3 || enemyMaterial < MaterialEvaluation.GetPieceValue(PieceTypeEnum.Rook))
                return 0;

            var weight = AttackUnitWeights[System.Math.Min(attackers, AttackUnitWeights.Length - 1)];
            return attackValue * weight / 100 * System.Math.Min(enemyMaterial, 1500)
                / 1500;
        }

        private static int EvaluateKingTropism(
            BoardContext context,
            EvaluationData data,
            byte kingPlayer,
            int kingRank,
            int kingFile)
        {
            var enemy = (byte)(1 - kingPlayer);
            var enemyMaterial = data.GetNonPawnMaterial(enemy);
            if (enemyMaterial < MaterialEvaluation.GetPieceValue(PieceTypeEnum.Rook))
                return 0;

            var tropism = 0;
            for (PieceTypeEnum pieceType = PieceTypeEnum.Knight;
                pieceType <= PieceTypeEnum.Queen; pieceType++)
            {
                var pieceWeight = pieceType switch
                {
                    PieceTypeEnum.Knight => 2,
                    PieceTypeEnum.Bishop => 1,
                    PieceTypeEnum.Rook => 2,
                    PieceTypeEnum.Queen => 3,
                    _ => 0
                };
                var pieces = context.Pieces[enemy][(byte)pieceType];
                while (pieces != 0)
                {
                    var square = BitOperations.TrailingZeroCount(pieces);
                    pieces &= pieces - 1;
                    var rankDistance = System.Math.Abs((int)BoardConsts.RANK_FROM_SQUARE[square] - kingRank);
                    var fileDistance = System.Math.Abs((int)BoardConsts.FILE_FROM_SQUARE[square] - kingFile);
                    var distance = System.Math.Max(rankDistance, fileDistance);
                    tropism += (7 - distance) * pieceWeight;
                }
            }

            return tropism * System.Math.Min(enemyMaterial, 1500) / 1500;
        }

        private static int GetAttackValue(PieceTypeEnum pieceType)
        {
            return pieceType switch
            {
                PieceTypeEnum.Knight or PieceTypeEnum.Bishop => 20,
                PieceTypeEnum.Rook => 40,
                PieceTypeEnum.Queen => 80,
                _ => 0
            };
        }
    }
}
