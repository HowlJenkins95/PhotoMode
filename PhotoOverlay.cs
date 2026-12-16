using System;
using System.Collections.Generic;
using PointF = Microsoft.Xna.Framework.Vector2;
using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PhotoMode {

    /// <summary>
    /// Control a pantalla completa que dibuja guias, marco de aspecto, datos de camara y temporizador.
    /// Solo captura el raton en el tirador de arrastre del marco.
    /// </summary>
    internal class PhotoOverlay : Control {

        private readonly PhotoModeModule _module;

        public PhotoOverlay(PhotoModeModule module) {
            _module = module;
        }

        // Captura el ratón únicamente cuando está sobre el tirador o mientras
        // se mantiene un arrastre iniciado desde él. Así GW2 no recibe el clic
        // inicial ni los movimientos durante el arrastre, pero conserva el
        // control completo en el resto de la pantalla.
        protected override CaptureType CapturesInput() =>
            _module.ShouldCaptureCropMouse() ? CaptureType.Mouse : CaptureType.None;

        protected override void OnLeftMouseButtonPressed(MouseEventArgs e) {
            base.OnLeftMouseButtonPressed(e);
            _module.BeginCropDrag();
        }

        protected override void Paint(SpriteBatch spriteBatch, Rectangle bounds) {
            Rectangle frame = FrameMath.Fit(bounds, _module.Frame, _module.CropOffsetX, _module.CropOffsetY, _module.CropZoom);

            bool shaped = FrameMath.IsShaped(_module.Frame);
            if (!shaped) DrawBars(spriteBatch, bounds, frame);
            else DrawShapeOutside(spriteBatch, bounds, frame, _module.Frame);
            if (_module.Frame != FrameRatio.Off) {
                if (shaped) DrawShapeOutline(spriteBatch, frame, _module.Frame);
                else DrawFrameOutline(spriteBatch, frame);
            }
            // Tirador visible: solo esta zona debe iniciar el arrastre del encuadre.
            if (_module.Frame != FrameRatio.Off) DrawDragHandle(spriteBatch, frame);
            DrawGuides(spriteBatch, frame);

            if (_module.ShowInfo)      DrawInfo(spriteBatch, bounds);
            if (_module.TimerText != null) DrawTimer(spriteBatch, bounds);
            if (_module.StatusText != null) DrawStatus(spriteBatch, bounds);
        }

        // ---------- Marco de aspecto ----------

        private void DrawBars(SpriteBatch sb, Rectangle bounds, Rectangle frame) {
            if (frame == bounds) return;

            Color c = Color.Black * (_module.BarOpacity / 100f);

            Fill(sb, new Rectangle(bounds.X, bounds.Y, bounds.Width, frame.Y - bounds.Y), c);                       // arriba
            Fill(sb, new Rectangle(bounds.X, frame.Bottom, bounds.Width, bounds.Bottom - frame.Bottom), c);         // abajo
            Fill(sb, new Rectangle(bounds.X, frame.Y, frame.X - bounds.X, frame.Height), c);                        // izquierda
            Fill(sb, new Rectangle(frame.Right, frame.Y, bounds.Right - frame.Right, frame.Height), c);             // derecha
        }

        // Contorno visible y arrastrable del área de fotografía.
        private void DrawFrameOutline(SpriteBatch sb, Rectangle f) {
            int t = Math.Max(2, f.Height / 360);
            Color edge = _module.OutlineColor;
            Fill(sb, new Rectangle(f.Left, f.Top, f.Width, t), edge);
            Fill(sb, new Rectangle(f.Left, f.Bottom - t, f.Width, t), edge);
            Fill(sb, new Rectangle(f.Left, f.Top, t, f.Height), edge);
            Fill(sb, new Rectangle(f.Right - t, f.Top, t, f.Height), edge);
        }



        private PointF[] GetShapePoints(Rectangle f, FrameRatio shape) {
            if (shape == FrameRatio.Circle) {
                var circle = new PointF[360];
                for (int i=0;i<circle.Length;i++){ double a=Math.PI*2*i/circle.Length; circle[i]=new PointF(f.Center.X+(float)Math.Cos(a)*f.Width*.5f, f.Center.Y+(float)Math.Sin(a)*f.Height*.5f); }
                return circle;
            }
            if (shape == FrameRatio.Diamond) return new PointF[] { new PointF(f.Center.X,f.Top), new PointF(f.Right,f.Center.Y), new PointF(f.Center.X,f.Bottom), new PointF(f.Left,f.Center.Y) };
            if (shape == FrameRatio.Heart)
                return Array.ConvertAll(FrameMath.HeartPoints(), p => new PointF(f.X + p.X * f.Width, f.Y + p.Y * f.Height));
            var pts = new PointF[6];
            for(int i=0;i<6;i++){double a=-Math.PI/2+i*Math.PI/3;pts[i]=new PointF(f.Center.X+(float)Math.Cos(a)*f.Width*.5f,f.Center.Y+(float)Math.Sin(a)*f.Height*.5f);}
            return pts;
        }

        private void DrawShapeOutline(SpriteBatch sb, Rectangle f, FrameRatio shape) {
            PointF[] pts=GetShapePoints(f,shape); Color c=_module.OutlineColor;
            for(int i=0;i<pts.Length;i++) DrawSegment(sb,pts[i],pts[(i+1)%pts.Length],c,3);
        }

        // Oscurece también el área situada dentro del rectángulo pero fuera de la silueta.
        private void DrawShapeOutside(SpriteBatch sb, Rectangle bounds, Rectangle f, FrameRatio shape) {
            PointF[] pts=GetShapePoints(f,shape); Color shade=Color.Black*(_module.BarOpacity/100f);
            // Oscurece todo el exterior de la silueta, incluido el área fuera del
            // rectángulo delimitador. Antes solo se sombreaba dentro del cuadrado.
            for(int y=bounds.Top;y<bounds.Bottom;y++) {
                float scan=y+.5f; var xs=new List<float>();
                for(int i=0;i<pts.Length;i++){PointF a=pts[i],b=pts[(i+1)%pts.Length]; if((a.Y<=scan&&b.Y>scan)||(b.Y<=scan&&a.Y>scan)){float x=a.X+(scan-a.Y)*(b.X-a.X)/(b.Y-a.Y);xs.Add(x);}}
                // Sombrea los huecos entre tramos (el corazón no es convexo).
                xs.Sort(); int prev=bounds.Left;
                for(int i=0;i+1<xs.Count;i+=2){int left=(int)Math.Floor(xs[i]);Fill(sb,new Rectangle(prev,y,left-prev,1),shade);prev=(int)Math.Ceiling(xs[i+1]);}
                Fill(sb,new Rectangle(prev,y,bounds.Right-prev,1),shade);
            }
        }
        private void DrawSegment(SpriteBatch sb, PointF a, PointF b, Color c, int thickness) {
            float dx=b.X-a.X,dy=b.Y-a.Y,len=(float)Math.Sqrt(dx*dx+dy*dy); int n=Math.Max(1,(int)(len/1.0f));
            for(int i=0;i<=n;i++){float k=i/(float)n; Fill(sb,new Rectangle((int)(a.X+dx*k)-thickness/2,(int)(a.Y+dy*k)-thickness/2,thickness,thickness),c);}
        }

        // Tirador grande y fácil de localizar. El área interactiva coincide con el dibujo.
        private void DrawDragHandle(SpriteBatch sb, Rectangle frame) {
            Rectangle h = _module.CropHandleBounds(frame);
            Fill(sb, new Rectangle(h.X + 2, h.Y + 3, h.Width, h.Height), Color.Black * 0.55f);
            Fill(sb, h, new Color((int)18, (int)24, (int)34, (int)245));
            int border = 2;
            Fill(sb, new Rectangle(h.X, h.Y, h.Width, border), new Color((int)255, (int)218, (int)112, (int)255));
            Fill(sb, new Rectangle(h.X, h.Bottom - border, h.Width, border), new Color((int)255, (int)218, (int)112, (int)255));
            Fill(sb, new Rectangle(h.X, h.Y, border, h.Height), new Color((int)255, (int)218, (int)112, (int)255));
            Fill(sb, new Rectangle(h.Right - border, h.Y, border, h.Height), new Color((int)255, (int)218, (int)112, (int)255));

            // Icono de movimiento de cuatro direcciones.
            int cx = h.Center.X;
            int cy = h.Center.Y;
            Color grip = Color.White;
            Fill(sb, new Rectangle(cx - 2, cy - 10, 4, 20), grip);
            Fill(sb, new Rectangle(cx - 10, cy - 2, 20, 4), grip);
            Fill(sb, new Rectangle(cx - 5, cy - 10, 10, 3), grip);
            Fill(sb, new Rectangle(cx - 5, cy + 7, 10, 3), grip);
            Fill(sb, new Rectangle(cx - 10, cy - 5, 3, 10), grip);
            Fill(sb, new Rectangle(cx + 7, cy - 5, 3, 10), grip);
        }

        // ---------- Guias de composicion ----------

        private void DrawGuides(SpriteBatch sb, Rectangle f) {
            int t = Math.Max(1, f.Height / 540);
            Color line = Color.White * (_module.GridOpacity / 100f);

            switch (_module.Grid) {
                case GridType.RuleOfThirds:
                    FractionLines(sb, f, new[] { 1f / 3f, 2f / 3f }, t, line);
                    break;

                case GridType.GoldenRatio:
                    FractionLines(sb, f, new[] { 0.381966f, 0.618034f }, t, line);
                    break;

                case GridType.Center:
                    FractionLines(sb, f, new[] { 0.5f }, t, line);
                    break;

                case GridType.Diagonals:
                    Dashed(sb, new Point(f.Left, f.Top),  new Point(f.Right, f.Bottom), line, t * 2);
                    Dashed(sb, new Point(f.Right, f.Top), new Point(f.Left, f.Bottom),  line, t * 2);
                    break;

                case GridType.Grid:
                    int cell = Math.Max(8, f.Width / 8);
                    for (int x = f.Left + cell; x < f.Right - 1; x += cell) VLine(sb, x, f.Top, f.Bottom, t, line);
                    for (int y = f.Top + cell;  y < f.Bottom - 1; y += cell) HLine(sb, y, f.Left, f.Right, t, line);
                    break;
            }
        }

        private void FractionLines(SpriteBatch sb, Rectangle f, float[] fractions, int t, Color c) {
            foreach (float k in fractions) {
                VLine(sb, f.Left + (int)Math.Round(f.Width * k),  f.Top,  f.Bottom, t, c);
                HLine(sb, f.Top  + (int)Math.Round(f.Height * k), f.Left, f.Right,  t, c);
            }
        }

        private void VLine(SpriteBatch sb, int x, int y0, int y1, int t, Color c) {
            Fill(sb, new Rectangle(x - t / 2 + t, y0, t, y1 - y0), Color.Black * 0.35f); // sombra para contraste
            Fill(sb, new Rectangle(x - t / 2,     y0, t, y1 - y0), c);
        }

        private void HLine(SpriteBatch sb, int y, int x0, int x1, int t, Color c) {
            Fill(sb, new Rectangle(x0, y - t / 2 + t, x1 - x0, t), Color.Black * 0.35f);
            Fill(sb, new Rectangle(x0, y - t / 2,     x1 - x0, t), c);
        }

        private void Dashed(SpriteBatch sb, Point a, Point b, Color c, int size) {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            int steps = (int)(len / (size * 4));
            if (steps < 1) return;

            for (int i = 0; i <= steps; i++) {
                float k = i / (float)steps;
                Fill(sb, new Rectangle((int)(a.X + dx * k) - size / 2, (int)(a.Y + dy * k) - size / 2, size, size), c);
            }
        }

        // ---------- Datos de camara ----------

        private void DrawInfo(SpriteBatch sb, Rectangle bounds) {
            var font  = GameService.Content.DefaultFont16;
            string[] lines = _module.GetInfoLines();

            int pad = 8;
            int lh  = font.LineHeight + 2;
            var panel = new Rectangle(bounds.Left + 16, bounds.Bottom - 16 - (lines.Length * lh + pad * 2), 560, lines.Length * lh + pad * 2);

            Fill(sb, panel, Color.Black * 0.5f);

            for (int i = 0; i < lines.Length; i++) {
                sb.DrawStringOnCtrl(this, lines[i], font,
                                    new Rectangle(panel.X + pad, panel.Y + pad + i * lh, panel.Width - pad * 2, lh),
                                    Color.White);
            }
        }

        // ---------- Temporizador ----------

        private void DrawTimer(SpriteBatch sb, Rectangle bounds) {
            var font = GameService.Content.DefaultFont32;
            sb.DrawStringOnCtrl(this, _module.TimerText, font, bounds, Color.White, false, true, 2,
                                HorizontalAlignment.Center, VerticalAlignment.Middle);
        }

        // ---------- Mensaje de estado (ruta de la foto, avisos) ----------

        private void DrawStatus(SpriteBatch sb, Rectangle bounds) {
            var font = GameService.Content.DefaultFont16;
            int y = _module.ToolbarBottom + 10;
            sb.DrawStringOnCtrl(this, _module.StatusText, font,
                                new Rectangle(bounds.X, y, bounds.Width, font.LineHeight + 8),
                                Color.White, false, true, 2,
                                HorizontalAlignment.Center, VerticalAlignment.Top);
        }

        private void Fill(SpriteBatch sb, Rectangle r, Color c) {
            if (r.Width <= 0 || r.Height <= 0) return;
            sb.DrawOnCtrl(this, ContentService.Textures.Pixel, r, c);
        }
    }
}
