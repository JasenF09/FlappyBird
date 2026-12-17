using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;


namespace FlappyBird
{
    internal class PipeManager
    {
        private static readonly Random _random = new Random();
        private List<Pipe> _pipes = new List<Pipe>();
        private const float Spacing = 200f;
        private float _gap; // gap size
        private int _gapTop; // top height of the gap
        private Texture2D _texture;
        private const float InitialSpeed = 100f;
        private float _speed = InitialSpeed;
        private int _lastGapTop = 200;
        private int _lastSpeedTier;
        GraphicsDeviceManager _graphics;

        public readonly ScoreManager _scoreManager;

        public PipeManager(ScoreManager scoreManager)
        {
            _scoreManager = scoreManager;
        }

        public List<Pipe> GetPipes()
        {
            return _pipes;
        }

        public PipeManager(GraphicsDeviceManager graphics, Texture2D texture)
        {
            _graphics = graphics;
            _texture = texture;
        }

        // Seconds between spawns, so pipes end up Spacing px apart
        private float SpawnInterval => Spacing / _speed;
        private float _spawnTimer;

        private void ApplyScoreSpeed(int score)
        {
            int speedTier = score / 5;

            if (speedTier > 75)
                speedTier = 75; // top speed is 100 + 75 * 8 = 700  
            if (speedTier > _lastSpeedTier)
            {
                _speed += (speedTier - _lastSpeedTier) * 8f;
                _lastSpeedTier = speedTier;
            }
        }

        public void SpawnPipe(int score)
        {
            ApplyScoreSpeed(score);

            _gap = 170;
            // Keep the whole gap on screen with a margin above and below
            int lowest = _graphics.PreferredBackBufferHeight - (int)_gap - 30;

            int maxUp = (int)(50000 / _speed);   // lower this if climbs are impossible
            int maxDown = (int)(90000 / _speed); // raise this for more variance

            int min = Math.Max(30, _lastGapTop - maxUp);
            int max = Math.Min(lowest, _lastGapTop + maxDown);

            _gapTop = _random.Next(min, max + 1);
            _lastGapTop = _gapTop;
            // Spawn pipe off the right edge of the screen
            Pipe pipe = new Pipe(_texture, _speed, _graphics, _gapTop, _gap, _graphics.PreferredBackBufferWidth);
            _pipes.Add(pipe);
            _spawnTimer = 0f;
        }

        public void Update(float deltaTime, int score)
        {
            _spawnTimer += deltaTime;

            if (_spawnTimer >= SpawnInterval)
            {
                SpawnPipe(score);
            }

            foreach (Pipe pipe in _pipes)
            {
                // Keep every pipe at the current speed so faster new pipes don't catch up to older ones
                pipe.Speed = _speed;
                pipe.Update(deltaTime);
            }

            // Drop pipes that have scrolled off the left edge
            _pipes.RemoveAll(p => p.IsOffScreen);
        }
        // is recycled to just behind the last pipe, new gap

        public void Draw(SpriteBatch spriteBatch) => Draw(spriteBatch, Color.White);

        public void Draw(SpriteBatch spriteBatch, Color tint)
        {
            foreach (Pipe pipe in _pipes)
            {
                pipe.Draw(spriteBatch, tint);
            }
        }

        //Collides(Rectangle bird) : true if it hits any pipe
        public bool Collision(Bird bird)
        {
            foreach (Pipe pipe in _pipes)
            {
                if (bird.Intersects(pipe._topHalf) || bird.Intersects(pipe._bottomHalf))
                {
                    return true;
                }
            }
            return false;
        }
        public void Reset(int score)
        {
            _pipes.Clear();
            _speed = InitialSpeed;
            _lastSpeedTier = 0;
            _spawnTimer = 0f;
            SpawnPipe(score);
        }

    }
}