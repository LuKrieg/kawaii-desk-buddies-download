using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace KawaiiCompanion
{
    public class EffectsWindow : Window
    {
        private class HeartParticle
        {
            public double X, Y, Vx, Vy;
            public double Radius, TargetRadius;
            public double Age, MaxAge;
            public double Phase, WobbleAmp, WobbleFreq;
            public double AngleDeg;
            public Color Color;
        }

        private class SparkleParticle
        {
            public double X, Y, Vx, Vy;
            public double Radius;
            public double Age, MaxAge;
            public double AngleDeg, SpinSpeed;
            public Color Color;
        }

        private class CrumbParticle
        {
            public double X, Y, Vx, Vy;
            public double Radius;
            public double Age, MaxAge;
            public Color Color;
        }

        private class BubbleParticle
        {
            public BubbleShape Shape;
            public double X, Y, Vx, Vy;
            public double Radius, TargetRadius;
            public double Age, MaxAge;
            public double Phase, WobbleAmp, WobbleFreq;
            public double RotationDeg, SpinSpeed;
            public Color Color;
        }

        private class FeedingSequence
        {
            public SnackType Snack;
            public Point StartPos;
            public Point TargetPos;
            public double Elapsed;
            public int LastBiteIndex;
            public bool HappyBurstDone;
            public string HappyMessage;
        }

        private class SpeechToast
        {
            public double X, Y;
            public string Text;
            public double Age, MaxAge;
            public Color AccentColor;
        }

        private class EffectsCanvas : FrameworkElement
        {
            private readonly EffectsWindow _owner;

            public EffectsCanvas(EffectsWindow owner)
            {
                _owner = owner;
                IsHitTestVisible = false;
            }

            protected override void OnRender(DrawingContext dc)
            {
                _owner.RenderEffects(dc);
            }
        }

        private readonly EffectsCanvas _canvas;
        private readonly DispatcherTimer _timer;
        private readonly Random _rng = new Random();

        private readonly List<HeartParticle> _hearts = new List<HeartParticle>();
        private readonly List<SparkleParticle> _sparkles = new List<SparkleParticle>();
        private readonly List<CrumbParticle> _crumbs = new List<CrumbParticle>();
        private readonly List<BubbleParticle> _bubbles = new List<BubbleParticle>();
        private readonly List<SpeechToast> _toasts = new List<SpeechToast>();

        private FeedingSequence _activeFeed;
        private bool _isBlowingBubbles;
        private double _bubbleBlowRemaining;
        private double _bubbleBlowElapsed;
        private double _bubbleSpawnCarry;
        private double _ambientBubbleCarry;

        private Point _buddyCenterScreen;
        private Rect _buddyRectScreen;
        private DateTime _lastTickUtc;

        public bool IsBlowingBubbles
        {
            get { return _isBlowingBubbles; }
        }

        public event Action BubbleStateChanged;

        private static readonly string[] HappyPhrases = new string[]
        {
            "¡Qué rico! (≧◡≦) ♡",
            "¡Ñam ñam~ ♡",
            "¡Me encantó! ✨♡",
            "♡ ¡Muy feliz! ♡",
            "¡Gracias! (´｡• ᵕ •｡`) ♡"
        };

        public EffectsWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            IsHitTestVisible = false;
            ResizeMode = ResizeMode.NoResize;

            SyncToVirtualScreen();

            _canvas = new EffectsCanvas(this);
            Content = _canvas;

            _timer = new DispatcherTimer(DispatcherPriority.Render);
            _timer.Interval = TimeSpan.FromMilliseconds(16);
            _timer.Tick += OnFrameTick;

            SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                Win32Interop.MakeClickThroughOverlay(hwnd);
            };
        }

        public void SyncToVirtualScreen()
        {
            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.VirtualScreenWidth;
            Height = SystemParameters.VirtualScreenHeight;
        }

        public void UpdateBuddyAnchor(Rect buddyDipRect)
        {
            _buddyRectScreen = buddyDipRect;
            _buddyCenterScreen = new Point(
                buddyDipRect.Left + buddyDipRect.Width * 0.50,
                buddyDipRect.Top + buddyDipRect.Height * 0.48);
        }

        public void StartFeeding(SnackType snack, Point boxScreenPos, Rect buddyDipRect)
        {
            SyncToVirtualScreen();
            UpdateBuddyAnchor(buddyDipRect);

            Point startLocal = ScreenToCanvas(boxScreenPos);
            Point targetLocal = ScreenToCanvas(new Point(
                buddyDipRect.Left + buddyDipRect.Width * 0.50,
                buddyDipRect.Top + buddyDipRect.Height * 0.54));

            _activeFeed = new FeedingSequence
            {
                Snack = snack,
                StartPos = startLocal,
                TargetPos = targetLocal,
                Elapsed = 0.0,
                LastBiteIndex = 0,
                HappyBurstDone = false,
                HappyMessage = HappyPhrases[_rng.Next(HappyPhrases.Length)]
            };

            // Initial little sparkle pop from the box
            SpawnSparkleBurst(startLocal.X, startLocal.Y, 6, KawaiiArt.GoldSoft);
            EnsureAnimating();
        }

        public void ToggleBubbleBlower(Rect buddyDipRect, double durationSeconds)
        {
            if (_isBlowingBubbles)
            {
                StopBubbleBlower();
            }
            else
            {
                StartBubbleBlower(buddyDipRect, durationSeconds);
            }
        }

        public void StartBubbleBlower(Rect buddyDipRect, double durationSeconds)
        {
            SyncToVirtualScreen();
            UpdateBuddyAnchor(buddyDipRect);

            _isBlowingBubbles = true;
            _bubbleBlowRemaining = Math.Max(4.0, durationSeconds);
            _bubbleBlowElapsed = 0.0;
            _bubbleSpawnCarry = 0.0;
            _ambientBubbleCarry = 0.0;

            Point headLocal = ScreenToCanvas(new Point(
                buddyDipRect.Left + buddyDipRect.Width * 0.50,
                buddyDipRect.Top + 6));
            AddToast(headLocal.X, headLocal.Y, "¡Fuuu~ burbujas! ✨", Color.FromRgb(120, 200, 255), 2.3);

            // Immediate joyful burst so bubbles appear instantly
            Point wandTip = GetWandTipLocal();
            for (int i = 0; i < 14; i++)
            {
                SpawnBubbleFromWand(wandTip, true);
            }

            if (BubbleStateChanged != null) BubbleStateChanged();
            EnsureAnimating();
        }

        public void StopBubbleBlower()
        {
            if (!_isBlowingBubbles) return;
            _isBlowingBubbles = false;
            _bubbleBlowRemaining = 0.0;
            if (BubbleStateChanged != null) BubbleStateChanged();
        }

        public void ShowToastAt(Point screenPos, string text)
        {
            SyncToVirtualScreen();
            Point p = ScreenToCanvas(screenPos);
            AddToast(p.X, p.Y, text, KawaiiArt.LavenderAccent, 2.5);
            EnsureAnimating();
        }

        private void AddToast(double x, double y, string text, Color accent, double maxAge)
        {
            _toasts.Add(new SpeechToast
            {
                X = x,
                Y = y,
                Text = text,
                Age = 0.0,
                MaxAge = maxAge,
                AccentColor = accent
            });
        }

        private Point ScreenToCanvas(Point screenDip)
        {
            return new Point(screenDip.X - Left, screenDip.Y - Top);
        }

        private Point GetWandTipLocal()
        {
            Point wandScreen = new Point(
                _buddyRectScreen.Left + _buddyRectScreen.Width * 0.24,
                _buddyRectScreen.Top + _buddyRectScreen.Height * 0.44);
            Point local = ScreenToCanvas(wandScreen);
            return new Point(local.X - 6, local.Y - 12);
        }

        private void EnsureAnimating()
        {
            if (!IsVisible) Show();
            if (!_timer.IsEnabled)
            {
                _lastTickUtc = DateTime.UtcNow;
                _timer.Start();
            }
        }

        private void OnFrameTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.UtcNow;
            double dt = (now - _lastTickUtc).TotalSeconds;
            _lastTickUtc = now;
            if (dt <= 0.001) dt = 0.016;
            if (dt > 0.05) dt = 0.05;

            UpdateFeeding(dt);
            UpdateBubbleBlower(dt);
            UpdateParticles(dt);

            _canvas.InvalidateVisual();

            bool anythingActive =
                _activeFeed != null ||
                _isBlowingBubbles ||
                _hearts.Count > 0 ||
                _sparkles.Count > 0 ||
                _crumbs.Count > 0 ||
                _bubbles.Count > 0 ||
                _toasts.Count > 0;

            if (!anythingActive)
            {
                _timer.Stop();
            }
        }

        private void UpdateFeeding(double dt)
        {
            if (_activeFeed == null) return;

            // Keep target locked to buddy if user moves buddy mid-feed
            _activeFeed.TargetPos = ScreenToCanvas(new Point(
                _buddyRectScreen.Left + _buddyRectScreen.Width * 0.50,
                _buddyRectScreen.Top + _buddyRectScreen.Height * 0.54));

            _activeFeed.Elapsed += dt;
            double t = _activeFeed.Elapsed;

            // 0.0 - 0.55s: snack flies smoothly in an arc to the character
            // 0.55 - 1.55s: 3 cute bites with crumbs and mini hearts
            if (t >= 0.65 && _activeFeed.LastBiteIndex < 1)
            {
                _activeFeed.LastBiteIndex = 1;
                SpawnBiteEffects(_activeFeed.TargetPos, 5);
            }
            if (t >= 1.00 && _activeFeed.LastBiteIndex < 2)
            {
                _activeFeed.LastBiteIndex = 2;
                SpawnBiteEffects(_activeFeed.TargetPos, 6);
            }
            if (t >= 1.35 && _activeFeed.LastBiteIndex < 3)
            {
                _activeFeed.LastBiteIndex = 3;
                SpawnBiteEffects(_activeFeed.TargetPos, 7);
            }

            // 1.45s: full happy celebration! Floating hearts, sparkles, happy speech bubble!
            if (t >= 1.45 && !_activeFeed.HappyBurstDone)
            {
                _activeFeed.HappyBurstDone = true;
                Point buddyHead = ScreenToCanvas(new Point(
                    _buddyRectScreen.Left + _buddyRectScreen.Width * 0.50,
                    _buddyRectScreen.Top + 4));

                AddToast(buddyHead.X, buddyHead.Y, _activeFeed.HappyMessage, KawaiiArt.PinkDeep, 2.8);
                SpawnHappyHeartShower(ScreenToCanvas(_buddyCenterScreen), Math.Max(90, _buddyRectScreen.Width * 0.65), 22);
                SpawnSparkleBurst(_activeFeed.TargetPos.X, _activeFeed.TargetPos.Y - 22, 14, KawaiiArt.GoldSoft);
            }

            // Extra trailing happy hearts during happiness glow
            if (t > 1.6 && t < 3.0 && _rng.NextDouble() < dt * 7.0)
            {
                Point bc = ScreenToCanvas(_buddyCenterScreen);
                SpawnSingleHeart(
                    bc.X + (_rng.NextDouble() - 0.5) * Math.Max(80, _buddyRectScreen.Width * 0.7),
                    bc.Y + (_rng.NextDouble() - 0.5) * 40);
            }

            if (t >= 3.2)
            {
                _activeFeed = null;
            }
        }

        private void SpawnBiteEffects(Point p, int crumbCount)
        {
            Color[] crumbColors = new Color[]
            {
                Color.FromRgb(255, 224, 152),
                Color.FromRgb(255, 174, 206),
                Color.FromRgb(255, 245, 220),
                Color.FromRgb(215, 185, 255)
            };

            for (int i = 0; i < crumbCount; i++)
            {
                double ang = _rng.NextDouble() * Math.PI * 2.0;
                double spd = 35.0 + _rng.NextDouble() * 75.0;
                _crumbs.Add(new CrumbParticle
                {
                    X = p.X + (_rng.NextDouble() - 0.5) * 14,
                    Y = p.Y + (_rng.NextDouble() - 0.5) * 10,
                    Vx = Math.Cos(ang) * spd,
                    Vy = Math.Sin(ang) * spd - 35.0,
                    Radius = 2.2 + _rng.NextDouble() * 2.6,
                    Age = 0.0,
                    MaxAge = 0.55 + _rng.NextDouble() * 0.35,
                    Color = crumbColors[_rng.Next(crumbColors.Length)]
                });
            }

            // Pop 2 cute immediate hearts per bite
            SpawnSingleHeart(p.X - 18 + _rng.NextDouble() * 36, p.Y - 16);
            SpawnSingleHeart(p.X - 24 + _rng.NextDouble() * 48, p.Y - 24);
        }

        private void SpawnHappyHeartShower(Point center, double spreadX, int count)
        {
            for (int i = 0; i < count; i++)
            {
                double ox = (_rng.NextDouble() - 0.5) * spreadX;
                double oy = (_rng.NextDouble() - 0.5) * 65.0 - 10.0;
                SpawnSingleHeart(center.X + ox, center.Y + oy);
            }
        }

        private void SpawnSingleHeart(double x, double y)
        {
            double targetR = 7.0 + _rng.NextDouble() * 9.5;
            _hearts.Add(new HeartParticle
            {
                X = x,
                Y = y,
                Vx = (_rng.NextDouble() - 0.5) * 28.0,
                Vy = -(42.0 + _rng.NextDouble() * 58.0),
                Radius = 1.5,
                TargetRadius = targetR,
                Age = 0.0,
                MaxAge = 1.6 + _rng.NextDouble() * 1.4,
                Phase = _rng.NextDouble() * Math.PI * 2.0,
                WobbleAmp = 14.0 + _rng.NextDouble() * 22.0,
                WobbleFreq = 2.4 + _rng.NextDouble() * 2.0,
                AngleDeg = (_rng.NextDouble() - 0.5) * 24.0,
                Color = KawaiiArt.HeartPalette[_rng.Next(KawaiiArt.HeartPalette.Length)]
            });
        }

        private void SpawnSparkleBurst(double x, double y, int count, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                double ang = _rng.NextDouble() * Math.PI * 2.0;
                double spd = 25.0 + _rng.NextDouble() * 75.0;
                _sparkles.Add(new SparkleParticle
                {
                    X = x + (_rng.NextDouble() - 0.5) * 16,
                    Y = y + (_rng.NextDouble() - 0.5) * 16,
                    Vx = Math.Cos(ang) * spd,
                    Vy = Math.Sin(ang) * spd - 12.0,
                    Radius = 4.5 + _rng.NextDouble() * 6.5,
                    Age = 0.0,
                    MaxAge = 0.65 + _rng.NextDouble() * 0.55,
                    AngleDeg = _rng.NextDouble() * 90.0,
                    SpinSpeed = (_rng.NextDouble() - 0.5) * 140.0,
                    Color = (i % 3 == 0) ? KawaiiArt.PinkMid : color
                });
            }
        }

        private void UpdateBubbleBlower(double dt)
        {
            if (!_isBlowingBubbles) return;

            _bubbleBlowElapsed += dt;
            _bubbleBlowRemaining -= dt;

            // Stream bubbles from the character's wand (~14 bubbles/sec)
            Point wandTip = GetWandTipLocal();
            _bubbleSpawnCarry += dt * 14.0;
            while (_bubbleSpawnCarry >= 1.0 && _bubbles.Count < 145)
            {
                _bubbleSpawnCarry -= 1.0;
                SpawnBubbleFromWand(wandTip, false);
            }

            // Also gently fill the entire desktop screen (~11 screen-wide bubbles/sec)
            _ambientBubbleCarry += dt * 11.0;
            while (_ambientBubbleCarry >= 1.0 && _bubbles.Count < 145)
            {
                _ambientBubbleCarry -= 1.0;
                SpawnScreenWideBubble();
            }

            if (_bubbleBlowRemaining <= 0.0)
            {
                StopBubbleBlower();
            }
        }

        private BubbleShape PickRandomBubbleShape()
        {
            // Balanced variety of circles, stars, and hearts!
            int r = _rng.Next(3);
            if (r == 0) return BubbleShape.Circle;
            if (r == 1) return BubbleShape.Star;
            return BubbleShape.Heart;
        }

        private void SpawnBubbleFromWand(Point wandTip, bool initialBurst)
        {
            // Spray upward and outward across the screen from the buddy's wand
            double dirAngle = -Math.PI * (0.20 + _rng.NextDouble() * 0.65);
            double speed = (initialBurst ? 95.0 : 75.0) + _rng.NextDouble() * 140.0;
            double vx = Math.Cos(dirAngle) * speed + (_rng.NextDouble() - 0.5) * 180.0;
            double vy = -Math.Abs(Math.Sin(dirAngle) * speed) - 25.0;

            double targetR = 13.0 + _rng.NextDouble() * 28.0;
            _bubbles.Add(new BubbleParticle
            {
                Shape = PickRandomBubbleShape(),
                X = wandTip.X + (_rng.NextDouble() - 0.5) * 14.0,
                Y = wandTip.Y + (_rng.NextDouble() - 0.5) * 14.0,
                Vx = vx,
                Vy = vy,
                Radius = 3.0,
                TargetRadius = targetR,
                Age = 0.0,
                MaxAge = 5.5 + _rng.NextDouble() * 5.0,
                Phase = _rng.NextDouble() * Math.PI * 2.0,
                WobbleAmp = 16.0 + _rng.NextDouble() * 28.0,
                WobbleFreq = 1.4 + _rng.NextDouble() * 1.6,
                RotationDeg = (_rng.NextDouble() - 0.5) * 30.0,
                SpinSpeed = (_rng.NextDouble() - 0.5) * 28.0,
                Color = KawaiiArt.BubblePalette[_rng.Next(KawaiiArt.BubblePalette.Length)]
            });
        }

        private void SpawnScreenWideBubble()
        {
            // Spawn across the full bottom & sides of the screen so the whole monitor fills up!
            double w = Math.Max(400.0, Width);
            double h = Math.Max(300.0, Height);

            double x = _rng.NextDouble() * w;
            double y;
            double vx;
            double vy;

            int edge = _rng.Next(10);
            if (edge < 7)
            {
                // Rising from bottom edge across full screen width
                y = h + 20.0;
                vx = (_rng.NextDouble() - 0.5) * 55.0;
                vy = -(55.0 + _rng.NextDouble() * 95.0);
            }
            else if (edge < 9)
            {
                // Drifting in from left/right edges at random heights
                bool fromLeft = _rng.Next(2) == 0;
                x = fromLeft ? -20.0 : (w + 20.0);
                y = h * (0.25 + _rng.NextDouble() * 0.70);
                vx = fromLeft ? (55.0 + _rng.NextDouble() * 85.0) : -(55.0 + _rng.NextDouble() * 85.0);
                vy = -(35.0 + _rng.NextDouble() * 65.0);
            }
            else
            {
                // Blooming softly mid-screen for lush full-screen coverage
                y = h * (0.35 + _rng.NextDouble() * 0.60);
                vx = (_rng.NextDouble() - 0.5) * 45.0;
                vy = -(45.0 + _rng.NextDouble() * 70.0);
            }

            double targetR = 14.0 + _rng.NextDouble() * 32.0;
            _bubbles.Add(new BubbleParticle
            {
                Shape = PickRandomBubbleShape(),
                X = x,
                Y = y,
                Vx = vx,
                Vy = vy,
                Radius = 2.0,
                TargetRadius = targetR,
                Age = 0.0,
                MaxAge = 6.0 + _rng.NextDouble() * 5.5,
                Phase = _rng.NextDouble() * Math.PI * 2.0,
                WobbleAmp = 18.0 + _rng.NextDouble() * 30.0,
                WobbleFreq = 1.2 + _rng.NextDouble() * 1.5,
                RotationDeg = (_rng.NextDouble() - 0.5) * 35.0,
                SpinSpeed = (_rng.NextDouble() - 0.5) * 24.0,
                Color = KawaiiArt.BubblePalette[_rng.Next(KawaiiArt.BubblePalette.Length)]
            });
        }

        private void UpdateParticles(double dt)
        {
            // Hearts
            for (int i = _hearts.Count - 1; i >= 0; i--)
            {
                HeartParticle p = _hearts[i];
                p.Age += dt;
                if (p.Age >= p.MaxAge)
                {
                    _hearts.RemoveAt(i);
                    continue;
                }
                double grow = Math.Min(1.0, p.Age / 0.25);
                p.Radius = p.TargetRadius * (0.35 + 0.65 * EaseOutBack(grow));
                p.X += (p.Vx + Math.Sin(p.Age * p.WobbleFreq + p.Phase) * p.WobbleAmp) * dt;
                p.Y += p.Vy * dt;
                p.Vy *= (1.0 - 0.15 * dt);
            }

            // Sparkles
            for (int i = _sparkles.Count - 1; i >= 0; i--)
            {
                SparkleParticle s = _sparkles[i];
                s.Age += dt;
                if (s.Age >= s.MaxAge)
                {
                    _sparkles.RemoveAt(i);
                    continue;
                }
                s.X += s.Vx * dt;
                s.Y += s.Vy * dt;
                s.Vx *= (1.0 - 1.6 * dt);
                s.Vy *= (1.0 - 1.6 * dt);
                s.AngleDeg += s.SpinSpeed * dt;
            }

            // Crumbs
            for (int i = _crumbs.Count - 1; i >= 0; i--)
            {
                CrumbParticle c = _crumbs[i];
                c.Age += dt;
                if (c.Age >= c.MaxAge)
                {
                    _crumbs.RemoveAt(i);
                    continue;
                }
                c.Vy += 260.0 * dt;
                c.X += c.Vx * dt;
                c.Y += c.Vy * dt;
            }

            // Bubbles
            for (int i = _bubbles.Count - 1; i >= 0; i--)
            {
                BubbleParticle b = _bubbles[i];
                b.Age += dt;
                if (b.Age >= b.MaxAge || b.Y < -90 || b.X < -120 || b.X > Width + 120)
                {
                    if (b.Age >= b.MaxAge && b.Y > 0 && b.Y < Height)
                    {
                        // Tiny kawaii pop sparkle when a bubble pops in mid-air
                        _sparkles.Add(new SparkleParticle
                        {
                            X = b.X,
                            Y = b.Y,
                            Vx = 0,
                            Vy = -10,
                            Radius = Math.Min(12.0, b.Radius * 0.45),
                            Age = 0.0,
                            MaxAge = 0.32,
                            AngleDeg = b.RotationDeg,
                            SpinSpeed = 90.0,
                            Color = b.Color
                        });
                    }
                    _bubbles.RemoveAt(i);
                    continue;
                }

                double grow = Math.Min(1.0, b.Age / 0.35);
                b.Radius = b.TargetRadius * (0.2 + 0.8 * EaseOutBack(grow));

                // Gentle air drag on initial spray so bubbles float dreamingly
                b.Vx *= (1.0 - 0.32 * dt);
                if (b.Vy < -110.0) b.Vy *= (1.0 - 0.45 * dt);

                b.X += (b.Vx + Math.Sin(b.Age * b.WobbleFreq + b.Phase) * b.WobbleAmp) * dt;
                b.Y += b.Vy * dt;
                b.RotationDeg += b.SpinSpeed * dt;
            }

            // Speech toasts
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                SpeechToast st = _toasts[i];
                st.Age += dt;
                st.Y -= 12.0 * dt;
                if (st.Age >= st.MaxAge)
                {
                    _toasts.RemoveAt(i);
                }
            }
        }

        private void RenderEffects(DrawingContext dc)
        {
            // 1. Render fullscreen colorful bubbles (circles, stars, hearts)
            for (int i = 0; i < _bubbles.Count; i++)
            {
                BubbleParticle b = _bubbles[i];
                double lifeFrac = b.Age / b.MaxAge;
                double fadeIn = Math.Min(1.0, b.Age / 0.22);
                double fadeOut = (lifeFrac > 0.86) ? Math.Max(0.0, (1.0 - lifeFrac) / 0.14) : 1.0;
                double squash = 1.0 + 0.055 * Math.Sin(b.Age * 3.8 + b.Phase);
                KawaiiArt.DrawSoapBubble(dc, b.Shape, b.X, b.Y, b.Radius, b.RotationDeg, squash, b.Color, fadeIn * fadeOut * 0.92);
            }

            // 2. Render bubble wand next to buddy while blowing
            if (_isBlowingBubbles)
            {
                Point wandBase = ScreenToCanvas(new Point(
                    _buddyRectScreen.Left + _buddyRectScreen.Width * 0.24,
                    _buddyRectScreen.Top + _buddyRectScreen.Height * 0.48));
                double bobY = Math.Sin(_bubbleBlowElapsed * 4.5) * 4.5;
                double tilt = -22.0 + Math.Sin(_bubbleBlowElapsed * 3.8) * 10.0;
                double blowPulse = 0.5 + 0.5 * Math.Sin(_bubbleBlowElapsed * 9.0);
                double fade = Math.Min(1.0, _bubbleBlowElapsed / 0.25) * Math.Min(1.0, _bubbleBlowRemaining / 0.45);
                KawaiiArt.DrawBubbleWand(dc, wandBase.X, wandBase.Y + bobY, tilt, blowPulse, fade);
            }

            // 3. Render active snack feeding animation
            if (_activeFeed != null)
            {
                RenderActiveFeed(dc, _activeFeed);
            }

            // 4. Render bite crumbs
            for (int i = 0; i < _crumbs.Count; i++)
            {
                CrumbParticle c = _crumbs[i];
                double alpha = Math.Max(0.0, 1.0 - c.Age / c.MaxAge);
                SolidColorBrush br = new SolidColorBrush(Color.FromArgb((byte)(235 * alpha), c.Color.R, c.Color.G, c.Color.B));
                dc.DrawEllipse(br, null, new Point(c.X, c.Y), c.Radius, c.Radius);
            }

            // 5. Render sparkles
            for (int i = 0; i < _sparkles.Count; i++)
            {
                SparkleParticle s = _sparkles[i];
                double frac = s.Age / s.MaxAge;
                double alpha = (frac < 0.25) ? (frac / 0.25) : Math.Max(0.0, (1.0 - frac) / 0.75);
                double r = s.Radius * (0.6 + 0.5 * Math.Sin(frac * Math.PI));
                KawaiiArt.DrawSparkle(dc, s.X, s.Y, r, s.AngleDeg, s.Color, alpha);
            }

            // 6. Render rising happy hearts
            for (int i = 0; i < _hearts.Count; i++)
            {
                HeartParticle h = _hearts[i];
                double frac = h.Age / h.MaxAge;
                double fadeIn = Math.Min(1.0, h.Age / 0.20);
                double fadeOut = (frac > 0.65) ? Math.Max(0.0, (1.0 - frac) / 0.35) : 1.0;
                double swayAngle = h.AngleDeg + Math.Sin(h.Age * 3.0 + h.Phase) * 10.0;
                KawaiiArt.DrawHeart(dc, h.X, h.Y, h.Radius, swayAngle, h.Color, fadeIn * fadeOut, true);
            }

            // 7. Render kawaii floating speech bubbles / happy emotes
            for (int i = 0; i < _toasts.Count; i++)
            {
                RenderToast(dc, _toasts[i]);
            }
        }

        private void RenderActiveFeed(DrawingContext dc, FeedingSequence feed)
        {
            double t = feed.Elapsed;
            if (t < 1.50)
            {
                Point pos;
                double scale;
                double opacity = 1.0;

                if (t < 0.55)
                {
                    // Parabolic arc from the cajita to the character
                    double u = t / 0.55;
                    double ease = 1.0 - Math.Pow(1.0 - u, 3.0);
                    double arcHeight = Math.Sin(u * Math.PI) * 58.0;
                    pos = new Point(
                        feed.StartPos.X + (feed.TargetPos.X - feed.StartPos.X) * ease,
                        feed.StartPos.Y + (feed.TargetPos.Y - feed.StartPos.Y) * ease - arcHeight);
                    scale = 0.75 + 0.55 * Math.Sin(u * Math.PI * 0.5);
                }
                else
                {
                    // Eating phase: gentle bounce with each bite and shrinking
                    double biteT = t - 0.55;
                    double chewBounce = Math.Abs(Math.Sin(biteT * 14.0)) * 5.0;
                    pos = new Point(feed.TargetPos.X, feed.TargetPos.Y - chewBounce);
                    scale = Math.Max(0.25, 1.25 - feed.LastBiteIndex * 0.32);
                    if (t > 1.30) opacity = Math.Max(0.0, (1.50 - t) / 0.20);
                }

                KawaiiArt.DrawSnack(dc, feed.Snack, pos.X, pos.Y, scale, opacity);
            }

            // Soft warm rosy happiness halo around buddy after eating
            if (t >= 1.35 && t < 3.1)
            {
                double hFrac = (t - 1.35) / 1.75;
                double haloAlpha = Math.Sin(hFrac * Math.PI) * 0.34;
                Point bc = ScreenToCanvas(_buddyCenterScreen);
                double rad = Math.Max(65.0, _buddyRectScreen.Width * 0.42);

                RadialGradientBrush halo = new RadialGradientBrush();
                halo.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(170 * haloAlpha), 255, 182, 218), 0.0));
                halo.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(90 * haloAlpha), 255, 224, 150), 0.55));
                halo.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 182, 218), 1.0));
                dc.DrawEllipse(halo, null, bc, rad, rad * 0.85);
            }
        }

        private void RenderToast(DrawingContext dc, SpeechToast toast)
        {
            double frac = toast.Age / toast.MaxAge;
            double fadeIn = Math.Min(1.0, toast.Age / 0.20);
            double fadeOut = (frac > 0.70) ? Math.Max(0.0, (1.0 - frac) / 0.30) : 1.0;
            double alpha = fadeIn * fadeOut;
            if (alpha <= 0.02) return;

            Typeface tf = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
            double ppd = VisualTreeHelper.GetDpi(_canvas).PixelsPerDip;
            FormattedText ft = new FormattedText(
                toast.Text,
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                tf,
                13.5,
                new SolidColorBrush(KawaiiArt.TextDark),
                ppd);

            double padX = 12.0;
            double padY = 6.0;
            double w = ft.Width + padX * 2.0;
            double h = ft.Height + padY * 2.0;
            Rect box = new Rect(toast.X - w * 0.5, toast.Y - h, w, h);

            dc.PushOpacity(alpha);
            try
            {
                SolidColorBrush bg = new SolidColorBrush(Color.FromArgb(245, 255, 251, 255));
                Pen border = new Pen(new SolidColorBrush(toast.AccentColor), 1.8);
                dc.DrawRoundedRectangle(bg, border, box, h * 0.5, h * 0.5);
                dc.DrawText(ft, new Point(box.Left + padX, box.Top + padY));
            }
            finally
            {
                dc.Pop();
            }
        }

        private static double EaseOutBack(double x)
        {
            double c1 = 1.70158;
            double c3 = c1 + 1.0;
            return 1.0 + c3 * Math.Pow(x - 1.0, 3.0) + c1 * Math.Pow(x - 1.0, 2.0);
        }
    }
}
