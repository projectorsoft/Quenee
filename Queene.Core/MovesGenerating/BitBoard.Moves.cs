using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Pieces;

namespace Queene.Core.MovesGenerating
{
    public partial class BitBoard
    {
        /// <summary>
        /// Moves the pieces of the player on turn and updates everything which depends on their placement.
        /// Side to move and en passant part of the hash are handled by Board.
        /// </summary>
        public void MakeMove(ref ExtendedMove move)
        {
            byte player = _context.Player.Current;
            byte opponent = _context.Player.Oponnent;
            var piecesPlayer = _context.PlayerPieces(player);
            var piecesOpponent = _context.PlayerPieces(opponent);
            var zPieces = _zorbistHash.Pieces;

            var pieceType = move.PieceType;
            byte pieceTypeByte = (byte)pieceType;
            ulong fromMask = 1UL << move.From;
            ulong toMask = 1UL << move.To;

            if (move.MoveType == MoveTypeEnum.Castle)
            {
                MoveCastlingRook(ref move);
                HashCastlingRook(ref move);
            }

            var occupied = _context.OccupiedSquares ^ fromMask;

            piecesPlayer[pieceTypeByte] ^= fromMask;
            _context.Hash ^= zPieces[player][pieceTypeByte][move.From];

            if (move.MoveType == MoveTypeEnum.Promotion)
            {
                byte promoted = (byte)move.PromotedTo;
                piecesPlayer[promoted] |= toMask;
                _context.Hash ^= zPieces[player][promoted][move.To];
                _context.Squares[move.To] = move.PromotedTo;
            }
            else
            {
                piecesPlayer[pieceTypeByte] |= toMask;
                _context.Hash ^= zPieces[player][pieceTypeByte][move.To];
                _context.Squares[move.To] = pieceType;
            }

            if (move.IsPawnDoubleMove())
                _context.EnPassantSquare = _context.Player.Current == Player.White ? (byte)(move.To - 8) : (byte)(move.To + 8);
            else
                _context.EnPassantSquare = null;

            if (move.IsCapture)
            {
                byte capType = (byte)move.Captured;
                byte capSquare = move.CaptureSquare;
                ulong capMask = 1UL << capSquare;

                piecesOpponent[capType] ^= capMask;
                piecesOpponent[(byte)PieceTypeEnum.All] ^= capMask;
                occupied ^= capMask;

                _context.Hash ^= zPieces[opponent][capType][capSquare];
            }

            //covers king moves, rook moves and rooks captured on their initial square
            var rights = _context.CastlingRights;
            var newRights = (byte)(rights & BoardContext.CastlingRightsMasks[move.From] & BoardContext.CastlingRightsMasks[move.To]);

            if (newRights != rights)
            {
                _context.CastlingRights = newRights;
                _context.Hash ^= _zorbistHash.CastlingKeys[rights] ^ _zorbistHash.CastlingKeys[newRights];
            }

            piecesPlayer[(byte)PieceTypeEnum.All] ^= fromMask;
            piecesPlayer[(byte)PieceTypeEnum.All] |= toMask;

            _context.OccupiedSquares = occupied | toMask;
        }

        /// <summary>
        /// Reverts MovePieces, the player who made the move has to be on turn
        /// </summary>
        public void UnmakeMove(ref ExtendedMove move)
        {
            byte player = _context.Player.Current;
            byte opponent = _context.Player.Oponnent;
            var piecesPlayer = _context.PlayerPieces(player);
            var piecesOpponent = _context.PlayerPieces(opponent);

            var pieceType = move.PieceType;
            byte pieceTypeByte = (byte)pieceType;
            ulong fromMask = 1UL << move.From;
            ulong toMask = 1UL << move.To;

            if (move.MoveType == MoveTypeEnum.Castle)
                MoveCastlingRook(ref move);

            _context.EnPassantSquare = move.EnPassanteSquare;
            _context.CastlingRights = move.PreviousCastlingRights;
            _context.Hash = move.PreviousHash;

            piecesPlayer[pieceTypeByte] |= fromMask;
            _context.Squares[move.From] = pieceType;

            if (move.MoveType == MoveTypeEnum.Promotion)
            {
                byte promoted = (byte)move.PromotedTo;
                piecesPlayer[promoted] ^= toMask;
            }
            else
            {
                piecesPlayer[pieceTypeByte] ^= toMask;
            }

            if (move.IsCapture)
            {
                byte capType = (byte)move.Captured;
                byte capSquare = move.CaptureSquare;
                ulong capMask = 1UL << capSquare;

                piecesOpponent[capType] |= capMask;
                piecesOpponent[(byte)PieceTypeEnum.All] |= capMask;

                _context.Squares[capSquare] = move.Captured;
            }

            piecesPlayer[(byte)PieceTypeEnum.All] |= fromMask;
            piecesPlayer[(byte)PieceTypeEnum.All] ^= toMask;

            var occupied = (_context.OccupiedSquares ^ toMask) | fromMask;

            if (move.IsCapture)
                occupied |= 1UL << move.CaptureSquare;

            _context.OccupiedSquares = occupied;
        }

        //its own reverse, used to make and unmake
        private void MoveCastlingRook(ref ExtendedMove move)
        {
            if (move.IsCastleKingSideMove)
            {
                _context.Pieces[BoardContext.Index(_context.Player.Current, PieceTypeEnum.Rook)] ^= 1UL << Rook.KingSideSourceSquare[_context.Player.Current];
                _context.Pieces[BoardContext.Index(_context.Player.Current, PieceTypeEnum.Rook)] ^= 1UL << Rook.KingSideDestinationSquare[_context.Player.Current];
                _context.Pieces[BoardContext.Index(_context.Player.Current, PieceTypeEnum.All)] ^= 1UL << Rook.KingSideSourceSquare[_context.Player.Current];
                _context.Pieces[BoardContext.Index(_context.Player.Current, PieceTypeEnum.All)] ^= 1UL << Rook.KingSideDestinationSquare[_context.Player.Current];
                _context.OccupiedSquares ^= (1UL << Rook.KingSideSourceSquare[_context.Player.Current])
                    | (1UL << Rook.KingSideDestinationSquare[_context.Player.Current]);

                //one of these is empty, which is fine as only occupied squares are read
                _context.Squares[Rook.KingSideSourceSquare[_context.Player.Current]] = PieceTypeEnum.Rook;
                _context.Squares[Rook.KingSideDestinationSquare[_context.Player.Current]] = PieceTypeEnum.Rook;
            }
            else if (move.IsCastleQueenSideMove)
            {
                _context.Pieces[BoardContext.Index(_context.Player.Current, PieceTypeEnum.Rook)] ^= 1UL << Rook.QueenSideSourceSquare[_context.Player.Current];
                _context.Pieces[BoardContext.Index(_context.Player.Current, PieceTypeEnum.Rook)] ^= 1UL << Rook.QueenSideDestinationSquare[_context.Player.Current];
                _context.Pieces[BoardContext.Index(_context.Player.Current, PieceTypeEnum.All)] ^= 1UL << Rook.QueenSideSourceSquare[_context.Player.Current];
                _context.Pieces[BoardContext.Index(_context.Player.Current, PieceTypeEnum.All)] ^= 1UL << Rook.QueenSideDestinationSquare[_context.Player.Current];
                _context.OccupiedSquares ^= (1UL << Rook.QueenSideSourceSquare[_context.Player.Current])
                    | (1UL << Rook.QueenSideDestinationSquare[_context.Player.Current]);

                _context.Squares[Rook.QueenSideSourceSquare[_context.Player.Current]] = PieceTypeEnum.Rook;
                _context.Squares[Rook.QueenSideDestinationSquare[_context.Player.Current]] = PieceTypeEnum.Rook;
            }
        }

        private void HashCastlingRook(ref ExtendedMove move)
        {
            var player = _context.Player.Current;
            var keys = _zorbistHash.Pieces[player][(byte)PieceTypeEnum.Rook];

            _context.Hash ^= move.IsCastleKingSideMove
                ? keys[Rook.KingSideSourceSquare[player]] ^ keys[Rook.KingSideDestinationSquare[player]]
                : keys[Rook.QueenSideSourceSquare[player]] ^ keys[Rook.QueenSideDestinationSquare[player]];
        }
    }
}
