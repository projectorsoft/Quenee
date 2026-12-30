using Queene.Core.Converters;
using Queene.Core.Enums;
using Queene.Core.Exceptions;
using System;
using System.Globalization;

namespace Queene.Core.Fen
{
    public static class FenHelper
	{
		public const string FEN_INITIAL_START_POSITION = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
		public const string FEN_ALLOWED_PIECES_CHARACTERS = "PRNBQKprnbqk/";
		public const string FEN_ALLOWED_CASTLES_CHARACTERS = "KQkq";
		public const string EMPTY_SECTION_CHARACTER = "-";

		//used for the sections missing at the end of a fen: player, castling, en passant, half move, full move
		private static readonly string[] DefaultSections = ["w", EMPTY_SECTION_CHARACTER, EMPTY_SECTION_CHARACTER, "0", "1"];

		public static BoardState CreateBoardState(string fen)
		{
			var result = new BoardState(new BoardStateToFenConverter());

			if (string.IsNullOrWhiteSpace(fen))
				throw new FenValidationException("Invalid Fen string");

			var sections = AddMissingSections(fen);

			FenHelperValidator.Validate(string.Join(" ", sections));

			HandlePieces(sections[0], result);
			HandlePlayer(sections[1], result);
			HandleCastlingRights(sections[2], result);
			HandleEnPassantSquare(sections[3], result);

			//both already checked by the validator
			result.HalfMoveNumber = byte.Parse(sections[4], CultureInfo.InvariantCulture);
			result.FullMoveNumber = byte.Parse(sections[5], CultureInfo.InvariantCulture);

			return result;
		}

		private static string[] AddMissingSections(string fen)
		{
			var sections = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);

			//the pieces section has no default, so it is always the first one
			return sections.Length > DefaultSections.Length
				? sections
				: [.. sections, .. DefaultSections[(sections.Length - 1)..]];
		}

		private static void HandleEnPassantSquare(string enPassanteSquarePart, BoardState result)
		{
			if (enPassanteSquarePart == EMPTY_SECTION_CHARACTER)
				return;

			result.EnPassant = enPassanteSquarePart;
		}

		private static void HandleCastlingRights(string castlingPart, BoardState result)
		{
			if (castlingPart == EMPTY_SECTION_CHARACTER)
			{
				result.WhiteCastlingRights = result.BlackCastlingRights = CastleTypeEnum.None;
				return;
			}

			foreach (var c in castlingPart)
			{
				switch(c)
				{
					case 'K':
						if (result.WhiteCastlingRights == CastleTypeEnum.None)
							result.WhiteCastlingRights = CastleTypeEnum.CastleKingSide;
						else result.WhiteCastlingRights = CastleTypeEnum.Both;
						break;
					case 'k':
						if (result.BlackCastlingRights == CastleTypeEnum.None)
							result.BlackCastlingRights = CastleTypeEnum.CastleKingSide;
						else result.BlackCastlingRights = CastleTypeEnum.Both;
						break;
					case 'Q':
						if (result.WhiteCastlingRights == CastleTypeEnum.None)
							result.WhiteCastlingRights = CastleTypeEnum.CastleQueenSide;
						else result.WhiteCastlingRights = CastleTypeEnum.Both;
						break;
					case 'q':
						if (result.BlackCastlingRights == CastleTypeEnum.None)
							result.BlackCastlingRights = CastleTypeEnum.CastleQueenSide;
						else result.BlackCastlingRights = CastleTypeEnum.Both;
						break;
				}
			}
		}

		private static void HandlePlayer(string playerPart, BoardState result)
		{
			result.TurnToMove = playerPart.Equals("w", StringComparison.OrdinalIgnoreCase) ? PlayerEnum.White : PlayerEnum.Black;
		}

		private static void HandlePieces(string piecesPart, BoardState result)
		{
			byte index = 63;

			foreach (var c in piecesPart)
			{
				if (char.IsDigit(c))
				{
					index -= byte.Parse(c.ToString(), CultureInfo.InvariantCulture.NumberFormat);
					continue;
				}

				switch (c)
				{
					case 'P':
						result.WhitePieces[PieceTypeEnum.Pawn].Add(index--);
						break;
					case 'p':
						result.BlackPieces[PieceTypeEnum.Pawn].Add(index--);
						break;
					case 'R':
						result.WhitePieces[PieceTypeEnum.Rook].Add(index--);
						break;
					case 'r':
						result.BlackPieces[PieceTypeEnum.Rook].Add(index--);
						break;
					case 'N':
						result.WhitePieces[PieceTypeEnum.Knight].Add(index--);
						break;
					case 'n':
						result.BlackPieces[PieceTypeEnum.Knight].Add(index--);
						break;
					case 'B':
						result.WhitePieces[PieceTypeEnum.Bishop].Add(index--);
						break;
					case 'b':
						result.BlackPieces[PieceTypeEnum.Bishop].Add(index--);
						break;
					case 'Q':
						result.WhitePieces[PieceTypeEnum.Queen].Add(index--);
						break;
					case 'q':
						result.BlackPieces[PieceTypeEnum.Queen].Add(index--);
						break;
					case 'K':
						result.WhitePieces[PieceTypeEnum.King].Add(index--);
						break;
					case 'k':
						result.BlackPieces[PieceTypeEnum.King].Add(index--);
						break;
					case '/':
						continue;
				}
			}
		}
	}
}
