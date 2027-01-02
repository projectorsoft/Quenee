using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;

namespace Queene.Core
{
    public interface IQueeneGame
    {
        BoardContext Context { get; }
        
        void NewGame();
        void SetupPosition(string fen);
        Move[] GenerateMoves(MoveGenerationTypeEnum generationType = MoveGenerationTypeEnum.All);
        ExtendedMove MakeMove(Move move);
        bool UnmakeMove();
        string GetFen();
        Board CloneBoard();
        /// <summary>
        /// How many times the position has been on the board before
        /// </summary>
        int CountRepetitions();
        /// <summary>
        /// Fifty moves of both players without a capture or a pawn move
        /// </summary>
        bool IsFiftyMoveRule();
        /// <summary>
        /// Neither player has enough pieces to mate
        /// </summary>
        bool IsInsufficientMaterial();
    }
}
