using Microsoft.Extensions.Logging;
using Queene.Core;
using Queene.Core.Engine.Search;
using Quenee.ConsoleApp.Commands.Abstract;
using Quenee.ConsoleApp.Commands.PerftCommand;
using System.Collections.Generic;
using System.Diagnostics;

namespace Quenee.ConsoleApp.Commands.SearchCommand
{
    public class SearchCommand : ICommand<SearchCommandRequest, SearchCommandResponse>
    {
        private readonly IQueeneGame _game;
        private readonly ILogger<SearchCommand> _logger;

        public string Name => "search";

        public string Description => "Searches for the best move.";

        public List<CommandParameterBase> Params => [
                new CommandParameter<int>(nameof(PerftCommandRequest.Ply), 0, alias: "p",
                    description: "Number of half moves to search", valueName: "DEPTH")
            ];

        public SearchCommand(IQueeneGame game,
            ILogger<SearchCommand> logger)
        {
            _game = game;
            _logger = logger;
        }

        public SearchCommandResponse Execute(SearchCommandRequest request)
        {
            if (request.Ply < 1)
            {
                _logger.Log(LogLevel.Information, $"Depth must be at least 1 \r\n");
                return new SearchCommandResponse();
            }

            _logger.Log(LogLevel.Information, $"Searching for the best move... \r\n");

            var search = new ParallelSearch(_game);
            search.OnPrintResults += PrintMoves;

            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var bestMove = search.RunInParallel(request.Ply);

            stopwatch.Stop();

            //_logger.Log(LogLevel.Information, $"Moves count: {search.Stats.NodesSearched} in {stopwatch.ElapsedMilliseconds} ms");
            //moves have just been generated for this position, so the check flag is its own
            var result = bestMove.HasValue
                ? $"Best move: {bestMove}"
                : $"No legal moves: {(_game.Context.IsCheck ? "checkmate" : "stalemate")}";

            _logger.Log(LogLevel.Information, $"{result} \r\n");

            return new SearchCommandResponse
            {
                //NodesCount = search.Stats.NodesSearched,
                TotalTimeInMs = stopwatch.ElapsedMilliseconds
            };
        }

        private void PrintMoves(string move, long count, string pv)
        {
            _logger.Log(LogLevel.Information, $"{move}: {count} -> {pv} \r\n");
        }
    }
}
