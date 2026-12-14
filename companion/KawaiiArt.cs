using System;
using System.Windows;
using System.Windows.Media;

namespace KawaiiCompanion
{
    public enum SnackType
    {
        Strawberry = 0,
        Shortcake = 1,
        Dango = 2,
        Cookie = 3,
        Cupcake = 4
    }

    public enum BubbleShape
    {
        Circle = 0,
        Star = 1,
        Heart = 2
    }

    public static class KawaiiArt
    {
        public static readonly Color OutlineColor = Color.FromRgb(74, 53, 92);       // #4A355C
        public static readonly Color LavenderBg = Color.FromRgb(248, 243, 255);    // #F8F3FF
        public static readonly Color LavenderMid = Color.FromRgb(218, 196, 255);   // #DAC4FF
        public static readonly Color LavenderAccent = Color.FromRgb(139, 92, 246); // #8B5CF6
        public static readonly Color PinkSoft = Color.FromRgb(255, 214, 232);      // #FFD6E8
        public static readonly Color PinkMid = Color.FromRgb(255, 148, 194);       // #FF94C2
        public static readonly Color PinkDeep = Color.FromRgb(240, 98, 146);       // #F06292
        public static readonly Color GoldSoft = Color.FromRgb(255, 218, 102);      // #FFDA66
        public static readonly Color TextDark = Color.FromRgb(72, 47, 104);        // #482F68

        public static readonly Color[] BubblePalette = new Color[]
        {
            Color.FromRgb(255, 138, 200), // Pastel Pink
            Color.FromRgb(120, 205, 255), // Sky Blue
            Color.FromRgb(110, 245, 224), // Mint Aqua
            Color.FromRgb(196, 152, 255), // Soft Lavender
            Color.FromRgb(255, 228, 112), // Butter Yellow
            Color.FromRgb(255, 174, 132), // Warm Peach
            Color.FromRgb(255, 118, 168)  // Rose Berry
        };

        public static readonly Color[] HeartPalette = new Color[]
        {
            Color.FromRgb(255, 107, 157),
            Color.FromRgb(255, 150, 197),
            Color.FromRgb(255, 122, 138),
            Color.FromRgb(206, 147, 255),
            Color.FromRgb(255, 205, 112)
        };

        private static readonly Geometry UnitHeartGeometry = BuildUnitHeartGeometry();
        private static readonly Geometry UnitStarGeometry = BuildUnitStarGeometry();
        private static readonly Geometry UnitSparkleGeometry = BuildUnitSparkleGeometry();

        public static string GetSnackLabel(SnackType snack)
        {
            switch (snack)
            {
                case SnackType.Strawberry: return "Fresa";
                case SnackType.Shortcake: return "Pastelito";
                case SnackType.Dango: return "Dango";
                case SnackType.Cookie: return "Galletita";
                case SnackType.Cupcake: return "Cupcake";
                default: return "Premio";
            }
        }

        private static Geometry BuildUnitHeartGeometry()
        {
            // Plump kawaii heart normalized roughly to [-1, 1]
            PathFigure fig = new PathFigure();
            fig.StartPoint = new Point(0.0, 0.92);
            fig.IsClosed = true;
            fig.IsFilled = true;

            fig.Segments.Add(new BezierSegment(
                new Point(-0.18, 0.72),
                new Point(-1.05, 0.25),
                new Point(-1.00, -0.32),
                true));
            fig.Segments.Add(new BezierSegment(
                new Point(-0.96, -0.82),
                new Point(-0.36, -0.96),
                new Point(0.0, -0.46),
                true));
            fig.Segments.Add(new BezierSegment(
                new Point(0.36, -0.96),
                new Point(0.96, -0.82),
                new Point(1.00, -0.32),
                true));
            fig.Segments.Add(new BezierSegment(
                new Point(1.05, 0.25),
                new Point(0.18, 0.72),
                new Point(0.0, 0.92),
                true));

            PathGeometry pg = new PathGeometry();
            pg.Figures.Add(fig);
            pg.Freeze();
            return pg;
        }

        private static Geometry BuildUnitStarGeometry()
        {
            // Soft rounded 5-point kawaii star normalized to radius 1.0
            const int points = 5;
            const double outerR = 1.0;
            const double innerR = 0.48;
            Point[] verts = new Point[points * 2];

            for (int i = 0; i < points * 2; i++)
            {
                double angle = -Math.PI / 2.0 + i * Math.PI / points;
                double r = (i % 2 == 0) ? outerR : innerR;
                verts[i] = new Point(Math.Cos(angle) * r, Math.Sin(angle) * r);
            }

            // Smooth corners using quadratic Bezier midpoints for puffy kawaii look
            PathFigure fig = new PathFigure();
            fig.IsClosed = true;
            fig.IsFilled = true;

            Point firstMid = MidPoint(verts[verts.Length - 1], verts[0]);
            fig.StartPoint = firstMid;

            for (int i = 0; i < verts.Length; i++)
            {
                Point curr = verts[i];
                Point next = verts[(i + 1) % verts.Length];
                Point nextMid = MidPoint(curr, next);
                fig.Segments.Add(new QuadraticBezierSegment(curr, nextMid, true));
            }

            PathGeometry pg = new PathGeometry();
            pg.Figures.Add(fig);
            pg.Freeze();
            return pg;
        }

        private static Geometry BuildUnitSparkleGeometry()
        {
            PathFigure fig = new PathFigure();
            fig.StartPoint = new Point(0, -1.0);
            fig.IsClosed = true;
            fig.IsFilled = true;

            fig.Segments.Add(new QuadraticBezierSegment(new Point(0.16, -0.16), new Point(1.0, 0), true));
            fig.Segments.Add(new QuadraticBezierSegment(new Point(0.16, 0.16), new Point(0, 1.0), true));
            fig.Segments.Add(new QuadraticBezierSegment(new Point(-0.16, 0.16), new Point(-1.0, 0), true));
            fig.Segments.Add(new QuadraticBezierSegment(new Point(-0.16, -0.16), new Point(0, -1.0), true));

            PathGeometry pg = new PathGeometry();
            pg.Figures.Add(fig);
            pg.Freeze();
            return pg;
        }

        private static Point MidPoint(Point a, Point b)
        {
            return new Point((a.X + b.X) * 0.5, (a.Y + b.Y) * 0.5);
        }

        public static void DrawHeart(DrawingContext dc, double x, double y, double radius, double angleDeg, Color color, double opacity, bool glossy)
        {
            if (opacity <= 0.01 || radius <= 0.5) return;

            TransformGroup tg = new TransformGroup();
            tg.Children.Add(new ScaleTransform(radius, radius));
            if (Math.Abs(angleDeg) > 0.1)
                tg.Children.Add(new RotateTransform(angleDeg));
            tg.Children.Add(new TranslateTransform(x, y));

            dc.PushTransform(tg);
            try
            {
                byte fillA = (byte)Math.Max(0, Math.Min(255, (int)(235 * opacity)));
                byte strokeA = (byte)Math.Max(0, Math.Min(255, (int)(220 * opacity)));
                SolidColorBrush fill = new SolidColorBrush(Color.FromArgb(fillA, color.R, color.G, color.B));
                Pen outline = new Pen(new SolidColorBrush(Color.FromArgb(strokeA, OutlineColor.R, OutlineColor.G, OutlineColor.B)), 0.11);
                outline.LineJoin = PenLineJoin.Round;

                dc.DrawGeometry(fill, outline, UnitHeartGeometry);

                if (glossy)
                {
                    byte hiA = (byte)Math.Max(0, Math.Min(255, (int)(200 * opacity)));
                    SolidColorBrush hi = new SolidColorBrush(Color.FromArgb(hiA, 255, 255, 255));
                    dc.DrawEllipse(hi, null, new Point(-0.42, -0.34), 0.20, 0.12);
                }
            }
            finally
            {
                dc.Pop();
            }
        }

        public static void DrawSparkle(DrawingContext dc, double x, double y, double radius, double angleDeg, Color color, double opacity)
        {
            if (opacity <= 0.01 || radius <= 0.5) return;

            TransformGroup tg = new TransformGroup();
            tg.Children.Add(new ScaleTransform(radius, radius));
            if (Math.Abs(angleDeg) > 0.1)
                tg.Children.Add(new RotateTransform(angleDeg));
            tg.Children.Add(new TranslateTransform(x, y));

            dc.PushTransform(tg);
            try
            {
                byte a = (byte)Math.Max(0, Math.Min(255, (int)(255 * opacity)));
                SolidColorBrush brush = new SolidColorBrush(Color.FromArgb(a, color.R, color.G, color.B));
                dc.DrawGeometry(brush, null, UnitSparkleGeometry);
            }
            finally
            {
                dc.Pop();
            }
        }

        public static void DrawSoapBubble(
            DrawingContext dc,
            BubbleShape shape,
            double x,
            double y,
            double radius,
            double rotationDeg,
            double squashX,
            Color baseColor,
            double opacity)
        {
            if (opacity <= 0.01 || radius <= 1.0) return;

            double scaleX = radius * squashX;
            double scaleY = radius / Math.Max(0.7, squashX);

            // Complementary iridescent rim color for rainbow soap shimmer
            Color rimColor = Color.FromRgb(
                (byte)Math.Min(255, (baseColor.G + 255) / 2),
                (byte)Math.Min(255, (baseColor.B + 235) / 2),
                (byte)Math.Min(255, (baseColor.R + 245) / 2));

            RadialGradientBrush fill = new RadialGradientBrush();
            fill.Center = new Point(0.45, 0.45);
            fill.GradientOrigin = new Point(0.32, 0.28);
            fill.RadiusX = 0.65;
            fill.RadiusY = 0.65;

            fill.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(35 * opacity), 255, 255, 255), 0.0));
            fill.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(70 * opacity), baseColor.R, baseColor.G, baseColor.B), 0.55));
            fill.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(155 * opacity), baseColor.R, baseColor.G, baseColor.B), 0.88));
            fill.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(190 * opacity), rimColor.R, rimColor.G, rimColor.B), 1.0));

            LinearGradientBrush rimBrush = new LinearGradientBrush(
                Color.FromArgb((byte)(235 * opacity), 255, 255, 255),
                Color.FromArgb((byte)(220 * opacity), baseColor.R, baseColor.G, baseColor.B),
                45.0);

            if (shape == BubbleShape.Circle)
            {
                TransformGroup tg = new TransformGroup();
                if (Math.Abs(rotationDeg) > 0.1)
                    tg.Children.Add(new RotateTransform(rotationDeg));
                tg.Children.Add(new TranslateTransform(x, y));

                dc.PushTransform(tg);
                try
                {
                    Pen pen = new Pen(rimBrush, Math.Max(1.4, radius * 0.085));
                    dc.DrawEllipse(fill, pen, new Point(0, 0), scaleX, scaleY);

                    // Top-left specular curved shine
                    SolidColorBrush hiMain = new SolidColorBrush(Color.FromArgb((byte)(215 * opacity), 255, 255, 255));
                    dc.PushTransform(new RotateTransform(-32, -scaleX * 0.34, -scaleY * 0.34));
                    dc.DrawEllipse(hiMain, null, new Point(-scaleX * 0.34, -scaleY * 0.34), scaleX * 0.24, scaleY * 0.12);
                    dc.Pop();

                    // Tiny sparkle dot
                    SolidColorBrush hiDot = new SolidColorBrush(Color.FromArgb((byte)(185 * opacity), 255, 255, 255));
                    dc.DrawEllipse(hiDot, null, new Point(-scaleX * 0.50, -scaleY * 0.06), scaleX * 0.075, scaleY * 0.075);

                    // Bottom iridescent reflection
                    SolidColorBrush botGlow = new SolidColorBrush(Color.FromArgb((byte)(95 * opacity), rimColor.R, rimColor.G, rimColor.B));
                    dc.DrawEllipse(botGlow, null, new Point(scaleX * 0.24, scaleY * 0.42), scaleX * 0.26, scaleY * 0.11);
                }
                finally
                {
                    dc.Pop();
                }
            }
            else
            {
                Geometry geom = (shape == BubbleShape.Star) ? UnitStarGeometry : UnitHeartGeometry;
                double shapeBoost = (shape == BubbleShape.Star) ? 1.15 : 1.06;

                TransformGroup tg = new TransformGroup();
                tg.Children.Add(new ScaleTransform(scaleX * shapeBoost, scaleY * shapeBoost));
                if (Math.Abs(rotationDeg) > 0.1)
                    tg.Children.Add(new RotateTransform(rotationDeg));
                tg.Children.Add(new TranslateTransform(x, y));

                dc.PushTransform(tg);
                try
                {
                    Pen pen = new Pen(rimBrush, 0.095);
                    pen.LineJoin = PenLineJoin.Round;
                    dc.DrawGeometry(fill, pen, geom);

                    // Glossy shine inside star/heart bubble
                    SolidColorBrush hiMain = new SolidColorBrush(Color.FromArgb((byte)(210 * opacity), 255, 255, 255));
                    if (shape == BubbleShape.Heart)
                    {
                        dc.DrawEllipse(hiMain, null, new Point(-0.42, -0.35), 0.22, 0.12);
                        dc.DrawEllipse(hiMain, null, new Point(-0.62, -0.10), 0.08, 0.08);
                    }
                    else
                    {
                        dc.DrawEllipse(hiMain, null, new Point(-0.20, -0.26), 0.20, 0.11);
                        dc.DrawEllipse(hiMain, null, new Point(0.18, 0.26), 0.10, 0.07);
                    }
                }
                finally
                {
                    dc.Pop();
                }
            }
        }

        public static void DrawKawaiiBox(DrawingContext dc, double cx, double cy, double lidOpen, bool hovered, bool bubbleActive)
        {
            // Soft cushion shadow underneath the box
            SolidColorBrush shadow = new SolidColorBrush(Color.FromArgb(48, 92, 63, 138));
            dc.DrawEllipse(shadow, null, new Point(cx, cy + 25), 27, 7);

            Pen outline = new Pen(new SolidColorBrush(OutlineColor), 2.1);
            outline.LineJoin = PenLineJoin.Round;
            outline.StartLineCap = PenLineCap.Round;
            outline.EndLineCap = PenLineCap.Round;

            // Slight joyful bounce on hover
            double bounceY = hovered ? -2.0 : 0.0;
            double boxTop = cy - 11 + bounceY;
            double boxW = 44;
            double boxH = 34;
            double boxLeft = cx - boxW * 0.5;

            // Box body with soft pastel lavender gradient
            LinearGradientBrush bodyFill = new LinearGradientBrush(
                Color.FromRgb(245, 236, 255),
                Color.FromRgb(218, 194, 255),
                90.0);
            dc.DrawRoundedRectangle(bodyFill, outline, new Rect(boxLeft, boxTop, boxW, boxH), 8, 8);

            // Cute vertical pastel pink ribbon stripe
            SolidColorBrush ribbonFill = new SolidColorBrush(Color.FromRgb(255, 198, 224));
            dc.DrawRectangle(ribbonFill, null, new Rect(cx - 5, boxTop + 1.5, 10, boxH - 3));

            // Inner glowing magic peek when lid opens
            if (lidOpen > 0.05)
            {
                byte glowA = (byte)(180 * Math.Min(1.0, lidOpen));
                SolidColorBrush glow = new SolidColorBrush(Color.FromArgb(glowA, 255, 232, 145));
                dc.DrawEllipse(glow, null, new Point(cx, boxTop + 1), 16 * lidOpen, 6 * lidOpen);
            }

            // Adorable kawaii face on the front of the box
            SolidColorBrush faceBrush = new SolidColorBrush(OutlineColor);
            Pen facePen = new Pen(faceBrush, 1.7);
            facePen.StartLineCap = PenLineCap.Round;
            facePen.EndLineCap = PenLineCap.Round;

            double eyeY = boxTop + 17;
            if (hovered || lidOpen > 0.3 || bubbleActive)
            {
                // Happy ^ ^ eyes
                DrawMiniArc(dc, facePen, cx - 10, eyeY, 3.2, true);
                DrawMiniArc(dc, facePen, cx + 10, eyeY, 3.2, true);
            }
            else
            {
                // Cute round sparkling dot eyes
                dc.DrawEllipse(faceBrush, null, new Point(cx - 10, eyeY), 2.2, 2.5);
                dc.DrawEllipse(faceBrush, null, new Point(cx + 10, eyeY), 2.2, 2.5);
                dc.DrawEllipse(Brushes.White, null, new Point(cx - 10.7, eyeY - 0.8), 0.8, 0.8);
                dc.DrawEllipse(Brushes.White, null, new Point(cx + 9.3, eyeY - 0.8), 0.8, 0.8);
            }

            // Rosy cheeks
            SolidColorBrush blush = new SolidColorBrush(Color.FromArgb(165, 255, 142, 185));
            dc.DrawEllipse(blush, null, new Point(cx - 14.5, eyeY + 3.5), 3.3, 2.0);
            dc.DrawEllipse(blush, null, new Point(cx + 14.5, eyeY + 3.5), 3.3, 2.0);

            // Tiny cat-like "w" smile
            PathFigure smile = new PathFigure();
            smile.StartPoint = new Point(cx - 3.2, eyeY + 2.2);
            smile.Segments.Add(new QuadraticBezierSegment(new Point(cx - 1.6, eyeY + 4.4), new Point(cx, eyeY + 2.5), true));
            smile.Segments.Add(new QuadraticBezierSegment(new Point(cx + 1.6, eyeY + 4.4), new Point(cx + 3.2, eyeY + 2.2), true));
            PathGeometry smileGeo = new PathGeometry();
            smileGeo.Figures.Add(smile);
            dc.DrawGeometry(null, facePen, smileGeo);

            // Animated hinged lid!
            double lidLift = lidOpen * 7.5;
            double lidTilt = -lidOpen * 14.0;
            dc.PushTransform(new RotateTransform(lidTilt, boxLeft + 2, boxTop));
            dc.PushTransform(new TranslateTransform(0, -lidLift));
            try
            {
                LinearGradientBrush lidFill = new LinearGradientBrush(
                    Color.FromRgb(255, 186, 218),
                    Color.FromRgb(255, 148, 196),
                    90.0);
                Rect lidRect = new Rect(boxLeft - 3, boxTop - 8, boxW + 6, 12);
                dc.DrawRoundedRectangle(lidFill, outline, lidRect, 6, 6);

                // Lid specular shine
                SolidColorBrush shine = new SolidColorBrush(Color.FromArgb(130, 255, 255, 255));
                dc.DrawRoundedRectangle(shine, null, new Rect(boxLeft + 2, boxTop - 6.2, boxW - 14, 3.0), 1.5, 1.5);

                // Cute bow on top of the lid
                SolidColorBrush bowFill = new SolidColorBrush(Color.FromRgb(255, 232, 122));
                Pen bowPen = new Pen(new SolidColorBrush(OutlineColor), 1.7);
                bowPen.LineJoin = PenLineJoin.Round;

                // Left & right bow loops
                dc.PushTransform(new RotateTransform(-18, cx - 6, boxTop - 10));
                dc.DrawEllipse(bowFill, bowPen, new Point(cx - 7, boxTop - 10), 6.2, 4.0);
                dc.Pop();

                dc.PushTransform(new RotateTransform(18, cx + 6, boxTop - 10));
                dc.DrawEllipse(bowFill, bowPen, new Point(cx + 7, boxTop - 10), 6.2, 4.0);
                dc.Pop();

                // Center knot
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(255, 166, 206)), bowPen, new Point(cx, boxTop - 9.5), 3.4, 3.4);
            }
            finally
            {
                dc.Pop();
                dc.Pop();
            }

            // Little clasp heart right below the lid
            DrawHeart(dc, cx, boxTop + 5.5, 3.8, 0, GoldSoft, 0.95, false);

            // Sparkles when hovered or bubble blower active
            if (hovered || bubbleActive)
            {
                Color spColor = bubbleActive ? Color.FromRgb(120, 215, 255) : GoldSoft;
                DrawSparkle(dc, cx + 25, boxTop - 8, 5.5, 12, spColor, 0.95);
                DrawSparkle(dc, cx - 26, boxTop + 4, 4.2, -10, PinkMid, 0.9);
            }
        }

        private static void DrawMiniArc(DrawingContext dc, Pen pen, double cx, double cy, double r, bool archUp)
        {
            PathFigure fig = new PathFigure();
            fig.StartPoint = new Point(cx - r, cy + (archUp ? 1.0 : -1.0));
            fig.Segments.Add(new QuadraticBezierSegment(
                new Point(cx, cy + (archUp ? -r * 1.1 : r * 1.1)),
                new Point(cx + r, cy + (archUp ? 1.0 : -1.0)),
                true));
            PathGeometry pg = new PathGeometry();
            pg.Figures.Add(fig);
            dc.DrawGeometry(null, pen, pg);
        }

        public static void DrawSnack(DrawingContext dc, SnackType snack, double cx, double cy, double scale, double opacity)
        {
            if (opacity <= 0.01 || scale <= 0.05) return;

            TransformGroup tg = new TransformGroup();
            tg.Children.Add(new ScaleTransform(scale, scale));
            tg.Children.Add(new TranslateTransform(cx, cy));

            dc.PushOpacity(opacity);
            dc.PushTransform(tg);
            try
            {
                Pen outline = new Pen(new SolidColorBrush(OutlineColor), 1.9);
                outline.LineJoin = PenLineJoin.Round;
                outline.StartLineCap = PenLineCap.Round;
                outline.EndLineCap = PenLineCap.Round;

                if (snack == SnackType.Strawberry)
                {
                    PathFigure body = new PathFigure();
                    body.StartPoint = new Point(0, 14);
                    body.IsClosed = true;
                    body.IsFilled = true;
                    body.Segments.Add(new BezierSegment(new Point(-12, 8), new Point(-14, -6), new Point(-7, -10), true));
                    body.Segments.Add(new QuadraticBezierSegment(new Point(0, -12), new Point(7, -10), true));
                    body.Segments.Add(new BezierSegment(new Point(14, -6), new Point(12, 8), new Point(0, 14), true));
                    PathGeometry pg = new PathGeometry();
                    pg.Figures.Add(body);

                    LinearGradientBrush berry = new LinearGradientBrush(
                        Color.FromRgb(255, 110, 138),
                        Color.FromRgb(235, 58, 92),
                        90.0);
                    dc.DrawGeometry(berry, outline, pg);

                    // Seeds
                    SolidColorBrush seed = new SolidColorBrush(Color.FromRgb(255, 232, 150));
                    dc.DrawEllipse(seed, null, new Point(-4.5, -2), 1.1, 1.6);
                    dc.DrawEllipse(seed, null, new Point(4.5, -2), 1.1, 1.6);
                    dc.DrawEllipse(seed, null, new Point(0, 3), 1.1, 1.6);
                    dc.DrawEllipse(seed, null, new Point(-3.5, 6.5), 1.0, 1.4);
                    dc.DrawEllipse(seed, null, new Point(3.5, 6.5), 1.0, 1.4);

                    // Leaf crown
                    SolidColorBrush leaf = new SolidColorBrush(Color.FromRgb(120, 214, 128));
                    dc.DrawEllipse(leaf, outline, new Point(-5, -10), 5.5, 3.2);
                    dc.DrawEllipse(leaf, outline, new Point(5, -10), 5.5, 3.2);
                    dc.DrawEllipse(leaf, outline, new Point(0, -11), 4.0, 3.2);
                }
                else if (snack == SnackType.Shortcake)
                {
                    // Cake sponge triangle/block
                    SolidColorBrush cream = new SolidColorBrush(Color.FromRgb(255, 248, 236));
                    SolidColorBrush pinkLayer = new SolidColorBrush(Color.FromRgb(255, 174, 206));
                    dc.DrawRoundedRectangle(cream, outline, new Rect(-13, -6, 26, 18), 4, 4);
                    dc.DrawRectangle(pinkLayer, null, new Rect(-11.5, 1, 23, 4.5));

                    // Frosting top scallops
                    SolidColorBrush frost = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                    dc.DrawEllipse(frost, outline, new Point(-7, -6), 6, 4.5);
                    dc.DrawEllipse(frost, outline, new Point(0, -7), 6.5, 5);
                    dc.DrawEllipse(frost, outline, new Point(7, -6), 6, 4.5);

                    // Top mini strawberry
                    SolidColorBrush topBerry = new SolidColorBrush(Color.FromRgb(245, 76, 108));
                    dc.DrawEllipse(topBerry, outline, new Point(0, -12), 4.5, 5.2);
                    dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(120, 214, 128)), null, new Point(0, -16.5), 3.0, 1.6);
                }
                else if (snack == SnackType.Dango)
                {
                    // Wooden stick
                    Pen stick = new Pen(new SolidColorBrush(Color.FromRgb(196, 152, 108)), 2.8);
                    stick.StartLineCap = PenLineCap.Round;
                    stick.EndLineCap = PenLineCap.Round;
                    dc.DrawLine(stick, new Point(-11, 14), new Point(12, -13));

                    // Three mochi balls (matcha, cream, sakura pink)
                    dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(168, 224, 152)), outline, new Point(-5.5, 6.5), 6.5, 6.2);
                    dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(255, 250, 238)), outline, new Point(1.0, -1.0), 6.5, 6.2);
                    dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(255, 176, 206)), outline, new Point(7.5, -8.5), 6.5, 6.2);
                }
                else if (snack == SnackType.Cookie)
                {
                    SolidColorBrush dough = new SolidColorBrush(Color.FromRgb(238, 192, 134));
                    dc.DrawEllipse(dough, outline, new Point(0, 0), 13.5, 13.0);

                    SolidColorBrush chip = new SolidColorBrush(Color.FromRgb(106, 68, 52));
                    dc.DrawEllipse(chip, null, new Point(-5, -4), 2.4, 2.1);
                    dc.DrawEllipse(chip, null, new Point(4.5, -5.5), 2.1, 2.2);
                    dc.DrawEllipse(chip, null, new Point(1, 1), 2.6, 2.2);
                    dc.DrawEllipse(chip, null, new Point(-5.5, 4.5), 2.2, 2.0);
                    dc.DrawEllipse(chip, null, new Point(6, 4), 2.0, 2.2);
                }
                else // Cupcake
                {
                    // Lavender cup wrapper
                    PathFigure cup = new PathFigure();
                    cup.StartPoint = new Point(-10, 0);
                    cup.IsClosed = true;
                    cup.IsFilled = true;
                    cup.Segments.Add(new LineSegment(new Point(10, 0), true));
                    cup.Segments.Add(new LineSegment(new Point(7.5, 13), true));
                    cup.Segments.Add(new LineSegment(new Point(-7.5, 13), true));
                    PathGeometry cupGeo = new PathGeometry();
                    cupGeo.Figures.Add(cup);
                    dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(210, 184, 255)), outline, cupGeo);

                    // Fluffy frosting
                    SolidColorBrush icing = new SolidColorBrush(Color.FromRgb(255, 174, 214));
                    dc.DrawEllipse(icing, outline, new Point(-5, -2), 7.5, 6.5);
                    dc.DrawEllipse(icing, outline, new Point(5, -2), 7.5, 6.5);
                    dc.DrawEllipse(icing, outline, new Point(0, -7.5), 8.0, 6.5);

                    // Cute gold star topper
                    DrawSparkle(dc, 0, -13.5, 4.5, 0, GoldSoft, 1.0);
                }
            }
            finally
            {
                dc.Pop();
                dc.Pop();
            }
        }

        public static void DrawBubbleWand(DrawingContext dc, double cx, double cy, double angleDeg, double blowPulse, double opacity)
        {
            if (opacity <= 0.01) return;

            TransformGroup tg = new TransformGroup();
            tg.Children.Add(new RotateTransform(angleDeg));
            tg.Children.Add(new TranslateTransform(cx, cy));

            dc.PushOpacity(opacity);
            dc.PushTransform(tg);
            try
            {
                Pen outline = new Pen(new SolidColorBrush(OutlineColor), 2.0);
                outline.LineJoin = PenLineJoin.Round;

                // Pastel pink handle
                LinearGradientBrush handleFill = new LinearGradientBrush(
                    Color.FromRgb(255, 174, 214),
                    Color.FromRgb(204, 162, 255),
                    90.0);
                dc.DrawRoundedRectangle(handleFill, outline, new Rect(-4.5, 6, 9, 30), 4.5, 4.5);

                // Cute mini heart on the handle
                DrawHeart(dc, 0, 21, 3.6, 0, GoldSoft, 0.95, false);

                // Soap-film shimmer inside the loop
                RadialGradientBrush film = new RadialGradientBrush();
                film.GradientStops.Add(new GradientStop(Color.FromArgb(65, 255, 255, 255), 0.0));
                film.GradientStops.Add(new GradientStop(Color.FromArgb(125, 130, 224, 255), 0.55));
                film.GradientStops.Add(new GradientStop(Color.FromArgb(155, 255, 150, 210), 1.0));

                double loopRx = 12.0 + blowPulse * 2.2;
                double loopRy = 14.5 - blowPulse * 1.4;
                Pen loopOuter = new Pen(new SolidColorBrush(OutlineColor), 4.8);
                Pen loopInner = new Pen(new SolidColorBrush(Color.FromRgb(255, 154, 206)), 2.4);

                dc.DrawEllipse(film, loopOuter, new Point(0, -8), loopRx, loopRy);
                dc.DrawEllipse(null, loopInner, new Point(0, -8), loopRx, loopRy);

                // Specular gleam on soap film
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(180, 255, 255, 255)), null, new Point(-4.2, -13), 3.2, 1.8);
            }
            finally
            {
                dc.Pop();
                dc.Pop();
            }
        }
    }
}
