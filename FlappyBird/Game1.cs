using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace FlappyBird
{
    public class Game1 : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;
        private Background _background;
        private const int _screenWidth = 480;
        private const int _screenHeight = 750;
        private Texture2D _gameOver;

        public enum GameState
        {
            Ready,
            Playing,
            GameOver
        }
        private GameState _gameState = GameState.Ready;
        private KeyboardState _previousKeys;

        public static class Settings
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
            _gameOver = Content.Load<Texture2D>("GameOverScreen");
            // TODO: use this.Content to load your game content here
        }

        protected override void Update(GameTime gameTime)
        {
            _background.Update(gameTime, _screenWidth);
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            KeyboardState keys = Keyboard.GetState();
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            bool flapPressed = keys.IsKeyDown(Keys.Space) && !_previousKeys.IsKeyDown(Keys.Space); 

            if (_gameState == GameState.Ready)
            {
                if (flapPressed)
                {
                    _gameState = GameState.Playing;
                }
            }

            else if (_gameState == GameState.Playing)
            {
                _background.Update(gameTime, _screenWidth);

                // Update game logic here

            }

            else if (_gameState == GameState.GameOver)
            {
                if (flapPressed)
                {
                    _gameState = GameState.Ready;
                }
            }

            // TODO: Add your update logic here

            _previousKeys = keys;
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);
            _spriteBatch.Begin();

            if (_gameState == GameState.Playing)
            {
                _background.Draw(_spriteBatch, _screenWidth, _screenHeight);
            }
            if (_gameState == GameState.GameOver)
            {
                _spriteBatch.Draw(_gameOver, new Rectangle(0, 0, _screenWidth, _screenHeight), Color.White);
            }

            // TODO: Add your drawing code here
            _spriteBatch.End();

            base.Draw(gameTime);
        }
    }
}
