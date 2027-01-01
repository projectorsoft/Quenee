using Queene.Core.Consts;
using Queene.Core.Exceptions;
using System;
using System.Globalization;
using System.Linq;

namespace Queene.Core.Fen
{
    public static class FenHelperValidator
    {
		public static readonly string InvalidFen = "Fen string should not be empty";
		public static readonly string InvalidFenFormat = "Fen string has invalid format";
		public static readonly string InvalidMoveSection = "'{0}' is not valid number";
		public static readonly string InvalidEnpassantSection = "Invalid enpassant section";
		public static readonly string InvalidPlayerSection = "Invalid player section";
		public static readonly string InvalidPiecesSection = "Invalid pieces section";
		public static readonly string InvalidCastlingSection = "Invalid castling section";
		public static readonly string InvalidPawnRank = "Pawns can not stand on the first or the last rank";
		public static readonly string AdjacentKings = "Kings can not stand next to each other";
		public static readonly string OpponentInCheck = "The side which is not on turn is in check";

		private static readonly (int Row, int File)[] KnightSteps = [(-2, -1), (-2, 1), (-1, -2), (-1, 2), (1, -2), (1, 2), (2, -1), (2, 1)];
		private static readonly (int Row, int File)[] StraightSteps = [(-1, 0), (1, 0), (0, -1), (0, 1)];
		private static readonly (int Row, int File)[] DiagonalSteps = [(-1, -1), (-1, 1), (1, -1), (1, 1)];

		public static void Validate(string fen)
		{
			if (string.IsNullOrWhiteSpace(fen))
				throw new FenValidationException(InvalidFen);

			var sections = fen.Trim().Split(" ");

			if (sections.Length < 4)
				throw new FenValidationException(InvalidFenFormat);

			VaidatePiecesSection(sections[0]);
			ValidatePlayer(sections[1]);
			ValidatePosition(sections[0], sections[1]);
			ValidateCastleRights(sections[2]);
			ValidateEnPassantSquare(sections[3], sections[1], sections[0]);

			if (sections.Length >= 5)
				ValidateMove(sections[4]);

			if (sections.Length >= 6)
				ValidateMove(sections[5]);
		}

		//positions which can not be played, called for a validated pieces and player section
		private static void ValidatePosition(string piecesSection, string playerSection)
		{
			var board = ReadBoard(piecesSection);
			var whiteKing = Array.IndexOf(board, 'K');
			var blackKing = Array.IndexOf(board, 'k');

			//the first and the last row of the array
			for (var i = 0; i < 8; i++)
				if (char.ToUpperInvariant(board[i]) == 'P' || char.ToUpperInvariant(board[56 + i]) == 'P')
					throw new FenValidationException(InvalidPawnRank);

			if (Math.Abs(whiteKing / 8 - blackKing / 8) <= 1 && Math.Abs(whiteKing % 8 - blackKing % 8) <= 1)
				throw new FenValidationException(AdjacentKings);

			//the side which has just moved can not be in check, its king could be captured
			var isWhiteToMove = playerSection.Equals("w", StringComparison.OrdinalIgnoreCase);

			if (IsAttacked(board, isWhiteToMove ? blackKing : whiteKing, byWhite: isWhiteToMove))
				throw new FenValidationException(OpponentInCheck);
		}

		//the squares from a8 to h1, as they are listed in fen, a space is an empty one
		private static char[] ReadBoard(string piecesSection)
		{
			var board = new char[64];
			var square = 0;

			foreach (var c in piecesSection)
			{
				if (char.IsDigit(c))
					for (var empty = c - '0'; empty > 0; empty--)
						board[square++] = ' ';
				else if (c != '/')
					board[square++] = c;
			}

			return board;
		}

		//kings are left out, as they can not stand next to each other
		private static bool IsAttacked(char[] board, int square, bool byWhite)
		{
			var row = square / 8;
			var file = square % 8;

			bool IsPiece(int r, int f, char piece) => r is >= 0 and < 8 && f is >= 0 and < 8
				&& board[r * 8 + f] == (byWhite ? char.ToUpperInvariant(piece) : piece);

			//the first piece in the direction
			bool IsSliderOn(int rowStep, int fileStep, char slider)
			{
				for (int r = row + rowStep, f = file + fileStep; r is >= 0 and < 8 && f is >= 0 and < 8; r += rowStep, f += fileStep)
					if (board[r * 8 + f] != ' ')
						return IsPiece(r, f, slider) || IsPiece(r, f, 'q');

				return false;
			}

			//white pawns attack towards the eighth rank, which is the first row
			var pawnRow = byWhite ? row + 1 : row - 1;

			if (IsPiece(pawnRow, file - 1, 'p') || IsPiece(pawnRow, file + 1, 'p'))
				return true;

			foreach (var (r, f) in KnightSteps)
				if (IsPiece(row + r, file + f, 'n'))
					return true;

			foreach (var (r, f) in StraightSteps)
				if (IsSliderOn(r, f, 'r'))
					return true;

			foreach (var (r, f) in DiagonalSteps)
				if (IsSliderOn(r, f, 'b'))
					return true;

			return false;
		}

		private static void ValidateEnPassantSquare(string enPassantSection, string playerSection, string piecesSection)
		{
			if (enPassantSection == FenHelper.EMPTY_SECTION_CHARACTER)
				return;

			//the opponent's pawn which moved two squares has passed the sixth rank when white is to move, the third when black is
			var isWhiteToMove = playerSection.Equals("w", System.StringComparison.OrdinalIgnoreCase);
			var rank = isWhiteToMove ? '6' : '3';

			if (!BoardConsts.SQUARES_NAMES.Contains(enPassantSection.ToUpper(CultureInfo.InvariantCulture))
				|| enPassantSection[1] != rank)
				throw new FenValidationException(InvalidEnpassantSection);

			//the pawn has moved from its initial rank over the en passant square, so both of them are empty
			var file = char.ToLowerInvariant(enPassantSection[0]) - 'a';
			var (startRank, pawnRank, pawn) = isWhiteToMove ? (7, 5, 'p') : (2, 4, 'P');

			if (PieceAt(piecesSection, file, pawnRank) != pawn
				|| PieceAt(piecesSection, file, rank - '0') != null
				|| PieceAt(piecesSection, file, startRank) != null)
				throw new FenValidationException(InvalidEnpassantSection);
		}

		/// <summary>
		/// Piece on the square of an already validated pieces section, null when it is empty
		/// </summary>
		/// <param name="piecesSection">Pieces section of fen</param>
		/// <param name="file">File from 0 (a) to 7 (h)</param>
		/// <param name="rank">Rank from 1 to 8</param>
		private static char? PieceAt(string piecesSection, int file, int rank)
		{
			//ranks are listed from the eighth to the first one
			var current = 0;

			foreach (var c in piecesSection.Split('/')[8 - rank])
			{
				var width = char.IsDigit(c) ? c - '0' : 1;

				if (file < current + width)
					return char.IsDigit(c) ? null : c;

				current += width;
			}

			return null;
		}

		private static void ValidateCastleRights(string castlesSection)
		{
			if (castlesSection == FenHelper.EMPTY_SECTION_CHARACTER)
				return;

			//only K, Q, k and q, each at most once
			var isValid = castlesSection.All(c => FenHelper.FEN_ALLOWED_CASTLES_CHARACTERS.Contains(c, System.StringComparison.Ordinal))
				&& castlesSection.Distinct().Count() == castlesSection.Length;

			if (!isValid)
				throw new FenValidationException(InvalidCastlingSection);
		}

		private static void ValidatePlayer(string playerSection)
		{
			if (playerSection.Length != 1 || !"wb".Contains(playerSection, System.StringComparison.InvariantCultureIgnoreCase))
				throw new FenValidationException(InvalidPlayerSection);
		}

		private static void VaidatePiecesSection(string piecesSection)
		{
			var parts = piecesSection.Split('/');

			if (parts.Length != 8)
				throw new FenValidationException(InvalidPiecesSection);

			var result = true;

			foreach (var c in piecesSection)
			{
				result &= (char.IsDigit(c) || FenHelper.FEN_ALLOWED_PIECES_CHARACTERS.Contains(c, System.StringComparison.InvariantCultureIgnoreCase));
			}

			if (!result)
				throw new FenValidationException(InvalidPiecesSection);

			var wKing = piecesSection.Where(x => x == 'K').Count();
			var bKing = piecesSection.Where(x => x == 'k').Count();

			if (wKing != 1 || bKing != 1)
				throw new FenValidationException(InvalidPiecesSection);

			foreach (var part in parts)
				ValidatePiecesSectionPart(part);
		}

		private static void ValidatePiecesSectionPart(string piecePart)
		{
			var count = 0;

			foreach (var c in piecePart)
			{
				if (char.IsDigit(c))
				{
					count += byte.Parse(c.ToString(), CultureInfo.InvariantCulture.NumberFormat);
				}
				else
					count++;
			}

			if (count != 8)
				throw new FenValidationException(InvalidPiecesSection);
		}

		private static void ValidateMove(string moveSection)
		{
			if (!byte.TryParse(moveSection, out _))
				throw new FenValidationException(string.Format(CultureInfo.InvariantCulture, InvalidMoveSection, moveSection));
		}
	}
}
