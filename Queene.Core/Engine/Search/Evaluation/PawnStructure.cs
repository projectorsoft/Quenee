using Queene.Core.Models;
using System.Numerics;

namespace Queene.Core.Engine.Search.Evaluation
{
    /// <summary>
    /// Rules which depend on the pawns only, from https://www.chessprogramming.org/Pawn_Structure
    /// The page gives no values, they are a choice of this engine. All scores are centipawns.
    /// Bit 0 of a bitboard is h1, white pawns move towards higher squares.
    /// </summary>
    public static class PawnStructure
    {
        private const int Isolated = -15;
        private const int Backward = -10;
        //a weak pawn without an enemy pawn in front of it can be attacked by rooks
        private const int WeakOnHalfOpenFileMiddleGame = -10;
        private const int WeakOnHalfOpenFileEndGame = -5;
        private const int DoubledMiddleGame = -10;
        private const int DoubledEndGame = -20;

        //by rank as the owner of the pawn sees it, the first one is 0
        private static readonly int[] Connected = [0, 5, 5, 7, 10, 15, 20, 0];
        internal static readonly int[] PassedMiddleGame = [0, 5, 10, 15, 25, 40, 60, 0];
        internal static readonly int[] PassedEndGame = [0, 10, 20, 35, 60, 90, 130, 0];

        private const ulong FileH = 0x0101010101010101;
        private const ulong FileA = FileH << 7;

        /// <param name="Passed">Passed pawns of both players</param>
        public readonly record struct Score(int MiddleGame, int EndGame, ulong Passed = 0);

        /// <returns>Score of white minus score of black</returns>
        public static Score Evaluate(ulong whitePawns, ulong blackPawns)
        {
            var white = EvaluateSide(whitePawns, blackPawns, Player.White);
            var black = EvaluateSide(blackPawns, whitePawns, Player.Black);

            return new Score(white.MiddleGame - black.MiddleGame, white.EndGame - black.EndGame,
                white.Passed | black.Passed);
        }

        private static Score EvaluateSide(ulong own, ulong enemy, int player)
        {
            var isolated = IsolatedPawns(own);
            var backward = BackwardPawns(own, enemy, player);
            var weakOnHalfOpen = (isolated | backward) & ~Behind(enemy, player);

            var count = BitOperations.PopCount(isolated);
            var backwardCount = BitOperations.PopCount(backward);
            var halfOpenCount = BitOperations.PopCount(weakOnHalfOpen);
            var doubledCount = BitOperations.PopCount(DoubledPawns(own, player));

            var weak = Isolated * count + Backward * backwardCount;
            var middleGame = weak + WeakOnHalfOpenFileMiddleGame * halfOpenCount + DoubledMiddleGame * doubledCount;
            var endGame = weak + WeakOnHalfOpenFileEndGame * halfOpenCount + DoubledEndGame * doubledCount;

            for (var pawns = ConnectedPawns(own, player); pawns != 0; pawns &= pawns - 1)
            {
                var bonus = Connected[RelativeRank(pawns, player)];
                middleGame += bonus;
                endGame += bonus;
            }

            var passed = PassedPawns(own, enemy, player);

            for (var pawns = passed; pawns != 0; pawns &= pawns - 1)
            {
                var rank = RelativeRank(pawns, player);
                middleGame += PassedMiddleGame[rank];
                endGame += PassedEndGame[rank];
            }

            return new Score(middleGame, endGame, passed);
        }

        /// <summary>
        /// No own pawn on the neighbouring files
        /// </summary>
        public static ulong IsolatedPawns(ulong own) => own & ~Sideways(FillUp(own) | FillDown(own));

        /// <summary>
        /// Every pawn with another own pawn ahead of it on the same file, so one less than stand there
        /// </summary>
        public static ulong DoubledPawns(ulong own, int player) => own & Behind(own, player);

        /// <summary>
        /// Enemy pawns attack the square in front, and no own pawn can ever defend it.
        /// Isolated pawns are left out.
        /// </summary>
        public static ulong BackwardPawns(ulong own, ulong enemy, int player)
        {
            var defendable = Fill(Attacks(own, player), player);
            var lost = Push(own, player) & Attacks(enemy, player ^ 1) & ~defendable;

            return Push(lost, player ^ 1) & ~IsolatedPawns(own);
        }

        /// <summary>
        /// Defended by a pawn, or side by side with one
        /// </summary>
        public static ulong ConnectedPawns(ulong own, int player) => own & (Attacks(own, player) | Sideways(own));

        /// <summary>
        /// No enemy pawn ahead on the same or a neighbouring file, and no own pawn ahead on the same one
        /// </summary>
        public static ulong PassedPawns(ulong own, ulong enemy, int player)
        {
            var stopped = Behind(enemy, player);

            return own & ~(stopped | Sideways(stopped)) & ~Behind(own, player);
        }

        public static ulong Attacks(ulong pawns, int player) => Sideways(Push(pawns, player));

        //squares from which the pawns are ahead, as seen by the player
        private static ulong Behind(ulong pawns, int player) => Fill(Push(pawns, player ^ 1), player ^ 1);

        private static ulong Push(ulong squares, int player) => player == Player.White ? squares << 8 : squares >> 8;

        //the squares and all squares ahead of them
        private static ulong Fill(ulong squares, int player) =>
            player == Player.White ? FillUp(squares) : FillDown(squares);

        private static ulong FillUp(ulong squares)
        {
            squares |= squares << 8;
            squares |= squares << 16;

            return squares | squares << 32;
        }

        private static ulong FillDown(ulong squares)
        {
            squares |= squares >> 8;
            squares |= squares >> 16;

            return squares | squares >> 32;
        }

        //the squares on the neighbouring files
        private static ulong Sideways(ulong squares) => ((squares << 1) & ~FileH) | ((squares >> 1) & ~FileA);

        //of the lowest pawn of the bitboard
        private static int RelativeRank(ulong pawns, int player)
        {
            var rank = BitOperations.TrailingZeroCount(pawns) / 8;

            return player == Player.White ? rank : 7 - rank;
        }
    }
}
