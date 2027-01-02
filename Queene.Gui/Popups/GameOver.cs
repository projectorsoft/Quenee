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
            GameStatus.Repetition => "Draw by repetition. The same position has occurred three times.",
            GameStatus.FiftyMoves => "Draw by the fifty-move rule.",
            GameStatus.InsufficientMaterial => "Draw. Neither side has enough pieces to mate.",
            _ => null
        };
    }
}
