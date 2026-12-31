using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Pieces;
using QueeneEngine.Engine.Magics;
using System;
using System.Numerics;

namespace Queene.Core.Engine.Search
{
    /// <summary>
    /// Material won or lost by the series of captures a move starts on its destination square, when both
    /// sides capture with their least valuable piece first and may stop at any time. Nothing is moved on the board.
    /// Pins are not taken into account. See https://www.chessprogramming.org/SEE_-_The_Swap_Algorithm
    /// </summary>
    public static class StaticExchangeEvaluation
    {
        private const ulong FileA = 0x8080808080808080;
        private const ulong FileH = 0x0101010101010101;
        private const ulong PromotionRanks = BoardConsts.RANK_1_FULL_STATE | BoardConsts.RANK_8_FULL_STATE;

        //the least valuable first
        private static readonly PieceTypeEnum[] AttackerOrder =
        [
            PieceTypeEnum.Pawn, PieceTypeEnum.Knight, PieceTypeEnum.Bishop,
            PieceTypeEnum.Rook, PieceTypeEnum.Queen, PieceTypeEnum.King
        ];

        //indexed by PieceTypeEnum
        private static readonly int[] Values =
        [
            Knight.Value, Bishop.Value, Rook.Value, Queen.Value, Pawn.Value, King.Value
        ];

        public static int Value(PieceTypeEnum pieceType) => Values[(int)pieceType];

        /// <param name="context">Position before the move</param>
        /// <param name="move">Capture or quiet move of the side to move</param>
        /// <returns>Score in centipawns for the side to move, negative when the move loses material</returns>
        public static int Evaluate(BoardContext context, Move move)
        {
            //castling can not leave the rook or the king to be captured
            if (move.GetMoveType() == MoveTypeEnum.Castle)
                return 0;

            int player = context.Player.Current;
            int to = move.GetToSquare();
            var target = 1UL << to;
            var occupied = context.OccupiedSquares & ~(1UL << move.GetFromSquare());
            var onSquare = context.Squares[move.GetFromSquare()]; //piece which can be captured next

            //one entry per capture, there are at most 32 pieces
            Span<int> gain = stackalloc int[32];

            if (move.GetMoveType() == MoveTypeEnum.EnPassante)
            {
                occupied &= ~(1UL << (player == Player.White ? to - 8 : to + 8));
                gain[0] = Value(PieceTypeEnum.Pawn);
            }
            else
            {
                var victim = context.GetPieceType(to, context.Player.Oponnent);
                gain[0] = victim == PieceTypeEnum.Empty ? 0 : Value(victim);
            }

            if (move.GetMoveType() == MoveTypeEnum.Promotion)
            {
                onSquare = move.GetPromotionPieceType();
                gain[0] += Value(onSquare) - Value(PieceTypeEnum.Pawn);
            }

            var diagonal = Both(context, PieceTypeEnum.Bishop) | Both(context, PieceTypeEnum.Queen);
            var straight = Both(context, PieceTypeEnum.Rook) | Both(context, PieceTypeEnum.Queen);
            var attackers = Attackers(context, to, occupied, diagonal, straight);
            var side = player ^ 1;
            var depth = 0;

            while (TryGetLeastValuable(context, attackers, side, out var from, out var attacker))
            {
                //the king can not capture a defended piece
                if (attacker == PieceTypeEnum.King && (attackers & context.Pieces[BoardContext.Index(side ^ 1, PieceTypeEnum.All)]) != 0)
                    break;

                depth++;
                //gain if the capturing piece is not taken back
                gain[depth] = Value(onSquare) - gain[depth - 1];
                onSquare = attacker;

                if (attacker == PieceTypeEnum.Pawn && (target & PromotionRanks) != 0)
                {
                    onSquare = PieceTypeEnum.Queen;
                    gain[depth] += Value(PieceTypeEnum.Queen) - Value(PieceTypeEnum.Pawn);
                }

                occupied ^= from;

                //a slider standing behind the capturing piece attacks the square now
                attackers = (attackers | SliderAttackers(to, occupied, diagonal, straight)) & occupied;
                side ^= 1;
            }

            //from the last capture back: each side captures only when it is better than stopping
            for (; depth > 0; depth--)
                gain[depth - 1] = -Math.Max(-gain[depth - 1], gain[depth]);

            return gain[0];
        }

        private static ulong Both(BoardContext context, PieceTypeEnum pieceType) =>
            context.Pieces[BoardContext.Index(Player.White, pieceType)] | context.Pieces[BoardContext.Index(Player.Black, pieceType)];

        private static ulong SliderAttackers(int square, ulong occupied, ulong diagonal, ulong straight) =>
            (Slider.GetAttacks(occupied, MovesContainer.BishopMagics[square]) & diagonal)
            | (Slider.GetAttacks(occupied, MovesContainer.RookMagics[square]) & straight);

        /// <summary>
        /// Pieces of both sides which attack the square
        /// </summary>
        private static ulong Attackers(BoardContext context, int square, ulong occupied, ulong diagonal, ulong straight)
        {
            var target = 1UL << square;

            //pawns are found by looking from the square in the direction opposite to their captures
            var whitePawns = (((target >> 9) & ~FileA) | ((target >> 7) & ~FileH))
                & context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Pawn)];
            var blackPawns = (((target << 7) & ~FileA) | ((target << 9) & ~FileH))
                & context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Pawn)];

            var attackers = whitePawns | blackPawns
                | (MovesContainer.KnightMoves[square] & Both(context, PieceTypeEnum.Knight))
                | (MovesContainer.KingMoves[square] & Both(context, PieceTypeEnum.King))
                | SliderAttackers(square, occupied, diagonal, straight);

            return attackers & occupied;
        }

        private static bool TryGetLeastValuable(BoardContext context, ulong attackers, int side, out ulong from, out PieceTypeEnum pieceType)
        {
            foreach (var type in AttackerOrder)
            {
                var pieces = attackers & context.Pieces[BoardContext.Index(side, type)];

                if (pieces != 0)
                {
                    from = 1UL << BitOperations.TrailingZeroCount(pieces);
                    pieceType = type;

                    return true;
                }
            }

            from = 0;
            pieceType = PieceTypeEnum.Empty;

            return false;
        }
    }
}
