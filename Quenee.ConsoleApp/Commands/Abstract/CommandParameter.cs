namespace Quenee.ConsoleApp.Commands.Abstract
{
    public class CommandParameter<T> : CommandParameterBase
    {
        public override string Name { get; protected set; }

        public CommandParameter(string name, int order, bool required = true, string alias = null,
            string description = null, string valueName = null)
        {
            Name = name;
            Alias = alias;
            Description = description;
            ValueName = valueName;
            Order = order;
            IsRequired = required;
        }
    }
}
