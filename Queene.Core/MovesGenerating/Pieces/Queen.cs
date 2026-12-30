using Queene.Core.Enums;
using Queene.Core.MovesGenerating.Hashing;
using QueeneEngine.Engine.Magics;

namespace Queene.Core.MovesGenerating.Pieces
{
    public sealed class Queen : Slider
    {
        public override PieceTypeEnum PieceType => PieceTypeEnum.Queen;
        public const int Value = 900;

        public Queen(BoardContext bitBoardContext,
            MovesList movesList,
            ZorbistHash zorbistHash)
            : base(bitBoardContext, movesList, zorbistHash)
        {
        }

        public void GenerateMoves(MoveGenerationTypeEnum generationType)
        {
            GenerateSliderMoves(generationType, MovesContainer.BishopMagics, MovesContainer.RookMagics);
        }
    }
}
