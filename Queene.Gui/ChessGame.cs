using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D.UI;
using Queene.Core.Converters;
using Queene.Core.Magics;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Gui.Chessboard;
using Queene.Gui.Panel;
using Queene.Gui.Popups;
using Queene.Gui.Session;

namespace Queene.Gui
{
    /// <summary>
    /// The window of the application. MonoGame draws the board, Myra draws the controls on top of it.
    /// </summary>
    public sealed class ChessGame : Game
    {
        private const int Width = 1160;
        private const int Height = 760;
        //the space for the move list and the buttons
        private const int PanelWidth = 380;

        private static readonly Color Background = new(40, 44, 52);

        private readonly GraphicsDeviceManager _graphics;
        private readonly BoardController _board = new(new GameSession(new Core.Game(
            new BitBoardContextConverter(new BoardStateToFenConverter()),
            new MagicsBinaryPersisterService(),
            new ZorbistHash())));

        private Desktop _desktop;
        private SpriteBatch _spriteBatch;
        private BoardView _boardView;
        private Shapes _shapes;
        private SidePanel _panel;
        private PopupManager _popups;
        private ButtonState _previousButton;
        private bool _isHandShown;

        public ChessGame()
        {
            _graphics = new GraphicsDeviceManager(this)
            {
                PreferredBackBufferWidth = Width,
                PreferredBackBufferHeight = Height
            };

            IsMouseVisible = true;
            Window.AllowUserResizing = true;
            Window.Title = "Quenee";
        }

        private BoardLayout Layout => BoardLayout.Fit(
            GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height, PanelWidth);

        protected override void LoadContent()
        {
            MyraEnvironment.Game = this;
            _desktop = new Desktop();
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _shapes = new Shapes(GraphicsDevice);
            _boardView = new BoardView(GraphicsDevice, _shapes);
            //the characters come from the system, which knows the layout of the keyboard. Keys like backspace are read by Myra.
            _desktop.HasExternalTextInput = true;
            Window.TextInput += (_, e) =>
            {
                if (!char.IsControl(e.Character))
                    _desktop.OnChar(e.Character);
            };
            _popups = new PopupManager(_desktop, _board.Session);
            _panel = new SidePanel(_board, _popups.ShowSetPosition);
            _desktop.Root = new Myra.Graphics2D.UI.Panel();
            ((Myra.Graphics2D.UI.Panel)_desktop.Root).Widgets.Add(_panel.Controls);
        }

        protected override void Update(GameTime gameTime)
        {
            var mouse = Mouse.GetState();

            //once for every press, and not for the one which brings the window to the front
            if (IsActive && !_popups.IsOpen && mouse.LeftButton == ButtonState.Pressed && _previousButton == ButtonState.Released
                && Layout.SquareAt(mouse.Position) is int square)
                _board.Click(square);

            _previousButton = mouse.LeftButton;
            _board.Update(gameTime.ElapsedGameTime);
            _popups.Update(_board.Animation != null);

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Background);
            var layout = Layout;
            var panel = layout.Panel(PanelWidth);

            _boardView.Draw(_spriteBatch, _board, layout);

            _spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
            SidePanel.DrawFrame(_spriteBatch, _shapes, panel);
            _spriteBatch.End();

            _panel.SetBounds(panel);
            _desktop.Render();
            _panel.AfterRender();
            ShowCursor();

            base.Draw(gameTime);
        }

        //after Myra, which sets the cursor for its controls
        private void ShowCursor()
        {
            var isOverPiece = IsActive && !_popups.IsOpen && Layout.SquareAt(Mouse.GetState().Position) is int square
                && _board.Session.PieceAt(square) != null;

            if (isOverPiece)
                Mouse.SetCursor(MouseCursor.Hand);
            else if (_isHandShown)
                Mouse.SetCursor(MouseCursor.Arrow);

            _isHandShown = isOverPiece;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _boardView?.Dispose();
                _shapes?.Dispose();
                _spriteBatch?.Dispose();
                _desktop?.Dispose();
                _graphics.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
