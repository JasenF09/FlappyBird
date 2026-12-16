using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace FlappyBird
{
    // Every so often an airliner crosses the sky, usually straight through a flock.
    // Birds it hits burst into blood, feathers and halves; the plane gets splattered, drips,
    // and if it swallows enough birds its engine catches fire and it starts going down.
    internal class SkyPlane
    {
        // Side-on airliner, facing right. D outline, W body, L/G greys, B windows, R livery, K cockpit
        private static readonly string[] Art =
        {
            "...DD...........................................",
            "...DRD..........................................",
            "...DRRD.........................................",
            "...DRRRD........................................",
            "...DRRRRD.......................................",
            "...DWRRRRDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD.....",
            "..DWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWDD...",
            ".DDDDWWWBWWBWWBWWBWWBWWBWWBWWBWWBWWBWWBWWWKKKD..",
            ".DLLLDWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWD.",
            "..DDDRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRRD",
            "....DLLLLLLLLLLLLLLLDDDDDDDDDLLLLLLLLLLLLLLLLLLD",
            ".....DDDDDDDDDDDDDDDGGGGGGGGGDDDDDDDDDDDDDDDDDD.",
            "..................DGGGGGGGGGGD..................",
            ".................DKLLLLLLLLLGGD.................",
            "..................DDDDDDDDDDDD..................",
            "................................................",
        };
        private const int ArtWidth = 48, ArtHeight = 16;
        private const float Scale = 1.5f;

        // Distance haze is the same as the flock's (Flock.Distance): colours baked into the texture,
        // opacity applied when drawn
        private static readonly Vector2 Centre = new Vector2(ArtWidth / 2f, ArtHeight / 2f);
        private static readonly Vector2 EngineExhaust = new Vector2(17f, 13f); // back of the engine pod, in art pixels

        private const float MinDelay = 12f, MaxDelay = 28f;   // seconds between planes
        private const int FireAfterHits = 6;                  // bird strikes before an engine catches fire
        private const int MaxSplats = 28;   // enough to look grim without hiding the plane

        private struct Splat
        {
            public Vector2 Local;   // art-space offset from Centre, as if facing right
            public float Size;
            public Color Color;
        }

        private readonly Texture2D _texture;
        private readonly Texture2D _pixel;
        private readonly Flock _flock;
        private readonly Gore _gore;
        private readonly int _screenWidth, _screenHeight;
        private readonly Random _rng = new Random();
        private readonly List<Splat> _splats = new List<Splat>();

        private bool _active;
        private float _timer = 8f;  // first plane fairly early
        private Vector2 _position;  // centre of the sprite
        private Vector2 _velocity;
        private int _direction;
        private float _rotation;
        private float _time;
        private int _hits;
        private float _dripTimer;

        public SkyPlane(GraphicsDevice device, Flock flock, Gore gore, int screenWidth, int screenHeight)
        {
            _flock = flock;
            _gore = gore;
            _screenWidth = screenWidth;
            _screenHeight = screenHeight;

            var palette = new Dictionary<char, Color>
            {
                ['.'] = Color.Transparent,
                ['D'] = new Color(70, 80, 95),
                ['W'] = new Color(245, 248, 252),
                ['L'] = new Color(200, 208, 218),
                ['G'] = new Color(150, 160, 175),
                ['B'] = new Color(70, 140, 220),
                ['R'] = new Color(220, 50, 50),
                ['K'] = new Color(40, 50, 70),
            };
            var pixels = new Color[ArtWidth * ArtHeight];
            for (int y = 0; y < ArtHeight; y++)
                for (int x = 0; x < ArtWidth; x++)
                {
                    pixels[y * ArtWidth + x] = Flock.Distance(palette[Art[y][x]], withOpacity: false);
                }
            _texture = new Texture2D(device, ArtWidth, ArtHeight);
            _texture.SetData(pixels);

            _pixel = new Texture2D(device, 1, 1);
            _pixel.SetData(new[] { Color.White });
        }

        private float R(float min, float max) => min + (float)_rng.NextDouble() * (max - min);

        // Art-space (facing right, relative to Centre) -> screen, and back
        private Vector2 ToWorld(Vector2 local)
        {
            Vector2 v = new Vector2(local.X * _direction, local.Y) * Scale;
            float c = (float)Math.Cos(_rotation), s = (float)Math.Sin(_rotation);
            return _position + new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
        }

        private Vector2 ToLocal(Vector2 world)
        {
            Vector2 v = world - _position;
            float c = (float)Math.Cos(-_rotation), s = (float)Math.Sin(-_rotation);
            v = new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c) / Scale;
            return new Vector2(v.X * _direction, v.Y);
        }

        private void Launch()
        {
            // Aim for the biggest flock on screen most of the time; otherwise wait a little for one
            float y;
            if (!_flock.TryPickTarget(_rng, out y))
            {
                if (_rng.NextDouble() < 0.9) { _timer = 1f; return; } // usually wait for a flock to show up
                y = R(70f, _screenHeight * 0.5f);
            }

            _active = true;
            _direction = _rng.NextDouble() < 0.5 ? -1 : 1;
            _position = new Vector2(_direction > 0 ? -ArtWidth * Scale : _screenWidth + ArtWidth * Scale, y + R(-6f, 6f));
            _velocity = new Vector2(_direction * R(150f, 210f), 0f);
            _rotation = 0f;
            _hits = 0;
            _time = 0f;
            _splats.Clear();
        }

        public void Update(float dt)
        {
            if (!_active)
            {
                _timer -= dt;
                if (_timer <= 0f) Launch();
                return;
            }

            _time += dt;
            bool onFire = _hits >= FireAfterHits;

            // A wrecked engine drags the nose down
            if (onFire)
                _velocity.Y = Math.Min(_velocity.Y + (8f + _hits * 0.6f) * dt, 70f);

            _position += _velocity * dt;
            float shudder = onFire ? (float)Math.Sin(_time * 38f) * 0.025f : 0f;
            _rotation = (float)Math.Atan2(_velocity.Y, Math.Abs(_velocity.X)) * _direction + shudder;

            // Mow through the flock
            float halfWidth = ArtWidth * Scale / 2f;
            _flock.StrikeBirds(_position.X - halfWidth, _position.X + halfWidth, HitsPlane, OnBirdHit,
                               _position, 55f, dt);

            if (onFire)
            {
                float intensity = Math.Min(1f + (_hits - FireAfterHits) / 12f, 3.5f);
                _gore.EngineFire(ToWorld(EngineExhaust - Centre), _velocity, intensity, dt);
            }

            // Blood streams off the splattered nose and wings
            if (_splats.Count > 0)
            {
                _dripTimer -= dt;
                if (_dripTimer <= 0f)
                {
                    _dripTimer = 0.3f / Math.Min(_splats.Count, 15);
                    Splat s = _splats[_rng.Next(_splats.Count)];
                    _gore.Drip(ToWorld(s.Local), _velocity);
                }
            }

            float margin = ArtWidth * Scale;
            if (_position.X < -margin - 10f || _position.X > _screenWidth + margin + 10f || _position.Y > _screenHeight + margin)
            {
                _active = false;
                _timer = R(MinDelay, MaxDelay);
            }
        }

        // Rough hull: fuselage ellipse, engine/wing box, tail fin box (all in art pixels)
        private bool HitsPlane(Vector2 birdPos, float birdRadius)
        {
            Vector2 p = ToLocal(birdPos);
            float r = birdRadius / Scale;

            float ex = p.X / (24f + r), ey = (p.Y + 0.5f) / (3.5f + r);
            if (ex * ex + ey * ey <= 1f) return true;
            if (p.X > -7f - r && p.X < 6f + r && p.Y > 2.5f - r && p.Y < 7f + r) return true; // engine + wing
            if (p.X > -21f - r && p.X < -15f + r && p.Y > -8f - r && p.Y < -3f + r) return true; // tail fin
            return false;
        }

        private void OnBirdHit(Vector2 pos, float scale, Color tint, int frame, int birdDirection)
        {
            _hits++;
            _gore.BirdStrike(pos, _velocity, scale, tint, frame, birdDirection);

            // Leave a smear where it landed, clamped onto the hull
            Vector2 local = ToLocal(pos);
            local.X = MathHelper.Clamp(local.X, -21f, 23f);
            local.Y = MathHelper.Clamp(local.Y, -3.5f, 2.5f);
            if (local.X > -7f && local.X < 6f && pos.Y > _position.Y) local.Y = MathHelper.Clamp(local.Y, 2.5f, 5.5f);

            var splat = new Splat
            {
                Local = local,
                Size = R(0.7f, 1.4f) * scale / 0.4f,
                Color = Flock.Distance(new Color(110 + _rng.Next(100), _rng.Next(15), _rng.Next(15))),
            };
            if (_splats.Count < MaxSplats) _splats.Add(splat);
            else _splats[_rng.Next(MaxSplats)] = splat;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            if (!_active) return;

            SpriteEffects flip = _direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Color body = (_hits >= FireAfterHits ? new Color(200, 200, 205) : Color.White) * Flock.HazeOpacity; // scorched once burning
            spriteBatch.Draw(_texture, _position, null, body, _rotation, Centre, Scale, flip, 0f);

            // Splats, smeared backwards by the wind
            Vector2 origin = new Vector2(0.2f, 0.5f);
            float backwards = _rotation + (_direction > 0 ? MathHelper.Pi : 0f);
            foreach (Splat s in _splats)
            {
                spriteBatch.Draw(_pixel, ToWorld(s.Local), null, s.Color, backwards, origin,
                    new Vector2(s.Size * Scale * 1.6f, s.Size * Scale * 0.7f), SpriteEffects.None, 0f);
            }
        }
    }
}
