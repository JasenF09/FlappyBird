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
        public Rectangle _topHalf;
        public Rectangle _bottomHalf;
        private float _gap; // gap size
        private int _gapTop; // top height of the gap
        private const int Width = 62;
        private const int GapSize = 170;
        private float _speed;
        private float _parallaxMultiplier = 1.5f;
        GraphicsDeviceManager _graphics;
        public bool Scored { get; set; }
        public Pipe()
        { }

        public Pipe(Texture2D texture, float speed, GraphicsDeviceManager graphics, int gapTop, float gap, float spawnX = 0f)
        {
            _texture = texture;
            _speed = speed;
            _graphics = graphics;
            _gap = gap;
            _gapTop = gapTop;
            _position = new Vector2(spawnX, 0); // Initialize position
            _topHalf = new Rectangle((int) _position.X, 0, Width, _gapTop);
            _bottomHalf = new Rectangle((int)_position.X, ((int) _gapTop + (int) _gap), Width, _graphics.PreferredBackBufferHeight - ((int)_gapTop + (int)_gap));
        }

        private const float Scale = 2f;
        private const int TileSize = 32 * (int)Scale; // 64px on screen

        public float X => _position.X;
        public float Speed { get => _speed; set => _speed = value; }
        public bool IsOffScreen => _position.X + TileSize < 0;

        public void Update(float deltaTime)
        {
            _position.X -= _speed * deltaTime * _parallaxMultiplier;
            _topHalf = new Rectangle((int)_position.X, 0, Width, _gapTop);
            _bottomHalf = new Rectangle((int)_position.X, ((int)_gapTop + (int)_gap), Width, _graphics.PreferredBackBufferHeight - ((int)_gapTop + (int)_gap));
        }

        public void Draw(SpriteBatch spriteBatch) => Draw(spriteBatch, Color.White);

        public void Draw(SpriteBatch spriteBatch, Color tint)
        {
            float gapBottom = _gapTop + _gap;
            int screenHeight = _graphics.PreferredBackBufferHeight;

            // Top pipe: head flipped upside down so its lip sits on the top edge of the gap
            float topHeadY = _gapTop - TileSize;
            spriteBatch.Draw(_texture, new Vector2(_position.X, topHeadY), _head, tint, 0f, Vector2.Zero, Scale, SpriteEffects.FlipVertically, 0f);
            // Top body: stack upward from the head until off the top of the screen
            for (float y = topHeadY - TileSize; y > -TileSize; y -= TileSize)
            {
                spriteBatch.Draw(_texture, new Vector2(_position.X, y), _body, tint, 0f, Vector2.Zero, Scale, SpriteEffects.None, 0f);
            }

            // Bottom pipe: head upright with its lip on the bottom edge of the gap
            spriteBatch.Draw(_texture, new Vector2(_position.X, gapBottom), _head, tint, 0f, Vector2.Zero, Scale, SpriteEffects.None, 0f);
            // Bottom body: stack downward until off the bottom of the screen
            for (float y = gapBottom + TileSize; y < screenHeight; y += TileSize)
            {
                spriteBatch.Draw(_texture, new Vector2(_position.X, y), _body, tint, 0f, Vector2.Zero, Scale, SpriteEffects.None, 0f);
            }
        }
    }
}