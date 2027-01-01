using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D.UI;
using Queene.Core.Converters;
using Queene.Core.Magics;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Gui.Chessboard;
using Queene.Gui.Session;

namespace Queene.Gui
{
    /// <summary>
    /// The window of the application. MonoGame draws the board, Myra draws the controls on top of it.
    /// </summary>
    public sealed class ChessGame : Game
    {
        private const int Width = 1100;
        private const int Height = 760;
        //the space for the move list and the buttons
        private const int PanelWidth = 320;

        private static readonly Color Background = new(40, 44, 52);

        private readonly GraphicsDeviceManager _graphics;
        private readonly BoardController _board = new(new GameSession(new Core.Game(
            new BitBoardContextConverter(new BoardStateToFenConverter()),
            new MagicsBinaryPersisterService(),
            new ZorbistHash())));

        private Desktop _desktop;
        private SpriteBatch _spriteBatch;
        private BoardView _boardView;
        private ButtonState _previousButton;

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
            _boardView = new BoardView(GraphicsDevice);
        }

        protected override void Update(GameTime gameTime)
        {
            var mouse = Mouse.GetState();

            //once for every press, and not for the one which brings the window to the front
            if (IsActive && mouse.LeftButton == ButtonState.Pressed && _previousButton == ButtonState.Released
                && Layout.SquareAt(mouse.Position) is int square)
                _board.Click(square);

            _previousButton = mouse.LeftButton;
            _board.Update(gameTime.ElapsedGameTime);

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Background);
            _boardView.Draw(_spriteBatch, _board, Layout);
            _desktop.Render();

            base.Draw(gameTime);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _boardView?.Dispose();
                _spriteBatch?.Dispose();
                _desktop?.Dispose();
                _graphics.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
