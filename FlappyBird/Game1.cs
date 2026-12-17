using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipelines;
using System.Net.Mime;
using System.Runtime.CompilerServices;
using System.Threading;
using static System.Net.Mime.MediaTypeNames;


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
        private SpriteFont _fontGO;
        private SoundManager _soundManager = new SoundManager();
        private SoundEffect _soundManagerDie;
        private SoundEffect _soundManagerFlap;
        private Bird _bird;
        private KeyboardState _previousKeyboard;
        private MouseState _previousMouse;
        private const int _screenWidth = 480;
        private const int _screenHeight = 720; // must match Settings.ScreenHeight (the real window height)
        private Texture2D _gameOver;
        private Texture2D _readyScreen;
        private Texture2D _clickToStart;
        private Texture2D _scorePanel;
        private Texture2D _medals;

        public enum GameState
        {
            Ready,
            Playing,
            Paused,
            GameOver
        }
        private Texture2D _birdDeadTexture;
        private GameState _gameState = GameState.Ready;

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
            _background = new Background(Content.Load<Texture2D>("background-day"), Content.Load<Texture2D>("background-night"), 50f);
            _font = Content.Load<SpriteFont>("Score");
            _fontGO = Content.Load<SpriteFont>("GameOverFont");
            _scorePanel = Content.Load<Texture2D>("ScorePanel");
            _soundManagerDie = Content.Load<SoundEffect>("BirdDie");
            _soundManagerFlap = Content.Load<SoundEffect>("BirdFlap");
            _gameOver = Content.Load<Texture2D>("GameOverScreen");
            _readyScreen = Content.Load<Texture2D>("ReadyScreen");
            _clickToStart = Content.Load<Texture2D>("ClickToStart");

            _bird = new Bird(Content.Load<Texture2D>("bird"), new Vector2(_screenWidth / 3f, _screenHeight / 2f));
            _birdDeadTexture = Content.Load<Texture2D>("BirdDead");
            _bird.SetDeadTexture(_birdDeadTexture);

            _pipeSpriteMap = Content.Load<Texture2D>("Pipe");
            _pipeManager = new PipeManager(_graphics, _pipeSpriteMap);
            _scoreManager = new ScoreManager(_pipeManager);
            _pipeManager.SpawnPipe(_scoreManager.GetScore());

            _medals = Content.Load<Texture2D>("Medals");
        }

        protected override void Update(GameTime gameTime)
        {
            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            // Flap once per press
            KeyboardState keyboard = Keyboard.GetState();
            MouseState mouse = Mouse.GetState();
            bool UpPressed = keyboard.IsKeyDown(Keys.Up) && _previousKeyboard.IsKeyUp(Keys.Up);
            bool spacePressed = keyboard.IsKeyDown(Keys.Space) && _previousKeyboard.IsKeyUp(Keys.Space);
            bool clicked = mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
            bool pausePressed = (keyboard.IsKeyDown(Keys.P) && _previousKeyboard.IsKeyUp(Keys.P))
                             || (keyboard.IsKeyDown(Keys.Enter) && _previousKeyboard.IsKeyUp(Keys.Enter));
            _previousKeyboard = keyboard;
            _previousMouse = mouse;
            bool flapPressed = spacePressed;
            bool flapPressedUp = UpPressed;
            bool flapPressedMouse = clicked;

            // Pause: P or Enter while playing, or automatically when the window loses focus.
            // Nothing updates while paused, so the bird, pipes and background freeze in place.
            if (_gameState == GameState.Playing && (pausePressed || !IsActive))
            {
                _gameState = GameState.Paused;
            }
            else if (_gameState == GameState.Paused && IsActive)
            {
                // P/Enter resumes; a flap or click resumes and flaps straight away (handled below)
                if (pausePressed || flapPressed || flapPressedUp || flapPressedMouse)
                {
                    _gameState = GameState.Playing;
                }
            }

            // Day/night keeps turning on every screen except Paused
            if (_gameState != GameState.Paused)
            {
                _background.UpdateCycle(gameTime);
            }

            if (_gameState == GameState.Ready)
            {
                _background.Update(gameTime, _screenWidth);
                _bird.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
                if (flapPressed || flapPressedUp || flapPressedMouse)
                {
                    _gameState = GameState.Playing;
                    _bird.EnableMovement();  // Enable physics when playing
                }
            }

            if (_gameState == GameState.GameOver)
            {
                _bird.Update((float)gameTime.ElapsedGameTime.TotalSeconds);

                if (flapPressed || flapPressedUp || flapPressedMouse)
                {
                    _gameState = GameState.Ready;
                    _bird.Reset();

                    _scoreManager.ResetScore();
                    _pipeManager.Reset(_scoreManager.GetScore());
                }
            }

            if (_gameState == GameState.Playing)
            {
                _background.Update(gameTime, _screenWidth);

                if (flapPressed || flapPressedUp || flapPressedMouse)
                {
                    _bird.Flap();
                    _soundManagerFlap.Play(0.4f, 0f, 0f); // volume, pitch, pan
                }

                _bird.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
                _pipeManager.Update(deltaTime, _scoreManager.GetScore());

                // Die once if the bird leaves the screen (top or bottom) or hits a pipe
                bool offScreen = _bird.Bounds.Top > _screenHeight || _bird.Bounds.Top < 0;
                if (offScreen || _pipeManager.Collision(_bird))
                {
                    KillBird();
                }
                else
                {
                    _scoreManager.UpdateScore(_bird);
                }
            }

            base.Update(gameTime);
        }
        private void KillBird()
        {
            _gameState = GameState.GameOver;
            _bird.Dead();
            _soundManagerDie.Play(0.5f, 0f, 0f); // volume, pitch, pan
        }

        private Rectangle MedalSource(int coinLeft)
        {
            float scaleFactor = _medals.Width / 480f; 
            return new Rectangle((int)((coinLeft - 27) * scaleFactor), (int)(130 * scaleFactor), (int)(108 * scaleFactor), (int)(57 * scaleFactor));
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp);

            _background.Draw(_spriteBatch, _screenWidth, _screenHeight);


            Color worldTint = _background.Tint;
            _bird.Draw(_spriteBatch, worldTint);
            _pipeManager.Draw(_spriteBatch, worldTint);
            //if (_gameState == GameState.GameOver)
            //{
            //    _spriteBatch.Draw(_gameOver, new Rectangle(0, 0, _screenWidth, _screenHeight), Color.White);
            //}
            //if (_gameState == GameState.Ready)
            //{
            //    _spriteBatch.Draw(_readyScreen, new Rectangle(0, 0, _screenWidth, _screenHeight), Color.White);
            //}



            // TODO: Add your drawing code here
            GraphicsDevice.Clear(Color.CornflowerBlue);
            string text1 = _scoreManager.GetScore().ToString();
            Vector2 size1 = _font.MeasureString(text1);
            Vector2 pos1 = new Vector2((GraphicsDevice.Viewport.Width - size1.X) / 2f, 40);
            string text2 = "Score  " + _scoreManager.GetScore().ToString();
            Vector2 size2 = _font.MeasureString(text2);
            Vector2 pos2 = new Vector2((GraphicsDevice.Viewport.Width - size2.X) / 2f, 40);
            string htext = "High  Score  " + _scoreManager.GetHighScore().ToString();
            Vector2 hsize = _font.MeasureString(htext);
            Vector2 hpos = new Vector2((GraphicsDevice.Viewport.Width - hsize.X) / 2f, 80);
            string gotext = "Game    Over";
            Vector2 gosize = _font.MeasureString(gotext);
            Vector2 gopos = new Vector2((GraphicsDevice.Viewport.Width - gosize.X) / 2f, 40);
            string rtext = "Get      Ready!";
            Vector2 rsize = _font.MeasureString(rtext);
            Vector2 rpos = new Vector2((GraphicsDevice.Viewport.Width - rsize.X) / 2f, 40);
            string ctext = "Click      to      Start";
            string ptext = "Paused";
            Vector2 psize = _font.MeasureString(ptext);
            Vector2 ppos = new Vector2((GraphicsDevice.Viewport.Width - psize.X) / 2f, 40);
            string prtext = "Click      to      Resume";
            Vector2 prsize = _font.MeasureString(prtext);
            Vector2 prpos = new Vector2((GraphicsDevice.Viewport.Width - prsize.X) / 2f, 40);
            Vector2 csize = _font.MeasureString(ctext);
            Vector2 cpos = new Vector2((GraphicsDevice.Viewport.Width - csize.X) / 2f, 40);
            string mtext = "Medal";
            Vector2 msize = _font.MeasureString(mtext);
            Vector2 mpos = new Vector2((GraphicsDevice.Viewport.Width - msize.X) / 2f, 40);
            Vector2 SPpos = new Vector2((GraphicsDevice.Viewport.Width - 452) / 2f, 40);
            if (_gameState == GameState.Playing)
            {
                _spriteBatch.DrawString(_font, text1, pos1 + new Vector2(0, 4), new Color(84, 56, 71));
                DrawOutlinedText(_spriteBatch, _font, text1, pos1, Color.White, new Color(84, 56, 71), 2);
            }
            else if (_gameState == GameState.Paused)
            {
                // Same layout as READY: title up top, prompt below the bird, score kept visible
                _spriteBatch.DrawString(_font, text1, pos1 + new Vector2(0, 4), new Color(84, 56, 71));
                DrawOutlinedText(_spriteBatch, _font, text1, pos1, Color.White, new Color(84, 56, 71), 2);
                _spriteBatch.DrawString(_font, ptext, ppos + new Vector2(0, 104), new Color(84, 56, 71));
                DrawOutlinedText(_spriteBatch, _font, ptext, ppos + new Vector2(0, 100), Color.White, new Color(84, 56, 71), 2);
                _spriteBatch.DrawString(_font, prtext, prpos + new Vector2(0, 454), new Color(84, 56, 71));
                DrawOutlinedText(_spriteBatch, _font, prtext, prpos + new Vector2(0, 450), Color.White, new Color(84, 56, 71), 2);
            }
            else if (_gameState == GameState.GameOver)
            {
                _spriteBatch.DrawString(_font, gotext, gopos + new Vector2(0, 54), new Color(84, 56, 71));
                DrawOutlinedText(_spriteBatch, _font, gotext, gopos + new Vector2(0, 50), new Color(250, 184, 7), new Color(84, 56, 71), 2);
                _spriteBatch.Draw(_scorePanel, SPpos + new Vector2(0, 250), Color.White);
                _spriteBatch.DrawString(_fontGO, text2, pos2 + new Vector2(140, 291), new Color(251, 250, 171));
                _spriteBatch.DrawString(_fontGO, text2, pos2 + new Vector2(140, 290), new Color(253, 114, 81));
                //DrawOutlinedText(_spriteBatch, _fontGO, text2, pos2 + new Vector2(140, 290), new Color(253, 114, 81), new Color(84, 56, 71), 2);
                _spriteBatch.DrawString(_fontGO, htext, hpos + new Vector2(140, 341), new Color(251, 250, 171));
                _spriteBatch.DrawString(_fontGO, htext, hpos + new Vector2(140, 340), new Color(253, 114, 81));
                //DrawOutlinedText(_spriteBatch, _fontGO, htext, hpos + new Vector2(140, 340), new Color(253, 114, 81), new Color(84, 56, 71), 2);
                _spriteBatch.DrawString(_fontGO, mtext, mpos + new Vector2(-89, 281), new Color(251, 250, 171));
                _spriteBatch.DrawString(_fontGO, mtext, mpos + new Vector2(-89, 280), new Color(253, 114, 81));
                //DrawOutlinedText(_spriteBatch, _fontGO, mtext, mpos + new Vector2(-89, 280), new Color(253, 114, 81), new Color(84, 56, 71), 2);

                string medal = _scoreManager.GetMedal();

                // The empty circle on the score panel (x, y, width, height)
                Rectangle circle = new Rectangle(32, 380, 152, 80);

                if (medal == "Gold")
                {
                    _spriteBatch.Draw(_medals, circle, MedalSource(39), Color.White);
                }
                else if (medal == "Silver")
                {
                    _spriteBatch.Draw(_medals, circle, MedalSource(155), Color.White);
                }
                else if (medal == "Bronze")
                {
                    _spriteBatch.Draw(_medals, circle, MedalSource(271), Color.White);
                }
                else if (medal == "Platinum")
                {
                    _spriteBatch.Draw(_medals, circle, MedalSource(387), Color.White);
                }

            }
            else if (_gameState == GameState.Ready)
            {
                _spriteBatch.DrawString(_font, rtext, rpos + new Vector2(0, 104), new Color(84, 56, 71));
                DrawOutlinedText(_spriteBatch, _font, rtext, rpos + new Vector2(0,100), Color.White, new Color(84, 56, 71), 2);
                _spriteBatch.DrawString(_font, ctext, cpos + new Vector2(0, 454), new Color(84, 56, 71));
                DrawOutlinedText(_spriteBatch, _font, ctext, cpos + new Vector2(0, 450), Color.White, new Color(84, 56, 71), 2);
            }
            _spriteBatch.End();

            //if (_gameState == GameState.Ready)
            //{
            //    // Smooth filtering so the tilted text doesn't look jagged
            //    _spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
            //    DrawStartPrompt(gameTime);
            //    _spriteBatch.End();
            //}

            base.Draw(gameTime);
        }
        private void DrawOutlinedText(SpriteBatch sb, SpriteFont f, string text, Vector2 pos,
                      Color fill, Color outline, int thickness)
        {
            for (int x = -thickness; x <= thickness; x++)
            {
                for (int y = -thickness; y <= thickness; y++)
                {
                    if (x == 0 && y == 0) continue;
                    sb.DrawString(f, text, pos + new Vector2(x, y), outline);
                }
            }
            sb.DrawString(f, text, pos, fill);
        }

        // "CLICK TO START" (same lettering as READY), centred on screen below the bird
        private void DrawStartPrompt(GameTime gameTime)
        {
            const float width = 340f;
            float scale = width / _clickToStart.Width;

            Vector2 origin = new Vector2(_clickToStart.Width / 2f, _clickToStart.Height / 2f);
            Vector2 position = new Vector2(_screenWidth / 2f, _bird.Position.Y + 110f);

            _spriteBatch.Draw(_clickToStart, position, null, Color.White, 0f, origin, scale, SpriteEffects.None, 0f);
        }
    }
}