namespace Quenee.ConsoleApp.Commands.Abstract
{
    public abstract class CommandParameterBase
    {
        public abstract string Name { get; protected set; }

        /// <summary>
        /// Short form of the name, used as -alias
        /// </summary>
        public string Alias { get; protected set; }

        public string Description { get; protected set; }

        /// <summary>
        /// Placeholder of the value shown in help
        /// </summary>
        public string ValueName { get; protected set; }

        public int Order { get; protected set; }

        public bool IsRequired { get; protected set; }
    }
}
