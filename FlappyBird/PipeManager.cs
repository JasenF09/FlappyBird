using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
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
    internal class PipeManager
    {
        private static readonly Random _random = new Random();
        private List<Pipe> _pipes = new List<Pipe>();
        private const float Spacing = 200f;
        private float _gap; // gap size
        private int _gapTop; // top height of the gap
        private Texture2D _texture;
        private float _speed = 100f; // Set default speed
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

        public void SpawnPipe()
        {
            //if (_scoreManager.GetScore())
            {

            }
            _gap = 170;
            // Keep the whole gap on screen with a margin above and below
            _gapTop = _random.Next(60, _graphics.PreferredBackBufferHeight - (int)_gap - 60);
            // Spawn pipe off the right edge of the screen
            Pipe pipe = new Pipe(_texture, _speed, _graphics, _gapTop, _gap, _graphics.PreferredBackBufferWidth);
            _pipes.Add(pipe);
            _spawnTimer = 0f;
        }

        public void Update(float deltaTime)
        {
            _spawnTimer += deltaTime;
            if (_spawnTimer >= SpawnInterval)
            {
                SpawnPipe();
            }

            foreach (Pipe pipe in _pipes)
            {
                pipe.Update(deltaTime);
            }

            // Drop pipes that have scrolled off the left edge
            _pipes.RemoveAll(p => p.IsOffScreen);
        }
        // is recycled to just behind the last pipe, new gap

        public void Draw(SpriteBatch spriteBatch)
        {
            foreach (Pipe pipe in _pipes)
            {
                pipe.Draw(spriteBatch);
            }
        }

        //Collides(Rectangle bird) : true if it hits any pipe
        public bool Collision(Bird bird)
        {
            foreach (Pipe pipe in _pipes)
            {
                if (bird.Bounds.Intersects(pipe._topHalf) || bird.Bounds.Intersects(pipe._bottomHalf))
                {
                    return true;
                }
            }
            return false;
        }
        public void Reset()
        {
            _pipes.Clear();
            SpawnPipe();
        }

    }
}