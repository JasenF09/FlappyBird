using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace FlappyBird
{
    // Particle effects for bird strikes: blood spray, red mist, feathers, tumbling bird halves
    // that bleed as they fall, plus smoke and fire for planes that ate too many birds.
    // Everything lives in fixed-size pools, so a strike on a 400-bird flock can't cause lag.
    internal class Gore
    {
        private enum Kind : byte { Blood, Mist, Feather, Smoke, Fire }

        private struct Particle
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Life;          // seconds left
            public float MaxLife;
            public float Size;
            public float Grow;          // size change per second
            public float Rotation;
            public float Spin;
            public float Gravity;
            public float Drag;
            public Color Color;
            public Kind Kind;
        }

        private struct Chunk
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Rotation;
            public float Spin;
            public float Scale;
            public Rectangle Source;
            public bool FromDeadSheet;
            public SpriteEffects Flip;
            public Color Tint;
            public float Life;
            public float BleedTimer;
        }

        private const int MaxParticles = 4000;   // also caps how much of the screen a massacre can cover
        private const int MaxChunks = 600;

        private readonly Particle[] _particles = new Particle[MaxParticles];
        private readonly Chunk[] _chunks = new Chunk[MaxChunks];
        private int _particleCount;
        private int _chunkCount;

        private readonly Texture2D _pixel;
        private readonly Texture2D _soft;        // soft round puff for mist/smoke/fire
        private readonly Texture2D _birdSheet;
        private readonly Texture2D _deadSheet;
        private readonly int _screenHeight;
        private readonly Random _rng = new Random();

        public Gore(GraphicsDevice device, Texture2D hazedBirdSheet, Texture2D hazedDeadSheet, int screenHeight)
        {
            _birdSheet = hazedBirdSheet;
            _deadSheet = hazedDeadSheet;
            _screenHeight = screenHeight;

            _pixel = new Texture2D(device, 1, 1);
            _pixel.SetData(new[] { Color.White });

            const int n = 32;
            var soft = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = MathHelper.Clamp(1f - (float)Math.Sqrt(dx * dx + dy * dy), 0f, 1f);
                    soft[y * n + x] = Color.White * (a * a * (3f - 2f * a)); // smoothstep falloff, premultiplied
                }
            _soft = new Texture2D(device, n, n);
            _soft.SetData(soft);
        }

        private float R(float min, float max) => min + (float)_rng.NextDouble() * (max - min);

        private static Color BloodColor(Random rng)
        {
            int r = 120 + rng.Next(110);
            return new Color(r, rng.Next(18), rng.Next(22));
        }

        private void Add(Kind kind, Vector2 pos, Vector2 vel, float life, float size, float grow,
                         float gravity, float drag, Color color, float spin = 0f)
        {
            if (_particleCount >= MaxParticles) return;
            if (kind != Kind.Feather) color = Flock.Distance(color);   // far away, like the birds
            _particles[_particleCount++] = new Particle
            {
                Kind = kind, Position = pos, Velocity = vel, Life = life, MaxLife = life,
                Size = size, Grow = grow, Gravity = gravity, Drag = drag, Color = color,
                Rotation = R(0f, MathHelper.TwoPi), Spin = spin,
            };
        }

        // A bird meets a plane at 200 px/s
        public void BirdStrike(Vector2 pos, Vector2 planeVelocity, float birdScale, Color birdTint, int frame, int birdDirection)
        {
            float s = birdScale / 0.4f; // effects scale with how big (close) the bird is

            // Red mist burst
            for (int i = 0; i < 3; i++)
                Add(Kind.Mist, pos + new Vector2(R(-3, 3), R(-3, 3)) * s, planeVelocity * R(0.2f, 0.5f),
                    R(0.35f, 0.7f), R(6f, 10f) * s, R(30f, 55f) * s, 0f, 2.5f, new Color(170, 10, 10) * 0.55f);

            // Blood: a cone thrown along the plane's path plus a spray in every direction
            int drops = (int)(R(10, 18) * Math.Min(s, 1.4f));
            for (int i = 0; i < drops; i++)
            {
                double ang = _rng.NextDouble() * Math.PI * 2;
                float spd = R(30f, 180f) * s;
                Vector2 v = new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang)) * spd
                            + planeVelocity * R(0.3f, 1.0f);
                Add(Kind.Blood, pos, v, R(0.9f, 1.8f), R(0.8f, 1.8f) * s, 0f, R(260f, 420f), R(0.6f, 1.6f), BloodColor(_rng));
            }

            // Feathers drift down slowly long after the rest has fallen
            int feathers = _rng.Next(5, 11);
            for (int i = 0; i < feathers; i++)
            {
                Vector2 v = new Vector2(R(-80, 80), R(-90, 30)) * s + planeVelocity * R(0.1f, 0.4f);
                Color c = Color.Lerp(birdTint, Color.White * (birdTint.A / 255f), R(0f, 0.6f));
                if (_rng.NextDouble() < 0.25) c = Color.Lerp(c, Flock.Distance(new Color(150, 10, 10)), 0.6f); // blood-soaked
                Add(Kind.Feather, pos, v, R(3f, 5.5f), R(2.5f, 4f) * s, 0f, 40f, 3.5f, c, R(-6f, 6f));
            }

            // The bird itself, in pieces
            SpriteEffects flip = birdDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            bool lengthways = _rng.NextDouble() < 0.5;
            for (int piece = 0; piece < 2; piece++)
            {
                if (_chunkCount >= MaxChunks) break;
                Rectangle src;
                bool dead = false;
                if (lengthways)
                {
                    // front half (with the X-eyed face) and back half
                    int half = Bird.FrameWidth / 2;
                    bool front = piece == 0;
                    int sx = front ? half : 0; // the face is the right half of the source (flip happens when drawn)
                    src = new Rectangle(sx, 0, half, Bird.FrameHeight);
                    dead = front;
                }
                else
                {
                    int half = Bird.FrameHeight / 2;
                    src = new Rectangle(frame * Bird.FrameWidth, piece * half, Bird.FrameWidth, half);
                }

                Vector2 kick = new Vector2(R(-60, 60), piece == 0 ? R(-140, -40) : R(-20, 80)) * s;
                _chunks[_chunkCount++] = new Chunk
                {
                    Position = pos, Velocity = planeVelocity * R(0.4f, 0.9f) + kick,
                    Rotation = R(-0.5f, 0.5f), Spin = R(-14f, 14f), Scale = birdScale,
                    Source = src, FromDeadSheet = dead, Flip = flip,
                    Tint = Color.Lerp(birdTint, Flock.Distance(new Color(150, 20, 20)), 0.3f),
                    Life = 6f, BleedTimer = 0f,
                };
            }
        }

        // Fire and smoke pouring out of a damaged engine
        public void EngineFire(Vector2 pos, Vector2 planeVelocity, float intensity, float dt)
        {
            float smokeRate = 40f * intensity, fireRate = 55f * intensity;
            int smoke = Poisson(smokeRate * dt), fire = Poisson(fireRate * dt);
            for (int i = 0; i < smoke; i++)
            {
                int g = _rng.Next(35, 90);
                Add(Kind.Smoke, pos + new Vector2(R(-2, 2), R(-2, 2)), planeVelocity * R(-0.15f, 0.1f) + new Vector2(0, R(-25, -5)),
                    R(1.6f, 2.8f), R(5f, 8f), R(14f, 26f), -8f, 0.6f, new Color(g, g, g) * 0.75f);
            }
            for (int i = 0; i < fire; i++)
            {
                Color c = _rng.NextDouble() < 0.5 ? new Color(255, 200, 40) : new Color(255, 90, 10);
                Add(Kind.Fire, pos + new Vector2(R(-2, 2), R(-2, 2)), planeVelocity * R(-0.2f, 0.05f) + new Vector2(R(-15, 15), R(-30, 10)),
                    R(0.15f, 0.4f), R(5f, 9f), -12f, -20f, 1f, c);
            }
        }

        // Blood dripping off a gore-splattered plane
        public void Drip(Vector2 pos, Vector2 planeVelocity)
        {
            Add(Kind.Blood, pos, planeVelocity * R(0.6f, 0.95f) + new Vector2(R(-10, 10), R(0, 30)),
                R(0.8f, 1.4f), R(0.8f, 1.6f), 0f, 380f, 0.8f, BloodColor(_rng));
        }

        private int Poisson(float mean)
        {
            int n = (int)mean;
            if (_rng.NextDouble() < mean - n) n++;
            return n;
        }

        public void Update(float dt, float drift)
        {
            float killY = _screenHeight + 40f;

            for (int i = _particleCount - 1; i >= 0; i--)
            {
                ref Particle p = ref _particles[i];
                p.Life -= dt;
                if (p.Life <= 0f || p.Position.Y > killY || p.Size <= 0.2f)
                {
                    _particles[i] = _particles[--_particleCount];
                    continue;
                }
                p.Velocity.Y += p.Gravity * dt;
                p.Velocity *= (float)Math.Exp(-p.Drag * dt);
                if (p.Kind == Kind.Feather)
                    p.Velocity.X += (float)Math.Sin(p.Life * 5f + p.Spin) * 90f * dt; // see-saw flutter
                p.Position += p.Velocity * dt;
                p.Position.X -= drift * dt;
                p.Size += p.Grow * dt;
                p.Rotation += p.Spin * dt;
            }

            for (int i = _chunkCount - 1; i >= 0; i--)
            {
                ref Chunk c = ref _chunks[i];
                c.Life -= dt;
                if (c.Life <= 0f || c.Position.Y > killY)
                {
                    _chunks[i] = _chunks[--_chunkCount];
                    continue;
                }
                c.Velocity.Y += 420f * dt;
                c.Velocity.X *= (float)Math.Exp(-0.8f * dt);
                c.Position += c.Velocity * dt;
                c.Position.X -= drift * dt;
                c.Rotation += c.Spin * dt;

                // Leaves a trail of blood as it tumbles
                c.BleedTimer -= dt;
                if (c.BleedTimer <= 0f)
                {
                    c.BleedTimer = 0.05f;
                    Add(Kind.Blood, c.Position, c.Velocity * 0.3f + new Vector2(R(-20, 20), R(-20, 20)),
                        R(0.5f, 0.9f), R(0.8f, 1.5f) * c.Scale / 0.4f, 0f, 200f, 2f, BloodColor(_rng));
                }
            }
        }

        // Smoke goes behind the plane; everything else goes in front of it
        public void DrawBehind(SpriteBatch spriteBatch)
        {
            Vector2 softOrigin = new Vector2(_soft.Width / 2f, _soft.Height / 2f);
            for (int i = 0; i < _particleCount; i++)
            {
                ref Particle p = ref _particles[i];
                if (p.Kind != Kind.Smoke) continue;
                float fade = p.Life / p.MaxLife;
                spriteBatch.Draw(_soft, p.Position, null, p.Color * fade, p.Rotation, softOrigin,
                    p.Size / _soft.Width * 2f, SpriteEffects.None, 0f);
            }
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            Vector2 softOrigin = new Vector2(_soft.Width / 2f, _soft.Height / 2f);
            Vector2 pixelOrigin = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < _chunkCount; i++)
            {
                ref Chunk c = ref _chunks[i];
                Texture2D tex = c.FromDeadSheet ? _deadSheet : _birdSheet;
                Vector2 origin = new Vector2(c.Source.Width / 2f, c.Source.Height / 2f);
                float fade = MathHelper.Clamp(c.Life, 0f, 1f);
                spriteBatch.Draw(tex, c.Position, c.Source, c.Tint * fade, c.Rotation, origin, c.Scale, c.Flip, 0f);
            }

            for (int i = 0; i < _particleCount; i++)
            {
                ref Particle p = ref _particles[i];
                float t = p.Life / p.MaxLife;
                switch (p.Kind)
                {
                    case Kind.Blood:
                    {
                        // Stretched along its velocity so fast drops read as streaks
                        float speed = p.Velocity.Length();
                        float angle = (float)Math.Atan2(p.Velocity.Y, p.Velocity.X);
                        float fade = MathHelper.Clamp(p.Life / 0.4f, 0f, 1f);
                        Vector2 scale = new Vector2(p.Size + speed * 0.015f, p.Size);
                        spriteBatch.Draw(_pixel, p.Position, null, p.Color * fade, angle, pixelOrigin, scale, SpriteEffects.None, 0f);
                        break;
                    }
                    case Kind.Feather:
                    {
                        float fade = MathHelper.Clamp(p.Life / 0.8f, 0f, 1f);
                        spriteBatch.Draw(_pixel, p.Position, null, p.Color * fade, p.Rotation, pixelOrigin,
                            new Vector2(p.Size, p.Size * 0.4f), SpriteEffects.None, 0f);
                        break;
                    }
                    case Kind.Mist:
                    case Kind.Fire:
                        spriteBatch.Draw(_soft, p.Position, null, p.Color * t, p.Rotation, softOrigin,
                            p.Size / _soft.Width * 2f, SpriteEffects.None, 0f);
                        break;
                }
            }
        }
    }
}
