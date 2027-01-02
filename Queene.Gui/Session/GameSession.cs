using Queene.Core;
using Queene.Core.Enums;
using Queene.Core.Exceptions;
using Queene.Core.Models;
using Queene.Core.Notation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Queene.Gui.Session
{
    /// <summary>
    /// The game shown in the window: its position, the made moves and the moves which can be made again.
    /// Has no graphics.
    /// </summary>
    public sealed class GameSession
    {

        private readonly record struct Entry(Move Move, string San);

        private readonly IQueeneGame _game;
        private readonly List<Entry> _made = [];
        private readonly Stack<Entry> _undone = new();

        //of the first position, the move list counts from there
        private int _firstMoveNumber;
        private bool _blackStarts;
        private string _startFen;

        public GameSession(IQueeneGame game)
        {
            ArgumentNullException.ThrowIfNull(game);

            _game = game;
            NewGame();
        }

        /// <summary>
        /// Moves which can be played in the position
        /// </summary>
        public IReadOnlyList<Move> LegalMoves { get; private set; } = [];

        public GameStatus Status { get; private set; }

        /// <summary>
        /// Raised after every change of the position
        /// </summary>
        public event Action Changed;

        public string Fen => _game.GetFen();

        public bool IsWhiteToMove => _game.Context.Player.Current == Player.White;

        public Move? LastMove => _made.Count == 0 ? null : _made[^1].Move;

        /// <summary>
        /// The move which Redo makes
        /// </summary>
        public Move? NextMove => _undone.Count == 0 ? null : _undone.Peek().Move;

        /// <summary>
        /// Moves made since the first position, without the ones taken back
        /// </summary>
        public int MadeCount => _made.Count;

        public bool StartedWithWhite => !_blackStarts;

        /// <summary>
        /// The first position, which the made moves lead from
        /// </summary>
        public string StartFen => _startFen;

        public IReadOnlyList<Move> MadeMoves => _made.Select(x => x.Move).ToArray();

        public bool IsCheck { get; private set; }

        public bool CanUndo => _made.Count > 0;

        public bool CanRedo => _undone.Count > 0;

        public IReadOnlyList<MoveRow> MoveRows
        {
            get
            {
                var rows = new List<MoveRow>();
                //the place of the first move is skipped when black starts
                var offset = _blackStarts ? 1 : 0;

                for (int i = 0; i < _made.Count; i++)
                {
                    var half = i + offset;

                    if (half % 2 == 0)
                        rows.Add(new MoveRow(_firstMoveNumber + half / 2, _made[i].San, ""));
                    else if (rows.Count == 0)
                        rows.Add(new MoveRow(_firstMoveNumber, "...", _made[i].San));
                    else
                        rows[^1] = rows[^1] with { Black = _made[i].San };
                }

                return rows;
            }
        }

        /// <returns>Piece on the square, null when it is empty. Square 0 is h1.</returns>
        public (PieceTypeEnum Type, bool IsWhite)? PieceAt(int square)
        {
            var context = _game.Context;

            if ((context.OccupiedSquares & (1UL << square)) == 0)
                return null;

            var isWhite = context.GetPieceType(square, Player.White) != PieceTypeEnum.Empty;

            return (context.Squares[square], isWhite);
        }

        public void NewGame()
        {
            _game.NewGame();
            Reset();
        }

        /// <summary>
        /// Starts a game from the position. The current one stays when the position is not accepted.
        /// </summary>
        /// <param name="error">Why the position is not accepted, null when it is</param>
        public bool TrySetPosition(string fen, out string error)
        {
            try
            {
                _game.SetupPosition(fen);
            }
            catch (FenValidationException ex)
            {
                error = ex.Message;

                return false;
            }

            Reset();
            error = null;

            return true;
        }

        /// <param name="move">One of LegalMoves</param>
        public void Play(Move move)
        {
            if (!LegalMoves.Contains(move))
                throw new ArgumentException($"Move {move} is not legal", nameof(move));

            var entry = new Entry(move, SanFormatter.Format(_game, move));

            //a new move replaces the ones which were taken back
            _undone.Clear();
            Make(entry);
        }

        public bool Undo()
        {
            if (!CanUndo || !_game.UnmakeMove())
                return false;

            _undone.Push(_made[^1]);
            _made.RemoveAt(_made.Count - 1);
            Refresh();

            return true;
        }

        public bool Redo()
        {
            if (!CanRedo)
                return false;

            Make(_undone.Pop());

            return true;
        }

        private void Make(Entry entry)
        {
            _game.MakeMove(entry.Move);
            _made.Add(entry);
            Refresh();
        }

        private void Reset()
        {
            _made.Clear();
            _undone.Clear();
            _firstMoveNumber = _game.Context.FullMoveNumber;
            _blackStarts = !IsWhiteToMove;
            _startFen = Fen;
            Refresh();
        }

        private void Refresh()
        {
            LegalMoves = _game.GenerateMoves();

            IsCheck = _game.Context.IsCheck;

            if (LegalMoves.Count == 0)
                Status = IsCheck ? GameStatus.Checkmate : GameStatus.Stalemate;
            else
                Status = IsCheck ? GameStatus.Check : GameStatus.Playing;
            //a mate or a stalemate stays what it is
            if (Status is GameStatus.Check or GameStatus.Playing && FindDraw() is { } draw)
            {
                Status = draw;
                LegalMoves = [];
            }

                Changed?.Invoke();
        }

        private GameStatus? FindDraw()
        {
            if (_game.IsInsufficientMaterial())
                return GameStatus.InsufficientMaterial;

            if (_game.IsFiftyMoveRule())
                return GameStatus.FiftyMoves;

            //the third time the position is on the board
            return _game.CountRepetitions() >= 2 ? GameStatus.Repetition : null;
        }
    }
}
