using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FlappyBird
{
    internal class Bird
    {
        public bool BirdFlap = false;
        // Sprite sheet
        private const int FrameWidth = 48;
        private const int FrameHeight = 34;
        private const int FrameCount = 4;
        private const float FrameTime = 0.1f;        // seconds per animation frame

        private const float Gravity = 1200f;         // px/s^2, + is down
        private const float FlapSpeed = -400f;       // px/s, negative = upwards
        private const float MaxFallSpeed = 600f;     // terminal velocity

        // Tilt
        private const float MaxTiltUp = -25f;        // degrees
        private const float MaxTiltDown = 90f;       // degrees
        private const float TiltPerSpeed = 0.15f;    // degrees per px/s

        // Hitbox scaling
        private const int HitboxInset = 4;

        private readonly Texture2D _sheet;
        private Texture2D _deadSheet;
        private readonly Vector2 _startPosition;
        private Vector2 _position;    // CENTRE of bird
        private float _velocityY;    // + is down
        private int _frame;
        private float _frameTimer;
        private float _rotation;     // radians
        private bool _isDead;

        // Limiters
        private bool _canFlap = true;
        private bool _canMove = true;

        public Bird(Texture2D sheet, Vector2 startPosition)
        {
            _sheet = sheet;
            _startPosition = startPosition;
            _isDead = false;
            Reset();
        }

        public Vector2 Position => _position;
        public bool IsDead => _isDead;

        public void SetDeadTexture(Texture2D deadSheet)
        {
            _deadSheet = deadSheet;
        }

        public void Reset()
        {
            _position = _startPosition;
            _velocityY = 0f;
            _frame = 0;
            _frameTimer = 0.1f;
            _rotation = 0f;
            _isDead = false;
            _canFlap = true;
            _canMove = false;
        }

        public void Dead()
        {
            _isDead = true;
            _velocityY = -300f;
            _canFlap = false;
            _frame = 0;
        }

        public void Flap()
        {
            // A flap replaces the current speed rather than adding to it,
            if (!_isDead && _canFlap && _canMove)
            {
                _velocityY = FlapSpeed;
                _canFlap = false;  // Prevent multiple flaps from one press
            }
        }

        public void EnableMovement()
        {
            _canMove = true;
        }

        public void Update(float dt)
        {
            if (_canMove)
            {
                // 1. gravity changes the velocity
                _velocityY = MathHelper.Min(_velocityY + Gravity * dt, MaxFallSpeed);

                // 2. the velocity changes the position
                _position.Y += _velocityY * dt;

                // 3. tilt follows the vertical speed, clamped so it never spins round
                float tiltDegrees = MathHelper.Clamp(_velocityY * TiltPerSpeed, MaxTiltUp, MaxTiltDown);
                _rotation = MathHelper.ToRadians(tiltDegrees);
                
                // Reset flap flag when falling (allow next flap)
                if (_velocityY > 0)
                    _canFlap = true;
            }

            // 4. Animation always plays (unless dead)
            if (!_isDead)
            {
                _frameTimer += dt;
                while (_frameTimer >= FrameTime)
                {
                    _frameTimer -= FrameTime;
                    _frame = (_frame + 1) % FrameCount;
                }
            }
        }

        public bool BirdFlapAnswer()
        {
            return BirdFlap;
        }

        public Rectangle Bounds => new Rectangle(
            (int)(_position.X - FrameWidth / 2f) + HitboxInset,
            (int)(_position.Y - FrameHeight / 2f) + HitboxInset,
            FrameWidth - HitboxInset * 2,
            FrameHeight - HitboxInset * 2);

        public void Draw(SpriteBatch spriteBatch)
        {
            Texture2D textureToUse = _isDead ? _deadSheet : _sheet;
            Rectangle source = new Rectangle(_frame * FrameWidth, 0, FrameWidth, FrameHeight);
            Vector2 origin = new Vector2(FrameWidth / 2f, FrameHeight / 2f);
            spriteBatch.Draw(textureToUse, _position, source,
                Color.White, _rotation, origin, 1f,
                SpriteEffects.None, 0f);
        }
    }
}
