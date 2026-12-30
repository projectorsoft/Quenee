using Queene.Core.Enums;
using QueeneEngine.Engine.Magics;

namespace Queene.Core.MovesGenerating.Pieces
{
    public sealed class Queen : Slider
    {
        public override PieceTypeEnum PieceType => PieceTypeEnum.Queen;
        public const int Value = 900;

        public Queen(BoardContext bitBoardContext,
            MovesList movesList)
            : base(bitBoardContext, movesList)
        {
        }

        public void GenerateMoves(MoveGenerationTypeEnum generationType)
        {
            GenerateSliderMoves(generationType, MovesContainer.BishopMagics, MovesContainer.RookMagics);
        }
    }
}
