using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FlappyBird
{
    internal class Bird
    {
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
        private const int HitboxInset = 5;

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
            _canMove = false;
        }

        public void Dead()
        {
            _isDead = true;
            _velocityY = -300f;
            _frame = 0;
        }

        public void Flap()
        {
            // A flap replaces the current speed rather than adding to it.
            // Game1 only calls this on the frame the key/button goes down, so no extra limiter is needed.
            if (!_isDead && _canMove)
            {
                _velocityY = FlapSpeed;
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


        public Rectangle Bounds => new Rectangle(
            (int)(_position.X - FrameWidth / 2f) + HitboxInset,
            (int)(_position.Y - FrameHeight / 2f) + HitboxInset,
            FrameWidth - HitboxInset * 2,
            FrameHeight - HitboxInset * 2);

        // True if the bird's hitbox, rotated to match the drawn tilt, overlaps the rectangle.
        // Bounds can't be used for this: it never rotates, so when the bird dives nose-down
        // its unrotated box sticks out past the bird's back and touches pipes too early.
        public bool Intersects(Rectangle other)
        {
            float halfW = (FrameWidth - HitboxInset * 2) / 2f;
            float halfH = (FrameHeight - HitboxInset * 2) / 2f;
            Vector2 axisX = new Vector2((float)System.Math.Cos(_rotation), (float)System.Math.Sin(_rotation));
            Vector2 axisY = new Vector2(-axisX.Y, axisX.X);

            Vector2[] birdCorners =
            {
                _position + axisX * -halfW + axisY * -halfH,
                _position + axisX *  halfW + axisY * -halfH,
                _position + axisX *  halfW + axisY *  halfH,
                _position + axisX * -halfW + axisY *  halfH,
            };
            Vector2[] rectCorners =
            {
                new Vector2(other.Left, other.Top),
                new Vector2(other.Right, other.Top),
                new Vector2(other.Right, other.Bottom),
                new Vector2(other.Left, other.Bottom),
            };

            // Separating axis test: if the shapes don't overlap on any one of these axes, they don't touch
            foreach (Vector2 axis in new[] { Vector2.UnitX, Vector2.UnitY, axisX, axisY })
            {
                Project(birdCorners, axis, out float birdMin, out float birdMax);
                Project(rectCorners, axis, out float rectMin, out float rectMax);
                if (birdMax <= rectMin || rectMax <= birdMin)
                {
                    return false;
                }
            }
            return true;
        }

        private static void Project(Vector2[] corners, Vector2 axis, out float min, out float max)
        {
            min = max = Vector2.Dot(corners[0], axis);
            for (int i = 1; i < corners.Length; i++)
            {
                float p = Vector2.Dot(corners[i], axis);
                if (p < min) min = p;
                if (p > max) max = p;
            }
        }

        public void Draw(SpriteBatch spriteBatch) => Draw(spriteBatch, Color.White);

        public void Draw(SpriteBatch spriteBatch, Color tint)
        {
            Texture2D textureToUse = _isDead ? _deadSheet : _sheet;
            Rectangle source = new Rectangle(_frame * FrameWidth, 0, FrameWidth, FrameHeight);
            Vector2 origin = new Vector2(FrameWidth / 2f, FrameHeight / 2f);
            spriteBatch.Draw(textureToUse, _position, source,
                tint, _rotation, origin, 1f,
                SpriteEffects.None, 0f);
        }
    }
}
