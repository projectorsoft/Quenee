using Microsoft.Extensions.Logging;
using Queene.Core;
using Queene.Core.Engine.PerftCounter;
using Quenee.ConsoleApp.Commands.Abstract;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace Quenee.ConsoleApp.Commands.PerftCommand
{
    public class PerftCommand : ICommand<PerftCommandRequest, PerftCommandResponse>
    {
        public string Name => "perft";

        public string Description => "Counts the positions reachable in the given number of half moves.";

        public List<CommandParameterBase> Params => [
                new CommandParameter<int>(nameof(PerftCommandRequest.Ply), 0, alias: "p",
                    description: "Number of half moves to count", valueName: "DEPTH"),
                new CommandParameter<int>(nameof(PerftCommandRequest.MaxParallelOperations), 1, required: false, alias: "m",
                    description: "Number of parallel tasks (default: number of processors)", valueName: "COUNT"),
                new CommandParameter<int>(nameof(PerftCommandRequest.UseTable), 2, required: false, alias: "t",
                    description: "1 to use a transposition table (default: 0)", valueName: "0|1")
            ];

        private readonly IQueeneGame _game;
        private readonly ILogger<PerftCommand> _logger;

        public PerftCommand(IQueeneGame game,
            ILogger<PerftCommand> logger)
        {
            _game = game;
            _logger = logger;
        }

        public PerftCommandResponse Execute(PerftCommandRequest request)
        {
            _logger.Log(LogLevel.Information, $"Running perft using {request.MaxParallelOperations} tasks{(request.UseTable != 0 ? " and a transposition table" : "")} \r\n");

            var perft = new ParallelPerft(_game);
            perft.OnPrintResults += PrintMoves;

            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var movesCount = perft.RunInParallel(request.Ply, request.MaxParallelOperations, request.UseTable != 0);

            stopwatch.Stop();

            _logger.Log(LogLevel.Information, $"Moves count: {FormatCount(movesCount)} in {stopwatch.ElapsedMilliseconds} ms \r\n\r\n");

            return new PerftCommandResponse
            {
                NodesCount = movesCount,
                TotalTimeInMs = stopwatch.ElapsedMilliseconds
            };
        }

        //thousands separated with commas, whatever the system culture is
        private static string FormatCount(ulong count) => count.ToString("N0", CultureInfo.InvariantCulture);

        private void PrintMoves(string move, ulong count)
        {
            _logger.Log(LogLevel.Information, $"{move}: {FormatCount(count)} \r\n");
        }
    }
}
