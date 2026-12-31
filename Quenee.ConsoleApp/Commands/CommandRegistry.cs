using Microsoft.Extensions.DependencyInjection;
using Quenee.ConsoleApp.Commands.Abstract;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Quenee.ConsoleApp.Commands
{
    public static class CommandRegistry
    {
        /// <summary>
        /// Creates every command of the application, ordered by name
        /// </summary>
        public static List<ICommandInfo> Create(IServiceProvider serviceProvider) =>
            Assembly.GetExecutingAssembly()
                .GetTypes()
                .Where(x => x.IsClass && x.IsPublic && !x.IsAbstract && typeof(ICommandInfo).IsAssignableFrom(x))
                .Select(x => (ICommandInfo)ActivatorUtilities.CreateInstance(serviceProvider, x))
                .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
    }
}
