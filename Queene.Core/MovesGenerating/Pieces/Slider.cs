using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Magics;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Core.Utils;
using QueeneEngine.Helpers.Bitwise;

namespace Queene.Core.MovesGenerating.Pieces
{
    public abstract class Slider : PieceBase
    {
        public Slider(BoardContext bitBoardContext,
            IList<Move> movesList,
            ZorbistHash zorbistHash)
            : base(bitBoardContext, movesList, zorbistHash)
        {
        }

        /// <summary>
        /// Generates moves for every piece of this type. Queen passes both magic tables.
        /// </summary>
        protected void GenerateSliderMoves(MoveGenerationTypeEnum generationType, MagicResult[] magics, MagicResult[] secondMagics = null)
        {
            var player = _bitBoardContext.Player.Current;
            var pieces = _bitBoardContext.Pieces[player][(byte)PieceType];

            if (pieces == 0)
                return;

            var occupied = _bitBoardContext.OccupiedSquares;
            var target = TargetMask(generationType);
            var pinnedSquares = _bitBoardContext.PinnedSquares;
            var linesThroughKing = SquaresBetweenMasksGeneratorHelper.MasksLineThroughSquares[_bitBoardContext.KingSquare(player)];

            for (; pieces != 0; pieces &= pieces - 1)
            {
                var square = BitwiseHelper.FastBitScanForward(pieces);
                var attacks = GetAttacks(occupied, magics[square]);

                if (secondMagics != null)
                    attacks |= GetAttacks(occupied, secondMagics[square]);

                var moves = attacks & target;

                //pinned piece can only move along the line it is pinned on
                if ((pinnedSquares & Powers.powersOfTwo[square]) != 0)
                    moves &= linesThroughKing[square];

                if (moves != 0)
                    AddMoves(moves, square, MoveTypeEnum.Move);
            }
        }

        public static ulong GetAttacks(ulong occupied, MagicResult magic)
        {
            occupied &= magic.Mask;
            occupied *= magic.Magic;
            occupied >>= magic.Shift;
            return magic.Attacks[occupied];
        }

        public static ulong GetXRayAttacks(ulong occcupied, ulong blockers, MagicResult magic)
        {
            ulong attacks = GetAttacks(occcupied, magic);
            blockers &= attacks;
            return attacks ^ GetAttacks(occcupied ^ blockers, magic);
        }
    }
}
