using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FlappyBird
{
    internal class Background
    {
        // Day/night cycle
        private const float HoldTime = 10f;
        private const float FadeTime = 2f;
        private const float CycleLength = (HoldTime + FadeTime) * 2f;

        // Tint
        private static readonly Color NightTint = new Color(150, 160, 210);

        private readonly Texture2D _day;
        private readonly Texture2D _night;
        private readonly float _skyFactor;
        private float _offset;
        private float _cycleTimer;

        public Background(Texture2D day, Texture2D night, float speed)
        {
            _day = day;
            _night = night;
            _skyFactor = speed;
        }

        // 0 = full day, 1 = full night
        public float Darkness
        {
            get
            {
                float t = _cycleTimer;
                if (t < HoldTime) return 0f;                                       // day
                t -= HoldTime;
                if (t < FadeTime) return Smooth(t / FadeTime);                     // day -> night
                t -= FadeTime;
                if (t < HoldTime) return 1f;                                       // night
                t -= HoldTime;
                return 1f - Smooth(t / FadeTime);                                  // night -> day
            }
        }

        // Colour to draw sprites with so they follow the lighting
        public Color Tint => Color.Lerp(Color.White, NightTint, Darkness);

        private static float Smooth(float x) => x * x * (3f - 2f * x);

        // Scroll the sky
        public void Update(GameTime gameTime, int screenWidth)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _offset = (_offset + dt * _skyFactor) % screenWidth;
        }

        // Advance the day/night clock
        public void UpdateCycle(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _cycleTimer = (_cycleTimer + dt) % CycleLength;
        }

        public void Draw(SpriteBatch spriteBatch, int screenWidth, int screenHeight)
        {
            int x = -(int)_offset;
            float darkness = Darkness;

            DrawLayer(spriteBatch, _day, x, screenWidth, screenHeight, Color.White);
            if (darkness > 0f)
            {
                // Textures are premultiplied, so scaling the colour fades the night sky in
                DrawLayer(spriteBatch, _night, x, screenWidth, screenHeight, Color.White * darkness);
            }
        }

        private static void DrawLayer(SpriteBatch spriteBatch, Texture2D texture, int x, int screenWidth, int screenHeight, Color color)
        {
            spriteBatch.Draw(texture, new Rectangle(x, 0, screenWidth, screenHeight), color);
            spriteBatch.Draw(texture, new Rectangle(x + screenWidth, 0, screenWidth, screenHeight), color);
        }
    }
}
