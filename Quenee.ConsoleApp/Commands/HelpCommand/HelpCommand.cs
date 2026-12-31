using Microsoft.Extensions.Logging;
using Quenee.ConsoleApp.Commands.Abstract;
using System;
using System.Collections.Generic;

namespace Quenee.ConsoleApp.Commands.HelpCommand
{
    public class HelpCommand : ICommand<HelpCommandRequest, SetPositionCommandResponse>
    {
        public string Name => "help";

        public string Description => "Shows help of all commands or of the given one.";

        public List<CommandParameterBase> Params => [
                new CommandParameter<string>(nameof(HelpCommandRequest.Command), 0, required: false, alias: "c",
                    description: "Command to show help of", valueName: "NAME")
            ];

        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<HelpCommand> _logger;

        public HelpCommand(IServiceProvider serviceProvider,
            ILogger<HelpCommand> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public SetPositionCommandResponse Execute(HelpCommandRequest request)
        {
            var commands = CommandRegistry.Create(_serviceProvider);

            if (request.Command != null)
            {
                commands = commands.FindAll(x => x.Name.Equals(request.Command, StringComparison.OrdinalIgnoreCase));

                if (commands.Count == 0)
                    _logger.Log(LogLevel.Information, $"Unknown command {request.Command} \r\n");
            }

            foreach (var command in commands)
                _logger.Log(LogLevel.Information, $"{HelpFormatter.Format(command)}\r\n");

            return new SetPositionCommandResponse();
        }
    }
}
