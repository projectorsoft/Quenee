using Microsoft.Extensions.Logging;
using Queene.Core;
using Quenee.ConsoleApp.Commands.Abstract;
using System;
using System.Collections.Generic;
using System.Text;

namespace Quenee.ConsoleApp.Commands.PrintBoardCommand
{
    public class PrintBoardCommand : ICommand<PrintBoardCommandRequest, PrintBoardCommandResponse>
    {
        private const string Line = "  +---+---+---+---+---+---+---+---+";

        public string Name => "print";

        public string Description => "Prints the board and its FEN.";

        public List<CommandParameterBase> Params => [];

        private readonly IQueeneGame _game;
        private readonly ILogger<PrintBoardCommand> _logger;

        public PrintBoardCommand(IQueeneGame game,
            ILogger<PrintBoardCommand> logger)
        {
            _game = game;
            _logger = logger;
        }

        public PrintBoardCommandResponse Execute(PrintBoardCommandRequest request)
        {
            var fen = _game.GetFen();

            _logger.Log(LogLevel.Information, $"{Environment.NewLine}{DrawBoard(fen)}{Environment.NewLine}Fen: {fen}\r\n\r\n");

            return new PrintBoardCommandResponse();
        }

        /// <summary>
        /// Draws the pieces section of fen, white pieces are upper case and white is at the bottom
        /// </summary>
        private static string DrawBoard(string fen)
        {
            var board = new StringBuilder().AppendLine(Line);
            var rank = 8;

            //fen lists ranks from the eighth to the first one, each from file a to h
            foreach (var squares in fen.Split(' ')[0].Split('/'))
            {
                board.Append(rank--).Append(" |");

                foreach (var symbol in squares)
                {
                    //a digit is a number of empty squares
                    var count = char.IsDigit(symbol) ? symbol - '0' : 1;
                    var piece = char.IsDigit(symbol) ? ' ' : symbol;

                    for (int i = 0; i < count; i++)
                        board.Append(' ').Append(piece).Append(" |");
                }

                board.AppendLine().AppendLine(Line);
            }

            return board.AppendLine("    a   b   c   d   e   f   g   h").ToString();
        }
    }
}
