using Queene.Gui.Session;

namespace Queene.Gui.Popups
{
    public static class GameOver
    {
        /// <returns>How the game has ended, null while it goes on</returns>
        public static string Message(GameStatus status, bool isWhiteToMove) => status switch
        {
            //the side to move has lost
            GameStatus.Checkmate => $"Checkmate. {(isWhiteToMove ? "Black" : "White")} wins.",
            GameStatus.Stalemate => "Stalemate. The game is a draw.",
            _ => null
        };
    }
}
