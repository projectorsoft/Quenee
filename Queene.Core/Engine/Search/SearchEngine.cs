using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using System;
using System.Linq;
using System.Threading;

namespace Queene.Core.Engine.Search
{
    public class SearchEngine
    {
        public const int Infinity = 999999;
        public const int MaxDepth = 32;

        //scores further from zero than this are mates
        internal const int MateThreshold = Infinity - 1000;

        //depth reduction of the search after a null move, and the smallest depth it is worth at
        private const int NullMoveReduction = 2;
        private const int NullMoveMinDepth = 3;

        //depth reduction of the search which looks for a first move when none is known
        private const int InternalDeepeningReduction = 2;
        public const int InternalDeepeningMinDepth = 4;

        //late move reductions: smallest depth, and number of moves always searched with the full depth
        private const int ReductionMinDepth = 3;
        private const int FullDepthMoves = 4;
        private static readonly int[][] Reductions = CreateReductions();

        private readonly Board _board;
        private readonly QuiescenceSearch _quiescenceSearch;
        private readonly int _initialDepth;
        private readonly TranspositionTable _table;
        private readonly KillerMoves _killers;
        private readonly HistoryTable _history = new();
        private readonly PrincipalVariationTable _pv = new();
        private readonly Move[] _previousPv;
        private readonly bool _useNullMove;
        private readonly int _internalDeepeningMinDepth;
        private readonly bool _useReductions;
        private readonly CancellationToken _cancellation;

        //true while the position is reached by the moves of the previous line
        private bool _followPv = true;

        public SearchStats Stats { get; } = new SearchStats();

        /// <summary>
        /// Moves both sides are expected to play, as found by the last Run
        /// </summary>
        public ReadOnlySpan<Move> PrincipalVariation => _pv.Line(0);

        /// <param name="board">Position to search</param>
        /// <param name="initialDepth">Depth which Run is going to be called with</param>
        /// <param name="table">Optional, can be shared with other engines</param>
        /// <param name="previousPv">Optional principal variation of a shallower search, its moves are searched first</param>
        /// <param name="useNullMove">Skip positions which are good enough even without making a move</param>
        /// <param name="internalDeepeningMinDepth">Smallest depth at which a shallower search looks for the first move</param>
        /// <param name="useReductions">Search quiet moves which are ordered late less deeply</param>
        /// <param name="cancellation">Makes Run throw, the board is left in the middle of the search then</param>
        public SearchEngine(Board board, int initialDepth, TranspositionTable table = null, Move[] previousPv = null,
            bool useNullMove = true, int internalDeepeningMinDepth = InternalDeepeningMinDepth,
            bool useReductions = true, CancellationToken cancellation = default)


        {
            _board = board;
            _quiescenceSearch = new QuiescenceSearch(_board, Stats, _pv);
            _initialDepth = initialDepth;
            _table = table;
            _killers = new KillerMoves(initialDepth);
            _previousPv = previousPv ?? [];
            _useNullMove = useNullMove;
            _internalDeepeningMinDepth = internalDeepeningMinDepth;
            _useReductions = useReductions;
            _cancellation = cancellation;
        }

        /// <summary>
        /// Fail hard principal variation search: negamax with alpha-beta pruning, where moves following
        /// the best one only have to show that they are not better, see https://www.chessprogramming.org/Principal_Variation_Search
        /// </summary>
        public int Run(int alpha, int beta, int depth) => Search(alpha, beta, depth, _initialDepth - depth, nullMoveAllowed: true);

        //the ply is not derived from the depth, as reduced searches skip depths
        private int Search(int alpha, int beta, int depth, int ply, bool nullMoveAllowed)
        {

            //the same position may be searched again, with another window
            if (ply == 0)
                _followPv = true;
            //a position which comes back once can come back again, so it is scored as a draw
            if (_board.CountRepetitions() > 0)
            {
                _pv.Clear(ply);

                return Math.Clamp(0, alpha, beta);
            }


            if (depth == 0)
                return _quiescenceSearch.Run(alpha, beta, ply);

            //positions of depth zero are counted by the quiescence search
            Stats.NodesSearched++;

            if ((Stats.NodesSearched & 2047) == 0)
                _cancellation.ThrowIfCancellationRequested();
            _pv.Clear(ply);

            var hash = _board.BoardContext.Hash;
            Move hashMove = default;

            if (_table != null && _table.TryGet(hash, out var entry))
            {
                hashMove = entry.BestMove;

                //a score inside of the window is searched again, so the principal variation stays complete
                if (entry.Depth >= depth)
                {
                    var stored = FromTableScore(entry.Score, ply);

                    if (entry.Bound != BoundType.Upper && stored >= beta)
                        return beta;

                    if (entry.Bound != BoundType.Lower && stored <= alpha)
                        return alpha;
                }
            }

            Span<Move> moves = stackalloc Move[BoardConsts.MAX_MOVES_NUMBER];
            int count = _board.GenerateMoves(moves);

            if (count == 0)
            {
                //shortest path to mate, otherwise draw
                var result = _board.BoardContext.IsCheck ? -(Infinity - ply) : 0;
                Store(hash, result, depth, ply, BoundType.Exact, default);

                return result;
            }

            //only now, as a mate on the last move wins
            if (_board.IsFiftyMoveRule())
                return Math.Clamp(0, alpha, beta);

            var pvMove = _followPv && ply < _previousPv.Length ? _previousPv[ply] : default;
            //read before other searches from this position overwrite it
            bool inCheck = _board.BoardContext.IsCheck;

            if (nullMoveAllowed && CanTryNullMove(beta, alpha, depth) && NullMoveFails(beta, depth, ply))
            {
                Store(hash, beta, depth, ply, BoundType.Lower, hashMove);
                return beta;
            }

            var firstMove = pvMove.IsNullMove() ? hashMove : pvMove;

            //internal iterative deepening, only where the exact score is needed
            if (firstMove.IsNullMove() && depth >= _internalDeepeningMinDepth && beta - alpha > 1)
                firstMove = FindFirstMove(alpha, beta, depth, ply);

            Span<int> scores = stackalloc int[count];
            var killers = _killers.Get(ply);
            MoveOrdering.ScoreMoves(_board.BoardContext, moves[..count], scores, firstMove, killers, _history);

            int bestScore = -Infinity;
            int originalAlpha = alpha;
            Move bestMove = default;
            bool raisedAlpha = false;

            for (int i = 0; i < count; i++)
            {
                var move = MoveOrdering.PickBest(moves[..count], scores, i);

                //captures, promotions, killers and evasions are always searched with the full depth
                int reduction = _useReductions && !inCheck && depth >= ReductionMinDepth && i >= FullDepthMoves
                    && move != killers.First && move != killers.Second && MoveOrdering.Score(_board.BoardContext, move) == 0
                    ? Reduction(depth, i, isPvNode: beta - alpha > 1)
                    : 0;

                var extMove = _board.MakeMove(move);

                _followPv = move == pvMove;
                int score = 0;
                bool searchFully = true;

                //so are moves which give check
                if (reduction > 0 && !_board.IsInCheck())
                {
                    score = -Search(-alpha - 1, -alpha, depth - 1 - reduction, ply + 1, true);
                    //a move which looks better than the best one is searched again
                    searchFully = score > alpha;
                    _followPv = move == pvMove;
                }

                if (searchFully && !raisedAlpha)
                    score = -Search(-beta, -alpha, depth - 1, ply + 1, true);
                else if (searchFully)
                {
                    //a null window can only tell whether the move is better than the best one
                    score = -Search(-alpha - 1, -alpha, depth - 1, ply + 1, true);

                    //it is, so its score is needed
                    if (score > alpha && score < beta)
                    {
                        _followPv = move == pvMove;
                        score = -Search(-beta, -alpha, depth - 1, ply + 1, true);
                    }
                }

                _board.UnmakeMove(extMove);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = move;
                    _pv.Update(ply, move);
                }

                if (score >= beta)
                {
                    //captures and promotions are already searched early
                    if (MoveOrdering.Score(_board.BoardContext, move) == 0)
                    {
                        _killers.Add(ply, move);
                        _history.Add(_board.BoardContext.Player.Current, move, depth);
                    }

                    Store(hash, beta, depth, ply, BoundType.Lower, move);
                    return beta; //cut off
                }

                if (score > alpha)
                {
                    alpha = score;
                    raisedAlpha = true;
                }
            }

            //when no move raised alpha, none of them is known to be the best one
            if (alpha > originalAlpha)
                Store(hash, alpha, depth, ply, BoundType.Exact, bestMove);
            else
                Store(hash, alpha, depth, ply, BoundType.Upper, hashMove);

            return alpha;
        }

        /// <summary>
        /// Plies a late quiet move is searched less deeply, see https://www.chessprogramming.org/Late_Move_Reductions
        /// </summary>
        private static int Reduction(int depth, int moveIndex, bool isPvNode)
        {
            var reduction = Reductions[Math.Min(depth, 63)][Math.Min(moveIndex, 63)];

            //less where the exact score is needed
            if (isPvNode)
                reduction--;

            //at least one ply is left for the reduced search
            return Math.Clamp(reduction, 0, depth - 2);
        }

        //the formula of the engine Obsidian
        private static int[][] CreateReductions() =>
            Enumerable.Range(0, 64)
                .Select(depth => Enumerable.Range(0, 64)
                    .Select(move => (int)(0.99 + Math.Log(Math.Max(depth, 1)) * Math.Log(Math.Max(move, 1)) / 3.14))
                    .ToArray())
                .ToArray();

        /// <summary>
        /// Best move of a shallower search of the position,
        /// see https://www.chessprogramming.org/Internal_Iterative_Deepening
        /// </summary>
        private Move FindFirstMove(int alpha, int beta, int depth, int ply)
        {
            _followPv = false;
            Search(alpha, beta, Math.Max(0, depth - InternalDeepeningReduction), ply, false);

            var line = _pv.Line(ply);
            var move = line.IsEmpty ? default : line[0];

            //the line of the shallower search is not a result of this one
            _pv.Clear(ply);

            return move;
        }

        private bool CanTryNullMove(int beta, int alpha, int depth)
        {
            var context = _board.BoardContext;

            //only in null window searches: elsewhere the exact score and the principal variation are needed
            if (!_useNullMove || depth < NullMoveMinDepth || beta - alpha > 1 || context.IsCheck || Math.Abs(beta) >= MateThreshold)
                return false;

            var player = context.Player.Current;

            //with king and pawns only, every move can be worse than passing (zugzwang)
            var pawnsAndKing = context.Pieces[BoardContext.Index(player, PieceTypeEnum.Pawn)]
                | context.Pieces[BoardContext.Index(player, PieceTypeEnum.King)];

            return context.Pieces[BoardContext.Index(player, PieceTypeEnum.All)] != pawnsAndKing
                && Evaluation.Evaluation.Evaluate(context) >= beta;
        }

        /// <summary>
        /// True when the opponent can not get below beta even with two moves in a row,
        /// see https://www.chessprogramming.org/Null_Move_Pruning
        /// </summary>
        private bool NullMoveFails(int beta, int depth, int ply)
        {
            var state = _board.MakeNullMove();
            _followPv = false;

            //two null moves in a row would only repeat the position with less depth
            var score = -Search(-beta, -beta + 1, Math.Max(0, depth - 1 - NullMoveReduction), ply + 1, false);

            _board.UnmakeNullMove(state);

            return score >= beta;
        }

        private void Store(ulong hash, int score, int depth, int ply, BoundType bound, Move bestMove) =>
            _table?.Store(hash, new TranspositionEntry(ToTableScore(score, ply), depth, bound, bestMove));

        //mate scores count plies from the root, in the table they count from the stored position,
        //which can be reached again at another distance from the root
        private static int ToTableScore(int score, int ply) =>
            score > MateThreshold ? score + ply : score < -MateThreshold ? score - ply : score;

        private static int FromTableScore(int score, int ply) =>
            score > MateThreshold ? score - ply : score < -MateThreshold ? score + ply : score;
    }
}
