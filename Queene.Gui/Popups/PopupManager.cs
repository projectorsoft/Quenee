using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Myra.Graphics2D.UI;
using Queene.Gui.Chessboard;
using Queene.Gui.Session;

namespace Queene.Gui.Popups
{
    /// <summary>
    /// The windows over the application. While one is open, the rest does not react.
    /// </summary>
    public sealed class PopupManager
    {
        private const int InputWidth = 560;
        private const int ButtonWidth = 150;
        private const int ButtonHeight = 38;
        private const int Spacing = 12;

        private readonly Desktop _desktop;
        private readonly GameSession _session;
        private readonly Opponents _opponents;

        //set by a change of the position, the end of the game is announced when it is visible
        private bool _checkGameOver;

        public PopupManager(Desktop desktop, GameSession session, Opponents opponents)
        {
            _desktop = desktop;
            _session = session;
            _opponents = opponents;
            _session.Changed += () => _checkGameOver = true;
        }

        public bool IsOpen => _desktop.HasModalWidget;

        /// <param name="isAnimating">A piece is still on its way</param>
        public void Update(bool isAnimating)
        {
            if (!_checkGameOver || isAnimating || IsOpen)
                return;

            _checkGameOver = false;

            if (GameOver.Message(_session.Status, _session.IsWhiteToMove) is { } message)
                ShowGameOver(message);
        }

        /// <summary>
        /// Choice of the opponent and of the color
        /// </summary>
        public void ShowNewGame()
        {
            var white = CreateButton("Play white");
            var black = CreateButton("Play black");
            var two = CreateButton("Two players");
            var cancel = CreateButton("Cancel");
            var text = new Label { Text = "Play against the computer, or two players on one board?" };
            var window = CreateWindow("New game", [text], white, black, two, cancel);

            void Start(bool? humanIsWhite)
            {
                window.Close();
                _opponents.NewGame(humanIsWhite);
            }

            white.Click += (_, _) => Start(true);
            black.Click += (_, _) => Start(false);
            two.Click += (_, _) => Start(null);
            cancel.Click += (_, _) => window.Close();

            window.ShowModal(_desktop);
        }

        /// <summary>
        /// Input of a position, which stays open until it is accepted or cancelled
        /// </summary>
        public void ShowSetPosition()
        {
            //the current position can be copied or edited
            var input = new TextBox { Text = _session.Fen, Width = InputWidth };
            var error = new Label { TextColor = Color.OrangeRed, Width = InputWidth, Wrap = true };
            var set = CreateButton("Set position");
            var cancel = CreateButton("Cancel");
            var window = CreateWindow("Set position from FEN", [input, error], set, cancel);

            void Submit()
            {
                if (_session.TrySetPosition(input.Text?.Trim() ?? "", out var message))
                    window.Close();
                else
                    error.Text = message;
            }

            set.Click += (_, _) => Submit();
            cancel.Click += (_, _) => window.Close();
            //the keys go to the input, not to the window
            input.KeyDown += (_, e) =>
            {
                if (e.Data == Keys.Enter)
                    Submit();
                else if (e.Data == Keys.Escape)
                    window.Close();
            };

            window.ShowModal(_desktop);

            //typing or pasting replaces the old text
            _desktop.FocusedKeyboardWidget = input;
            input.SelectAll();
        }

        private void ShowGameOver(string message)
        {
            var newGame = CreateButton("New game");
            var close = CreateButton("Close");
            var window = CreateWindow("Game over", [new Label { Text = message }], newGame, close);

            newGame.Click += (_, _) =>
            {
                window.Close();
                ShowNewGame();
            };
            close.Click += (_, _) => window.Close();

            window.ShowModal(_desktop);
        }

        //the widgets one under another, and the buttons in a row at the bottom
        private static Window CreateWindow(string title, Widget[] widgets, params Button[] buttons)
        {
            var row = new HorizontalStackPanel { Spacing = Spacing, HorizontalAlignment = HorizontalAlignment.Right };

            foreach (var button in buttons)
                row.Widgets.Add(button);

            var content = new VerticalStackPanel { Spacing = Spacing, Margin = new Myra.Graphics2D.Thickness(Spacing) };

            foreach (var widget in widgets)
                content.Widgets.Add(widget);

            content.Widgets.Add(row);

            return new Window { Title = title, Content = content };
        }

        private static Button CreateButton(string text) => new()
        {
            Content = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            Width = ButtonWidth,
            Height = ButtonHeight
        };
    }
}
