using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using System.Numerics;

namespace Queene.Core
{
    public partial class Board
    {
        //half moves of both players without a capture or a pawn move
        private const int FiftyMoves = 100;

        //every second square, h1 is one of the others
        private const ulong DarkSquares = 0xAA55AA55AA55AA55;

        /// <summary>
        /// A checkmate made by the last of these moves still counts, so it has to be looked for first,
        /// see https://www.chessprogramming.org/Fifty-move_Rule
        /// </summary>
        public bool IsFiftyMoveRule() => BoardContext.HalfMoveNumber >= FiftyMoves;

        /// <summary>
        /// No sequence of moves leads to a mate: the kings alone, with one knight or bishop, or with bishops
        /// which all stand on squares of one color, see https://www.chessprogramming.org/Material#InsufficientMaterial
        /// </summary>
        public bool IsInsufficientMaterial()
        {
            if ((Both(PieceTypeEnum.Pawn) | Both(PieceTypeEnum.Rook) | Both(PieceTypeEnum.Queen)) != 0)
                return false;

            var knights = Both(PieceTypeEnum.Knight);
            var bishops = Both(PieceTypeEnum.Bishop);

            if (BitOperations.PopCount(knights | bishops) <= 1)
                return true;

            return knights == 0 && ((bishops & DarkSquares) == 0 || (bishops & ~DarkSquares) == 0);
        }

        //pieces of both players
        private ulong Both(PieceTypeEnum type) =>
            BoardContext.Pieces[MovesGenerating.BoardContext.Index(Models.Player.White, type)]
            | BoardContext.Pieces[MovesGenerating.BoardContext.Index(Models.Player.Black, type)];
    }
}
