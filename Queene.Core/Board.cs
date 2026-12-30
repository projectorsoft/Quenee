using Queene.Core.Consts;
using Queene.Core.Converters;
using Queene.Core.Enums;
using Queene.Core.Fen;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Core.MovesGenerating.Pieces;
using System;
using System.Numerics;

namespace Queene.Core
{
    public class Board
    {
        private readonly IList<Move> _movesList = new MovesList();
        private readonly BitBoard _bitBoard;
        private readonly IPiece[] _pieces;
        private readonly ZorbistHash _zorbistHash;

        public BoardContext BoardContext => _bitBoard.Context;

        public Board(IBitBoardContextConverter bitBoardContextConverter,
            ZorbistHash zorbistHash)
        {
            _zorbistHash = zorbistHash;
            _bitBoard = new BitBoard(bitBoardContextConverter, zorbistHash);

            _pieces = new IPiece[6];
            _pieces[(byte)PieceTypeEnum.Pawn] = new Pawn(_bitBoard.Context, _movesList, zorbistHash);
            _pieces[(byte)PieceTypeEnum.King] = new King(_bitBoard.Context, _movesList, zorbistHash);
            _pieces[(byte)PieceTypeEnum.Rook] = new Rook(_bitBoard.Context, _movesList, zorbistHash);
            _pieces[(byte)PieceTypeEnum.Knight] = new Knight(_bitBoard.Context, _movesList, zorbistHash);
            _pieces[(byte)PieceTypeEnum.Bishop] = new Bishop(_bitBoard.Context, _movesList, zorbistHash);
            _pieces[(byte)PieceTypeEnum.Queen] = new Queen(_bitBoard.Context, _movesList, zorbistHash);
        }

        public void NewGame(string fen)
        {
            var boardState = FenHelper.CreateBoardState(fen);

            _bitBoard.SetupBoard(boardState);
            _movesList.Clear();
        }

        public Move[] GenerateMoves(MoveGenerationTypeEnum generationType = MoveGenerationTypeEnum.All)
        {
            FillMovesList(generationType);

            return _movesList.Get();
        }

        /// <summary>
        /// Generates moves into a caller owned buffer without heap allocation
        /// </summary>
        /// <param name="destination">Buffer of at least BoardConsts.MAX_MOVES_NUMBER elements</param>
        /// <param name="generationType">Which moves to generate</param>
        /// <returns>Number of generated moves</returns>
        public int GenerateMoves(Span<Move> destination, MoveGenerationTypeEnum generationType = MoveGenerationTypeEnum.All)
        {
            FillMovesList(generationType);
            _movesList.CopyTo(destination);

            return _movesList.Count;
        }

        private void FillMovesList(MoveGenerationTypeEnum generationType)
        {
            var ctx = _bitBoard.Context;
            var movesList = _movesList;

            movesList.Clear();
            ctx.SetOpponnentSliders();

            var king = (King)_pieces[(byte)PieceTypeEnum.King];

            _bitBoard.SetupCheckingSquaresAndAttackers(ctx.Player, king.Square);

            king.GenerateMoves(generationType);

            var attackers = ctx.Attackers;
            bool doubleCheck = attackers != 0 && BitOperations.PopCount(attackers) > 1;

            if (!doubleCheck)
            {
                _bitBoard.SetupPinnedPiecesAndPinners(ctx.Player, king.Square);

                _pieces[(byte)PieceTypeEnum.Pawn].GenerateMoves(generationType);
                _pieces[(byte)PieceTypeEnum.Rook].GenerateMoves(generationType);
                _pieces[(byte)PieceTypeEnum.Knight].GenerateMoves(generationType);
                _pieces[(byte)PieceTypeEnum.Bishop].GenerateMoves(generationType);
                _pieces[(byte)PieceTypeEnum.Queen].GenerateMoves(generationType);
            }
        }

        public ExtendedMove MakeMove(Move move)
        {
            var extMove = new ExtendedMove(move, _bitBoard.Context);

            var oldPlayer = _bitBoard.Context.Player.Current;
            var oldEnPassant = _bitBoard.Context.EnPassantSquare;
            var oldCastlingKey = _zorbistHash.CastlingKey(_bitBoard.Context);

            _pieces[(byte)extMove.PieceType].MakeMove(ref extMove);

            if (extMove.Captured == PieceTypeEnum.Rook)
                RevokeCapturedRookCastleRight(ref extMove);

            _bitBoard.Context.Hash ^= oldCastlingKey ^ _zorbistHash.CastlingKey(_bitBoard.Context);

            if (oldEnPassant.HasValue)
                _bitBoard.Context.Hash ^= _zorbistHash.EnPassantKey(oldPlayer, oldEnPassant.Value);

            _bitBoard.Context.Hash ^= _zorbistHash.Player[oldPlayer];
            _bitBoard.Context.Player.Change();
            _bitBoard.Context.Hash ^= _zorbistHash.Player[_bitBoard.Context.Player.Current];

            var newEnPassant = _bitBoard.Context.EnPassantSquare;
            if (newEnPassant.HasValue)
                _bitBoard.Context.Hash ^= _zorbistHash.EnPassantKey(_bitBoard.Context.Player.Current, newEnPassant.Value);

            return extMove;
        }

        public void UnmakeMove(ExtendedMove extMove)
        {
            var currentPlayer = _bitBoard.Context.Player.Current;

            if (_bitBoard.Context.EnPassantSquare.HasValue)
                _bitBoard.Context.Hash ^= _zorbistHash.EnPassantKey(currentPlayer, _bitBoard.Context.EnPassantSquare.Value);

            _bitBoard.Context.Hash ^= _zorbistHash.Player[currentPlayer];
            _bitBoard.Context.Player.Change();
            _bitBoard.Context.Hash ^= _zorbistHash.Player[_bitBoard.Context.Player.Current];

            if (extMove.EnPassanteSquare.HasValue)
                _bitBoard.Context.Hash ^= _zorbistHash.EnPassantKey(_bitBoard.Context.Player.Current, extMove.EnPassanteSquare.Value);

            var oldCastlingKey = _zorbistHash.CastlingKey(_bitBoard.Context);

            _pieces[(byte)extMove.PieceType].UnmakeMove(ref extMove);

            if (extMove.OpponentKingSideCastleBreak)
                _bitBoard.Context.SetKingSideCastleAllowance(_bitBoard.Context.Player.Oponnent, true);
            else if (extMove.OpponentQueenSideCastleBreak)
                _bitBoard.Context.SetQueenSideCastleAllowance(_bitBoard.Context.Player.Oponnent, true);

            _bitBoard.Context.Hash ^= oldCastlingKey ^ _zorbistHash.CastlingKey(_bitBoard.Context);
        }

        /// <summary>
        /// A rook captured on its initial square can't be used for castling, even if another rook gets there later
        /// </summary>
        private void RevokeCapturedRookCastleRight(ref ExtendedMove move)
        {
            var ctx = _bitBoard.Context;
            var opponent = ctx.Player.Oponnent;

            if (move.To == Rook.KingSideSourceSquare[opponent] && ctx.CanCastleKingSide[opponent])
            {
                move.OpponentKingSideCastleBreak = true;
                ctx.SetKingSideCastleAllowance(opponent, false);
            }
            else if (move.To == Rook.QueenSideSourceSquare[opponent] && ctx.CanCastleQueenSide[opponent])
            {
                move.OpponentQueenSideCastleBreak = true;
                ctx.SetQueenSideCastleAllowance(opponent, false);
            }
        }

        public string GetFen()
        {
            return _bitBoard.Context.ToString();
        }
    }
}
