using Queene.Core.Enums;
using Queene.Core.Consts;
using Queene.Core.Engine.Search.Evaluation;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Pieces;
using System;
using System.Numerics;
using QueeneEngine.Engine.Magics;

namespace Queene.Core.Engine.Search
{
    public static class MoveOrdering
    {
        private const int PreferredMoveScore = 1_000_000;
        private const int HashMoveScore = 900_000;
        private const int GoodCaptureScore = 500_000;
        private const int PromotionScore = 400_000;
        private const int KillerMoveScore = 300_000;
        private const int BadCaptureScore = 20_000;
        private static readonly PieceTypeEnum[] LeastValuableAttackers =
        [
            PieceTypeEnum.Pawn,
            PieceTypeEnum.Knight,
            PieceTypeEnum.Bishop,
            PieceTypeEnum.Rook,
            PieceTypeEnum.Queen,
            PieceTypeEnum.King
        ];

        public static void SelectNextMove(
            Move[] moves,
            int startIndex,
            BoardContext context,
            Move preferredMove,
            SearchHeuristics heuristics = null,
            int ply = 0,
            int moveCount = -1,
            Move hashMove = default)
        {
            var count = moveCount < 0 ? moves.Length : moveCount;
            var bestIndex = startIndex;
            var bestScore = Score(moves[startIndex], context, preferredMove, hashMove, heuristics, ply);

            for (var index = startIndex + 1; index < count; index++)
            {
                var score = Score(moves[index], context, preferredMove, hashMove, heuristics, ply);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = index;
                }
            }

            if (bestIndex != startIndex)
                (moves[startIndex], moves[bestIndex]) = (moves[bestIndex], moves[startIndex]);
        }

        private static int Score(
            Move move,
            BoardContext context,
            Move preferredMove,
            Move hashMove,
            SearchHeuristics heuristics,
            int ply)
        {
            if (!preferredMove.IsNullMove() && move == preferredMove)
                return PreferredMoveScore;
            if (!hashMove.IsNullMove() && move == hashMove)
                return HashMoveScore;

            var victim = GetCapturedPiece(move, context);
            if (victim.HasValue)
            {
                var attacker = context.GetPieceType(move.GetFromSquare(), context.Player.Current);
                var mvvLva = MaterialEvaluation.GetPieceValue(victim.Value) * 16
                    - GetPieceValue(attacker);
                var see = StaticExchangeEvaluation(move, context);
                return see >= 0
                    ? GoodCaptureScore + see * 32 + mvvLva
                    : BadCaptureScore + see * 8 + mvvLva;
            }

            if (move.IsPromotionMove())
                return PromotionScore + GetPieceValue(move.GetPromotionPieceType());

            if (heuristics == null)
                return 0;

            if (heuristics.IsKillerMove(move, ply))
                return KillerMoveScore + heuristics.GetHistoryScore(move, context);

            return heuristics.GetHistoryScore(move, context);
        }

        public static int StaticExchangeEvaluation(Move move, BoardContext context)
        {
            var from = move.GetFromSquare();
            var to = move.GetToSquare();
            var player = context.Player.Current;
            var opponent = context.Player.Oponnent;
            var movingPiece = context.GetPieceType(from, player);
            var capturedPiece = GetCapturedPiece(move, context);
            var captureSquare = move.IsEnPassantMove()
                ? context.Player.Current == Player.White ? BoardConsts.SQUARES_BACKWARD[to] : BoardConsts.SQUARES_FORWARD[to]
                : to;

            if (!capturedPiece.HasValue)
                return move.IsPromotionMove()
                    ? GetPieceValue(move.GetPromotionPieceType()) - MaterialEvaluation.GetPieceValue(PieceTypeEnum.Pawn)
                    : 0;

            Span<ulong> pieces = stackalloc ulong[12];
            for (byte side = Player.Black; side <= Player.White; side++)
                for (byte type = 0; type < 6; type++)
                    pieces[side * 6 + type] = context.Pieces[side][type];

            var occupancy = context.OccupiedSquares;
            pieces[player * 6 + (byte)movingPiece] &= ~(1UL << from);
            pieces[opponent * 6 + (byte)capturedPiece.Value] &= ~(1UL << captureSquare);
            occupancy &= ~(1UL << from);
            occupancy &= ~(1UL << captureSquare);

            var placedPiece = move.IsPromotionMove() ? move.GetPromotionPieceType() : movingPiece;
            pieces[player * 6 + (byte)placedPiece] |= 1UL << to;
            occupancy |= 1UL << to;

            Span<int> gains = stackalloc int[32];
            gains[0] = MaterialEvaluation.GetPieceValue(capturedPiece.Value)
                + (move.IsPromotionMove()
                    ? GetPieceValue(move.GetPromotionPieceType()) - MaterialEvaluation.GetPieceValue(PieceTypeEnum.Pawn)
                    : 0);

            var targetPieceValue = GetPieceValue(placedPiece);
            var sideToMove = opponent;
            var depth = 0;
            while (depth < gains.Length - 1
                && TryFindLeastValuableAttacker(pieces, occupancy, sideToMove, to,
                    out var attackerType, out var attackerSquare))
            {
                var otherSide = (byte)(1 - sideToMove);
                if (attackerType == PieceTypeEnum.King
                    && TryFindLeastValuableAttacker(pieces, occupancy & ~(1UL << attackerSquare),
                        otherSide, to, out _, out _))
                    break;

                var resultingPiece = attackerType;
                var promotionBonus = 0;
                var targetRank = BoardConsts.RANK_FROM_SQUARE[to];
                if (attackerType == PieceTypeEnum.Pawn
                    && (sideToMove == Player.White && targetRank == 7
                        || sideToMove == Player.Black && targetRank == 0))
                {
                    resultingPiece = PieceTypeEnum.Queen;
                    promotionBonus = GetPieceValue(resultingPiece)
                        - MaterialEvaluation.GetPieceValue(PieceTypeEnum.Pawn);
                }

                depth++;
                gains[depth] = targetPieceValue + promotionBonus - gains[depth - 1];
                pieces[sideToMove * 6 + (byte)attackerType] &= ~(1UL << attackerSquare);
                pieces[otherSide * 6 + (byte)placedPiece] &= ~(1UL << to);
                occupancy &= ~(1UL << attackerSquare);
                pieces[sideToMove * 6 + (byte)resultingPiece] |= 1UL << to;
                occupancy |= 1UL << to;
                targetPieceValue = GetPieceValue(resultingPiece);
                placedPiece = resultingPiece;
                sideToMove = otherSide;
            }

            while (depth > 0)
            {
                gains[depth - 1] = -Math.Max(-gains[depth - 1], gains[depth]);
                depth--;
            }

            return gains[0];
        }

        private static bool TryFindLeastValuableAttacker(
            Span<ulong> pieces, ulong occupancy, byte player, byte target,
            out PieceTypeEnum attackerType, out byte attackerSquare)
        {
            var targetMask = 1UL << target;
            foreach (var pieceType in LeastValuableAttackers)
            {
                var attackers = pieces[player * 6 + (byte)pieceType];
                while (attackers != 0)
                {
                    var square = (byte)BitOperations.TrailingZeroCount(attackers);
                    attackers &= attackers - 1;
                    if ((GetAttacks(pieceType, player, square, occupancy) & targetMask) == 0)
                        continue;

                    attackerType = pieceType;
                    attackerSquare = square;
                    return true;
                }
            }

            attackerType = PieceTypeEnum.Empty;
            attackerSquare = 0;
            return false;
        }

        private static ulong GetAttacks(PieceTypeEnum pieceType, byte player, int square, ulong occupancy)
        {
            return pieceType switch
            {
                PieceTypeEnum.Pawn => player == Player.White
                    ? MovesContainer.PawnWhiteCaptures[square]
                    : MovesContainer.PawnBlackCaptures[square],
                PieceTypeEnum.Knight => MovesContainer.KnightMoves[square],
                PieceTypeEnum.Bishop => Slider.GetAttacks(occupancy, MovesContainer.BishopMagics[square]),
                PieceTypeEnum.Rook => Slider.GetAttacks(occupancy, MovesContainer.RookMagics[square]),
                PieceTypeEnum.Queen => Slider.GetAttacks(occupancy, MovesContainer.BishopMagics[square])
                    | Slider.GetAttacks(occupancy, MovesContainer.RookMagics[square]),
                PieceTypeEnum.King => MovesContainer.KingMoves[square],
                _ => 0UL
            };
        }

        public static bool IsQuiet(Move move, BoardContext context)
        {
            return !move.IsPromotionMove() && !GetCapturedPiece(move, context).HasValue;
        }

        private static PieceTypeEnum? GetCapturedPiece(Move move, BoardContext context)
        {
            if (move.IsEnPassantMove())
                return PieceTypeEnum.Pawn;

            return context.GetCapturedPieceType(move.GetToSquare(), context.Player.Oponnent);
        }

        private static int GetPieceValue(PieceTypeEnum pieceType)
        {
            return pieceType == PieceTypeEnum.King
                ? 20_000
                : MaterialEvaluation.GetPieceValue(pieceType);
        }
    }
}
