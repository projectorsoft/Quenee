using Quenee.ConsoleApp.Commands.Abstract;

namespace Quenee.ConsoleApp.Commands.SearchCommand
{
    public class SearchCommandRequest : CommandRequestBase
    {
        public int Ply {  get; set; }

        //0 to search without a transposition table
        public int UseTable { get; set; } = 1;
    }
}
