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
        private readonly MovesList _movesList = new();
        private readonly BitBoard _bitBoard;
        private readonly Pawn _pawn;
        private readonly Knight _knight;
        private readonly Bishop _bishop;
        private readonly Rook _rook;
        private readonly Queen _queen;
        private readonly King _king;
        private readonly ZorbistHash _zorbistHash;

        public BoardContext BoardContext => _bitBoard.Context;

        public Board(IBitBoardContextConverter bitBoardContextConverter,
            ZorbistHash zorbistHash)
        {
            _zorbistHash = zorbistHash;
            _bitBoard = new BitBoard(bitBoardContextConverter, zorbistHash);

            _pawn = new Pawn(_bitBoard.Context, _movesList, zorbistHash);
            _king = new King(_bitBoard.Context, _movesList, zorbistHash);
            _rook = new Rook(_bitBoard.Context, _movesList, zorbistHash);
            _knight = new Knight(_bitBoard.Context, _movesList, zorbistHash);
            _bishop = new Bishop(_bitBoard.Context, _movesList, zorbistHash);
            _queen = new Queen(_bitBoard.Context, _movesList, zorbistHash);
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

            _bitBoard.SetupCheckingSquaresAndAttackers(ctx.Player, _king.Square);

            _king.GenerateMoves(generationType);

            var attackers = ctx.Attackers;
            bool doubleCheck = attackers != 0 && BitOperations.PopCount(attackers) > 1;

            if (!doubleCheck)
            {
                _bitBoard.SetupPinnedPiecesAndPinners(ctx.Player, _king.Square);

                _pawn.GenerateMoves(generationType);
                _rook.GenerateMoves(generationType);
                _knight.GenerateMoves(generationType);
                _bishop.GenerateMoves(generationType);
                _queen.GenerateMoves(generationType);
            }
        }

        public ExtendedMove MakeMove(Move move)
        {
            var extMove = new ExtendedMove(move, _bitBoard.Context);

            var oldPlayer = _bitBoard.Context.Player.Current;
            var oldEnPassant = _bitBoard.Context.EnPassantSquare;

            _bitBoard.MakeMove(ref extMove);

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
            _bitBoard.Context.Player.Change();

            //restores the hash and castling rights saved in the move
            _bitBoard.UnmakeMove(ref extMove);
        }

        public string GetFen()
        {
            return _bitBoard.Context.ToString();
        }
    }
}
