using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace FlappyBird
{
    // Background decoration: every few seconds a blue-tinted flock of small, far-away birds
    // crosses the sky behind the pipes. Size ranges from 3 birds to a few hundred.
    internal class Flock
    {
        // Spawn timing (seconds between flocks)
        private const float MinSpawnDelay = 3f;
        private const float MaxSpawnDelay = 7f;

        // Flock size: mostly small flocks, occasionally a huge murmuration
        private const int MinBirds = 3;
        private const int MaxBirds = 400;
        private const int MaxBirdsAlive = 2000;      // hard cap so overlapping flocks can't pile up

        // "Far away" look
        private const float MinScale = 0.28f;
        private const float MaxScale = 0.55f;
        // The sky is teal (78,192,202). Tinting the yellow/orange sprite straight blue crushes the
        // reds to near-black, so the sheet is first turned into a light greyscale copy (darkest pixel
        // = MinBrightness) and then tinted with a soft blue that sits just off the sky colour.
        public const float MinBrightness = 0.6f;
        public static readonly Color BaseTint = new Color(115, 185, 255);
        // Shared distance haze for everything else in the far sky (plane, blood, smoke, fire...):
        // pull the colour HazeMix of the way towards the birds' blue-tinted look, then draw it at
        // HazeOpacity so the sky shows through
        public const float HazeMix = 0.6f;
        public const float HazeOpacity = 0.8f;

        public static Color Distance(Color c, bool withOpacity = true)
        {
            if (c.A == 0) return c;
            float a = c.A / 255f;                                   // colours are premultiplied
            Vector3 rgb = c.ToVector3() / a;
            float lum = 0.299f * rgb.X + 0.587f * rgb.Y + 0.114f * rgb.Z;
            Vector3 hazed = BaseTint.ToVector3() * MathHelper.Lerp(MinBrightness, 1f, MathHelper.Clamp(lum, 0f, 1f));
            Vector3 mixed = Vector3.Lerp(rgb, hazed, HazeMix);
            float alpha = a * (withOpacity ? HazeOpacity : 1f);
            return new Color(mixed * alpha) { A = (byte)(alpha * 255f) };
        }

        private const float FarOpacity = 0.6f;
        private const float NearOpacity = 0.95f;

        // Parallax: the sky scrolls left at this speed while the game is moving (matches the
        // Background speed set in Game1). Far flocks drift left with it, so a flock flying left
        // (towards the player) crosses the screen faster than one flying the same way as the player.
        public const float SkyScrollSpeed = 50f;
        private const float MinOnScreenSpeed = 25f;  // a flock flying right never stalls on screen

        private struct FlockBird
        {
            public Vector2 Offset;      // from the flock's centre
            public float Phase;         // bob/sway phase so birds don't move in lockstep
            public float Scale;         // each bird its own size, so the flock has depth
            public Color Tint;          // smaller (further) birds fade more into the sky
            public float FrameTimer;
            public int Frame;
            public bool Dead;           // flattened by a plane
            public Vector2 Scatter;     // panic velocity when something big flies through the flock
        }

        private class Group
        {
            public FlockBird[] Birds;
            public Vector2 Position;
            public float Speed;         // px/s airspeed, always positive
            public float Drift;         // px/s this flock is pushed left by parallax at full scroll
            public int AliveCount;
            public int Direction;       // -1 = flying left, +1 = flying right
            public float Scale;
            public float ExtentX;       // half-width of the whole flock, for off-screen checks
            public float Time;
            public float Sway;          // how much birds drift around inside the flock
            public float WaveAmp;       // a slow wave that ripples along the flock as one body
            public float WaveLength;
        }

        private readonly Texture2D _sheet;
        private readonly int _screenWidth;
        private readonly int _screenHeight;
        private readonly Random _rng = new Random();
        private readonly List<Group> _groups = new List<Group>();
        private float _spawnTimer;
        private int _birdsAlive;

        public Flock(Texture2D sheet, int screenWidth, int screenHeight)
        {
            _sheet = MakeHazedSheet(sheet);
            _screenWidth = screenWidth;
            _screenHeight = screenHeight;
            _spawnTimer = 1.5f; // first flock shows up quickly
        }

        // Light greyscale copy of the bird sheet so a blue tint comes out bright instead of muddy
        private static Texture2D MakeHazedSheet(Texture2D source)
        {
            Color[] pixels = new Color[source.Width * source.Height];
            source.GetData(pixels);
            for (int i = 0; i < pixels.Length; i++)
            {
                Color p = pixels[i];
                if (p.A == 0) continue;
                // Content-pipeline textures are premultiplied, so un-premultiply before measuring brightness
                float a = p.A / 255f;
                float lum = (0.299f * p.R + 0.587f * p.G + 0.114f * p.B) / 255f / a;
                float v = MathHelper.Lerp(MinBrightness, 1f, MathHelper.Clamp(lum, 0f, 1f)) * a;
                byte g = (byte)(v * 255f);
                pixels[i] = new Color(g, g, g, p.A);
            }

            var hazed = new Texture2D(source.GraphicsDevice, source.Width, source.Height);
            hazed.SetData(pixels);
            return hazed;
        }

        public void Update(float dt, bool scrolling)
        {
            float scroll = scrolling ? 1f : 0f;
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                Spawn();
                _spawnTimer = MinSpawnDelay + (float)_rng.NextDouble() * (MaxSpawnDelay - MinSpawnDelay);
            }

            for (int g = _groups.Count - 1; g >= 0; g--)
            {
                Group group = _groups[g];
                group.Time += dt;
                float screenSpeed = group.Direction * group.Speed - group.Drift * scroll;
                if (group.Direction > 0) screenSpeed = Math.Max(screenSpeed, MinOnScreenSpeed);
                group.Position.X += screenSpeed * dt;

                bool gone = group.AliveCount == 0 || (group.Direction < 0
                    ? group.Position.X + group.ExtentX < -20f
                    : group.Position.X - group.ExtentX > _screenWidth + 20f);
                if (gone)
                {
                    _birdsAlive -= group.AliveCount;
                    _groups.RemoveAt(g);
                    continue;
                }

                FlockBird[] birds = group.Birds;
                float damping = (float)Math.Exp(-1.5 * dt);
                for (int i = 0; i < birds.Length; i++)
                {
                    if (birds[i].Dead) continue;
                    birds[i].Offset += birds[i].Scatter * dt;
                    birds[i].Scatter *= damping;
                    birds[i].FrameTimer += dt;
                    float frameTime = 0.1f / (0.8f + 0.4f * group.Scale); // smaller birds flap a touch slower
                    while (birds[i].FrameTimer >= frameTime)
                    {
                        birds[i].FrameTimer -= frameTime;
                        birds[i].Frame = (birds[i].Frame + 1) % Bird.FrameCount;
                    }
                }
            }
        }

        private void Spawn()
        {
            int count = MinBirds + (int)(Math.Pow(_rng.NextDouble(), 4) * (MaxBirds - MinBirds + 1));
            count = Math.Min(count, MaxBirdsAlive - _birdsAlive);
            if (count < MinBirds) return;

            // Bigger flocks sit further away (smaller birds), so a murmuration doesn't fill the sky
            float sizeT = (float)(count - MinBirds) / (MaxBirds - MinBirds);
            var group = new Group
            {
                Birds = new FlockBird[count],
                Direction = _rng.NextDouble() < 0.7 ? -1 : 1,
                Scale = (MinScale + (float)_rng.NextDouble() * (MaxScale - MinScale)) * MathHelper.Lerp(1f, 0.6f, sizeT),
            };

            // Smaller = further away = slower
            float depth = MathHelper.Clamp((group.Scale - MinScale) / (MaxScale - MinScale), 0f, 1f); // 0 far .. 1 near
            group.Speed = MathHelper.Lerp(45f, 90f, depth) * (0.85f + 0.3f * (float)_rng.NextDouble());
            group.Drift = SkyScrollSpeed * MathHelper.Lerp(0.35f, 0.75f, depth); // nearer = more parallax
            group.AliveCount = count;

            float spacing = Bird.FrameWidth * group.Scale * 0.55f;
            bool vFormation = count <= 15 && _rng.NextDouble() < 0.6;

            // Shape of a non-V flock: a long, narrow ribbon that bends gently, dense in the
            // middle and thinning toward its ends, like real starling/pigeon flocks
            float root = (float)Math.Sqrt(count);
            float ribbonLength = spacing * root * 2.2f;
            float thickness = spacing * root * 0.2f + spacing;
            float bendAmp = thickness * (0.4f + 0.7f * (float)_rng.NextDouble());
            float bendFreq = 0.4f + 0.6f * (float)_rng.NextDouble();
            float bendPhase = (float)(_rng.NextDouble() * Math.PI * 2);
            float slope = ((float)_rng.NextDouble() - 0.5f) * 0.5f;

            group.Sway = vFormation ? spacing * 0.3f : spacing * 0.35f;
            group.WaveAmp = vFormation ? 0f : thickness * 0.35f;
            group.WaveLength = Math.Max(ribbonLength, 1f);

            float maxX = 0f, maxY = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector2 offset;
                if (vFormation)
                {
                    // Leader in front, the rest trailing back in two arms
                    float vSpacing = spacing * 2f;
                    int rank = (i + 1) / 2;
                    int side = i % 2 == 0 ? 1 : -1;
                    offset = new Vector2(-group.Direction * rank * vSpacing, side * rank * vSpacing * 0.6f);
                    offset += new Vector2((float)(_rng.NextDouble() - 0.5), (float)(_rng.NextDouble() - 0.5)) * vSpacing * 0.3f;
                }
                else
                {
                    float u = (float)(_rng.NextDouble() + _rng.NextDouble() - 1.0); // -1..1, most near 0
                    float x = u * ribbonLength / 2f;
                    float localThickness = thickness * (1f - 0.75f * u * u);
                    float y = (float)Math.Sin(u * Math.PI * bendFreq + bendPhase) * bendAmp
                              + x * slope
                              + Gaussian() * localThickness * 0.5f;
                    offset = new Vector2(x, y);
                }

                // Every bird gets its own size (+-20%); smaller ones read as further back and fade more
                float birdScale = group.Scale * (0.8f + 0.4f * (float)_rng.NextDouble());
                float birdDepth = MathHelper.Clamp((birdScale - MinScale * 0.6f) / (MaxScale * 1.2f - MinScale * 0.6f), 0f, 1f);

                group.Birds[i] = new FlockBird
                {
                    Offset = offset,
                    Phase = (float)(_rng.NextDouble() * Math.PI * 2),
                    Scale = birdScale,
                    Tint = BaseTint * MathHelper.Lerp(FarOpacity, NearOpacity, birdDepth),
                    Frame = _rng.Next(Bird.FrameCount),
                    FrameTimer = (float)_rng.NextDouble() * 0.1f,
                };
                maxX = Math.Max(maxX, Math.Abs(offset.X));
                maxY = Math.Max(maxY, Math.Abs(offset.Y));
            }

            // Draw small (far) birds first so nearer ones overlap them
            Array.Sort(group.Birds, (a, b) => a.Scale.CompareTo(b.Scale));

            float birdHalf = Bird.FrameWidth * group.Scale * 1.2f;
            group.ExtentX = maxX + group.Sway + birdHalf + 40f; // margin for birds scattered by planes
            maxY += group.WaveAmp;

            // Keep the whole flock in the upper part of the sky
            float top = 30f + maxY;
            float bottom = Math.Max(top, _screenHeight * 0.55f - maxY);
            float yPos = top + (float)_rng.NextDouble() * (bottom - top);
            float xPos = group.Direction < 0 ? _screenWidth + group.ExtentX : -group.ExtentX;
            group.Position = new Vector2(xPos, yPos);

            _groups.Add(group);
            _birdsAlive += count;
        }

        // Standard normal random number (Box-Muller)
        private float Gaussian()
        {
            double u1 = 1.0 - _rng.NextDouble();
            double u2 = _rng.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
        }

        // Where a bird is drawn right now: flock centre + its slot + ripple + its own bob/drift
        private static Vector2 BirdPosition(Group group, in FlockBird bird, out float t)
        {
            float bob = Bird.FrameHeight * group.Scale * 0.2f;
            float waveK = MathHelper.TwoPi / group.WaveLength;
            t = group.Time * 2.2f + bird.Phase;
            float wave = (float)Math.Sin(group.Time * 1.3f + bird.Offset.X * waveK) * group.WaveAmp;
            return group.Position + bird.Offset + new Vector2(
                (float)Math.Sin(t * 0.37f) * group.Sway,
                (float)Math.Sin(t) * bob + wave);
        }

        public delegate bool HitTest(Vector2 position, float radius);
        public delegate void BirdHit(Vector2 position, float scale, Color tint, int frame, int direction);

        // Kills every live bird the test says is hit (between minX and maxX) and makes the
        // survivors near panicCentre scatter away from it. Returns how many died.
        public int StrikeBirds(float minX, float maxX, HitTest isHit, BirdHit onHit,
                               Vector2 panicCentre, float panicRadius, float dt)
        {
            int kills = 0;
            foreach (Group group in _groups)
            {
                if (group.AliveCount == 0) continue;
                if (group.Position.X + group.ExtentX < minX - panicRadius ||
                    group.Position.X - group.ExtentX > maxX + panicRadius) continue;

                FlockBird[] birds = group.Birds;
                for (int i = 0; i < birds.Length; i++)
                {
                    if (birds[i].Dead) continue;
                    Vector2 pos = BirdPosition(group, birds[i], out _);
                    float radius = Bird.FrameHeight * birds[i].Scale * 0.4f;

                    if (isHit(pos, radius))
                    {
                        birds[i].Dead = true;
                        group.AliveCount--;
                        _birdsAlive--;
                        kills++;
                        onHit(pos, birds[i].Scale, birds[i].Tint, birds[i].Frame, group.Direction);
                        continue;
                    }

                    // Birds that see it coming try to get out of the way (most are too slow)
                    Vector2 away = pos - panicCentre;
                    float dist = away.Length();
                    if (dist < panicRadius && dist > 0.01f)
                    {
                        away /= dist;
                        if (Math.Abs(away.Y) < 0.3f) away.Y = away.Y < 0 ? -0.3f : 0.3f; // mostly dive or climb
                        birds[i].Scatter += away * 900f * (1f - dist / panicRadius) * dt;
                    }
                }
            }
            return kills;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            Vector2 origin = new Vector2(Bird.FrameWidth / 2f, Bird.FrameHeight / 2f);

            foreach (Group group in _groups)
            {
                // The sprite faces right; flip it for flocks heading left
                SpriteEffects flip = group.Direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

                foreach (FlockBird bird in group.Birds)
                {
                    if (bird.Dead) continue;
                    Vector2 pos = BirdPosition(group, bird, out float t);
                    float tilt = (float)Math.Cos(t) * 0.12f * group.Direction;

                    Rectangle source = new Rectangle(bird.Frame * Bird.FrameWidth, 0, Bird.FrameWidth, Bird.FrameHeight);
                    spriteBatch.Draw(_sheet, pos, source, bird.Tint, tilt, origin, bird.Scale, flip, 0f);
                }
            }
        }

        // For the plane: the height of a random live bird, currently on screen, in the biggest
        // visible flock. Returns false if no flock is on screen.
        public bool TryPickTarget(Random rng, out float y)
        {
            y = 0f;
            Group best = null;
            foreach (Group group in _groups)
            {
                bool onScreen = group.Position.X + group.ExtentX > 0f && group.Position.X - group.ExtentX < _screenWidth;
                if (group.AliveCount > 0 && onScreen && (best == null || group.AliveCount > best.AliveCount))
                    best = group;
            }
            if (best == null) return false;

            for (int attempt = 0; attempt < 40; attempt++)
            {
                FlockBird bird = best.Birds[rng.Next(best.Birds.Length)];
                if (bird.Dead) continue;
                Vector2 pos = BirdPosition(best, bird, out _);
                if (pos.X < 20f || pos.X > _screenWidth - 20f) continue;
                y = pos.Y;
                return true;
            }
            return false;
        }

        public Texture2D Sheet => _sheet;
        public static Texture2D Haze(Texture2D source) => MakeHazedSheet(source);
    }
}
