using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Hashing;
using QueeneEngine.Helpers.Bitwise;

namespace Queene.Core.MovesGenerating.Pieces
{
    public abstract class PieceBase
    {
        public abstract PieceTypeEnum PieceType { get; }

        protected readonly BoardContext _bitBoardContext;
        protected readonly MovesList _movesList;
        protected readonly ZorbistHash _zorbistHash;

        public PieceBase(BoardContext bitBoardContext,
            MovesList movesList,
            ZorbistHash zorbistHash)
        {
            _bitBoardContext = bitBoardContext;
            _movesList = movesList;
            _zorbistHash = zorbistHash;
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
            var movesList = _movesList;
            var localFrom = fromSquare;
            var localMoveType = moveType;
            var localPromotion = promotionPieceType;

            while (mask != 0)
            {
                var sq = BitwiseHelper.FastBitScanForward(mask);
                movesList.Add(new Move(localFrom, sq, localMoveType, localPromotion));
                mask &= mask - 1UL;
            }
        }
    }
}
