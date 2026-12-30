using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Queene.Core;
using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;

namespace Queene.ChessUI
{
    public sealed class ChessBoardView : FrameworkElement
    {
        private static readonly Brush LightSquare = new SolidColorBrush(Color.FromRgb(163, 194, 231));
        private static readonly Brush DarkSquare = new SolidColorBrush(Color.FromRgb(92, 131, 154));
        private static readonly Brush LastMoveBrush = new SolidColorBrush(Color.FromArgb(125, 218, 165, 59));
        private static readonly Brush SelectedBrush = new SolidColorBrush(Color.FromArgb(145, 0, 204, 255));
        private static readonly Brush LightPieceBrush = new SolidColorBrush(Color.FromRgb(252, 252, 255));
        private static readonly Brush LightPieceOutline = new SolidColorBrush(Color.FromRgb(0, 68, 170));
        private static readonly Brush DarkPieceBrush = new SolidColorBrush(Color.FromRgb(41, 40, 54));
        private static readonly Brush DarkPieceOutline = new SolidColorBrush(Color.FromRgb(163, 194, 231));
        private static readonly Brush PieceShadow = new SolidColorBrush(Color.FromArgb(110, 0, 35, 90));
        private static readonly IReadOnlyDictionary<(byte player, PieceTypeEnum piece), string> Symbols =
            new Dictionary<(byte, PieceTypeEnum), string>
            {
                [(Player.White, PieceTypeEnum.King)] = "♔",
                [(Player.White, PieceTypeEnum.Queen)] = "♕",
                [(Player.White, PieceTypeEnum.Rook)] = "♖",
                [(Player.White, PieceTypeEnum.Bishop)] = "♗",
                [(Player.White, PieceTypeEnum.Knight)] = "♘",
                [(Player.White, PieceTypeEnum.Pawn)] = "♙",
                [(Player.Black, PieceTypeEnum.King)] = "♚",
                [(Player.Black, PieceTypeEnum.Queen)] = "♛",
                [(Player.Black, PieceTypeEnum.Rook)] = "♜",
                [(Player.Black, PieceTypeEnum.Bishop)] = "♝",
                [(Player.Black, PieceTypeEnum.Knight)] = "♞",
                [(Player.Black, PieceTypeEnum.Pawn)] = "♟"
            };

        private static readonly TimeSpan MoveAnimationDuration = TimeSpan.FromMilliseconds(220);
        private readonly (byte player, PieceTypeEnum piece)?[] _pieces = new (byte, PieceTypeEnum)?[64];
        private byte? _selectedSquare;
        private byte? _lastMoveFrom;
        private byte? _lastMoveTo;
        private (byte player, PieceTypeEnum piece)? _movingPiece;
        private DateTime _animationStartedAt;
        private bool _isFlipped;

        public event EventHandler<byte>? SquareClicked;

        public ChessBoardView()
        {
            SnapsToDevicePixels = true;
            UseLayoutRounding = true;
            CacheMode = new BitmapCache();
        }

        public void UpdatePosition(Board board, byte? selectedSquare, byte? lastMoveFrom, byte? lastMoveTo, bool isFlipped,
            bool animateLastMove = false)
        {
            StopMoveAnimation();
            var movingPiece = animateLastMove && lastMoveFrom.HasValue && lastMoveTo.HasValue
                ? _pieces[lastMoveFrom.Value]
                : null;

            Array.Clear(_pieces);
            for (byte player = 0; player <= 1; player++)
            {
                var playerPieces = board.BoardContext.Pieces[player];
                for (byte piece = (byte)PieceTypeEnum.Knight; piece <= (byte)PieceTypeEnum.King; piece++)
                {
                    var squares = playerPieces[piece];
                    while (squares != 0)
                    {
                        var square = (byte)System.Numerics.BitOperations.TrailingZeroCount(squares);
                        _pieces[square] = (player, (PieceTypeEnum)piece);
                        squares &= squares - 1;
                    }
                }

                var pawns = playerPieces[(byte)PieceTypeEnum.Pawn];
                while (pawns != 0)
                {
                    var square = (byte)System.Numerics.BitOperations.TrailingZeroCount(pawns);
                    _pieces[square] = (player, PieceTypeEnum.Pawn);
                    pawns &= pawns - 1;
                }
            }

            _selectedSquare = selectedSquare;
            _lastMoveFrom = lastMoveFrom;
            _lastMoveTo = lastMoveTo;
            _isFlipped = isFlipped;

            if (movingPiece.HasValue && lastMoveFrom.HasValue && lastMoveTo.HasValue)
            {
                _movingPiece = movingPiece;
                _animationStartedAt = DateTime.UtcNow;
                CompositionTarget.Rendering += OnRendering;
            }

            InvalidateVisual();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(640, 640);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            var side = Math.Min(ActualWidth, ActualHeight);
            if (side <= 0)
                return;

            var left = (ActualWidth - side) / 2;
            var top = (ActualHeight - side) / 2;
            var squareSize = side / 8;
            drawingContext.DrawRectangle(Brushes.White, null, new Rect(left, top, side, side));

            for (var row = 0; row < 8; row++)
            {
                for (var column = 0; column < 8; column++)
                {
                    var square = GetSquare(row, column);
                    var rect = new Rect(left + column * squareSize, top + row * squareSize, squareSize, squareSize);
                    drawingContext.DrawRectangle((row + column) % 2 == 0 ? LightSquare : DarkSquare,
                        null, rect);

                    if (_lastMoveFrom == square || _lastMoveTo == square)
                        drawingContext.DrawRectangle(LastMoveBrush, null, rect);
                    if (_selectedSquare == square)
                        drawingContext.DrawRectangle(SelectedBrush, null, rect);

                    var piece = _pieces[square];
                    if (piece.HasValue && (!IsAnimating || square != _lastMoveTo))
                        DrawPiece(drawingContext, Symbols[(piece.Value.player, piece.Value.piece)],
                            piece.Value.player, rect);
                }
            }

            if (IsAnimating && _lastMoveFrom.HasValue && _lastMoveTo.HasValue && _movingPiece.HasValue)
            {
                var progress = Math.Clamp((DateTime.UtcNow - _animationStartedAt).TotalMilliseconds
                    / MoveAnimationDuration.TotalMilliseconds, 0, 1);
                var from = GetSquareCenter(_lastMoveFrom.Value, left, top, squareSize);
                var to = GetSquareCenter(_lastMoveTo.Value, left, top, squareSize);
                var center = new Point(from.X + (to.X - from.X) * progress, from.Y + (to.Y - from.Y) * progress);
                var movingRect = new Rect(center.X - squareSize / 2, center.Y - squareSize / 2, squareSize, squareSize);
                DrawPiece(drawingContext, Symbols[(_movingPiece.Value.player, _movingPiece.Value.piece)],
                    _movingPiece.Value.player, movingRect);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var square = GetSquareAt(e.GetPosition(this));
            Cursor = square.HasValue && _pieces[square.Value].HasValue
                ? Cursors.Hand
                : Cursors.Arrow;
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            Cursor = Cursors.Arrow;
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            var square = GetSquareAt(e.GetPosition(this));
            if (!square.HasValue)
                return;

            SquareClicked?.Invoke(this, square.Value);
            e.Handled = true;
        }

        private byte? GetSquareAt(Point point)
        {
            var side = Math.Min(ActualWidth, ActualHeight);
            if (side <= 0)
                return null;

            var left = (ActualWidth - side) / 2;
            var top = (ActualHeight - side) / 2;
            var squareSize = side / 8;
            var column = (int)((point.X - left) / squareSize);
            var row = (int)((point.Y - top) / squareSize);
            if ((uint)row >= 8 || (uint)column >= 8)
                return null;

            return GetSquare(row, column);
        }

        private byte GetSquare(int row, int column)
        {
            return (byte)(_isFlipped
                ? row * 8 + column
                : (7 - row) * 8 + (7 - column));
        }

        private bool IsAnimating => _movingPiece.HasValue;

        private Point GetSquareCenter(byte square, double left, double top, double squareSize)
        {
            var row = _isFlipped ? square / 8 : 7 - square / 8;
            var column = _isFlipped ? square % 8 : 7 - square % 8;
            return new Point(left + (column + 0.5) * squareSize, top + (row + 0.5) * squareSize);
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            if (DateTime.UtcNow - _animationStartedAt >= MoveAnimationDuration)
                StopMoveAnimation();

            InvalidateVisual();
        }

        private void StopMoveAnimation()
        {
            CompositionTarget.Rendering -= OnRendering;
            _movingPiece = null;
        }

        private void DrawPiece(DrawingContext drawingContext, string symbol, byte player, Rect rect)
        {
            var isWhite = player == Player.White;
            var text = new FormattedText(symbol, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI Symbol"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                rect.Height * 0.76, isWhite ? LightPieceBrush : DarkPieceBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            var origin = new Point(
                rect.Left + (rect.Width - text.Width) / 2,
                rect.Top + (rect.Height - text.Height) / 2);
            var geometry = text.BuildGeometry(origin);
            drawingContext.DrawGeometry(PieceShadow, null,
                text.BuildGeometry(new Point(origin.X + 1.5, origin.Y + 2.5)));
            drawingContext.DrawGeometry(isWhite ? LightPieceBrush : DarkPieceBrush,
                new Pen(isWhite ? LightPieceOutline : DarkPieceOutline, Math.Max(1, rect.Height * 0.025)), geometry);
        }
    }
}
