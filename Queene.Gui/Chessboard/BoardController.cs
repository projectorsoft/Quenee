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
    /// What is done on the board: selecting a piece, making its move, taking it back, and animating all of these.
    /// Has no graphics.
    /// </summary>
    public sealed class BoardController
    {
        private static readonly PieceTypeEnum[] PromotionPieces =
            [PieceTypeEnum.Queen, PieceTypeEnum.Knight, PieceTypeEnum.Rook, PieceTypeEnum.Bishop];

        public BoardController(GameSession session)
        {
            Session = session;
            //a selection or an animation does not belong to another position
            session.Changed += Reset;
        }

        public GameSession Session { get; }

        /// <summary>
        /// Black is at the bottom. A view of the board only, the position stays.
        /// </summary>
        public bool IsFlipped { get; set; }

        public int? Selected { get; private set; }

        /// <summary>
        /// Squares the selected piece can move to
        /// </summary>
        public IReadOnlyList<int> Targets { get; private set; } = [];

        public MoveAnimation Animation { get; private set; }

        /// <summary>
        /// Pieces to choose from while a pawn waits to be promoted, each on its square. Empty at other times.
        /// </summary>
        public IReadOnlyList<(int Square, Piece Piece)> PromotionChoices { get; private set; } = [];

        public void Click(int square)
        {
            //a click does not wait for the last move to arrive
            Animation = null;

            if (PromotionChoices.Count > 0)
            {
                Choose(square);
                return;
            }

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

        public void Undo()
        {
            if (Session.LastMove is not { } move || !Session.Undo())
                return;

            //the pieces stand where they were before the move, so its animation can be made and turned around.
            //A captured piece is back on the board, so it is not a part of it.
            var slides = CreateAnimation(move).Slides.Select(s => s with { From = s.To, To = s.From }).ToArray();
            Animation = new MoveAnimation(slides, null);
        }

        public void Redo()
        {
            if (Session.NextMove is not { } move)
                return;

            var animation = CreateAnimation(move);

            Session.Redo();
            Animation = animation;
        }

        public void Update(TimeSpan elapsed)
        {
            Animation?.Update(elapsed);

            if (Animation?.IsFinished == true)
                Animation = null;
        }

        private void Reset()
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
            PromotionChoices = [];
        }

        private void Play(int from, int to)
        {
            var moves = MovesBetween(from, to);

            if (moves.Length == 1)
                Play(moves[0]);
            else
                ShowPromotionChoices(to);
        }

        /// <summary>
        /// Makes the move with its animation
        /// </summary>
        public void Play(Move move)
        {
            var animation = CreateAnimation(move);

            Session.Play(move);
            Animation = animation;
            ClearSelection();
        }

        private Move[] MovesBetween(int from, int to) =>
            Session.LegalMoves.Where(m => m.GetFromSquare() == from && m.GetToSquare() == to).ToArray();

        //a column from the promotion square towards the own side
        private void ShowPromotionChoices(int to)
        {
            var isWhite = Session.IsWhiteToMove;
            var step = isWhite ? -8 : 8;

            PromotionChoices = PromotionPieces.Select((type, i) => (to + i * step, new Piece(type, isWhite))).ToArray();
            //the pawn stays selected until the piece is chosen
            Targets = [];
        }

        //a click next to the choices gives up the move
        private void Choose(int square)
        {
            var choices = PromotionChoices;
            var from = Selected.Value;

            ClearSelection();

            foreach (var (choiceSquare, piece) in choices)
                if (choiceSquare == square)
                {
                    //the first choice stands on the promotion square
                    Play(MovesBetween(from, choices[0].Square).First(m => m.GetPromotionPieceType() == piece.Type));
                    return;
                }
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
