using FluentAssertions;
using Xunit;

namespace Quenee.ConsoleApp.Tests
{
    public class CommandParserTests : CommandTestsBase
    {
        [Theory(DisplayName = "Should bind parameters given by name, alias or position")]
        [InlineData("perft 3", 16, false)]
        [InlineData("perft --ply 3", 16, false)]
        [InlineData("perft -p 3", 16, false)]
        [InlineData("PERFT --PLY 3", 16, false)]
        [InlineData("  perft   -P   3  ", 16, false)]
        [InlineData("perft 3 4", 4, false)]
        [InlineData("perft 3 4 1", 4, true)]
        [InlineData("perft -p 3 -m 2", 2, false)]
        [InlineData("perft -m 2 -p 3", 2, false)]
        [InlineData("perft --ply 3 --max-parallel-operations 2", 2, false)]
        [InlineData("perft --ply 3 --MaxParallelOperations 2", 2, false)]
        [InlineData("perft -p 3 --use-table 1", 16, true)]
        [InlineData("perft -t 1 3 4", 4, true)] //positional values fill what is left
        [InlineData("perft 3 -t 1 4", 4, true)]
        [InlineData("perft 3 4 0 99", 4, false)] //additional values are ignored
        public void ShouldBindParameters(string commandLine, int workers, bool useTable)
        {
            //the default number of workers depends on the machine
            if (workers == 16)
                workers = System.Environment.ProcessorCount;

            var output = Output(commandLine);

            output.Should().Contain($"Running perft using {workers} tasks{(useTable ? " and a transposition table" : "")} ");
            output.Should().Contain("Moves count: 8,902 in");
        }

        [Theory(DisplayName = "Should report invalid parameters")]
        [InlineData("perft", "Parameter Ply is required")]
        [InlineData("perft -m 2", "Parameter Ply is required")]
        [InlineData("perft -p", "Missing value of parameter -p")]
        [InlineData("perft --ply -m 2", "Missing value of parameter --ply")]
        [InlineData("perft -x 3", "Unknown parameter -x")]
        [InlineData("perft --depth 3", "Unknown parameter --depth")]
        [InlineData("perft --ply=3", "Unknown parameter --ply=3")]
        [InlineData("perft -p 3 --ply 4", "Parameter Ply is given more than once")]
        [InlineData("perft -p abc", "Invalid property Ply")]
        [InlineData("perft three", "Invalid property Ply")]
        [InlineData("move e2", "Parameter To is required")]
        [InlineData("position", "Parameter Fen is required")]
        public void ShouldReportInvalidParameters(string commandLine, string message)
        {
            ShouldFail(commandLine, message);
        }

        [Fact(DisplayName = "Should read negative number as a value")]
        public void ShouldReadNegativeNumberAsValue()
        {
            Output("perft -p 3 -m -1").Should().Contain("Moves count: 8,902 in");
        }

        [Theory(DisplayName = "Should ignore empty line and unknown command")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("unknown -p 1")]
        public void ShouldIgnoreLine(string commandLine)
        {
            Execute(commandLine).Should().BeEmpty();
            Game.GetFen().Should().Be(StartFen);
        }
    }
}
