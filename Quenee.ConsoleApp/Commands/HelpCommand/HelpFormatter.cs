using Quenee.ConsoleApp.Commands.Abstract;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Quenee.ConsoleApp.Commands.HelpCommand
{
    public static class HelpFormatter
    {
        public static string Format(ICommandInfo command)
        {
            var options = command.Params
                .OrderBy(x => x.Order)
                .Select(x => (Names: $"-{x.Alias}, --{ToLongName(x.Name)} <{x.ValueName}>",
                    Description: x.IsRequired ? $"{x.Description} (required)" : x.Description))
                .ToList();

            options.Add(("-h, --help", "Show this help message and exit"));

            //descriptions start in one column
            var width = options.Max(x => x.Names.Length);

            var help = new StringBuilder()
                .AppendLine($"Usage: {command.Name} [OPTIONS]")
                .AppendLine("Description:")
                .AppendLine($"  {command.Description}")
                .AppendLine("Options:");

            foreach (var (names, description) in options)
                help.AppendLine($"  {names.PadRight(width)}   {description}");

            return help.ToString();
        }

        //MaxParallelOperations => max-parallel-operations
        private static string ToLongName(string name) =>
            Regex.Replace(name, "(?<!^)(?=[A-Z])", "-").ToLowerInvariant();
    }
}
