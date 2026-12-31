using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.Utils;
using QueeneEngine.Engine.Magics;
using QueeneEngine.Helpers.Bitwise;
using System.Numerics;

namespace Queene.Core.MovesGenerating.Pieces
{
    public sealed class Pawn : PieceBase
    {
        public override PieceTypeEnum PieceType => PieceTypeEnum.Pawn;
        public const int Value = 100;

        //a pawn can only reach its own last rank, so both can be checked at once
        private const ulong PromotionRanks = BoardConsts.RANK_1_FULL_STATE | BoardConsts.RANK_8_FULL_STATE;
        private const ulong FileA = 0x8080808080808080;
        private const ulong FileH = 0x0101010101010101;

        public Pawn(BoardContext bitBoardContext,
            MovesList movesList)
            : base(bitBoardContext, movesList)
        {
        }

        public void GenerateMoves(MoveGenerationTypeEnum generationType)
        {
            GenerateEnPassant();

            var player = _bitBoardContext.Player.Current;
            var pawns = _bitBoardContext.Pieces[BoardContext.Index(player, PieceTypeEnum.Pawn)];

            if (pawns == 0)
                return;

            var pinnedSquares = _bitBoardContext.PinnedSquares;
            var checkMask = CheckMask();

            GeneratePawnMoves(generationType, pawns & ~pinnedSquares, checkMask);

            var pinnedPawns = pawns & pinnedSquares;
            if (pinnedPawns == 0)
                return;

            var linesThroughKing = SquaresBetweenMasksGeneratorHelper.MasksLineThroughSquares[_bitBoardContext.KingSquare(player)];

            //each pinned pawn has its own line it can move along, so they are processed one by one
            for (; pinnedPawns != 0; pinnedPawns &= pinnedPawns - 1)
            {
                var square = BitwiseHelper.FastBitScanForward(pinnedPawns);
                GeneratePawnMoves(generationType, 1UL << square, checkMask & linesThroughKing[square]);
            }
        }

        /// <summary>
        /// Generates pushes and captures of all given pawns at once by shifting the whole bitboard.
        /// White moves towards higher squares and h file has the lowest bit of each rank.
        /// </summary>
        /// <param name="generationType">Which moves to generate</param>
        /// <param name="pawns">Pawns of the current player</param>
        /// <param name="targetMask">Squares the pawns are allowed to move to</param>
        private void GeneratePawnMoves(MoveGenerationTypeEnum generationType, ulong pawns, ulong targetMask)
        {
            var isWhite = _bitBoardContext.Player.Current == Player.White;
            var empty = _bitBoardContext.EmptySquares;
            var enemies = _bitBoardContext.Pieces[BoardContext.Index(_bitBoardContext.Player.Oponnent, PieceTypeEnum.All)] & targetMask;

            if (generationType == MoveGenerationTypeEnum.All)
            {
                //target mask is applied after the double push, which only needs the first square to be empty
                if (isWhite)
                {
                    var single = (pawns << 8) & empty;
                    var twice = ((single & BoardConsts.RANK_3_FULL_STATE) << 8) & empty;

                    AddPawnMoves(single & targetMask, 8);
                    AddPawnMoves(twice & targetMask, 16);
                }
                else
                {
                    var single = (pawns >> 8) & empty;
                    var twice = ((single & BoardConsts.RANK_6_FULL_STATE) >> 8) & empty;

                    AddPawnMoves(single & targetMask, -8);
                    AddPawnMoves(twice & targetMask, -16);
                }
            }

            //captures which wrapped around to the other side of the board are removed with the file masks
            if (isWhite)
            {
                AddPawnMoves((pawns << 7) & ~FileA & enemies, 7);
                AddPawnMoves((pawns << 9) & ~FileH & enemies, 9);
            }
            else
            {
                AddPawnMoves((pawns >> 9) & ~FileA & enemies, -9);
                AddPawnMoves((pawns >> 7) & ~FileH & enemies, -7);
            }
        }

        /// <param name="targets">Destination squares</param>
        /// <param name="offset">Difference between destination and source square</param>
        private void AddPawnMoves(ulong targets, int offset)
        {
            if (_movesList.CountOnly)
            {
                //a move to the last rank is counted once for each of the four promotion pieces
                var moves = BitOperations.PopCount(targets) + 3 * BitOperations.PopCount(targets & PromotionRanks);
                _movesList.SetCount(_movesList.Count + moves);
                return;
            }

            var buffer = _movesList.Buffer;
            var count = _movesList.Count;

            for (; targets != 0; targets &= targets - 1)
            {
                var to = BitwiseHelper.FastBitScanForward(targets);
                var from = (byte)(to - offset);

                if ((PromotionRanks & (1UL << to)) == 0)
                {
                    buffer[count++] = new Move(from, to, MoveTypeEnum.Move);
                    continue;
                }

                buffer[count++] = new Move(from, to, MoveTypeEnum.Promotion, PieceTypeEnum.Knight);
                buffer[count++] = new Move(from, to, MoveTypeEnum.Promotion, PieceTypeEnum.Bishop);
                buffer[count++] = new Move(from, to, MoveTypeEnum.Promotion, PieceTypeEnum.Rook);
                buffer[count++] = new Move(from, to, MoveTypeEnum.Promotion, PieceTypeEnum.Queen);
            }

            _movesList.SetCount(count);
        }

        private void GenerateEnPassant()
        {
            var enpOpt = _bitBoardContext.EnPassantSquare;
            if (!enpOpt.HasValue)
                return;

            var enp = enpOpt.Value;
            var player = _bitBoardContext.Player.Current;
            var isWhite = player == Player.White;

            //our pawns attack the en passant square from the squares an enemy pawn standing there would attack
            var fromMask = isWhite ? MovesContainer.PawnBlackCaptures[enp] : MovesContainer.PawnWhiteCaptures[enp];
            var capturers = fromMask & _bitBoardContext.Pieces[BoardContext.Index(player, PieceTypeEnum.Pawn)];

            if (capturers == 0)
                return;

            var capturedSquare = isWhite ? enp - 8 : enp + 8;
            var attackers = _bitBoardContext.Attackers;

            //when in check the move has to block it or capture the checking pawn
            if (attackers != 0
                && (_bitBoardContext.CheckedSquares & (1UL << enp)) == 0
                && (attackers & (1UL << capturedSquare)) == 0)
                return;

            var kingSquare = _bitBoardContext.KingSquare(player);
            //occupancy after the capture, without the capturing pawn
            var occupied = (_bitBoardContext.OccupiedSquares ^ (1UL << capturedSquare)) | (1UL << enp);

            for (; capturers != 0; capturers &= capturers - 1)
            {
                var from = BitwiseHelper.FastBitScanForward(capturers);

                if (!IsKingAttackedBySlider(kingSquare, occupied ^ (1UL << from)))
                    _movesList.Add(new Move(from, enp, MoveTypeEnum.EnPassante));
            }
        }

        private bool IsKingAttackedBySlider(byte kingSquare, ulong occupied)
        {
            var rooksAndQueens = _bitBoardContext.OpponentRooksAndQueens;
            var bishopsAndQueens = _bitBoardContext.OpponentBishopsAndQueens;

            //magic lookup is needed only when an enemy slider is on a line with the king
            if ((SquaresBetweenMasksGeneratorHelper.MasksStraightRays[kingSquare] & rooksAndQueens) != 0 &&
                (Slider.GetAttacks(occupied, MovesContainer.RookMagics[kingSquare]) & rooksAndQueens) != 0)
                return true;

            return (SquaresBetweenMasksGeneratorHelper.MasksDiagonalRays[kingSquare] & bishopsAndQueens) != 0 &&
                (Slider.GetAttacks(occupied, MovesContainer.BishopMagics[kingSquare]) & bishopsAndQueens) != 0;
        }
    }
}
