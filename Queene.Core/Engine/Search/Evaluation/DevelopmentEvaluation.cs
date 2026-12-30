using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using System.Numerics;

namespace Queene.Core.Engine.Search.Evaluation
{
    /// <summary>
    /// Opening and middle game incentives: develop the minor pieces and get the king castled.
    /// The score fades out together with the game phase.
    /// </summary>
    public static class DevelopmentEvaluation
    {
        public const int UndevelopedKnightPenalty = 20;
        public const int UndevelopedBishopPenalty = 35;
        public const int BlockedCenterPawnPenalty = 15;
        public const int CastledKingBonus = 55;
        public const int LostCastlingPenalty = 40;

        private const int MaxGamePhase = 24;

        // Masks are for white; black uses the same files shifted to the eighth rank.
        private const ulong CenterPawns = 0x1800;
        private const ulong KingSideCastledSquares = 0x03;
        private const ulong QueenSideCastledSquares = 0xE0;
        private const int BlackRankShift = 56;

        public static int Evaluate(BoardContext context, int phase)
        {
            phase = System.Math.Clamp(phase, 0, MaxGamePhase);
            var score = EvaluatePlayer(context, Player.White) - EvaluatePlayer(context, Player.Black);
            return score * phase / MaxGamePhase;
        }

        private static int EvaluatePlayer(BoardContext context, byte player)
        {
            return EvaluateMinorDevelopment(context, player) + EvaluateCastling(context, player);
        }

        private static int EvaluateMinorDevelopment(BoardContext context, byte player)
        {
            var isWhite = player == Player.White;
            var pieces = context.Pieces[player];
            var shift = isWhite ? 0 : BlackRankShift;

            var homeKnights = pieces[(byte)PieceTypeEnum.Knight] & (BoardConsts.W_KNIGHTS_STARTING_POS << shift);
            var homeBishops = pieces[(byte)PieceTypeEnum.Bishop] & (BoardConsts.W_BISHOPS_STARTING_POS << shift);

            // A piece standing in front of an unmoved d or e pawn keeps a bishop shut in.
            var centerPawns = pieces[(byte)PieceTypeEnum.Pawn]
                & (isWhite ? CenterPawns : CenterPawns << 40);
            var squaresInFront = isWhite ? centerPawns << 8 : centerPawns >> 8;
            var blockedPawns = squaresInFront & pieces[(byte)PieceTypeEnum.All];

            return -(BitOperations.PopCount(homeKnights) * UndevelopedKnightPenalty
                + BitOperations.PopCount(homeBishops) * UndevelopedBishopPenalty
                + BitOperations.PopCount(blockedPawns) * BlockedCenterPawnPenalty);
        }

        private static int EvaluateCastling(BoardContext context, byte player)
        {
            if (IsKingCastled(context, player))
                return CastledKingBonus;

            var canStillCastle = context.CanCastle[player]
                && (context.CanCastleKingSide[player] || context.CanCastleQueenSide[player]);

            return canStillCastle ? 0 : -LostCastlingPenalty;
        }

        /// <summary>
        /// Judged from the position only, so that equal positions always score the same.
        /// The king has to be on a flank of its home rank without a rook shut in the corner behind it.
        /// </summary>
        private static bool IsKingCastled(BoardContext context, byte player)
        {
            var shift = player == Player.White ? 0 : BlackRankShift;
            var king = context.Pieces[player][(byte)PieceTypeEnum.King] >> shift;
            var homeRankRooks = (context.Pieces[player][(byte)PieceTypeEnum.Rook] >> shift) & 0xFF;

            if ((king & KingSideCastledSquares) != 0)
                return (homeRankRooks & (king - 1)) == 0;

            if ((king & QueenSideCastledSquares) != 0)
                return (homeRankRooks & ~((king << 1) - 1)) == 0;

            return false;
        }
    }
}
