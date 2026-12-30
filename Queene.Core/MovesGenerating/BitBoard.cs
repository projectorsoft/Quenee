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

			UpdateAllPiecesMasks();
			UpdateBoardState();

            _context.SetOpponnentSliders();
			_context.InitSquares();

			var kingSquare = _context.KingSquare(_context.Player.Current);

			SetupCastlingRights(state);

            _context.Hash = _zorbistHash.CreateHash(_context);
            SetupCheckingSquaresAndAttackers(_context.Player, kingSquare);
            SetupPinnedPiecesAndPinners(_context.Player, kingSquare);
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

		public void SetupCheckingSquaresAndAttackers(Player player, byte kingSquare)
		{
			_context.CheckedSquares = GetCheckedSquaresAndAttackers(player, kingSquare, out var attackers);
			_context.Attackers = attackers;
		}

		public void SetupPinnedPiecesAndPinners(Player player, byte kingSquare)
		{
			_context.PinnedSquares = GetPinnedPieces(player, kingSquare, out ulong pinners);
			_context.Pinners = pinners;
		}

        private ulong GetCheckedSquaresAndAttackers(Player player, byte square, out ulong attackers)
        {
            ulong result = 0;
            ulong occupied = _context.OccupiedSquares;

            ulong rookAttacks = Slider.GetAttacks(occupied, MovesContainer.RookMagics[square]) & _context.OpponentRooksAndQueens;
            ulong bishopAttacks = Slider.GetAttacks(occupied, MovesContainer.BishopMagics[square]) & _context.OpponentBishopsAndQueens;

            ulong knightAttacks = MovesContainer.KnightMoves[square] & _context.Pieces[BoardContext.Index(player.Oponnent, PieceTypeEnum.Knight)];
            ulong kingAttacks = MovesContainer.KingMoves[square] & _context.Pieces[BoardContext.Index(player.Oponnent, PieceTypeEnum.King)];

            ulong pawnAttacks = player.Current == Player.White
                ? MovesContainer.PawnWhiteCaptures[square] & _context.Pieces[BoardContext.Index(player.Oponnent, PieceTypeEnum.Pawn)]
                : MovesContainer.PawnBlackCaptures[square] & _context.Pieces[BoardContext.Index(player.Oponnent, PieceTypeEnum.Pawn)];

            attackers = rookAttacks | bishopAttacks | knightAttacks | kingAttacks | pawnAttacks;

			if (BitOperations.PopCount(attackers) > 1)
                return attackers;

            if (rookAttacks != 0)
            {
                ulong attacksToSquare = rookAttacks;
                while (attacksToSquare > 0)
                {
                    var toSquare = BitwiseHelper.FastBitScanForward(attacksToSquare);
                    result |= SquaresBetweenMasksGeneratorHelper.MasksBeetwenSquaresRanksAndFiles[toSquare][square];
                    attacksToSquare ^= 1UL << toSquare;
                }
            }

            if (bishopAttacks != 0)
            {
                ulong attacksToSquare = bishopAttacks;
                while (attacksToSquare > 0)
                {
                    var toSquare = BitwiseHelper.FastBitScanForward(attacksToSquare);
                    result |= SquaresBetweenMasksGeneratorHelper.MasksBeetwenSquaresDiagonals[toSquare][square];
                    attacksToSquare ^= 1UL << toSquare;
                }
            }

            result |= knightAttacks;
            result |= kingAttacks;
            result |= pawnAttacks;

            return result;
        }

        private ulong GetPinnedPieces(Player player, byte kingSquare, out ulong pinners)
        {
            var playerIdx = player.Current;
            ulong playerAll = _context.Pieces[BoardContext.Index(playerIdx, PieceTypeEnum.All)];
            ulong occupied = _context.OccupiedSquares;

            ulong rookPinners = Slider.GetXRayAttacks(occupied, playerAll, MovesContainer.RookMagics[kingSquare]) & _context.OpponentRooksAndQueens;

            ulong bishopPinners = Slider.GetXRayAttacks(occupied, playerAll, MovesContainer.BishopMagics[kingSquare]) & _context.OpponentBishopsAndQueens;

            pinners = rookPinners | bishopPinners;

            if (pinners == 0)
                return 0;

            ulong pinnedSquares = 0;

            ulong p = rookPinners;
            while (p != 0)
            {
                var toSquare = BitwiseHelper.FastBitScanForward(p);
                pinnedSquares |= SquaresBetweenMasksGeneratorHelper.MasksBeetwenSquaresRanksAndFiles[toSquare][kingSquare] & playerAll;
                p ^= 1UL << toSquare;
            }

            p = bishopPinners;
            while (p != 0)
            {
                var toSquare = BitwiseHelper.FastBitScanForward(p);
                pinnedSquares |= SquaresBetweenMasksGeneratorHelper.MasksBeetwenSquaresDiagonals[toSquare][kingSquare] & playerAll;
                p ^= 1UL << toSquare;
            }

            return pinnedSquares;
        }
    }
}
