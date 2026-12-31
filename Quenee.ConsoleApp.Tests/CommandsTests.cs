using FluentAssertions;
using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Quenee.ConsoleApp.Tests
{
    public class CommandsTests : CommandTestsBase
    {
        private const string MateInOne = "6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1";
        private const string AfterE4 = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1";

        [Theory(DisplayName = "Should set up position")]
        [InlineData("position '" + MateInOne + "'")]
        [InlineData("position --fen '" + MateInOne + "'")]
        [InlineData("position -f '" + MateInOne + "'")]
        public void ShouldSetPosition(string commandLine)
        {
            Execute(commandLine);

            Game.GetFen().Should().Be(MateInOne);
        }

        [Fact(DisplayName = "Should report invalid fen")]
        public void ShouldReportInvalidFen()
        {
            ShouldFail("position 'abc w - -'", "Invalid pieces section");
        }

        [Theory(DisplayName = "Should make move")]
        [InlineData("move e2 e4")]
        [InlineData("Move E2 E4")]
        [InlineData("move -f e2 -t e4")]
        [InlineData("move --to e4 --from e2")]
        [InlineData("move -t e4 e2")]
        public void ShouldMakeMove(string commandLine)
        {
            Output(commandLine).Should().Contain("Move done");

            Game.GetFen().Should().Be(AfterE4);
        }

        [Theory(DisplayName = "Should not make illegal move")]
        [InlineData("move e2 e5")]
        [InlineData("move e7 e5")]
        [InlineData("move z9 e4")]
        public void ShouldNotMakeIllegalMove(string commandLine)
        {
            Execute(commandLine).Should().BeEmpty();
            Game.GetFen().Should().Be(StartFen);
        }

        [Fact(DisplayName = "Should undo moves in reverse order")]
        public void ShouldUndoMoves()
        {
            Execute("move e2 e4");
            Execute("move e7 e5");

            Output("undo").Should().Contain("Move undone");
            Game.GetFen().Should().Be(AfterE4);

            Execute("Undo");
            Game.GetFen().Should().Be(StartFen);

            Execute("undo").Should().BeEmpty();
        }

        [Fact(DisplayName = "Should print board with fen below")]
        public void ShouldPrintBoard()
        {
            Execute("move e2 e4");

            var lines = Output("print").Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

            lines.Should().HaveCount(19);
            lines[0].Should().Be("  +---+---+---+---+---+---+---+---+");
            lines[1].Should().Be("8 | r | n | b | q | k | b | n | r |");
            lines[5].Should().Be("6 |   |   |   |   |   |   |   |   |");
            lines[9].Should().Be("4 |   |   |   |   | P |   |   |   |");
            lines[13].Should().Be("2 | P | P | P | P |   | P | P | P |");
            lines[15].Should().Be("1 | R | N | B | Q | K | B | N | R |");
            lines[17].Should().Be("    a   b   c   d   e   f   g   h");
            lines[18].Should().Be($"Fen: {AfterE4}");
        }

        [Theory(DisplayName = "Should print perft counts with commas in every culture")]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        [InlineData("pl-PL")]
        public void ShouldPrintPerftCounts(string culture)
        {
            var previous = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            try
            {
                var output = Output("perft 4");

                output.Should().Contain("Moves count: 197,281 in");
                output.Should().Contain("E2-E4: 13,160 ");
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Theory(DisplayName = "Should find mate")]
        [InlineData("search 3")]
        [InlineData("search --ply 3")]
        [InlineData("search -p 3")]
        public void ShouldSearch(string commandLine)
        {
            Execute($"position '{MateInOne}'");

            var output = Output(commandLine);

            output.Should().Contain("A1-A8: 999999 -> ");
            output.Should().Contain("Best move: A1A8");
            output.Should().MatchRegex(@"Moves count: [\d,]+ in \d+ ms");
            Game.GetFen().Should().Be(MateInOne);
        }

        [Theory(DisplayName = "Should report that there is no legal move")]
        [InlineData("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1", "checkmate")]
        [InlineData("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1", "stalemate")]
        public void ShouldReportNoLegalMoves(string fen, string reason)
        {
            Execute($"position '{fen}'");

            Output("search 3").Should().Contain($"No legal moves: {reason}").And.NotContain("Best move");
        }

        [Theory(DisplayName = "Should require depth of at least one")]
        [InlineData("search 0")]
        [InlineData("search -p 0")]
        [InlineData("search -p -2")]
        public void ShouldRequirePositiveDepth(string commandLine)
        {
            Output(commandLine).Trim().Should().Be("Depth must be at least 1");
        }

        [Theory(DisplayName = "Should turn off transposition table of search")]
        [InlineData("search 7 0")]
        [InlineData("search -p 7 -t 0")]
        [InlineData("search --ply 7 --use-table 0")]
        public void ShouldSearchWithoutTable(string commandLine)
        {
            //king and pawn endings repeat a lot, so the table saves many positions
            Execute("position '4k3/8/8/8/8/8/4P3/4K3 w - - 0 1'");

            var withTable = MovesCount(Output("search 7"));
            var output = Output(commandLine);

            output.Should().Contain("Searching for the best move without a transposition table...");
            MovesCount(output).Should().BeGreaterThan(withTable);
        }

        private static long MovesCount(string output) =>
            long.Parse(Regex.Match(output, @"Moves count: ([\d,]+)").Groups[1].Value, NumberStyles.AllowThousands, CultureInfo.InvariantCulture);


        [InlineData("search 1", "Moves count: 20 in ")] //no captures after any first move
        [InlineData("search 4", @"Moves count: \d{1,3}(,\d{3})+ in ")]
        public void ShouldPrintMovesCount(string commandLine, string expected)
        {
            Output(commandLine).Should().MatchRegex(expected);
        }

        [Fact(DisplayName = "Should search one half move")]
        public void ShouldSearchOneHalfMove()
        {
            Output("search 1").Should().Contain("Best move: ");
        }

        [Fact(DisplayName = "Should show help of every command")]
        public void ShouldPrintHelpOfAllCommands()
        {
            Execute("help")
                .Select(message => message.Split(Environment.NewLine)[0])
                .Should().Equal(new[] { "help", "move", "perft", "position", "print", "search", "undo" }
                    .Select(name => $"Usage: {name} [OPTIONS]"));
        }

        [Theory(DisplayName = "Should show help of one command instead of executing it")]
        [InlineData("help perft")]
        [InlineData("help --command PERFT")]
        [InlineData("help -c perft")]
        [InlineData("perft -h")]
        [InlineData("perft --help")]
        [InlineData("perft -p 3 -H")]
        [InlineData("perft -x --help")]
        public void ShouldPrintHelpOfCommand(string commandLine)
        {
            var expected = string.Join(Environment.NewLine,
                "Usage: perft [OPTIONS]",
                "Description:",
                "  Counts the positions reachable in the given number of half moves.",
                "Options:",
                "  -p, --ply <DEPTH>                       Number of half moves to count (required)",
                "  -m, --max-parallel-operations <COUNT>   Number of parallel tasks (default: number of processors)",
                "  -t, --use-table <0|1>                   1 to use a transposition table (default: 0)",
                "  -h, --help                              Show this help message and exit");

            Execute(commandLine).Should().ContainSingle().Which.TrimEnd().Should().Be(expected);
        }

        [Fact(DisplayName = "Should not execute command when its help is requested")]
        public void ShouldNotExecuteCommand()
        {
            Output("move e2 e4 -h").Should().StartWith("Usage: move [OPTIONS]");
            Game.GetFen().Should().Be(StartFen);
        }

        [Fact(DisplayName = "Should report unknown command in help")]
        public void ShouldReportUnknownCommand()
        {
            Output("help abc").Trim().Should().Be("Unknown command abc");
        }
    }
}
