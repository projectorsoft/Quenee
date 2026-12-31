using Queene.Core.Enums;
using Queene.Core.Models;
using QueeneEngine.Helpers.Bitwise;
using System.Numerics;

namespace Queene.Core.MovesGenerating.Pieces
{
    public abstract class PieceBase
    {
        public abstract PieceTypeEnum PieceType { get; }

        protected readonly BoardContext _bitBoardContext;
        protected readonly MovesList _movesList;

        public PieceBase(BoardContext bitBoardContext,
            MovesList movesList)
        {
            _bitBoardContext = bitBoardContext;
            _movesList = movesList;
        }

        /// <summary>
        /// Squares that resolve a check (blocking or capturing the attacker), all squares when not in check
        /// </summary>
        protected ulong CheckMask()
        {
            return _bitBoardContext.Attackers == 0
                ? ulong.MaxValue
                : _bitBoardContext.CheckedSquares | _bitBoardContext.Attackers;
        }

        /// <summary>
        /// Squares any non king piece is allowed to move to
        /// </summary>
        protected ulong TargetMask(MoveGenerationTypeEnum generationType)
        {
            ulong target = generationType == MoveGenerationTypeEnum.All
                ? ~_bitBoardContext.Pieces[BoardContext.Index(_bitBoardContext.Player.Current, PieceTypeEnum.All)]
                : _bitBoardContext.Pieces[BoardContext.Index(_bitBoardContext.Player.Oponnent, PieceTypeEnum.All)];

            return target & CheckMask();
        }

        protected void AddMoves(ulong mask, byte fromSquare, MoveTypeEnum moveType, PieceTypeEnum promotionPieceType = PieceTypeEnum.Knight)
        {
            if (_movesList.CountOnly)
            {
                _movesList.SetCount(_movesList.Count + BitOperations.PopCount(mask));
                return;
            }

            var buffer = _movesList.Buffer;
            var count = _movesList.Count;

            for (; mask != 0; mask &= mask - 1UL)
                buffer[count++] = new Move(fromSquare, BitwiseHelper.FastBitScanForward(mask), moveType, promotionPieceType);

            _movesList.SetCount(count);
        }
    }
}
