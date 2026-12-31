using Queene.Core.Enums;
using QueeneEngine.Engine.Magics;

namespace Queene.Core.MovesGenerating.Pieces
{
    public sealed class Bishop : Slider
    {
        public override PieceTypeEnum PieceType => PieceTypeEnum.Bishop;
        public const int Value = 330;

        public Bishop(BoardContext bitBoardContext,
            MovesList movesList)
            : base(bitBoardContext, movesList)
        {
        }

        public void GenerateMoves(MoveGenerationTypeEnum generationType)
        {
            GenerateSliderMoves(generationType, MovesContainer.BishopMagics);
        }
    }
}
