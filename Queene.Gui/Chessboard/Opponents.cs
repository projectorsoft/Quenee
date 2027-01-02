using Queene.Gui.Session;
using System;
using System.Threading;
using System.Threading.Tasks;
using Queene.Core.Models;

namespace Queene.Gui.Chessboard
{
    /// <summary>
    /// Who plays the game: two people, or a person against the computer. Makes the moves of the computer
    /// and takes back or repeats its moves together with the ones of the person.
    /// </summary>
    public sealed class Opponents
    {
        public const int MinDepth = 2;
        public const int MaxDepth = 16;
        //a move takes a few seconds at most
        public const int DefaultDepth = 10;

        private enum Replay { None, Undo, Redo }

        private readonly BoardController _board;
        private readonly FindMove _findMove;

        private Task<Move?> _search;
        private CancellationTokenSource _cancellation;
        //the second move of an undo or redo, made when the first one has been animated
        //the search was stopped by the person, its move is still wanted
        private bool _isStopped;
        //the person asked for a move of the own side
        private bool _isRequested;
        private Replay _replay;
        private int _depth = DefaultDepth;

        public Opponents(BoardController board, FindMove findMove)
        {
            _board = board;
            _findMove = findMove;
            //a search of another position is of no use
            Session.Changed += () =>
            {
                _isRequested = false;
                Discard();
            };
        }

        private GameSession Session => _board.Session;

        /// <summary>
        /// Half moves the computer looks ahead, every two of them take several times longer
        /// </summary>
        public int Depth
        {
            get => _depth;
            set
            {
                var depth = Math.Clamp(value, MinDepth, MaxDepth);

                if (depth == _depth)
                    return;

                _depth = depth;
                //the move being searched is searched again
                Discard();
            }
        }

        /// <summary>
        /// Color of the person playing against the computer, null when two people play
        /// </summary>
        public bool? HumanIsWhite { get; private set; }

        public bool IsComputerTurn => HumanIsWhite is { } human && human != Session.IsWhiteToMove;

        public bool IsThinking => _search != null && !_cancellation.IsCancellationRequested;

        //the first move of the computer can not be taken back, it would only make it again
        public bool CanUndo => Session.MadeCount > (HumanIsWhite is { } human && human != Session.StartedWithWhite ? 1 : 0);

        public bool CanRedo => Session.CanRedo;

        /// <summary>
        /// The computer can be asked to move for the side on turn
        /// </summary>
        public bool CanMoveNow => !IsComputerTurn && !_isRequested && Session.LegalMoves.Count > 0;

        /// <param name="humanIsWhite">Null for two people</param>
        public void NewGame(bool? humanIsWhite)
        {
            HumanIsWhite = humanIsWhite;
            //the person sees the board from the own side
            _board.IsFlipped = humanIsWhite == false;
            _replay = Replay.None;
            Session.NewGame();
        }

        public void Undo()
        {
            if (!CanUndo)
                return;

            _replay = Replay.None;
            _board.Undo();

            if (IsComputerTurn)
                _replay = Replay.Undo;
        }

        public void Redo()
        {
            if (!CanRedo)
                return;

            _replay = Replay.None;
            _board.Redo();

            if (IsComputerTurn && CanRedo)
                _replay = Replay.Redo;
        }

        /// <summary>
        /// The computer finds and makes a move for the side on turn, also when two people play
        /// </summary>
        public void MoveNow()
        {
            if (CanMoveNow)
                _isRequested = true;
        }

        /// <summary>
        /// The computer makes the best move it has found until now
        /// </summary>
        public void StopThinking()
        {
            if (!IsThinking)
                return;

            _isStopped = true;
            _cancellation.Cancel();
        }

        //the move being searched is not wanted any more
        private void Discard()
        {
            _isStopped = false;
            _cancellation?.Cancel();
        }

        /// <summary>
        /// Called on every frame
        /// </summary>
        /// <param name="isPaused">Nothing moves, for example while a popup is open</param>
        public void Update(bool isPaused)
        {
            if (_search != null)
            {
                //one search at a time, a cancelled one ends shortly
                var isWanted = _isStopped || !_cancellation.IsCancellationRequested;

                if (!_search.IsCompleted || (isPaused && isWanted) || _board.Animation != null)
                    return;

                var search = _search;
                _search = null;
                _cancellation.Dispose();
                _cancellation = null;

                _isStopped = false;

                //a search cancelled before its start has no result at all
                if (!isWanted || search.IsCanceled)
                    return;

                //a failed search throws here, instead of leaving the computer silent
                if (search.GetAwaiter().GetResult() is { } move)
                    _board.Play(move);

                return;
            }

            if (isPaused || _board.Animation != null)
                return;

            var replay = _replay;
            _replay = Replay.None;

            //not when the position has changed in another way in the meantime
            if (replay == Replay.Undo && IsComputerTurn)
                _board.Undo();
            else if (replay == Replay.Redo && IsComputerTurn)
                _board.Redo();
            else if ((IsComputerTurn || _isRequested) && Session.LegalMoves.Count > 0)
            {
                _cancellation = new CancellationTokenSource();
                _search = _findMove(Session.StartFen, Session.MadeMoves, Depth, _cancellation.Token);
            }
        }
    }
}
