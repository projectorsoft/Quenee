using Queene.Core.Consts;
using QueeneEngine.Helpers.Bitwise;

namespace Queene.Core.Utils
{
    public static class SquaresBetweenMasksGeneratorHelper
    {
		public static readonly ulong[][] MasksBeetwenSquaresRanksAndFiles = new ulong[64][];
		public static readonly ulong[][] MasksBeetwenSquaresDiagonals = new ulong[64][];
		public static readonly ulong[][] MasksSquareBySquareDiagonals = new ulong[64][];
		public static readonly ulong[][] MasksSquareBySquareRanksAndFiles = new ulong[64][];

		/// <summary>
		/// Whole rank, file or diagonal going through both squares, 0 when they are not aligned
		/// </summary>
		public static readonly ulong[][] MasksLineThroughSquares = new ulong[64][];

		/// <summary>
		/// Ranks and files of a square, used to tell if a rook or queen can be on a line with it
		/// </summary>
		public static readonly ulong[] MasksStraightRays = new ulong[64];

		/// <summary>
		/// Diagonals of a square, used to tell if a bishop or queen can be on a line with it
		/// </summary>
		public static readonly ulong[] MasksDiagonalRays = new ulong[64];

		static SquaresBetweenMasksGeneratorHelper()
        {
			for (int i = 0; i < 64; i++)
			{
				MasksLineThroughSquares[i] = new ulong[64];
				MasksBeetwenSquaresRanksAndFiles[i] = new ulong[64];
				MasksBeetwenSquaresDiagonals[i] = new ulong[64];
				MasksSquareBySquareDiagonals[i] = new ulong[64];
				MasksSquareBySquareRanksAndFiles[i] = new ulong[64];
			}
		}

		public static void GenerateMasksBeetwenSquares()
		{
			GenerateMasksBetweenSquaresInFiles();
			GenerateMasksBetweenSquaresInRanks();
			GenerateMasksBetweenSquaresInDiagonals();
			GenerateMasksBetweenSquaresInAntiDiagonals();
			GenerateMasksLineThroughSquares(BoardConsts.FileFullState, MasksStraightRays);
			GenerateMasksLineThroughSquares(BoardConsts.RankFullState, MasksStraightRays);
			GenerateMasksLineThroughSquares(BoardConsts.DiagFullState, MasksDiagonalRays);
			GenerateMasksLineThroughSquares(BoardConsts.AntyDiagFullState, MasksDiagonalRays);
		}

		private static void GenerateMasksLineThroughSquares(ulong[] lines, ulong[] rays)
		{
			foreach (var line in lines)
			{
				for (ulong from = line; from != 0; from &= from - 1)
				{
					for (ulong to = line; to != 0; to &= to - 1)
					{
						int a = BitwiseHelper.FastBitScanForward(from);
						int b = BitwiseHelper.FastBitScanForward(to);

						if (a != b)
							MasksLineThroughSquares[a][b] = line;

						rays[BitwiseHelper.FastBitScanForward(from)] |= line;
					}
				}
			}
		}

		private static void GenerateMasksBetweenSquaresInFiles()
        {
			for (int file = 0; file < 8; file++)
			{
				int?[] squaresInFile = new int?[8];

				byte count = 0;
				byte[] tab = BitwiseHelper.GetAllSetBitsInMask(BoardConsts.FileFullState[file], out count);

				for (int i = 0; i < count; i++)
					squaresInFile[i] = tab[i];

				for (int i = 0; i < count; i++)
				{
					for (int j = 0; j < count; j++)
					{
						if (i == j)
							continue;

						ulong tmp = 0;

						if (i - j == 1 || j - i == 1)
						{
							tmp |= Powers.powersOfTwo[squaresInFile[i].Value];
							tmp |= Powers.powersOfTwo[squaresInFile[j].Value];
							MasksSquareBySquareRanksAndFiles[squaresInFile[i].Value][squaresInFile[j].Value] = tmp;
							continue;
						}

						if (i < j)
						{
							for (int k = i + 1; k < j; k++)
								if (squaresInFile[k].HasValue)
									tmp |= Powers.powersOfTwo[squaresInFile[k].Value];
						}
						else
						{
							for (int k = j + 1; k < i; k++)
								if (squaresInFile[k].HasValue)
									tmp |= Powers.powersOfTwo[squaresInFile[k].Value];
						}

						if (squaresInFile[i].HasValue && squaresInFile[j].HasValue)
							MasksBeetwenSquaresRanksAndFiles[squaresInFile[i].Value][squaresInFile[j].Value] = tmp;
					}
				}
			}
		}

		private static void GenerateMasksBetweenSquaresInRanks()
        {
			for (int rank = 0; rank < 8; rank++)
			{
				int?[] squaresInRank = new int?[8];

				byte count = 0;
				byte[] tab = BitwiseHelper.GetAllSetBitsInMask(BoardConsts.RankFullState[rank], out count);

				for (int i = 0; i < count; i++)
					squaresInRank[i] = tab[i];

				for (int i = 0; i < count; i++)
				{
					for (int j = 0; j < count; j++)
					{
						if (i == j)
							continue;

						ulong tmp = 0;

						if (i - j == 1 || j - i == 1)
						{
							tmp |= Powers.powersOfTwo[squaresInRank[i].Value];
							tmp |= Powers.powersOfTwo[squaresInRank[j].Value];
							MasksSquareBySquareRanksAndFiles[squaresInRank[i].Value][squaresInRank[j].Value] = tmp;
							continue;
						}

						if (i < j)
						{
							for (int k = i + 1; k < j; k++)
								if (squaresInRank[k].HasValue)
									tmp |= Powers.powersOfTwo[squaresInRank[k].Value];
						}
						else
						{
							for (int k = j + 1; k < i; k++)
								if (squaresInRank[k].HasValue)
									tmp |= Powers.powersOfTwo[squaresInRank[k].Value];
						}

						if (squaresInRank[i].HasValue && squaresInRank[j].HasValue)
							MasksBeetwenSquaresRanksAndFiles[squaresInRank[i].Value][squaresInRank[j].Value] = tmp;
					}
				}
			}
		}

		private static void GenerateMasksBetweenSquaresInDiagonals()
        {
			for (int diag = 0; diag < 15; diag++)
			{
				int?[] squaresInDiag = new int?[8];
				byte count = 0;

				byte[] tab = BitwiseHelper.GetAllSetBitsInMask(BoardConsts.DiagFullState[diag], out count);
				for (int i = 0; i < count; i++)
					squaresInDiag[i] = tab[i];

				for (int i = 0; i < count; i++)
				{
					for (int j = 0; j < count; j++)
					{
						if (i == j)
							continue;

						ulong tmp = 0;

						if (i - j == 1 || j - i == 1)
						{
							tmp |= Powers.powersOfTwo[squaresInDiag[i].Value];
							tmp |= Powers.powersOfTwo[squaresInDiag[j].Value];
							MasksSquareBySquareDiagonals[squaresInDiag[i].Value][squaresInDiag[j].Value] = tmp;
							continue;
						}


						if (i < j)
						{
							for (int k = i + 1; k < j; k++)
								if (squaresInDiag[k].HasValue)
									tmp |= Powers.powersOfTwo[squaresInDiag[k].Value];
						}
						else
						{
							for (int k = j + 1; k < i; k++)
								if (squaresInDiag[k].HasValue)
									tmp |= Powers.powersOfTwo[squaresInDiag[k].Value];
						}

						if (squaresInDiag[i].HasValue && squaresInDiag[j].HasValue)
						{
							if (MasksBeetwenSquaresDiagonals[squaresInDiag[i].Value][squaresInDiag[j].Value] == 0)
								MasksBeetwenSquaresDiagonals[squaresInDiag[i].Value][squaresInDiag[j].Value] = tmp;
						}
					}
				}
			}
		}

		private static void GenerateMasksBetweenSquaresInAntiDiagonals()
		{
			for (int diag = 0; diag < 15; diag++)
			{
				int?[] squaresInDiag = new int?[8];
				byte count = 0;

				byte[] tab = BitwiseHelper.GetAllSetBitsInMask(BoardConsts.AntyDiagFullState[diag], out count);
				for (int i = 0; i < count; i++)
					squaresInDiag[i] = tab[i];

				for (int i = 0; i < count; i++)
				{
					for (int j = 0; j < count; j++)
					{
						if (i == j)
							continue;

						ulong tmp = 0;

						if (i - j == 1 || j - i == 1)
						{
							tmp |= Powers.powersOfTwo[squaresInDiag[i].Value];
							tmp |= Powers.powersOfTwo[squaresInDiag[j].Value];
							MasksSquareBySquareDiagonals[squaresInDiag[i].Value][squaresInDiag[j].Value] = tmp;
							continue;
						}

						if (i < j)
						{
							for (int k = i + 1; k < j; k++)
								if (squaresInDiag[k].HasValue)
									tmp |= Powers.powersOfTwo[squaresInDiag[k].Value];
						}
						else
						{
							for (int k = j + 1; k < i; k++)
								if (squaresInDiag[k].HasValue)
									tmp |= Powers.powersOfTwo[squaresInDiag[k].Value];
						}


						if (squaresInDiag[i].HasValue && squaresInDiag[j].HasValue)
							if (MasksBeetwenSquaresDiagonals[squaresInDiag[i].Value][squaresInDiag[j].Value] == 0)
								MasksBeetwenSquaresDiagonals[squaresInDiag[i].Value][squaresInDiag[j].Value] = tmp;
					}
				}
			}
		}
	}
}
