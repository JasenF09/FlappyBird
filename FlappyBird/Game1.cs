using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;


namespace FlappyBird
{
    public class Game1 : Game
    {
        Texture2D _pipeSpriteMap;
        PipeManager _pipeManager;
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;
        private const int _screenWidth = 480;
        private const int _screenHeight = 750;
        private Texture2D _gameOver;

        public enum GameState
        {
            Ready,
            Playing,
            GameOver
        }
        private Background _background;
        private Bird _bird;
        private KeyboardState _previousKeyboard;
        private MouseState _previousMouse;
        private Texture2D _birdDeadTexture;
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

            _graphics.PreferredBackBufferWidth = Settings.ScreenWidth;
            _graphics.PreferredBackBufferHeight = Settings.ScreenHeight;
            _gameState = GameState.Ready;
        }

        protected override void Initialize()
        {
            // TODO: Add your initialization logic here

            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _pipeSpriteMap = Content.Load<Texture2D>("Pipe");
            _pipeManager = new PipeManager(_graphics, _pipeSpriteMap);
            _pipeManager.SpawnPipe();
            _background = new Background(Content.Load<Texture2D>("Sky"), 50f);
            _bird = new Bird(Content.Load<Texture2D>("bird"), new Vector2(_screenWidth / 3f, _screenHeight / 2f));
            _birdDeadTexture = Content.Load<Texture2D>("BirdDead");
            _bird.SetDeadTexture(_birdDeadTexture);
            _pipeManager = new PipeManager(_graphics, Content.Load<Texture2D>("Pipe"));
            _pipeManager.SpawnPipe();

            _gameOver = Content.Load<Texture2D>("GameOverScreen");
            // TODO: use this.Content to load your game content here.
        }

        protected override void Update(GameTime gameTime)
        {

            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            // Flap once per press
            KeyboardState keyboard = Keyboard.GetState();
            MouseState mouse = Mouse.GetState();
            bool spacePressed = keyboard.IsKeyDown(Keys.Space) && _previousKeyboard.IsKeyUp(Keys.Space);
            bool clicked = mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
            _previousKeyboard = keyboard;
            _previousMouse = mouse;

            
            KeyboardState keys = Keyboard.GetState();
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            bool flapPressed = (keys.IsKeyDown(Keys.Space) && !_previousKeys.IsKeyDown(Keys.Space));

            if (_gameState == GameState.Ready)
            {
                _background.Update(gameTime, _screenWidth);
                _bird.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
                if (flapPressed || clicked)
                {
                    _gameState = GameState.Playing;
                    _bird.EnableMovement();  // Enable physics when playing
                }
            }

            if (_gameState == GameState.GameOver)
            {
                _bird.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
                if (flapPressed || clicked)
                {
                    _gameState = GameState.Ready;
                    _bird.Reset();
                    _pipeManager = new PipeManager(_graphics, _pipeSpriteMap);
                    _pipeManager.SpawnPipe();
                }
            }

            if (_gameState == GameState.Playing)
            {
                _background.Update(gameTime, _screenWidth);

                if (spacePressed || clicked)
                {
                    _bird.Flap();
                }

                _bird.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
                _pipeManager.Update((float)gameTime.ElapsedGameTime.TotalSeconds);

                // Check if bird fell off the bottom
                if (_bird.Bounds.Top > _screenHeight)
                {
                    _gameState = GameState.GameOver;
                    _bird.Dead();
                }

                // Check collision with pipes
                if (_pipeManager.Collision(_bird))
                {
                    _gameState = GameState.GameOver;
                    _bird.Dead();
                }
                // TODO: Implement collision detection with _pipeManager
            }

            // TODO: Add your update logic here
            _previousKeys = keys;
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);
            _spriteBatch.Begin();

            _background.Draw(_spriteBatch, _screenWidth, _screenHeight);


            _bird.Draw(_spriteBatch);

            _pipeManager.Draw(_spriteBatch);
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