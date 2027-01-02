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
    public partial class Board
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

            _pawn = new Pawn(_bitBoard.Context, _movesList);
            _king = new King(_bitBoard.Context, _movesList);
            _rook = new Rook(_bitBoard.Context, _movesList);
            _knight = new Knight(_bitBoard.Context, _movesList);
            _bishop = new Bishop(_bitBoard.Context, _movesList);
            _queen = new Queen(_bitBoard.Context, _movesList);
        }

        public void NewGame(string fen)
        {
            var boardState = FenHelper.CreateBoardState(fen);

            _bitBoard.SetupBoard(boardState);
            _history.Clear();
            _barriers.Clear();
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

        /// <summary>
        /// Number of moves in the position, without creating them
        /// </summary>
        public int CountMoves(MoveGenerationTypeEnum generationType = MoveGenerationTypeEnum.All)
        {
            _movesList.CountOnly = true;
            FillMovesList(generationType);
            _movesList.CountOnly = false;

            return _movesList.Count;
        }

        /// <summary>
        /// Whether the side to move is in check, without generating moves
        /// </summary>
        public bool IsInCheck()
        {
            var ctx = _bitBoard.Context;

            ctx.SetOpponnentSliders();
            _bitBoard.SetupChecksAndPins(ctx.Player, _king.Square);

            return ctx.IsCheck;
        }

        private void FillMovesList(MoveGenerationTypeEnum generationType)
        {
            var ctx = _bitBoard.Context;
            var movesList = _movesList;

            movesList.Clear();
            ctx.SetOpponnentSliders();

            _bitBoard.SetupChecksAndPins(ctx.Player, _king.Square);

            _king.GenerateMoves(generationType);

            var attackers = ctx.Attackers;
            bool doubleCheck = attackers != 0 && BitOperations.PopCount(attackers) > 1;

            if (!doubleCheck)
            {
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
            _history.Add(RepetitionKey());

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

            //half moves are counted since the last capture or pawn move, full moves after black moved
            if (extMove.IsCapture || extMove.PieceType == PieceTypeEnum.Pawn)
                _bitBoard.Context.HalfMoveNumber = 0;
            else
                _bitBoard.Context.HalfMoveNumber++;

            if (oldPlayer == Player.Black)
                _bitBoard.Context.FullMoveNumber++;

            return extMove;
        }

        public void UnmakeMove(ExtendedMove extMove)
        {
            _bitBoard.Context.Player.Change();
            _bitBoard.Context.HalfMoveNumber = extMove.PreviousHalfMoveNumber;

            if (_bitBoard.Context.Player.Current == Player.Black)
                _bitBoard.Context.FullMoveNumber--;

            //restores the hash and castling rights saved in the move
            _bitBoard.UnmakeMove(ref extMove);
            _history.RemoveAt(_history.Count - 1);
        }

        /// <summary>
        /// Passes the turn to the opponent without moving a piece. Not a chess move, used by the search only.
        /// Not allowed while the side to move is in check.
        /// </summary>
        /// <returns>State which UnmakeNullMove needs</returns>
        public (ulong Hash, byte? EnPassantSquare) MakeNullMove()
        {
            var context = _bitBoard.Context;
            var state = (context.Hash, context.EnPassantSquare);
            _barriers.Push(_history.Count);
            var player = context.Player.Current;

            //en passant is possible only right after the double pawn move
            if (context.EnPassantSquare.HasValue)
            {
                context.Hash ^= _zorbistHash.EnPassantKey(player, context.EnPassantSquare.Value);
                context.EnPassantSquare = null;
            }

            context.Hash ^= _zorbistHash.Player[player];
            context.Player.Change();
            context.Hash ^= _zorbistHash.Player[context.Player.Current];

            return state;
        }

        public void UnmakeNullMove((ulong Hash, byte? EnPassantSquare) state)
        {
            var context = _bitBoard.Context;

            context.Player.Change();
            context.EnPassantSquare = state.EnPassantSquare;
            context.Hash = state.Hash;
            _barriers.Pop();
        }

        public string GetFen()
        {
            return _bitBoard.Context.ToString();
        }
    }
}
