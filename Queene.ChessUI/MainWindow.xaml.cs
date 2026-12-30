using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Threading.Tasks;
using Queene.Core;
using Queene.Core.Consts;
using Queene.Core.Converters;
using Queene.Core.Enums;
using Queene.Core.Engine.Search.Evaluation;
using Queene.Core.Fen;
using Queene.Core.Magics;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Core.Utils;
using QueeneEngine.Engine.Magics;

namespace Queene.ChessUI
{
    public partial class MainWindow : Window
    {
        private const string InitialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        private readonly Board _board;
        private readonly List<string> _history = [];
        private readonly List<Move?> _moveHistory = [];
        private readonly ObservableCollection<MoveListEntry> _moveList = [];
        private int _historyIndex;
        private byte? _selectedSquare;
        private byte? _lastMoveFrom;
        private byte? _lastMoveTo;
        private bool _isFlipped;
        private bool _isComputerThinking;
        private bool _gameEnded;

        public MainWindow()
        {
            var magics = new MagicsBinaryPersisterService();
            SquaresBetweenMasksGeneratorHelper.GenerateMasksBeetwenSquares();
            MovesContainer.InitMovesMasks(magics);

            var converter = new BoardStateToFenConverter();
            var contextConverter = new BitBoardContextConverter(converter);
            var hash = new ZorbistHash();
            hash.Init();
            _board = new Board(contextConverter, hash);

            InitializeComponent();
            BoardView.SquareClicked += SquareClick;
            MoveListGrid.ItemsSource = _moveList;
            MoveListGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "#",
                Binding = new Binding(nameof(MoveListEntry.Number)),
                Width = 36
            });
            MoveListGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "White",
                Binding = new Binding(nameof(MoveListEntry.WhiteMove)),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            });
            MoveListGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Black",
                Binding = new Binding(nameof(MoveListEntry.BlackMove)),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            });

            SetPosition(InitialFen, clearHistory: true);
        }

        private void NewGameClick(object sender, RoutedEventArgs e) => SetPosition(InitialFen, clearHistory: true);

        private void FlipBoardClick(object sender, RoutedEventArgs e)
        {
            _isFlipped = !_isFlipped;
            RefreshBoard();
        }

        private void UndoClick(object sender, RoutedEventArgs e)
        {
            if (_historyIndex == 0)
                return;

            _historyIndex--;
            SetPosition(_history[_historyIndex], clearHistory: false, startComputerMove: false);
            StatusText.Text = "Move undone";
        }

        private void RedoClick(object sender, RoutedEventArgs e)
        {
            if (_historyIndex >= _history.Count - 1)
                return;

            _historyIndex++;
            SetPosition(_history[_historyIndex], clearHistory: false, startComputerMove: false);
            StatusText.Text = "Move redone";
        }

        private void SetPositionClick(object sender, RoutedEventArgs e) => SetPosition(FenTextBox.Text, clearHistory: true);

        private void SetPosition(string fen, bool clearHistory, bool startComputerMove = true)
        {
            try
            {
                _board.NewGame(fen.Trim());
                _selectedSquare = null;

                if (clearHistory)
                {
                    _history.Clear();
                    _moveHistory.Clear();
                    _history.Add(_board.GetFen());
                    _moveHistory.Add(null);
                    _historyIndex = 0;
                }

                UpdateMoveList();
                var previousMove = _moveHistory[_historyIndex];
                _lastMoveFrom = previousMove?.GetFromSquare();
                _lastMoveTo = previousMove?.GetToSquare();
                _gameEnded = false;
                GameResultBanner.Visibility = Visibility.Collapsed;
                StatusText.Text = "Ready";
                RefreshBoard();
                if (!UpdateGameResult() && startComputerMove)
                    TryStartComputerMove();
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or IndexOutOfRangeException)
            {
                StatusText.Text = $"Invalid FEN: {ex.Message}";
            }
        }

        private void SquareClick(object? sender, byte square)
        {
            if (_gameEnded || _isComputerThinking
                || (IsComputerEnabled() && _board.BoardContext.Player.Current != GetHumanSide()))
                return;

            if (!_selectedSquare.HasValue)
            {
                if (GetPiece(square).HasValue && GetPiece(square)!.Value.player == _board.BoardContext.Player.Current)
                {
                    _selectedSquare = square;
                    SelectionText.Text = $"Selected {BoardConsts.SQUARES_NAMES[square]}";
                    RefreshBoard();
                }

                return;
            }

            if (square == _selectedSquare.Value)
            {
                _selectedSquare = null;
                SelectionText.Text = string.Empty;
                RefreshBoard();
                return;
            }

            var move = FindMove(_selectedSquare.Value, square);
            if (!move.HasValue)
            {
                StatusText.Text = "That move is not legal.";
                _selectedSquare = null;
                SelectionText.Text = string.Empty;
                RefreshBoard();
                return;
            }

            _board.MakeMove(move.Value);
            RecordCurrentPosition(move.Value);
            _selectedSquare = null;
            SelectionText.Text = string.Empty;
            StatusText.Text = $"Played {BoardConsts.SQUARES_NAMES[move.Value.GetFromSquare()]}{BoardConsts.SQUARES_NAMES[move.Value.GetToSquare()]}";
            RefreshBoard(animateLastMove: true);
            if (!UpdateGameResult())
                TryStartComputerMove();
        }

        private void RecordCurrentPosition(Move move)
        {
            if (_historyIndex < _history.Count - 1)
            {
                var positionsToRemove = _history.Count - _historyIndex - 1;
                _history.RemoveRange(_historyIndex + 1, positionsToRemove);
                _moveHistory.RemoveRange(_historyIndex + 1, positionsToRemove);
            }

            _history.Add(_board.GetFen());
            _moveHistory.Add(move);
            _historyIndex++;
            _lastMoveFrom = move.GetFromSquare();
            _lastMoveTo = move.GetToSquare();
            UpdateMoveList();
        }

        private void UpdateMoveList()
        {
            _moveList.Clear();
            if (_history.Count == 0)
                return;

            var rootFields = _history[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var moveNumber = rootFields.Length > 5 && int.TryParse(rootFields[5], out var parsedMoveNumber)
                ? parsedMoveNumber
                : 1;
            var startsWithBlack = rootFields.Length > 1 && rootFields[1] == "b";
            var currentEntry = -1;

            for (var position = 1; position < _moveHistory.Count; position++)
            {
                var ply = position - 1;
                var blackMove = (ply + (startsWithBlack ? 1 : 0)) % 2 == 1;
                var rowNumber = moveNumber + (ply + (startsWithBlack ? 1 : 0)) / 2;
                var entryIndex = _moveList.Count - 1;

                if (!blackMove || entryIndex < 0 || _moveList[entryIndex].Number != rowNumber)
                {
                    _moveList.Add(new MoveListEntry(rowNumber));
                    entryIndex = _moveList.Count - 1;
                }

                var move = _moveHistory[position];
                if (move.HasValue)
                {
                    var notation = move.Value.ToString();
                    if (blackMove)
                        _moveList[entryIndex].BlackMove = notation;
                    else
                        _moveList[entryIndex].WhiteMove = notation;
                }

                if (position == _historyIndex)
                    currentEntry = entryIndex;
            }

            MoveListGrid.SelectedItem = currentEntry >= 0 ? _moveList[currentEntry] : null;
        }

        private sealed class MoveListEntry(int number)
        {
            public int Number { get; } = number;
            public string WhiteMove { get; set; } = string.Empty;
            public string BlackMove { get; set; } = string.Empty;
        }

        private void ComputerMoveClick(object sender, RoutedEventArgs e) => StartComputerMove(force: true);

        private void ComputerSettingsChanged(object sender, RoutedEventArgs e) => TryStartComputerMove();

        private void HumanSideChanged(object sender, SelectionChangedEventArgs e) => TryStartComputerMove();

        private void SearchDepthChanged(object sender, SelectionChangedEventArgs e) => TryStartComputerMove();

        private void TryStartComputerMove() => StartComputerMove(force: false);

        private async void StartComputerMove(bool force)
        {
            if (_gameEnded || _isComputerThinking
                || (!force && (!IsComputerEnabled() || _board.BoardContext.Player.Current == GetHumanSide())))
                return;

            var depth = GetSearchDepth();
            _isComputerThinking = true;
            SetComputerControlsEnabled(false);
            ThinkingProgressBar.Visibility = Visibility.Visible;
            ThinkingText.Visibility = Visibility.Visible;
            StatusText.Text = "Computer is thinking...";

            try
            {
                var result = await Task.Run(() =>
                {
                    var search = new Queene.Core.Engine.Search.SearchEngine(_board, depth);
                    return search.Run(-Queene.Core.Engine.Search.SearchEngine.Infinity, Queene.Core.Engine.Search.SearchEngine.Infinity, depth);
                });

                if (result.Item2.Count == 0)
                {
                    UpdateGameResult();
                    return;
                }

                var move = result.Item2[0].Move;
                _board.MakeMove(move);
                RecordCurrentPosition(move);
                StatusText.Text = $"Computer played {BoardConsts.SQUARES_NAMES[move.GetFromSquare()]}{BoardConsts.SQUARES_NAMES[move.GetToSquare()]}";
                _selectedSquare = null;
                RefreshBoard(animateLastMove: true);
                UpdateGameResult();
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Computer move failed: {ex.Message}";
            }
            finally
            {
                ThinkingProgressBar.Visibility = Visibility.Collapsed;
                ThinkingText.Visibility = Visibility.Collapsed;
                _isComputerThinking = false;
                SetComputerControlsEnabled(true);
            }
        }

        private bool IsComputerEnabled() => ComputerEnabledCheckBox?.IsChecked == true;

        private byte GetHumanSide()
        {
            return (HumanSideComboBox?.SelectedItem as ComboBoxItem)?.Tag is string tag && byte.TryParse(tag, out var side)
                ? side
                : Player.White;
        }

        private int GetSearchDepth()
        {
            return (SearchDepthComboBox?.SelectedItem as ComboBoxItem)?.Tag is string tag && int.TryParse(tag, out var depth)
                ? depth
                : 2;
        }

        private void SetComputerControlsEnabled(bool enabled)
        {
            MainToolbar.IsEnabled = enabled;
            ComputerEnabledCheckBox.IsEnabled = enabled;
            HumanSideComboBox.IsEnabled = enabled;
            SearchDepthComboBox.IsEnabled = enabled;
            ComputerMoveButton.IsEnabled = enabled;
            BoardView.IsEnabled = enabled;
        }

        private Move? FindMove(byte from, byte to)
        {
            var moves = _board.GenerateMoves();
            Move? queenPromotion = null;

            foreach (var move in moves)
            {
                if (move.GetFromSquare() != from || move.GetToSquare() != to)
                    continue;

                if (!move.IsPromotionMove())
                    return move;

                if (move.GetPromotionPieceType() == PieceTypeEnum.Queen)
                    queenPromotion = move;
            }

            return queenPromotion;
        }

        private (byte player, PieceTypeEnum piece)? GetPiece(byte square)
        {
            ulong mask = 1UL << square;
            for (byte player = 0; player <= 1; player++)
            {
                var pieces = _board.BoardContext.Pieces[player];
                for (byte piece = (byte)PieceTypeEnum.Knight; piece <= (byte)PieceTypeEnum.King; piece++)
                    if ((pieces[piece] & mask) != 0)
                        return (player, (PieceTypeEnum)piece);
            }

            return null;
        }

        private bool UpdateGameResult()
        {
            var legalMoves = _board.GenerateMoves();
            string? result = null;

            if (legalMoves.Length == 0)
            {
                result = _board.BoardContext.IsCheck
                    ? GetWinnerMessage(_board.BoardContext.Player.Oponnent)
                    : "Draw";
            }
            else if (MaterialEvaluation.IsInsufficientMaterial(_board.BoardContext))
            {
                result = "Draw";
            }
            else if (_board.BoardContext.HalfMoveNumber >= 150)
            {
                result = "Draw";
            }
            else if (_historyIndex >= 0 && CountRepeatedPositions() >= 3)
            {
                result = "Draw";
            }

            _gameEnded = result is not null;
            GameResultBanner.Visibility = _gameEnded ? Visibility.Visible : Visibility.Collapsed;
            if (_gameEnded)
            {
                GameResultText.Text = result;
                StatusText.Text = result;
            }

            return _gameEnded;
        }

        private string GetWinnerMessage(byte winner)
        {
            if (!IsComputerEnabled())
                return winner == Player.White ? "White won" : "Black won";

            return winner == GetHumanSide() ? "You won" : "You lost";
        }

        private int CountRepeatedPositions()
        {
            var currentPosition = GetPositionKey(_board.GetFen());
            return _history.Take(_historyIndex + 1).Count(fen => GetPositionKey(fen) == currentPosition);
        }

        private static string GetPositionKey(string fen)
        {
            var fields = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return string.Join(' ', fields.Take(4));
        }

        private void RefreshBoard(bool animateLastMove = false)
        {
            var context = _board.BoardContext;
            BoardView.UpdatePosition(_board, _selectedSquare, _lastMoveFrom, _lastMoveTo, _isFlipped, animateLastMove);

            TurnText.Text = $"Turn: {(context.Player.Current == Player.White ? "White" : "Black")}";
            CurrentFenTextBox.Text = _board.GetFen();
            FenTextBox.Text = CurrentFenTextBox.Text;
        }
    }
}

