using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Queene.Core;
using Quenee.ConsoleApp.Commands;
using Quenee.ConsoleApp.Commands.Exceptions;
using System;
using System.Collections.Concurrent;
using System.Linq;
using Xunit;

//move generation tables are static, so the tests run one by one
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Quenee.ConsoleApp.Tests
{
    /// <summary>
    /// Runs command lines the way Program does, with the real services and a logger which keeps the messages
    /// </summary>
    public abstract class CommandTestsBase : IDisposable
    {
        protected const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        private readonly ServiceProvider _provider;
        private readonly IServiceScope _scope;
        private readonly CommandParser _parser;
        private readonly MessageLog _log = new();

        protected IQueeneGame Game { get; }

        protected CommandTestsBase()
        {
            var services = new ServiceCollection();
            QueeneIocModule.RegisterServices(services);
            services.AddLogging(builder => builder.AddProvider(_log));

            _provider = services.BuildServiceProvider(true);
            _scope = _provider.CreateScope();
            _parser = new CommandParser(_scope.ServiceProvider);

            Game = _scope.ServiceProvider.GetRequiredService<IQueeneGame>();
            Game.NewGame();
        }

        /// <returns>Messages logged by the command</returns>
        protected string[] Execute(string commandLine)
        {
            _log.Messages.Clear();
            _parser.Execute(commandLine);

            return _log.Messages.ToArray();
        }

        /// <returns>Everything logged by the command as one text</returns>
        protected string Output(string commandLine) => string.Join(Environment.NewLine, Execute(commandLine));

        protected void ShouldFail(string commandLine, string message)
        {
            Action act = () => Execute(commandLine);

            //the message Program prints
            act.Should().Throw<CommandParserException>()
                .Which.InnerException.InnerException.Message.Trim().Should().Be(message);
        }

        public void Dispose()
        {
            _scope.Dispose();
            _provider.Dispose();
        }

        private sealed class MessageLog : ILoggerProvider, ILogger
        {
            public ConcurrentQueue<string> Messages { get; } = new();

            public ILogger CreateLogger(string categoryName) => this;

            public IDisposable BeginScope<TState>(TState state) => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter) =>
                Messages.Enqueue(formatter(state, exception));

            public void Dispose()
            {
            }
        }
    }
}
