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
        private const float Spacing = 260f;
        private float _gap; // gap size
        private int _gapTop; // top height of the gap
        private Texture2D _texture;
        private float _speed;
        GraphicsDeviceManager _graphics;

        public PipeManager(GraphicsDeviceManager graphics, Texture2D texture)
        {
            _graphics = graphics;
            _texture = texture;
        }

        // px between pipes
        public void SpawnPipe()
        {
            _gapTop = _random.Next(50, 400);
            _gap = (170);
            Pipe pipe = new Pipe(_texture, _speed, _graphics, _gapTop, _gap);
            _pipes.Add(pipe);
        }

        // TODO: Start() : 3 pipes, spaced out off the right edge
        // TODO: Update() : move every pipe.A pipe that is off screen
        public void Update(float deltaTime)
        {
            foreach (Pipe pipe in _pipes)
            {
                pipe.Update(deltaTime);
            }
        }
        // is recycled to just behind the last pipe, new gap
        // TODO: Collides(Rectangle bird) : true if it hits any pipe

        public void Draw(SpriteBatch spriteBatch)
        {
            foreach (Pipe pipe in _pipes)
            {
                pipe.Draw(spriteBatch);
            }
        }
    }
}