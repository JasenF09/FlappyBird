using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlappyBird
{
    internal class Pipe
    {
        private static readonly Random _random = new Random();
        private Texture2D _texture;
        private Color _colour;
        private Vector2 _position;
        Rectangle _head = new Rectangle(0, 0, 32, 32);
        Rectangle _body = new Rectangle(32, 0, 32, 32);
        private float _gapCentre; // centre of the gap
        private int _gapTop; // top height of the gap
        private const int Width = 80;
        private const int GapSize = 170;
        private int Height;
        private bool _scored;
        private float _speed;
        SpriteEffects _spriteEffects;
        GraphicsDeviceManager _graphics;

        public Pipe()
        { }

        public Pipe(Texture2D texture,float speed, Color colour, GraphicsDeviceManager graphics, float gapCentre, int gapTop)
        {
            _texture = texture;
            _colour = colour;
            _speed = speed;
            _graphics = graphics;
            _gapCentre = gapCentre;
            _gapTop = gapTop;
        }

        public void SpawnRandom(GraphicsDeviceManager graphics)
        {
            Height = _random.Next(0, _graphics.PreferredBackBufferHeight);
        }

        public void Update(float deltaTime)
        {
            _position.X -= _speed * deltaTime;
            // TODO: slide left at Settings.ScrollSpeed
        }

        public Rectangle TopRect
        {
            get { return new Rectangle((int)_position.X, 0, Width, Height); }
        }
        public Rectangle BottomReact
        {
            get { return new Rectangle((int)_position.X, 0, Width, Height); }
        }
        public bool IsOffScreen() { return _position.X < 0; }
        // TODO: Recycle(float newX, float newGapY), Scored property

        public void Draw(SpriteBatch spriteBatch)
        {
            {
                spriteBatch.Draw(_texture, new Vector2(_position.X, _position.Y), _colour, _speed, _graphics, _gapCentre, _gapTop);
            }
        }
    }
}
