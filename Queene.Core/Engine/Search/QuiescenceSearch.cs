using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using System;

namespace Queene.Core.Engine.Search
{
    public class QuiescenceSearch
    {
        //plies of quiescence in which every evasion of a check is searched, the cost grows very fast with it
        private const int EvasionPlies = 1;

        private readonly Board _board;
        private readonly SearchStats _stats;
        private readonly PrincipalVariationTable _pv;

        /// <param name="board">Position to search</param>
        /// <param name="stats">Optional, counts the searched positions</param>
        public QuiescenceSearch(Board board, SearchStats stats = null, PrincipalVariationTable pv = null)
        {
            _board = board;
            _stats = stats ?? new SearchStats();
            _pv = pv ?? new PrincipalVariationTable();
        }

        /// <summary>
        /// Searches captures until the position is quiet. Mate and stalemate are detected in every position.
        /// </summary>
        /// <param name="alpha">Lower bound</param>
        /// <param name="beta">Upper bound</param>
        /// <param name="ply">Distance from the root, a shorter mate has a better score</param>
        public int Run(int alpha, int beta, int ply = 0) => Search(alpha, beta, ply, 0);

        private int Search(int alpha, int beta, int ply, int quiescencePly)
        {
            _stats.NodesSearched++;
            _pv.Clear(ply);

            //a capture may leave too little to mate with, whatever the material is worth
            if (_board.IsInsufficientMaterial())
                return 0;

            Span<Move> moves = stackalloc Move[BoardConsts.MAX_MOVES_NUMBER];
            int count = _board.GenerateMoves(moves, MoveGenerationTypeEnum.OnlyCaptures);

            //known only after moves of this position have been generated
            bool isCheck = _board.BoardContext.IsCheck;
            bool searchEvasions = isCheck && quiescencePly < EvasionPlies;

            if (searchEvasions)
                count = _board.GenerateMoves(moves);

            //without a capture or an evasion to search, the other moves are only counted
            if (count == 0 && (searchEvasions || _board.CountMoves() == 0))
                return isCheck ? -(SearchEngine.Infinity - ply) : 0;

            int bestScore = -SearchEngine.Infinity;

            //the side to move may stop capturing, but while evasions are searched it can not ignore the check
            if (!searchEvasions)
            {
                bestScore = Evaluation.Evaluation.Evaluate(_board.BoardContext);

                if (bestScore >= beta)
                    return bestScore;

                if (bestScore > alpha)
                    alpha = bestScore;
            }

            Span<int> scores = stackalloc int[count];
            MoveOrdering.ScoreMoves(_board.BoardContext, moves[..count], scores[..count]);

            for (int i = 0; i < count; i++)
            {
                var move = MoveOrdering.PickBest(moves[..count], scores, i);
                var extMove = _board.MakeMove(move);

                var score = -Search(-beta, -alpha, ply + 1, quiescencePly + 1);

                _board.UnmakeMove(extMove);

                if (score >= beta)
                    return score;

                if (score > bestScore)
                    bestScore = score;

                if (score > alpha)
                {
                    alpha = score;
                    _pv.Update(ply, move);
                }
            }

            return bestScore;
        }
    }
}
