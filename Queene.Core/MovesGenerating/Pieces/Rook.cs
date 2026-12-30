using Queene.Core.Enums;
using Queene.Core.MovesGenerating.Hashing;
using QueeneEngine.Engine.Magics;
using QueeneEngine.Helpers.Bitwise;

namespace Queene.Core.MovesGenerating.Pieces
{
    public sealed class Rook : Slider
    {
        public override PieceTypeEnum PieceType => PieceTypeEnum.Rook;
        public const int Value = 500;

        public static readonly byte[] KingSideSourceSquare = [56, 0];
        public static readonly byte[] QueenSideSourceSquare = [63, 7];
        public static readonly byte[] KingSideDestinationSquare = [58, 2];
        public static readonly byte[] QueenSideDestinationSquare = [60, 4];

        public Rook(BoardContext bitBoardContext,
            MovesList movesList,
            ZorbistHash zorbistHash)
            : base(bitBoardContext, movesList, zorbistHash)
        {
        }

        public void GenerateMoves(MoveGenerationTypeEnum generationType)
        {
            GenerateSliderMoves(generationType, MovesContainer.RookMagics);
        }

        public static bool IsRookOnKingSideInitialPosition(BoardContext bitBoardContext)
        {
            return BitwiseHelper.IsSet(bitBoardContext.Pieces[BoardContext.Index(bitBoardContext.Player.Current, PieceTypeEnum.Rook)], KingSideSourceSquare[bitBoardContext.Player.Current]);
        }

        public static bool IsRookOnQueenSideInitialPosition(BoardContext bitBoardContext)
        {
            return BitwiseHelper.IsSet(bitBoardContext.Pieces[BoardContext.Index(bitBoardContext.Player.Current, PieceTypeEnum.Rook)], QueenSideSourceSquare[bitBoardContext.Player.Current]);
        }
    }
}
