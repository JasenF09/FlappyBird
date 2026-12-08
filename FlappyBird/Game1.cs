using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Audio;
using System.Threading;
using System.Runtime.CompilerServices;
using System.IO.Pipelines;
using System.Net.Mime;
using Microsoft.Xna.Framework.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace FlappyBird
{
    public class Game1 : Game
    {
        Texture2D _pipeSpriteMap;
        PipeManager _pipeManager;
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;
        private Background _background;
        private ScoreManager _scoreManager;
        private SpriteFont _font;
        private SoundManager _soundManager = new SoundManager();
        private SoundEffect _soundManagerDie;
        private SoundEffect _soundManagerFlap;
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
            _scoreManager = new ScoreManager();
            _background = new Background(Content.Load<Texture2D>("Sky"), 50f);
            _font = Content.Load<SpriteFont>("MyFont");
            _soundManagerDie = Content.Load<SoundEffect>("BirdDie");
            _soundManagerFlap = Content.Load<SoundEffect>("BirdFlap");

            _pipeSpriteMap = Content.Load<Texture2D>("Pipe");
            _pipeManager = new PipeManager(_graphics, _pipeSpriteMap);
            _pipeManager.SpawnPipe();
            // TODO: use this.Content to load your game content here
        }

        protected override void Update(GameTime gameTime)
        {

            _background.Update(gameTime, _screenWidth);
            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();
            // TODO: Add your update logic here
            //_soundManager.PlayBirdDeathSound(_soundManagerDie);
            //_soundManager.PlayBirdFlapSound(_soundManagerFlap);

            _pipeManager.Update(deltaTime);
            base.Update(gameTime);
        }
        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);
            _spriteBatch.Begin();
            _background.Draw(_spriteBatch, _screenWidth, _screenHeight);
            // TODO: Add your drawing code here
            _spriteBatch.End();
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            _pipeManager.Draw(_spriteBatch);
            _spriteBatch.DrawString(_font, "Score: " + _scoreManager.GetScore(), new Vector2(10, 10), Color.Black);
            _spriteBatch.DrawString(_font, "High Score: " + _scoreManager.GetHighScore(), new Vector2(10, 40), Color.Black);
            _spriteBatch.End();

            base.Draw(gameTime);
        }
    }
}