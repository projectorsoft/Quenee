using Microsoft.Xna.Framework;
using Myra;
using Myra.Graphics2D.UI;

namespace Queene.Gui
{
    /// <summary>
    /// The window of the application. Myra draws the controls on top of what MonoGame draws.
    /// </summary>
    public sealed class ChessGame : Game
    {
        private const int Width = 1100;
        private const int Height = 760;

        private static readonly Color Background = new(40, 44, 52);

        private readonly GraphicsDeviceManager _graphics;
        private Desktop _desktop;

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

        protected override void LoadContent()
        {
            MyraEnvironment.Game = this;
            _desktop = new Desktop();
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Background);
            _desktop.Render();

            base.Draw(gameTime);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _desktop?.Dispose();
                _graphics.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
