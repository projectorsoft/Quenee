using System.Collections.Generic;

namespace Quenee.ConsoleApp.Commands.Abstract
{
    /// <summary>
    /// What is known about a command without executing it
    /// </summary>
    public interface ICommandInfo
    {
        string Name { get; }
        string Description { get; }
        List<CommandParameterBase> Params { get; }
    }
}
