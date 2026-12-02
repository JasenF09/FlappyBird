using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FlappyBird
{
    // The bird never moves left or right: the world scrolls past it.
    internal class Bird
    {
        // Sprite sheet: 4 frames side by side, each 48 x 34 (up, middle, down, middle).
        private const int FrameWidth = 48;
        private const int FrameHeight = 34;
        private const int FrameCount = 4;
        private const float FrameTime = 0.1f;        // seconds per animation frame

        private const float Gravity = 1200f;         // px/s^2, + is down
        private const float FlapSpeed = -400f;       // px/s, negative = upwards
        private const float MaxFallSpeed = 600f;     // terminal velocity

        // Tilt: nose up while rising, nose down while falling.
        private const float MaxTiltUp = -25f;        // degrees
        private const float MaxTiltDown = 90f;       // degrees
        private const float TiltPerSpeed = 0.15f;    // degrees per px/s

        // Hitbox is a little smaller than the sprite, which feels fairer.
        private const int HitboxInset = 4;

        private readonly Texture2D _sheet;
        private readonly Vector2 _startPosition;
        private Vector2 _position;    // CENTRE of bird
        private float _velocityY;    // + is down
        private int _frame;
        private float _frameTimer;
        private float _rotation;     // radians

        public Bird(Texture2D sheet, Vector2 startPosition)
        {
            _sheet = sheet;
            _startPosition = startPosition;
            Reset();
        }

        public Vector2 Position => _position;

        public void Reset()
        {
            _position = _startPosition;
            _velocityY = 0f;
            _frame = 0;
            _frameTimer = 0f;
            _rotation = 0f;
        }

        public void Flap()
        {
            // A flap replaces the current speed rather than adding to it,
            // so every flap feels the same however fast you were falling.
            _velocityY = FlapSpeed;
        }

        public void Update(float dt)
        {
            // 1. gravity changes the velocity
            _velocityY = MathHelper.Min(_velocityY + Gravity * dt, MaxFallSpeed);

            // 2. the velocity changes the position
            _position.Y += _velocityY * dt;

            // 3. tilt follows the vertical speed, clamped so it never spins round
            float tiltDegrees = MathHelper.Clamp(_velocityY * TiltPerSpeed, MaxTiltUp, MaxTiltDown);
            _rotation = MathHelper.ToRadians(tiltDegrees);

            // 4. next animation frame every 0.1 s
            _frameTimer += dt;
            while (_frameTimer >= FrameTime)
            {
                _frameTimer -= FrameTime;
                _frame = (_frame + 1) % FrameCount;
            }
        }

        // _position is the centre, so step back half the size to get the top-left.
        public Rectangle Bounds => new Rectangle(
            (int)(_position.X - FrameWidth / 2f) + HitboxInset,
            (int)(_position.Y - FrameHeight / 2f) + HitboxInset,
            FrameWidth - HitboxInset * 2,
            FrameHeight - HitboxInset * 2);

        public void Draw(SpriteBatch spriteBatch)
        {
            Rectangle source = new Rectangle(_frame * FrameWidth, 0, FrameWidth, FrameHeight);
            Vector2 origin = new Vector2(FrameWidth / 2f, FrameHeight / 2f);
            spriteBatch.Draw(_sheet, _position, source,
                Color.White, _rotation, origin, 1f,
                SpriteEffects.None, 0f);
        }
    }
}
