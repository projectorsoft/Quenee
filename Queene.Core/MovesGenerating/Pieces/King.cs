using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Core.Utils;
using QueeneEngine.Engine.Magics;
using QueeneEngine.Helpers.Bitwise;

namespace Queene.Core.MovesGenerating.Pieces
{
    public class King : PieceBase, IPiece
    {
        public override PieceTypeEnum PieceType => PieceTypeEnum.King;
        public const int Value = 200;

        public byte Square => _bitBoardContext.KingSquare(_bitBoardContext.Player.Current);

        public static readonly byte[] InitialSquare = [59, 3];
        //Contains valid square number for castling as a mask
        private readonly ulong[] _castleKingSideDestinationSquareMasks = [0x200000000000000, 0x2];
        private readonly ulong[] _castleQueenSideDestinationSquareMasks = [0x2000000000000000, 0x20];

        private readonly ulong[] _castleKingSideSquaresLine = [0x600000000000000, 0x6];
        private readonly ulong[] _castleQueenSideOccupancySquaresLine = [0x7000000000000000, 0x70];

        //squares the king passes, none of them can be attacked
        private readonly ulong[] _castleKingSideKingPath = [0x600000000000000, 0x6];
        private readonly ulong[] _castleQueenSideKingPath = [0x3000000000000000, 0x30];

        private const ulong FileA = 0x8080808080808080;
        private const ulong FileH = 0x0101010101010101;

        private readonly byte[] _movesCounter = new byte[2];

        public King(BoardContext bitBoardContext,
            IList<Move> movesList,
            ZorbistHash zorbistHash)
            : base(bitBoardContext, movesList, zorbistHash)
        {
        }

        public void GenerateMoves(MoveGenerationTypeEnum generationType)
        {
            var player = _bitBoardContext.Player.Current;
            var square = Square;
            var targets = MovesContainer.KingMoves[square] & _bitBoardContext.Pieces[_bitBoardContext.Player.Oponnent][(byte)PieceTypeEnum.All];

            //castling out of check is not allowed
            var canCastle = false;

            if (generationType == MoveGenerationTypeEnum.All)
            {
                var quietMoves = MovesContainer.KingMoves[square] & _bitBoardContext.EmptySquares;

                if (_bitBoardContext.Attackers != 0)
                    quietMoves &= ~_bitBoardContext.CheckedSquares;
                else
                    canCastle = _bitBoardContext.CanCastle[player];

                targets |= quietMoves;
            }

            if (targets == 0 && !canCastle)
                return;

            var attacked = NonSliderAttacks();

            if (canCastle)
                GenerateCastlings(player, square, attacked);

            AddKingMoves(targets & ~attacked, square);
        }

        public override void MakeMove(ref ExtendedMove move)
        {
            if (move.MoveType == MoveTypeEnum.Castle)
            {
                MakeUnmakeCastleMove(ref move);

                if (move.IsCastleKingSideMove)
                    _bitBoardContext.SetKingSideCastleAllowance(_bitBoardContext.Player.Current, false);
                else if (move.IsCastleQueenSideMove)
                    _bitBoardContext.SetQueenSideCastleAllowance(_bitBoardContext.Player.Current, false);

                _bitBoardContext.SetCastleAllowance(_bitBoardContext.Player.Current, false);
            }
            //first king move - castling is impossible
            else if (_movesCounter[_bitBoardContext.Player.Current] == 0)
            {
                _bitBoardContext.SetCastleAllowance(_bitBoardContext.Player.Current, false);
            }

            //standard not castling move breaks castling ability
            if (_bitBoardContext.CanCastle[_bitBoardContext.Player.Current])
            {
                move.CastleBreak = true;
                _bitBoardContext.CanCastle[_bitBoardContext.Player.Current] = false;
            }

            _movesCounter[_bitBoardContext.Player.Current]++;

            base.MakeMove(ref move);
        }

        public override void UnmakeMove(ref ExtendedMove move)
        {
            _movesCounter[_bitBoardContext.Player.Current]--;

            if (move.MoveType == MoveTypeEnum.Castle)
            {
                MakeUnmakeCastleMove(ref move);

                if (move.IsCastleKingSideMove)
                    _bitBoardContext.SetKingSideCastleAllowance(_bitBoardContext.Player.Current, true);
                else if (move.IsCastleQueenSideMove)
                    _bitBoardContext.SetQueenSideCastleAllowance(_bitBoardContext.Player.Current, true);

                _bitBoardContext.SetCastleAllowance(_bitBoardContext.Player.Current, true);
            }
            //first king move - castling is again possible
            else if (_movesCounter[_bitBoardContext.Player.Current] == 0) //TODO: case when position read from FEN and king is already somewhere on the board
            {
                _bitBoardContext.SetCastleAllowance(_bitBoardContext.Player.Current, true);
            }

            if (move.CastleBreak)
                _bitBoardContext.CanCastle[_bitBoardContext.Player.Current] = true;

            base.UnmakeMove(ref move);
        }

        private void MakeUnmakeCastleMove(ref ExtendedMove move)
        {
            if (move.IsCastleKingSideMove)
            {
                _bitBoardContext.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.Rook] ^= Powers.powersOfTwo[Rook.KingSideSourceSquare[_bitBoardContext.Player.Current]];
                _bitBoardContext.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.Rook] ^= Powers.powersOfTwo[Rook.KingSideDestinationSquare[_bitBoardContext.Player.Current]];
                _bitBoardContext.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.All] ^= Powers.powersOfTwo[Rook.KingSideSourceSquare[_bitBoardContext.Player.Current]];
                _bitBoardContext.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.All] ^= Powers.powersOfTwo[Rook.KingSideDestinationSquare[_bitBoardContext.Player.Current]];

                _bitBoardContext.Hash ^= _zorbistHash.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.Rook][Rook.KingSideSourceSquare[_bitBoardContext.Player.Current]];
                _bitBoardContext.Hash ^= _zorbistHash.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.Rook][Rook.KingSideDestinationSquare[_bitBoardContext.Player.Current]];

                //one of these is empty, which is fine as only occupied squares are read
                _bitBoardContext.Squares[Rook.KingSideSourceSquare[_bitBoardContext.Player.Current]] = PieceTypeEnum.Rook;
                _bitBoardContext.Squares[Rook.KingSideDestinationSquare[_bitBoardContext.Player.Current]] = PieceTypeEnum.Rook;
            }
            else if (move.IsCastleQueenSideMove)
            {
                _bitBoardContext.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.Rook] ^= Powers.powersOfTwo[Rook.QueenSideSourceSquare[_bitBoardContext.Player.Current]];
                _bitBoardContext.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.Rook] ^= Powers.powersOfTwo[Rook.QueenSideDestinationSquare[_bitBoardContext.Player.Current]];
                _bitBoardContext.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.All] ^= Powers.powersOfTwo[Rook.QueenSideSourceSquare[_bitBoardContext.Player.Current]];
                _bitBoardContext.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.All] ^= Powers.powersOfTwo[Rook.QueenSideDestinationSquare[_bitBoardContext.Player.Current]];

                _bitBoardContext.Hash ^= _zorbistHash.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.Rook][Rook.QueenSideSourceSquare[_bitBoardContext.Player.Current]];
                _bitBoardContext.Hash ^= _zorbistHash.Pieces[_bitBoardContext.Player.Current][(byte)PieceTypeEnum.Rook][Rook.QueenSideDestinationSquare[_bitBoardContext.Player.Current]];

                _bitBoardContext.Squares[Rook.QueenSideSourceSquare[_bitBoardContext.Player.Current]] = PieceTypeEnum.Rook;
                _bitBoardContext.Squares[Rook.QueenSideDestinationSquare[_bitBoardContext.Player.Current]] = PieceTypeEnum.Rook;
            }
        }

        /// <summary>
        /// Generates castling moves if available. Must not be called when the king is in check.
        /// </summary>
        /// <param name="player">Player</param>
        /// <param name="square">King square</param>
        /// <param name="attacked">Squares attacked by enemy pawns, knights and king</param>
        private void GenerateCastlings(byte player, byte square, ulong attacked)
        {
            if (_bitBoardContext.CanCastleKingSide[player] &&
                Rook.IsRookOnKingSideInitialPosition(_bitBoardContext) &&
                !AreCastlingSquaresOccupied(_castleKingSideSquaresLine[player]) &&
                !AreCastlingSquaresUnderAttack(_castleKingSideKingPath[player], attacked))
                AddMoves(_castleKingSideDestinationSquareMasks[player], square, MoveTypeEnum.Castle);

            if (_bitBoardContext.CanCastleQueenSide[player] &&
                Rook.IsRookOnQueenSideInitialPosition(_bitBoardContext) &&
                !AreCastlingSquaresOccupied(_castleQueenSideOccupancySquaresLine[player]) &&
                !AreCastlingSquaresUnderAttack(_castleQueenSideKingPath[player], attacked))
                AddMoves(_castleQueenSideDestinationSquareMasks[player], square, MoveTypeEnum.Castle);
        }

        /// <summary>
        /// Adds king moves to squares which are not attacked by enemy sliders
        /// </summary>
        private void AddKingMoves(ulong targets, byte fromSquare)
        {
            //the king must not block the slider it is moving away from
            var occupied = _bitBoardContext.OccupiedSquares ^ Powers.powersOfTwo[fromSquare];

            for (; targets != 0; targets &= targets - 1)
            {
                var to = BitwiseHelper.FastBitScanForward(targets);

                if (!IsAttackedBySlider(to, occupied))
                    _movesList.Add(new Move(fromSquare, to, MoveTypeEnum.Move));
            }
        }

        /// <summary>
        /// All squares attacked by enemy pawns, knights and king
        /// </summary>
        private ulong NonSliderAttacks()
        {
            var enemy = _bitBoardContext.Pieces[_bitBoardContext.Player.Oponnent];
            var pawns = enemy[(byte)PieceTypeEnum.Pawn];

            //enemy pawns attack in the direction opposite to the current player
            var attacked = _bitBoardContext.Player.Current == Player.White
                ? ((pawns >> 9) & ~FileA) | ((pawns >> 7) & ~FileH)
                : ((pawns << 7) & ~FileA) | ((pawns << 9) & ~FileH);

            for (var knights = enemy[(byte)PieceTypeEnum.Knight]; knights != 0; knights &= knights - 1)
                attacked |= MovesContainer.KnightMoves[BitwiseHelper.FastBitScanForward(knights)];

            for (var king = enemy[(byte)PieceTypeEnum.King]; king != 0; king &= king - 1)
                attacked |= MovesContainer.KingMoves[BitwiseHelper.FastBitScanForward(king)];

            return attacked;
        }

        private bool IsAttackedBySlider(byte square, ulong occupied)
        {
            var rooksAndQueens = _bitBoardContext.OpponentRooksAndQueens;
            var bishopsAndQueens = _bitBoardContext.OpponentBishopsAndQueens;

            //magic lookup is needed only when an enemy slider is on a line with the square
            if ((SquaresBetweenMasksGeneratorHelper.MasksStraightRays[square] & rooksAndQueens) != 0 &&
                (Slider.GetAttacks(occupied, MovesContainer.RookMagics[square]) & rooksAndQueens) != 0)
                return true;

            return (SquaresBetweenMasksGeneratorHelper.MasksDiagonalRays[square] & bishopsAndQueens) != 0 &&
                (Slider.GetAttacks(occupied, MovesContainer.BishopMagics[square]) & bishopsAndQueens) != 0;
        }

        private bool AreCastlingSquaresUnderAttack(ulong kingPath, ulong attacked)
        {
            if ((kingPath & attacked) != 0)
                return true;

            for (; kingPath != 0; kingPath &= kingPath - 1)
            {
                if (IsAttackedBySlider(BitwiseHelper.FastBitScanForward(kingPath), _bitBoardContext.OccupiedSquares))
                    return true;
            }

            return false;
        }

        private bool AreCastlingSquaresOccupied(ulong castlingSquaresMask)
        {
            return (castlingSquaresMask & _bitBoardContext.OccupiedSquares) != 0;
        }
    }
}
