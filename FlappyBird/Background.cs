using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Runtime.InteropServices;

namespace FlappyBird
{
    internal class Background
    {
        private Texture2D _sky;
        private float _offset;
        private float SkyFactor;
        public Background(Texture2D texture, float speed)
        {
            _sky = texture;
            SkyFactor = speed;
        }
        public void Update(GameTime gameTime, int screenWidth)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _offset = (_offset + dt * SkyFactor) % screenWidth;
        }
        public void Draw(SpriteBatch spriteBatch, int screenWidth, int screenHeight)
        {
            int x = -(int)_offset;

            spriteBatch.Draw(_sky, new Rectangle(x, 0, screenWidth, screenHeight), Color.White);
            spriteBatch.Draw(_sky, new Rectangle(x + screenWidth, 0, screenWidth, screenHeight), Color.White);
        }
    }
}
