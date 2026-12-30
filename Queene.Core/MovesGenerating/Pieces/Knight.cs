using Queene.Core.Enums;
using QueeneEngine.Engine.Magics;
using QueeneEngine.Helpers.Bitwise;

namespace Queene.Core.MovesGenerating.Pieces
{
    public sealed class Knight : PieceBase
    {
        public override PieceTypeEnum PieceType => PieceTypeEnum.Knight;
        public const int Value = 300;

        public Knight(BoardContext bitBoardContext,
            MovesList movesList)
            : base(bitBoardContext, movesList)
        {
        }

        public void GenerateMoves(MoveGenerationTypeEnum generationType)
        {
            var target = TargetMask(generationType);

            //pinned knight can never move
            var knights = _bitBoardContext.Pieces[BoardContext.Index(_bitBoardContext.Player.Current, (PieceTypeEnum)(byte)PieceType)] & ~_bitBoardContext.PinnedSquares;

            for (; knights != 0; knights &= knights - 1)
            {
                var square = BitwiseHelper.FastBitScanForward(knights);
                var moves = MovesContainer.KnightMoves[square] & target;
                if (moves != 0)
                    AddMoves(moves, square, MoveTypeEnum.Move);
            }
        }
    }
}
