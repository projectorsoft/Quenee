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
		public ulong[][] Pieces { get; }
		public ulong EmptySquares { get; set; }
		public ulong OccupiedSquares { get; set; }
		public byte? EnPassantSquare { get; set; }
		public ulong Attackers { get; set; }
		public ulong CheckedSquares { get; set; }
		public ulong Pinners { get; set; }
		public ulong PinnedSquares { get; set; }
		public Player Player { get; }
		public bool[] CanCastle { get; }
		public bool[] CanCastleKingSide { get; }
		public bool[] CanCastleQueenSide { get; }
		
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

			Pieces = new ulong[2][];
			Pieces[0] = new ulong[8];
			Pieces[1] = new ulong[8];

			CanCastle = new bool[2];
			CanCastleKingSide = new bool[2];
			CanCastleQueenSide = new bool[2];

			CanCastle[0] = CanCastle[1] = false;
			CanCastleKingSide[0] = CanCastleKingSide[1] = false;
			CanCastleQueenSide[0] = CanCastleQueenSide[1] = false;

			Player = new Player(PlayerEnum.White);

			InitSquares();
		}

		public bool IsCheck => Attackers > 0;

		public byte KingSquare(byte player) =>
			BitwiseHelper.FastBitScanForward(Pieces[player][(byte)PieceTypeEnum.King]);

		/// <summary>
		/// Rebuilds Squares from the bitboards
		/// </summary>
		public void InitSquares()
		{
			Array.Fill(Squares, PieceTypeEnum.Empty);

			for (int player = 0; player < 2; player++)
				for (PieceTypeEnum pieceType = PieceTypeEnum.Knight; pieceType <= PieceTypeEnum.King; pieceType++)
					for (ulong mask = Pieces[player][(byte)pieceType]; mask != 0; mask &= mask - 1)
						Squares[BitwiseHelper.FastBitScanForward(mask)] = pieceType;
		}

		public void SetAllCastlesAllowance(byte player, bool value)
		{
			CanCastle[player] = CanCastleKingSide[player] = CanCastleQueenSide[player] = value;
		}

		public void SetCastleAllowance(byte player, bool value)
        {
			CanCastle[player] = value;
		}

		//Only when rook moved
		public void SetKingSideCastleAllowance(byte player, bool value)
		{
			CanCastleKingSide[player] = value;
        }

		//Only when rook moved
		public void SetQueenSideCastleAllowance(byte player, bool value)
		{
			CanCastleQueenSide[player] = value;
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
				var rooks = BitwiseHelper.GetAllSetBitsInMask(Pieces[player][(byte)PieceTypeEnum.Rook], out var _);
				if (!rooks.Any(s => s == Rook.KingSideSourceSquare[player]))
					SetKingSideCastleAllowance(player, false);

				if (!rooks.Any(s => s == Rook.QueenSideSourceSquare[player]))
					SetQueenSideCastleAllowance(player, false);
			}
		}

		public PieceTypeEnum GetPieceType(int square, byte playerByte)
		{
			return BitwiseHelper.IsSet(Pieces[playerByte][(byte)PieceTypeEnum.All], square)
				? Squares[square]
				: PieceTypeEnum.Empty;
		}

        public PieceTypeEnum? GetCapturedPieceType(int square, byte playerByte)
        {
            if (BitwiseHelper.IsSet(Pieces[playerByte][(byte)PieceTypeEnum.All], square))
                return GetPieceType(square, playerByte);

            return null;
        }

		public void SetOpponnentSliders()
		{
			var queens = Pieces[Player.Oponnent][(byte)PieceTypeEnum.Queen];
            OpponentRooksAndQueens = Pieces[Player.Oponnent][(byte)PieceTypeEnum.Rook] | queens;
			OpponentBishopsAndQueens = Pieces[Player.Oponnent][(byte)PieceTypeEnum.Bishop] | queens;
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
					for (ulong mask = Pieces[(byte)player][(byte)pieceType]; mask != 0; mask &= mask - 1)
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
