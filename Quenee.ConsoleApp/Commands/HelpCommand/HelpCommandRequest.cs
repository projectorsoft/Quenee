using Quenee.ConsoleApp.Commands.Abstract;

namespace Quenee.ConsoleApp.Commands.HelpCommand
{
    public class HelpCommandRequest : CommandRequestBase
    {
        public string Command { get; set; }
    }
}
