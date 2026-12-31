using Microsoft.Extensions.DependencyInjection;
using Quenee.ConsoleApp.Commands.Abstract;
using Quenee.ConsoleApp.Commands.Exceptions;
using Quenee.ConsoleApp.Commands.HelpCommand;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Quenee.ConsoleApp.Commands
{
    public class CommandParser
    {
        private readonly IServiceProvider _serviceProvider;

        public CommandParser(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public void Execute(string commandLine)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(commandLine))
                    return;

                var args = SplitCommand(commandLine.Trim(' '));

                var command = CommandRegistry.Create(_serviceProvider)
                    .Find(x => x.Name.Equals(args[0], StringComparison.InvariantCultureIgnoreCase));

                if (command == null)
                    return;

                //help of the command is shown instead of executing it
                if (args.Skip(1).Any(IsHelp))
                {
                    ActivatorUtilities.CreateInstance<HelpCommand.HelpCommand>(_serviceProvider)
                        .Execute(new HelpCommandRequest { Command = command.Name });
                    return;
                }

                var type = command.GetType();
                var requestType = type.GetInterfaces()
                    .First(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommand<,>))
                    .GenericTypeArguments[0];
                var requestInstance = Activator.CreateInstance(requestType);

                BindParameters(command.Params, requestType.GetProperties().ToList(), requestInstance, args.Skip(1).ToArray());

                var executeMethod = type.GetMethod(nameof(ICommand<,>.Execute), [requestType]);
                executeMethod.Invoke(command, [requestInstance]);
            }
            catch (Exception ex)
            {
                throw new CommandParserException(ex);
            }
        }

        /// <summary>
        /// Sets request properties from arguments given by name (--ply 5, -p 5) or by position (5).
        /// Positional arguments fill, in order, the parameters which were not given by name.
        /// </summary>
        private static void BindParameters(List<CommandParameterBase> parameters,
            List<PropertyInfo> requestProperties,
            object request,
            string[] args)
        {
            var values = new Dictionary<CommandParameterBase, string>();
            var positional = new Queue<string>();

            for (int i = 0; i < args.Length; i++)
            {
                if (!IsParameterName(args[i]))
                {
                    positional.Enqueue(args[i]);
                    continue;
                }

                var param = FindParameter(parameters, args[i]);

                if (i + 1 >= args.Length || IsParameterName(args[i + 1]))
                    throw new CommandParserException(new ArgumentException($"Missing value of parameter {args[i]} \r\n"));

                if (!values.TryAdd(param, args[++i]))
                    throw new CommandParserException(new ArgumentException($"Parameter {param.Name} is given more than once \r\n"));
            }

            foreach (var param in parameters.OrderBy(x => x.Order))
            {
                if (!values.TryGetValue(param, out var value) && !positional.TryDequeue(out value))
                {
                    if (param.IsRequired)
                        throw new CommandParserException(new ArgumentException($"Parameter {param.Name} is required \r\n\r\n"));

                    continue;
                }

                var property = requestProperties.First(x => x.Name.Equals(param.Name, StringComparison.InvariantCultureIgnoreCase));

                SetValue(property, request, value);
            }
        }

        private static bool IsHelp(string arg) =>
            arg.Equals("-h", StringComparison.OrdinalIgnoreCase) || arg.Equals("--help", StringComparison.OrdinalIgnoreCase);

        //a dash followed by a letter, so that negative numbers and "-" are values
        private static bool IsParameterName(string arg) =>
            arg.StartsWith("--", StringComparison.Ordinal) || (arg.Length > 1 && arg[0] == '-' && char.IsLetter(arg[1]));

        /// <summary>
        /// Long names ignore case and dashes, so --max-parallel-operations matches MaxParallelOperations
        /// </summary>
        private static CommandParameterBase FindParameter(List<CommandParameterBase> parameters, string arg)
        {
            var param = arg.StartsWith("--", StringComparison.Ordinal)
                ? parameters.FirstOrDefault(x => x.Name.Equals(arg[2..].Replace("-", "", StringComparison.Ordinal), StringComparison.InvariantCultureIgnoreCase))
                : parameters.FirstOrDefault(x => arg[1..].Equals(x.Alias, StringComparison.InvariantCultureIgnoreCase));

            return param ?? throw new CommandParserException(new ArgumentException($"Unknown parameter {arg} \r\n"));
        }

        private static void SetValue(PropertyInfo property, object request, string value)
        {
            if (property.PropertyType == typeof(int))
            {
                if (!int.TryParse(value, out var number))
                    throw new CommandParserException(new ArgumentException($"Invalid property {property.Name} \r\n"));

                property.SetValue(request, number);
            }
            else if (property.PropertyType == typeof(string))
                property.SetValue(request, value.Trim('\''));
        }

        private static string[] SplitCommand(string commandLine)
        {
            string pattern = @"'((?:\\'|[^'])*)'|(\S+)";
            var matches = Regex.Matches(commandLine, pattern);

            var tokens = new List<string>();

            foreach (Match m in matches)
            {
                if (m.Groups[1].Success)
                {
                    string inside = m.Groups[1].Value;

                    inside = inside.Replace("\\'", "'");
                    tokens.Add(inside);
                }
                else
                    tokens.Add(m.Groups[2].Value);
            }

            return tokens.ToArray();
        }
    }
}
