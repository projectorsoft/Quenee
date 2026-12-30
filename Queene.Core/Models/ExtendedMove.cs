using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.MovesGenerating;
using System;

namespace Queene.Core.Models
{
    public struct ExtendedMove
    {
        public Move Move { get; private set; }
        public byte From { get; private set; }
        public byte To { get; private set; }
        public PieceTypeEnum PieceType { get; private set; }
        /// <summary>
        /// Captured piece type, Empty when the move is not a capture
        /// </summary>
        public PieceTypeEnum Captured { get; private set; }

        /// <summary>
        /// Piece type after promotion, Empty when the move is not a promotion
        /// </summary>
        public PieceTypeEnum PromotedTo { get; private set; }
        public MoveTypeEnum MoveType { get; private set; }
        public int Value { get; set; }

        /// <summary>
        /// Board hash before the move, restored on unmake
        /// </summary>
        public ulong PreviousHash { get; private set; }

        /// <summary>
        /// Castling rights before the move, restored on unmake
        /// </summary>
        public byte PreviousCastlingRights { get; private set; }

        /// <summary>
        /// Half move number before the move, restored on unmake
        /// </summary>
        public byte PreviousHalfMoveNumber { get; private set; }

        public byte? EnPassanteSquare { get; set; }

        /// <summary>
        /// Square of the captured piece, valid only for captures
        /// </summary>
        public byte CaptureSquare { get; set; }

        public bool IsCapture => Captured != PieceTypeEnum.Empty;

        public bool IsCastleKingSideMove => MoveType == MoveTypeEnum.Castle && To < From;
        public bool IsCastleQueenSideMove => MoveType == MoveTypeEnum.Castle && To > From;

        public ExtendedMove(Move move, BoardContext context)
        {
            Move = move;
            From = move.GetFromSquare();
            To = move.GetToSquare();
            MoveType = move.GetMoveType();

            if (MoveType == MoveTypeEnum.Promotion)
                PromotedTo = move.GetPromotionPieceType();
            else
                PromotedTo = PieceTypeEnum.Empty;

            PieceType = context.GetPieceType(From, context.Player.Current);

            //differs from To only for en passant
            CaptureSquare = MoveType != MoveTypeEnum.EnPassante
                ? To
                : context.Player.Current == Player.White ? BoardConsts.SQUARES_BACKWARD[To] : BoardConsts.SQUARES_FORWARD[To];

            //the destination of a castling move is always empty
            Captured = context.GetPieceType(CaptureSquare, context.Player.Oponnent);

            EnPassanteSquare = context.EnPassantSquare;
            PreviousHash = context.Hash;
            PreviousCastlingRights = context.CastlingRights;
            PreviousHalfMoveNumber = context.HalfMoveNumber;
        }

        public bool IsPawnDoubleMove()
        {
            if (PieceType != PieceTypeEnum.Pawn)
                return false;

            return Math.Abs(To - From) == 16;
        }

        public override string ToString()
        {
            //if (MoveType == MoveTypeEnum.Castle)
            //    return IsCastleKingSideMove ? "O-O" : "O-O-O";

            //if (Captured.HasValue)
            //{
            //    var str = $"{BoardConsts.PIECE_TYPE_SYMBOL[PieceType]}{BoardConsts.SQUARES_NAMES[From]}x{BoardConsts.PIECE_TYPE_SYMBOL[Captured.Value]}{BoardConsts.SQUARES_NAMES[To]}({Captured})";

            //    if (PromotedTo.HasValue)
            //        str += $":{BoardConsts.PIECE_TYPE_SYMBOL[PromotedTo.Value]}";

            //    return str;
            //}

            //return $"{BoardConsts.PIECE_TYPE_SYMBOL[PieceType]}{BoardConsts.SQUARES_NAMES[From]}-{BoardConsts.SQUARES_NAMES[To]}";

            return $"{BoardConsts.SQUARES_NAMES[From]}{BoardConsts.SQUARES_NAMES[To]}";
        }
    }
}
