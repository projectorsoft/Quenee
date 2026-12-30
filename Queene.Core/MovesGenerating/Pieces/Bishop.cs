using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Hashing;
using QueeneEngine.Engine.Magics;

namespace Queene.Core.MovesGenerating.Pieces
{
    public class Bishop : Slider, IPiece
    {
        public override PieceTypeEnum PieceType => PieceTypeEnum.Bishop;
        public const int Value = 350;

        public Bishop(BoardContext bitBoardContext,
            IList<Move> movesList,
            ZorbistHash zorbistHash)
            : base(bitBoardContext, movesList, zorbistHash)
        {
        }

        public void GenerateMoves(MoveGenerationTypeEnum generationType)
        {
            GenerateSliderMoves(generationType, MovesContainer.BishopMagics);
        }
    }
}
