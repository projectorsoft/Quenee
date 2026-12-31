using Microsoft.Extensions.Logging;
using Queene.Core;
using Queene.Core.Consts;
using Quenee.ConsoleApp.Commands.Abstract;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Quenee.ConsoleApp.Commands.DoMoveCommand
{
    public class DoMoveCommand : ICommand<DoMoveCommandRequest, DoMoveCommandResponse>
    {
        public string Name => "move";

        public string Description => "Makes a move on the board.";

        public List<CommandParameterBase> Params => [
            new CommandParameter<string>(nameof(DoMoveCommandRequest.From), 0, alias: "f",
                    description: "Square to move from, like e2", valueName: "SQUARE"),
            new CommandParameter<string>(nameof(DoMoveCommandRequest.To), 1, alias: "t",
                    description: "Square to move to, like e4", valueName: "SQUARE")
        ];

        private readonly IQueeneGame _game;
        private readonly ILogger<DoMoveCommand> _logger;

        public DoMoveCommand(IQueeneGame game,
            ILogger<DoMoveCommand> logger)
        {
            _game = game;
            _logger = logger;
        }

        public DoMoveCommandResponse Execute(DoMoveCommandRequest request)
        {
            var from = BoardConsts.SQUARES_NAMES.IndexOf(request.From.ToUpper(CultureInfo.InvariantCulture));
            var to = BoardConsts.SQUARES_NAMES.IndexOf(request.To.ToUpper(CultureInfo.InvariantCulture));
            var hash = _game.Context.Hash;

            var moves = _game.GenerateMoves();
            var move = moves.FirstOrDefault(m => m.GetFromSquare() == from && m.GetToSquare() == to);

            if (!move.IsNullMove())
            {
                var madeMove = _game.MakeMove(move);

                _logger.Log(LogLevel.Information, $"Move done \r\n\r\n");
            }

            return new DoMoveCommandResponse();
        }
    }
}
