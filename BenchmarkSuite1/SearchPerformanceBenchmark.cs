using BenchmarkDotNet.Attributes;
using Queene.Core;
using Queene.Core.Converters;
using Queene.Core.Engine.Search;
using Queene.Core.Magics;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Core.Utils;
using QueeneEngine.Engine.Magics;
using System;

namespace BenchmarkSuite1
{
    [MemoryDiagnoser]
    public class SearchPerformanceBenchmark
    {
        private const int SearchDepth = 4;
        private Board _board = null!;
        private SearchStats _lastStats = null!;
        private int _lastScore;
        private string _lastBestMove = string.Empty;

        [Params(
            SearchPosition.Initial,
            SearchPosition.TacticalMiddlegame,
            SearchPosition.ComplexMiddlegame,
            SearchPosition.SparsePawnEndgame)]
        public SearchPosition Position { get; set; }

        [Params(false, true)]
        public bool UsePvs { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            var magicsBinaryPersister = new MagicsBinaryPersisterService();
            SquaresBetweenMasksGeneratorHelper.GenerateMasksBeetwenSquares();
            MovesContainer.InitMovesMasks(magicsBinaryPersister);
            PerftTranspositionTable.Init();
            SearchTranspositionTable.Init();

            var boardStateConverter = new BoardStateToFenConverter();
            var contextConverter = new BitBoardContextConverter(boardStateConverter);
            var hash = new ZorbistHash();
            hash.Init();

            _board = new Board(contextConverter, hash);
            ResetPosition();
        }

        [IterationSetup]
        public void ResetPosition()
        {
            _board.NewGame(GetFen(Position));
            SearchTranspositionTable.Init();
        }

        [Benchmark]
        public long SearchFixedDepth()
        {
            var search = new SearchEngine(_board, SearchDepth, new SearchHeuristics(), UsePvs);
            var (score, principalVariation) = search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, SearchDepth);

            _lastStats = search.Stats;
            _lastScore = score;
            _lastBestMove = principalVariation.Count == 0 ? "none" : principalVariation[0].ToString();

            return search.Stats.TotalNodesSearched;
        }

        [GlobalCleanup]
        public void PrintBaselineCounters()
        {
            Console.WriteLine(
                $"Search baseline {Position} depth {SearchDepth}: score={_lastScore}, best={_lastBestMove}, " +
                $"nodes={_lastStats.NodesSearched}, qnodes={_lastStats.QuiescenceNodesSearched}, " +
                $"total={_lastStats.TotalNodesSearched}, generated={_lastStats.MovesGenerated}, " +
                $"cutoffs={_lastStats.BetaCutoffs}, firstMoveCutoffs={_lastStats.FirstMoveBetaCutoffs}, " +
                $"ttProbes={_lastStats.TranspositionTableProbes}, ttHits={_lastStats.TranspositionTableHits}, " +
                $"ttCutoffs={_lastStats.TranspositionTableCutoffs}, " +
                $"pvsResearches={_lastStats.PvsResearches}, pvs={UsePvs}");
        }

        private static string GetFen(SearchPosition position)
        {
            return position switch
            {
                SearchPosition.Initial => "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
                SearchPosition.TacticalMiddlegame => "r1bq1rk1/ppp2ppp/2np1n2/2b1p3/2B1P3/2NP1N2/PPP2PPP/R1BQ1RK1 w - - 0 8",
                SearchPosition.ComplexMiddlegame => "r3k2r/p1ppqpb1/bn2pnp1/2pP4/1p2P3/2N2N2/PPQBBPPP/R3K2R w KQkq - 0 1",
                SearchPosition.SparsePawnEndgame => "4k3/p7/8/8/3P4/8/8/4K3 w - - 0 1",
                _ => throw new ArgumentOutOfRangeException(nameof(position), position, "Unknown benchmark position.")
            };
        }

        public enum SearchPosition
        {
            Initial,
            TacticalMiddlegame,
            ComplexMiddlegame,
            SparsePawnEndgame
        }
    }
}
