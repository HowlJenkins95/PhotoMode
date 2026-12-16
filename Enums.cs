using System;
using Microsoft.Xna.Framework;

namespace PhotoMode {

    public enum GridType {
        Off,
        RuleOfThirds,
        GoldenRatio,
        Center,
        Diagonals,
        Grid
    }

    public enum FrameRatio {
        Off,
        Ratio16x9,
        Ratio21x9,
        Ratio239x1,
        Ratio3x2,
        Ratio4x3,
        Ratio1x1,
        Ratio4x5,
        Ratio9x16,
        WideRectangle,
        ScreenRectangle,
        AvatarSquare,
        Circle,
        Diamond,
        Hexagon,
        Heart
    }

    internal static class FrameMath {

        public static bool IsShaped(FrameRatio r) =>
            r == FrameRatio.Circle || r == FrameRatio.Diamond || r == FrameRatio.Hexagon || r == FrameRatio.Heart;

        /// <summary>Contorno de corazón normalizado a 0..1.</summary>
        public static Vector2[] HeartPoints() {
            var p = new Vector2[120];
            for (int i = 0; i < p.Length; i++) {
                double t = Math.PI * 2 * i / p.Length, s = Math.Sin(t);
                double x = 16 * s * s * s;
                double y = 13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t);
                p[i] = new Vector2((float)((x + 16) / 32), (float)((12 - y) / 29));
            }
            return p;
        }

        public static float Ratio(FrameRatio r) {
            switch (r) {
                case FrameRatio.Ratio16x9:  return 16f / 9f;
                case FrameRatio.Ratio21x9:  return 21f / 9f;
                case FrameRatio.Ratio239x1: return 2.39f;
                case FrameRatio.Ratio3x2:   return 3f / 2f;
                case FrameRatio.Ratio4x3:   return 4f / 3f;
                case FrameRatio.Ratio1x1:   return 1f;
                case FrameRatio.Ratio4x5:   return 4f / 5f;
                case FrameRatio.Ratio9x16:  return 9f / 16f;
                case FrameRatio.WideRectangle: return 36f / 16f;
                case FrameRatio.ScreenRectangle: return 16f / 9f;
                case FrameRatio.AvatarSquare:
                case FrameRatio.Circle:
                case FrameRatio.Diamond:
                case FrameRatio.Hexagon:
                case FrameRatio.Heart:   return 1f;
                default:                    return 0f;
            }
        }

        /// <summary>
        /// Devuelve el área de encuadre. offsetX/Y se expresan como fracción del
        /// ancho/alto disponible; zoom 1 = tamaño normal; valores menores acercan (recortan más).
        /// El rectángulo siempre queda dentro de bounds.
        /// </summary>
        public static Rectangle Fit(Rectangle bounds, FrameRatio ratio, float offsetX, float offsetY, float zoom) {
            if (bounds.Width <= 0 || bounds.Height <= 0) return bounds;
            float target = Ratio(ratio);
            if (target <= 0f) return bounds;

            zoom = Math.Max(0.10f, Math.Min(1.50f, zoom));
            int w, h;
            if (ratio == FrameRatio.ScreenRectangle) {
                // Marco horizontal a todo el ancho; el zoom solo modifica su altura.
                w = bounds.Width;
                h = Math.Max(1, Math.Min(bounds.Height, (int)Math.Round(bounds.Height * zoom)));
            } else if (ratio == FrameRatio.WideRectangle) {
                w = Math.Max(1, (int)Math.Round(bounds.Width * 0.36f * zoom));
                h = Math.Max(1, (int)Math.Round(bounds.Height * 0.16f * zoom));
                float scale = Math.Min(1f, Math.Min(bounds.Width / (float)w, bounds.Height / (float)h));
                w = Math.Max(1, (int)Math.Round(w * scale));
                h = Math.Max(1, (int)Math.Round(h * scale));
            } else if (ratio == FrameRatio.AvatarSquare || ratio == FrameRatio.Circle || ratio == FrameRatio.Diamond || ratio == FrameRatio.Hexagon || ratio == FrameRatio.Heart) {
                int side = Math.Max(1, (int)Math.Round(Math.Min(bounds.Width, bounds.Height) * 0.38f * zoom));
                side = Math.Min(Math.Min(bounds.Width, bounds.Height), side);
                w = side; h = side;
            } else {
                float current = bounds.Width / (float)bounds.Height;
                w = bounds.Width; h = bounds.Height;
                if (current > target) w = (int)Math.Round(h * target);
                else h = (int)Math.Round(w / target);
                w = Math.Max(1, (int)Math.Round(w * zoom));
                h = Math.Max(1, (int)Math.Round(h * zoom));
                // El marco puede crecer hasta el 150 %, pero nunca excede la pantalla.
                float fitScale = Math.Min(1f, Math.Min(bounds.Width / (float)w, bounds.Height / (float)h));
                w = Math.Max(1, (int)Math.Round(w * fitScale));
                h = Math.Max(1, (int)Math.Round(h * fitScale));
            }

            int maxX = Math.Max(0, bounds.Width - w);
            int maxY = Math.Max(0, bounds.Height - h);
            int centeredX = (bounds.Width - w) / 2;
            int centeredY = (bounds.Height - h) / 2;
            int x = centeredX + (int)Math.Round(offsetX * bounds.Width);
            int y = centeredY + (int)Math.Round(offsetY * bounds.Height);
            x = Math.Max(0, Math.Min(maxX, x));
            y = Math.Max(0, Math.Min(maxY, y));
            return new Rectangle(bounds.X + x, bounds.Y + y, w, h);
        }

        public static Rectangle Fit(Rectangle bounds, FrameRatio ratio) => Fit(bounds, ratio, 0f, 0f, 1f);
    }
}
