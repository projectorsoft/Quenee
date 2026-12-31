using Queene.Core;
using Quenee.ConsoleApp.Commands.Abstract;
using System.Collections.Generic;

namespace Quenee.ConsoleApp.Commands.SetPositionCommand
{
    public class SetPositionCommand : ICommand<SetPositionCommandRequest, SetPositionCommandResponse>
    {
        private readonly IQueeneGame _game;

        public string Name => "position";

        public string Description => "Sets up a position on the board.";

        public List<CommandParameterBase> Params => [ new CommandParameter<string>(nameof(SetPositionCommandRequest.Fen), 0, alias: "f",
                    description: "Position in FEN, in single quotes when it has spaces", valueName: "FEN") ];

        public SetPositionCommand(IQueeneGame game)
        {
            _game = game;
        }

        public SetPositionCommandResponse Execute(SetPositionCommandRequest request)
        {
            _game.SetupPosition(request.Fen);

            return new SetPositionCommandResponse();
        }
    }
}
