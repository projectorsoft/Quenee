using Microsoft.Extensions.Logging;
using Queene.Core;
using Quenee.ConsoleApp.Commands.Abstract;
using System.Collections.Generic;

namespace Quenee.ConsoleApp.Commands.UndoMoveCommand
{
    public class UndoMoveCommand : ICommand<UndoMoveCommandRequest, UndoMoveCommandResponse>
    {
        public string Name => "undo";

        public string Description => "Takes back the last move.";

        public List<CommandParameterBase> Params => [];

        private readonly IQueeneGame _game;
        private readonly ILogger<UndoMoveCommand> _logger;

        public UndoMoveCommand(IQueeneGame game,
            ILogger<UndoMoveCommand> logger)
        {
            _game = game;
            _logger = logger;
        }

        public UndoMoveCommandResponse Execute(UndoMoveCommandRequest request)
        {
            var hash = _game.Context.Hash;

            if (_game.UnmakeMove())
                _logger.Log(LogLevel.Information, $"Move undone \r\n\r\n");

            return new UndoMoveCommandResponse();
        }
    }
}
