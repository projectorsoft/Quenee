using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using System;

namespace Queene.Core.Engine.Search
{
    /// <summary>
    /// Scores moves so that the likely good ones are searched first and alpha-beta cuts off sooner,
    /// see https://www.chessprogramming.org/Move_Ordering
    /// Captures are ordered by MVV-LVA: most valuable victim first, then least valuable attacker.
    /// Captures which lose material by static exchange evaluation are searched after the killer moves.
    /// </summary>
    public static class MoveOrdering
    {
        //indexed by PieceTypeEnum: knight, bishop, rook, queen, pawn, king
        private static readonly int[] Ranks = [2, 3, 4, 5, 1, 6];

        //greater than any attacker rank, so the victim always decides first
        private const int VictimWeight = 8;

        //bands of the search order, quiet moves which are not killers are ordered by their history
        private const int HashMoveScore = 3_000_000;
        private const int CaptureScore = 2_000_000; //also queen promotions, MVV-LVA is added
        private const int KillerScore = 1_000_000;
        private const int LosingCaptureScore = 900_000; //MVV-LVA is added, above every history score

        /// <returns>Positive for captures and queen promotions, zero for quiet moves, negative for underpromotions</returns>
        public static int Score(BoardContext context, Move move)
        {
            var moveType = move.GetMoveType();
            var victim = moveType == MoveTypeEnum.EnPassante
                ? PieceTypeEnum.Pawn
                : context.GetPieceType(move.GetToSquare(), context.Player.Oponnent);

            var score = victim == PieceTypeEnum.Empty
                ? 0
                : (Ranks[(int)victim] * VictimWeight) - Ranks[(int)context.Squares[move.GetFromSquare()]];

            if (moveType != MoveTypeEnum.Promotion)
                return score;

            //other promotions are rarely better than the queen one
            return move.GetPromotionPieceType() == PieceTypeEnum.Queen
                ? score + (Ranks[(int)PieceTypeEnum.Queen] * VictimWeight)
                : -1;
        }

        /// <summary>
        /// Has to be called before any of the moves is made
        /// </summary>
        /// <param name="context">Position the moves belong to</param>
        /// <param name="moves">Generated moves</param>
        /// <param name="scores">Receives a score for every move</param>
        /// <param name="hashMove">
        /// Best move of the transposition table, searched first. Ignored when it is not one of the moves,
        /// as the table may hold a colliding position.
        /// </param>
        /// <param name="killers">Quiet moves searched after captures, the first one before the second</param>
        /// <param name="history">Optional, orders the other quiet moves</param>
        public static void ScoreMoves(BoardContext context, ReadOnlySpan<Move> moves, Span<int> scores,
            Move hashMove = default, (Move First, Move Second) killers = default,
            HistoryTable history = null)
        {
            for (int i = 0; i < moves.Length; i++)
            {
                var move = moves[i];

                if (move == hashMove)
                {
                    scores[i] = HashMoveScore;
                    continue;
                }

                var score = Score(context, move);

                if (score > 0)
                    score += IsLosingCapture(context, move) ? LosingCaptureScore : CaptureScore;
                else if (score == 0 && move == killers.First)
                    score = KillerScore + 1;
                else if (score == 0 && move == killers.Second)
                    score = KillerScore;
                else if (score == 0 && history != null)
                    score = history.Get(context.Player.Current, move);

                scores[i] = score;
            }
        }

        private static bool IsLosingCapture(BoardContext context, Move move)
        {
            if (move.GetMoveType() != MoveTypeEnum.Move)
                return false;

            var victim = context.GetPieceType(move.GetToSquare(), context.Player.Oponnent);

            //taking a piece which is worth at least as much can not lose material, no need to look further
            return StaticExchangeEvaluation.Value(victim) < StaticExchangeEvaluation.Value(context.Squares[move.GetFromSquare()])
                && StaticExchangeEvaluation.Evaluate(context, move) < 0;
        }

        /// <summary>
        /// Puts the best of the remaining moves at the index. Picking one at a time is cheaper than sorting,
        /// as after a cut off the rest is never needed.
        /// </summary>
        public static Move PickBest(Span<Move> moves, Span<int> scores, int index)
        {
            var best = index;

            for (int i = index + 1; i < moves.Length; i++)
                if (scores[i] > scores[best])
                    best = i;

            (moves[index], moves[best]) = (moves[best], moves[index]);
            (scores[index], scores[best]) = (scores[best], scores[index]);

            return moves[index];
        }
    }
}
