using Queene.Core.Consts;
using Queene.Core.Converters;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Pieces;
using QueeneEngine.Helpers.Bitwise;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Queene.Core.MovesGenerating
{
    public class BoardContext
	{
		//one bitboard per player and piece type, use Index
		public ulong[] Pieces { get; }

		public static int Index(int player, PieceTypeEnum pieceType) => player * 8 + (int)pieceType;

		//all bitboards of one player, indexed by piece type
		public System.Span<ulong> PlayerPieces(int player) => new(Pieces, player * 8, 8);

		public ulong EmptySquares => ~OccupiedSquares;
		public ulong OccupiedSquares { get; set; }
		public byte? EnPassantSquare { get; set; }
		public ulong Attackers { get; set; }
		public ulong CheckedSquares { get; set; }
		public ulong Pinners { get; set; }
		public ulong PinnedSquares { get; set; }
		public Player Player { get; }
		/// <summary>
		/// Castling rights of both players as a 4 bit mask, see KingSideRight and QueenSideRight
		/// </summary>
		public byte CastlingRights { get; internal set; }

		public static int KingSideRight(int player) => 1 << (player * 2);

		public static int QueenSideRight(int player) => 2 << (player * 2);

		//rights which stay after a piece leaves or gets captured on the square
		public static readonly byte[] CastlingRightsMasks = CreateCastlingRightsMasks();

		public bool CanCastle(int player) => (CastlingRights & (KingSideRight(player) | QueenSideRight(player))) != 0;

		public bool CanCastleKingSide(int player) => (CastlingRights & KingSideRight(player)) != 0;

		public bool CanCastleQueenSide(int player) => (CastlingRights & QueenSideRight(player)) != 0;
		
		public byte FullMoveNumber { get; set; }
		public byte HalfMoveNumber { get; set; }

		/// <summary>
		/// Piece type standing on each square, valid only for occupied squares
		/// </summary>
		public PieceTypeEnum[] Squares { get; } = new PieceTypeEnum[64];

		public ulong OpponentRooksAndQueens { get; private set; }
		public ulong OpponentBishopsAndQueens { get; private set; }
		public ulong Hash {  get; set; }


		private readonly IBitBoardContextConverter _bitBoardContextConverter;

		public BoardContext(IBitBoardContextConverter bitBoardContextConverter)
		{
			_bitBoardContextConverter = bitBoardContextConverter;

			Pieces = new ulong[16];

			Player = new Player(PlayerEnum.White);

			InitSquares();
		}

		public bool IsCheck => Attackers > 0;

		public byte KingSquare(byte player) =>
			BitwiseHelper.FastBitScanForward(Pieces[Index(player, PieceTypeEnum.King)]);

		/// <summary>
		/// Rebuilds Squares from the bitboards
		/// </summary>
		public void InitSquares()
		{
			Array.Fill(Squares, PieceTypeEnum.Empty);

			for (int player = 0; player < 2; player++)
				for (PieceTypeEnum pieceType = PieceTypeEnum.Knight; pieceType <= PieceTypeEnum.King; pieceType++)
					for (ulong mask = Pieces[Index(player, pieceType)]; mask != 0; mask &= mask - 1)
						Squares[BitwiseHelper.FastBitScanForward(mask)] = pieceType;
		}

		public void SetAllCastlesAllowance(byte player, bool value) =>
			SetCastlingRight(KingSideRight(player) | QueenSideRight(player), value);

		public void SetKingSideCastleAllowance(byte player, bool value) =>
			SetCastlingRight(KingSideRight(player), value);

		public void SetQueenSideCastleAllowance(byte player, bool value) =>
			SetCastlingRight(QueenSideRight(player), value);

		private void SetCastlingRight(int rights, bool value) =>
			CastlingRights = (byte)(value ? CastlingRights | rights : CastlingRights & ~rights);

		private static byte[] CreateCastlingRightsMasks()
		{
			var masks = new byte[64];
			Array.Fill(masks, (byte)0xF);

			for (int player = 0; player < 2; player++)
			{
				masks[King.InitialSquare[player]] = (byte)(0xF & ~(KingSideRight(player) | QueenSideRight(player)));
				masks[Rook.KingSideSourceSquare[player]] = (byte)(0xF & ~KingSideRight(player));
				masks[Rook.QueenSideSourceSquare[player]] = (byte)(0xF & ~QueenSideRight(player));
			}

			return masks;
		}

		public void FixCastlingRights()
        {
			FixCastlingRights(Player.Current);
			FixCastlingRights(Player.Oponnent);
		}

		private void FixCastlingRights(byte player)
        {
			if (KingSquare(player) != King.InitialSquare[player])
				SetAllCastlesAllowance(player, false);
			else
			{
				var rooks = BitwiseHelper.GetAllSetBitsInMask(Pieces[Index(player, PieceTypeEnum.Rook)], out var _);
				if (!rooks.Any(s => s == Rook.KingSideSourceSquare[player]))
					SetKingSideCastleAllowance(player, false);

				if (!rooks.Any(s => s == Rook.QueenSideSourceSquare[player]))
					SetQueenSideCastleAllowance(player, false);
			}
		}

		public PieceTypeEnum GetPieceType(int square, byte playerByte)
		{
			return BitwiseHelper.IsSet(Pieces[Index(playerByte, PieceTypeEnum.All)], square)
				? Squares[square]
				: PieceTypeEnum.Empty;
		}

		public void SetOpponnentSliders()
		{
			var queens = Pieces[Index(Player.Oponnent, PieceTypeEnum.Queen)];
            OpponentRooksAndQueens = Pieces[Index(Player.Oponnent, PieceTypeEnum.Rook)] | queens;
			OpponentBishopsAndQueens = Pieces[Index(Player.Oponnent, PieceTypeEnum.Bishop)] | queens;
		}

		public string PrintPieces()
		{
			var sb = new StringBuilder();

			for (PlayerEnum player = PlayerEnum.Black; player <= PlayerEnum.White; player++)
			{
				sb.AppendLine();
                sb.AppendLine($"{player.ToString()}:");
				for (PieceTypeEnum pieceType = PieceTypeEnum.Knight; pieceType <= PieceTypeEnum.King; pieceType++)
				{
					var squares = new List<string>();
					for (ulong mask = Pieces[Index((int)player, pieceType)]; mask != 0; mask &= mask - 1)
						squares.Add(BoardConsts.SQUARES_NAMES[BitwiseHelper.FastBitScanForward(mask)]);

					sb.AppendLine($"{pieceType}: [{string.Join(", ", squares)}]");
				}
			}

			return sb.ToString();
        }

        public override string ToString()
		{
			var boardState = _bitBoardContextConverter?.Convert(this);

			return boardState.ToString();
		}
    }
}
