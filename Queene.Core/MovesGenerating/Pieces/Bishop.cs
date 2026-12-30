using Queene.Core.Enums;
using Queene.Core.MovesGenerating.Hashing;
using QueeneEngine.Engine.Magics;

namespace Queene.Core.MovesGenerating.Pieces
{
    public sealed class Bishop : Slider
    {
        public override PieceTypeEnum PieceType => PieceTypeEnum.Bishop;
        public const int Value = 350;

        public Bishop(BoardContext bitBoardContext,
            MovesList movesList,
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
