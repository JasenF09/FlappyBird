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
    internal class Pipe
    {
        private Texture2D _texture;
        private Vector2 _position;
        Rectangle _head = new Rectangle(0, 0, 32, 32);
        Rectangle _body = new Rectangle(32, 0, 32, 32);
        private float _gap; // gap size
        private int _gapTop; // top height of the gap
        private const int Width = 80;
        private const int GapSize = 170;
        private float _speed;
        SpriteEffects _spriteEffects;
        GraphicsDeviceManager _graphics;
        public Pipe()
        { }

        public Pipe(Texture2D texture, float speed, GraphicsDeviceManager graphics, int gapTop, float gap)
        {
            _texture = texture;
            _speed = speed;
            _graphics = graphics;
            _gap = gap;
            _gapTop = gapTop;
        }

        public void Update(float deltaTime)
        {
            _position.X -= _speed * deltaTime;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            {
                //Head
                spriteBatch.Draw(_texture, new Vector2(_position.X, _position.Y), _head, Color.White, (float)(100 * (Math.PI / 100)), Vector2.Zero, 2f, _spriteEffects, 0f);
                spriteBatch.Draw(_texture, new Vector2(_position.X - 64, _position.Y + _gap), _head, Color.White, 0f, Vector2.Zero, 2f, SpriteEffects.FlipHorizontally, 0f);

                //Body
                int _bodyAmount;
                _bodyAmount = (int)(_gapTop / 32);
                for (int i = 0; i < _bodyAmount; i++)
                {
                    spriteBatch.Draw(_texture, new Vector2(_position.X, _position.Y - (32 * i) - 64), _body, Color.White, (float)(100 * (Math.PI / 100)), Vector2.Zero, 2f, _spriteEffects, 0f);
                }
                _bodyAmount = (int)((_graphics.PreferredBackBufferHeight - (_position.Y + _gap * 32)) / 32);
                for (int i = 0; i < _bodyAmount; i++)
                {
                    spriteBatch.Draw(_texture, new Vector2(_position.X - 64, _position.Y + _gap + 64 + (64 * i)), _body, Color.White, 0f, Vector2.Zero, 2f, SpriteEffects.FlipHorizontally, 0f);
                }
            }//let me oush
        }
    }
}