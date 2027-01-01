using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Pieces;
using Queene.Gui.Session;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Queene.Gui.Chessboard
{
    /// <summary>
    /// What clicks on the board do: selecting a piece, making its move and animating it.
    /// Has no graphics.
    /// </summary>
    public sealed class BoardController(GameSession session)
    {
        public GameSession Session { get; } = session;

        public int? Selected { get; private set; }

        /// <summary>
        /// Squares the selected piece can move to
        /// </summary>
        public IReadOnlyList<int> Targets { get; private set; } = [];

        public MoveAnimation Animation { get; private set; }

        public void Click(int square)
        {
            //a click does not wait for the last move to arrive
            Animation = null;

            if (Selected is int from && Targets.Contains(square))
            {
                Play(from, square);
                return;
            }

            var piece = Session.PieceAt(square);

            if (square != Selected && piece?.IsWhite == Session.IsWhiteToMove)
                Select(square);
            else
                ClearSelection();
        }

        public void Update(TimeSpan elapsed)
        {
            Animation?.Update(elapsed);

            if (Animation?.IsFinished == true)
                Animation = null;
        }

        /// <summary>
        /// Needed after the position is changed other than by a click
        /// </summary>
        public void Reset()
        {
            Animation = null;
            ClearSelection();
        }

        private void Select(int square)
        {
            Selected = square;
            Targets = Session.LegalMoves
                .Where(m => m.GetFromSquare() == square)
                .Select(m => (int)m.GetToSquare())
                .Distinct()
                .ToArray();
        }

        private void ClearSelection()
        {
            Selected = null;
            Targets = [];
        }

        private void Play(int from, int to)
        {
            var moves = Session.LegalMoves.Where(m => m.GetFromSquare() == from && m.GetToSquare() == to).ToArray();
            //a pawn becomes a queen until there is a popup to choose the piece
            var move = moves.Length == 1 ? moves[0] : moves.First(m => m.GetPromotionPieceType() == PieceTypeEnum.Queen);

            var animation = CreateAnimation(move);

            Session.Play(move);
            Animation = animation;
            ClearSelection();
        }

        //made before the move, while the pieces stand where they were
        private MoveAnimation CreateAnimation(Move move)
        {
            int from = move.GetFromSquare();
            int to = move.GetToSquare();
            var piece = PieceOn(from).Value;
            var slides = new List<Slide> { new(piece, from, to) };

            if (move.IsCastleMove())
            {
                var player = piece.IsWhite ? Player.White : Player.Black;
                //bit 0 is h1, so the destination of the king side castling is the lower square
                var isKingSide = to < from;

                slides.Add(new Slide(new Piece(PieceTypeEnum.Rook, piece.IsWhite),
                    isKingSide ? Rook.KingSideSourceSquare[player] : Rook.QueenSideSourceSquare[player],
                    isKingSide ? Rook.KingSideDestinationSquare[player] : Rook.QueenSideDestinationSquare[player]));

                return new MoveAnimation(slides, null);
            }

            //the pawn captured en passant stands behind the target square
            var captureSquare = !move.IsEnPassantMove() ? to : piece.IsWhite ? to - 8 : to + 8;
            CapturedPiece? captured = PieceOn(captureSquare) is Piece victim ? new(victim, captureSquare) : null;

            return new MoveAnimation(slides, captured);
        }

        private Piece? PieceOn(int square) =>
            Session.PieceAt(square) is var (type, isWhite) ? new Piece(type, isWhite) : null;
    }
}
