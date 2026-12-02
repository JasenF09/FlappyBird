using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace FlappyBird
{
    public class Game1 : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;
        private Background _background;
        private Bird _bird;
        private KeyboardState _previousKeyboard;
        private MouseState _previousMouse;
        private const int _screenWidth = 480;
        private const int _screenHeight = 720;
        public enum GameState
        {
            Ready,
            Playing,
            GameOver
        }

        public static class settings
        {
            public static int ScreenWidth = 480;
            public static int ScreenHeight = 720;
            public const int GroundHeight = 112;
            public const float ScrollSpeed = 100f;
        }
        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;

            _graphics.PreferredBackBufferWidth = _screenWidth;
            _graphics.PreferredBackBufferHeight = _screenHeight;
        }

        protected override void Initialize()
        {
            // TODO: Add your initialization logic here

            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _background = new Background(Content.Load<Texture2D>("Sky"), 50f);
            _bird = new Bird(Content.Load<Texture2D>("bird"), new Vector2(_screenWidth / 3f, _screenHeight / 2f));

            // TODO: use this.Content to load your game content here
        }

        protected override void Update(GameTime gameTime)
        {
            _background.Update(gameTime, _screenWidth);
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            // Flap once per press (space or left click), not every frame it's held
            KeyboardState keyboard = Keyboard.GetState();
            MouseState mouse = Mouse.GetState();
            bool spacePressed = keyboard.IsKeyDown(Keys.Space) && _previousKeyboard.IsKeyUp(Keys.Space);
            bool clicked = mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
            if (spacePressed || clicked)
                _bird.Flap();
            _previousKeyboard = keyboard;
            _previousMouse = mouse;

            _bird.Update((float)gameTime.ElapsedGameTime.TotalSeconds);

            // Test only: put the bird back if it falls off the bottom
            if (_bird.Bounds.Top > _screenHeight)
                _bird.Reset();

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);
            _spriteBatch.Begin();
            _background.Draw(_spriteBatch, _screenWidth, _screenHeight);
            _bird.Draw(_spriteBatch);
            _spriteBatch.End();

            base.Draw(gameTime);
        }
    }
}
