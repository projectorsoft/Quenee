using BenchmarkDotNet.Attributes;
using Queene.Core;
using Queene.Core.Converters;
using Queene.Core.Engine.PerftCounter;
using Queene.Core.Magics;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Core.Utils;
using QueeneEngine.Engine.Magics;
using Microsoft.VSDiagnostics;

[CPUUsageDiagnoser]
public class PerftDepth5Benchmark
{
    private Board _board = null!;
    private Perft _perft = null!;
    [GlobalSetup]
    public void Setup()
    {
        var magicsBinaryPersister = new MagicsBinaryPersisterService();
        SquaresBetweenMasksGeneratorHelper.GenerateMasksBeetwenSquares();
        MovesContainer.InitMovesMasks(magicsBinaryPersister);
        PerftTranspositionTable.Init();
        var boardStateConverter = new BoardStateToFenConverter();
        var contextConverter = new BitBoardContextConverter(boardStateConverter);
        var hash = new ZorbistHash();
        hash.Init();
        _board = new Board(contextConverter, hash);
        _board.NewGame("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
        _perft = new Perft(_board);
    }

    [Benchmark]
    public ulong PerftDepth5() => _perft.Run(5);
}