using Queene.Core.Consts;
using Queene.Core.Converters;
using Queene.Core.Enums;
using Queene.Core.Fen;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Core.MovesGenerating.Pieces;
using Queene.Core.Utils;
using QueeneEngine.Engine.Magics;
using QueeneEngine.Helpers.Bitwise;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace Queene.Core.MovesGenerating
{
    public partial class BitBoard
	{
		private readonly BoardContext _context;
        private readonly ZorbistHash _zorbistHash;

        public BoardContext Context => _context;

		public BitBoard(IBitBoardContextConverter bitBoardContextConverter,
			ZorbistHash zorbistHash)
		{
			_context = new BoardContext(bitBoardContextConverter);
            _zorbistHash = zorbistHash;

            NewGame();
        }

		public void NewGame()
		{
			var boardState = FenHelper.CreateBoardState(FenHelper.FEN_INITIAL_START_POSITION);
			SetupBoard(boardState);
		}

		public void SetupBoard(BoardState state)
		{
			if (state is null)
				throw new ArgumentNullException($"{nameof(state)} cannot be null");

			ClearBoard();

			//TODO: setup rest board state information
			foreach (PieceTypeEnum piece in state.WhitePieces.Keys)
				SetupPieces(Player.White, piece, state.WhitePieces[piece]);

			foreach (PieceTypeEnum piece in state.BlackPieces.Keys)
				SetupPieces(Player.Black, piece, state.BlackPieces[piece]);

			if (!string.IsNullOrWhiteSpace(state.EnPassant))
				_context.EnPassantSquare = (byte)Array.IndexOf(BoardConsts.SQUARES_NAMES, state.EnPassant.ToUpper(CultureInfo.InvariantCulture));
			else
				_context.EnPassantSquare = null;

			_context.Player.Set(state.TurnToMove);
			_context.HalfMoveNumber = state.HalfMoveNumber;
			_context.FullMoveNumber = state.FullMoveNumber;

			UpdateAllPiecesMasks();
			UpdateBoardState();

            _context.SetOpponnentSliders();
			_context.InitSquares();

			var kingSquare = _context.KingSquare(_context.Player.Current);

			SetupCastlingRights(state);

            _context.Hash = _zorbistHash.CreateHash(_context);
            SetupChecksAndPins(_context.Player, kingSquare);
        }

		private void SetupCastlingRights(BoardState state)
		{
			_context.CastlingRights = 0;

			SetupCastlingRights(Player.Black, state.BlackCastlingRights);
			SetupCastlingRights(Player.White, state.WhiteCastlingRights);
			_context.FixCastlingRights();
		}

		private void SetupCastlingRights(byte player, CastleTypeEnum castleType)
		{
			switch (castleType)
			{
				case CastleTypeEnum.CastleKingSide:
					_context.SetKingSideCastleAllowance(player, true);
					break;
				case CastleTypeEnum.CastleQueenSide:
					_context.SetQueenSideCastleAllowance(player, true);
					break;
				case CastleTypeEnum.Both:
					_context.SetAllCastlesAllowance(player, true);
					break;
			}
		}

		private void SetupPieces(byte player, PieceTypeEnum piece, List<byte> pieces)
		{
			switch (piece)
			{
				case PieceTypeEnum.Pawn:
					_context.Pieces[BoardContext.Index(player, PieceTypeEnum.Pawn)] = BitwiseHelper.SetMask(pieces);
					break;
				case PieceTypeEnum.Rook:
					_context.Pieces[BoardContext.Index(player, PieceTypeEnum.Rook)] = BitwiseHelper.SetMask(pieces);
					break;
				case PieceTypeEnum.Knight:
					_context.Pieces[BoardContext.Index(player, PieceTypeEnum.Knight)] = BitwiseHelper.SetMask(pieces);
					break;
				case PieceTypeEnum.Bishop:
					_context.Pieces[BoardContext.Index(player, PieceTypeEnum.Bishop)] = BitwiseHelper.SetMask(pieces);
					break;
				case PieceTypeEnum.Queen:
					_context.Pieces[BoardContext.Index(player, PieceTypeEnum.Queen)] = BitwiseHelper.SetMask(pieces);
					break;
				case PieceTypeEnum.King:
					_context.Pieces[BoardContext.Index(player, PieceTypeEnum.King)] = BitwiseHelper.SetMask(pieces);
					break;
			}
		}

		public void ClearBoard()
		{
			for (int i = (int)PlayerEnum.Black; i <= (int)PlayerEnum.White; i++)
				for (int j = (int)PieceTypeEnum.Pawn; j <= (int)PieceTypeEnum.Empty; j++)
					_context.Pieces[BoardContext.Index(i, (PieceTypeEnum)j)] = 0;

			_context.OccupiedSquares = 0;
			_context.Attackers = 0;
			_context.CheckedSquares = 0;
		}

		private void UpdateBoardState()
		{
			_context.OccupiedSquares = _context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.All)] | _context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.All)];
		}

		private void UpdateAllPiecesMasks()
		{
			_context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.All)] = _context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Bishop)] 
				| _context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.King)] 
				| _context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Knight)] 
				| _context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Pawn)] 
				| _context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Queen)] 
				| _context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Rook)];

			_context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.All)] = _context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Bishop)] 
				| _context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.King)] 
				| _context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Knight)] 
				| _context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Pawn)] 
				| _context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Queen)] 
				| _context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Rook)];
		}

		/// <summary>
		/// Finds checkers, squares resolving the check and pinned pieces by looking only at
		/// enemy sliders standing on a line with the king
		/// </summary>
		public void SetupChecksAndPins(Player player, byte kingSquare)
		{
            var us = player.Current;
            var them = player.Oponnent;
            var occupied = _context.OccupiedSquares;
            var own = _context.Pieces[BoardContext.Index(us, PieceTypeEnum.All)];
            var captures = us == Player.White ? MovesContainer.PawnWhiteCaptures : MovesContainer.PawnBlackCaptures;

            ulong attackers = (MovesContainer.KnightMoves[kingSquare] & _context.Pieces[BoardContext.Index(them, PieceTypeEnum.Knight)])
                | (captures[kingSquare] & _context.Pieces[BoardContext.Index(them, PieceTypeEnum.Pawn)]);
            ulong checkedSquares = attackers;
            ulong pinned = 0;

            var straight = SquaresBetweenMasksGeneratorHelper.MasksStraightRays[kingSquare] & _context.OpponentRooksAndQueens;
            var diagonal = SquaresBetweenMasksGeneratorHelper.MasksDiagonalRays[kingSquare] & _context.OpponentBishopsAndQueens;
            var kingBit = 1UL << kingSquare;

            for (var snipers = straight | diagonal; snipers != 0; snipers &= snipers - 1)
            {
                var square = BitwiseHelper.FastBitScanForward(snipers);
                var sniperBit = 1UL << square;
                var line = (straight & sniperBit) != 0
                    ? SquaresBetweenMasksGeneratorHelper.MasksBeetwenSquaresRanksAndFiles[square][kingSquare]
                    : SquaresBetweenMasksGeneratorHelper.MasksBeetwenSquaresDiagonals[square][kingSquare];
                var blockers = line & occupied & ~(kingBit | sniperBit);

                if (blockers == 0)
                {
                    attackers |= sniperBit;
                    checkedSquares |= line;
                }
                else if ((blockers & (blockers - 1)) == 0 && (blockers & own) != 0)
                {
                    pinned |= blockers;
                }
            }

            _context.CheckedSquares = (attackers & (attackers - 1)) != 0 ? attackers : checkedSquares;
            _context.Attackers = attackers;
            _context.PinnedSquares = pinned;
        }
    }
}
