using System;
using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Content;
using Blish_HUD.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PhotoMode {
    internal enum Icon { None, Camera, Folder, Emote, Exit, Grid, Frame, Filter, Outline, Hud, Names, Reset, Position }

    internal static class Theme {
        public static readonly Color[] Accents = {
            new Color((int)90, (int)175, (int)255), new Color((int)190, (int)115, (int)245), new Color((int)70, (int)205, (int)155),
            new Color((int)235, (int)105, (int)145), new Color((int)225, (int)175, (int)75)
        };
        public static Color Ink => Color.Lerp(Color.White, Accent, 0.55f);

        // Iconografía dibujada con capas, luces y sombras para aproximarse al HUD clásico de GW2.
        // Se evita el aspecto de pictograma plano: cada símbolo tiene volumen, contorno y brillo.
        public static void DrawIcon(SpriteBatch sb, Control c, Icon icon, int x, int y, float scale = 1f, bool muted = false, Color? overrideColor = null) {
            Color baseColor = overrideColor ?? new Color((int)205, (int)214, (int)225);
            if (muted) {
                byte gray = (byte)((baseColor.R * 30 + baseColor.G * 59 + baseColor.B * 11) / 100);
                baseColor = new Color((int)gray, (int)gray, (int)gray);
            }
            Color shadow = new Color((int)8, (int)12, (int)19, (int)235);
            Color metal = new Color((int)205, (int)215, (int)225, (int)235);
            Color hi = Color.Lerp(baseColor, Color.White, 0.48f);
            Color mid = baseColor;
            Color low = Color.Lerp(baseColor, new Color((int)22, (int)30, (int)43), 0.55f);
            Action<int, int, int, int, Color> r = (l, t, w, h, col) =>
                Fill(sb, c, new Rectangle(x + (int)Math.Round(l * scale), y + (int)Math.Round(t * scale), Math.Max(1, (int)Math.Round(w * scale)), Math.Max(1, (int)Math.Round(h * scale))), col);
            Action<int, int, int, int, Color> circle = (cx, cy, radius, thickness, col) =>
                Ring(sb, c, x, y, cx, cy, radius, thickness, scale, col);

            switch (icon) {
                case Icon.Camera:
                    r(4,8,24,17,shadow); r(5,7,22,17,metal); r(6,9,20,13,new Color((int)43, (int)55, (int)70));
                    r(10,4,9,5,shadow); r(11,4,7,4,hi); r(13,2,4,3,metal);
                    r(7,10,18,2,new Color((int)115, (int)133, (int)151));
                    circle(16,17,8,2,shadow); circle(16,17,7,2,metal); circle(16,17,5,2,new Color((int)53, (int)105, (int)145));
                    circle(16,17,3,1,new Color((int)130, (int)205, (int)245)); r(13,13,3,2,new Color((int)225, (int)245, (int)255));
                    r(24,10,2,2,new Color((int)245, (int)190, (int)75));
                    break;
                case Icon.Grid:
                    r(4,4,24,24,shadow); r(5,5,22,22,metal); r(7,7,18,18,new Color((int)31, (int)49, (int)66));
                    for (int i=1;i<3;i++) { r(7+i*6,8,1,16,hi); r(8,7+i*6,16,1,hi); }
                    r(8,8,4,4,new Color((int)105, (int)190, (int)220, (int)150)); r(20,20,4,4,new Color((int)105, (int)190, (int)220, (int)150));
                    break;
                case Icon.Frame:
                    r(4,4,24,24,shadow); r(5,5,22,22,metal); r(7,7,18,18,new Color((int)28, (int)39, (int)53));
                    r(7,7,7,2,hi); r(7,7,2,7,hi); r(21,7,5,2,hi); r(26,7,2,7,hi);
                    r(7,21,2,7,hi); r(7,26,7,2,hi); r(26,21,2,7,hi); r(21,26,7,2,hi);
                    r(10,10,12,12,new Color((int)85, (int)125, (int)155, (int)90));
                    break;
                case Icon.Filter:
                    r(4,5,24,4,shadow); r(5,5,22,3,metal); r(7,6,18,1,hi);
                    r(8,10,16,3,shadow); r(9,10,14,2,mid); r(11,13,10,3,shadow); r(12,13,8,2,hi);
                    r(14,16,4,7,shadow); r(15,16,2,6,mid); r(15,21,2,4,hi);
                    break;
                case Icon.Outline:
                    r(4,5,24,22,shadow); r(5,6,22,20,metal); r(7,8,18,16,new Color((int)35, (int)47, (int)63));
                    r(8,9,16,2,hi); r(8,21,16,2,hi); r(8,9,2,14,hi); r(22,9,2,14,hi);
                    r(11,12,10,8,new Color((int)75, (int)105, (int)135)); r(12,13,8,6,new Color((int)35, (int)48, (int)65));
                    break;
                case Icon.Hud:
                    r(4,5,24,22,shadow); r(5,5,22,20,metal); r(7,7,18,16,new Color((int)33, (int)48, (int)64));
                    r(8,9,16,2,hi); r(9,13,4,2,new Color((int)115, (int)205, (int)225)); r(16,13,6,2,new Color((int)115, (int)205, (int)225));
                    r(9,17,13,2,new Color((int)100, (int)145, (int)175)); r(9,20,9,1,new Color((int)100, (int)145, (int)175));
                    break;
                case Icon.Names:
                    circle(16,9,5,1,shadow); circle(16,9,4,2,hi); r(10,14,12,2,shadow);
                    r(8,16,16,9,shadow); r(10,16,12,7,mid); r(11,17,10,2,hi);
                    r(4,12,4,2,new Color((int)170, (int)190, (int)210)); r(24,12,4,2,new Color((int)170, (int)190, (int)210));
                    break;
                case Icon.Emote:
                    circle(15,7,4,1,shadow); circle(15,7,3,2,new Color((int)235, (int)190, (int)125));
                    r(12,11,7,9,shadow); r(13,11,5,8,new Color((int)90, (int)175, (int)125)); r(13,12,5,2,hi);
                    r(10,13,3,2,mid); r(8,14,3,5,shadow); r(9,14,2,4,hi);
                    r(18,12,3,2,mid); r(20,9,2,5,shadow); r(21,9,1,4,hi);
                    r(13,19,2,7,shadow); r(16,19,2,7,shadow); r(14,20,1,5,hi); r(17,20,1,5,hi);
                    break;
                case Icon.Folder:
                    r(3,8,26,19,shadow); r(4,7,12,5,new Color((int)220, (int)160, (int)75)); r(5,9,22,16,new Color((int)174, (int)112, (int)48));
                    r(6,12,20,11,new Color((int)225, (int)165, (int)83)); r(6,12,20,2,new Color((int)250, (int)205, (int)125));
                    r(8,15,16,1,new Color((int)145, (int)90, (int)42));
                    break;
                case Icon.Reset:
                    circle(16,16,10,3,shadow); circle(16,16,8,2,new Color((int)115, (int)185, (int)225));
                    r(14,3,9,4,shadow); r(16,4,7,2,hi); r(21,5,4,5,shadow); r(22,6,3,3,mid);
                    r(6,20,5,4,shadow); r(5,18,5,4,mid);
                    break;
                case Icon.Position:
                    r(5,5,22,22,shadow); r(7,7,18,18,new Color((int)35, (int)49, (int)66));
                    r(9,10,10,3,hi); r(16,8,3,7,hi); r(14,8,5,3,hi);
                    r(13,19,10,3,mid); r(11,17,3,7,mid); r(11,23,5,3,mid);
                    break;
                case Icon.Exit:
                    r(5,3,15,26,shadow); r(6,4,13,24,metal); r(8,6,9,20,new Color((int)42, (int)53, (int)68));
                    r(16,7,2,18,new Color((int)175, (int)190, (int)205)); r(18,14,9,3,shadow); r(22,11,4,3,hi); r(22,17,4,3,hi);
                    r(25,13,3,5,new Color((int)225, (int)85, (int)80));
                    break;
            }
        }

        private static void Ring(SpriteBatch sb, Control c, int ox, int oy, int cx, int cy, int radius, int thickness, float scale, Color color) {
            int outer = Math.Max(1, (int)Math.Round(radius * scale));
            int inner = Math.Max(0, (int)Math.Round((radius - thickness) * scale));
            int centerX = ox + (int)Math.Round(cx * scale), centerY = oy + (int)Math.Round(cy * scale);
            for (int yy = -outer; yy <= outer; yy++) {
                int span = (int)Math.Sqrt(Math.Max(0, outer * outer - yy * yy));
                int innerSpan = Math.Abs(yy) < inner ? (int)Math.Sqrt(Math.Max(0, inner * inner - yy * yy)) : 0;
                int left = centerX - span, right = centerX + span;
                if (innerSpan > 0) {
                    Fill(sb, c, new Rectangle(left, centerY + yy, Math.Max(1, centerX - innerSpan - left), 1), color);
                    Fill(sb, c, new Rectangle(centerX + innerSpan, centerY + yy, Math.Max(1, right - centerX - innerSpan + 1), 1), color);
                } else Fill(sb, c, new Rectangle(left, centerY + yy, Math.Max(1, right - left + 1), 1), color);
            }
        }
        // Paleta inspirada en los tooltips de GW2: azul noche, carbón y metal frío.
        // Evita el gris plano de la versión anterior y no introduce tonos marrones/naranjas.
        public static Color Back   = new Color((int)12, (int)16, (int)25, (int)248);
        public static Color Button = new Color((int)20, (int)27, (int)40, (int)250);
        public static Color Hover  = new Color((int)31, (int)43, (int)61, (int)252);
        public static Color Edge   = new Color((int)76, (int)91, (int)116, (int)225);
        public static Color Accent = new Color((int)90, (int)175, (int)255, (int)255);

        // Cada muestra de la esquina superior derecha aplica un tinte real al fondo
        // de la barra, manteniendo luminancia baja y contraste para los iconos.
        public static void ApplyThemeColor(int index) {
            Color[] accents = {
                new Color((int)90, (int)175, (int)255), new Color((int)190, (int)115, (int)245),
                new Color((int)70, (int)205, (int)155), new Color((int)235, (int)105, (int)145),
                new Color((int)225, (int)175, (int)75)
            };
            Accent = accents[Math.Max(0, Math.Min(accents.Length - 1, index))];
            Back = new Color((byte)(8 + Accent.R * 0.075f), (byte)(11 + Accent.G * 0.075f), (byte)(19 + Accent.B * 0.09f), (byte)250);
            Button = new Color((byte)(13 + Accent.R * 0.09f), (byte)(18 + Accent.G * 0.09f), (byte)(29 + Accent.B * 0.11f), (byte)252);
            Hover = new Color((byte)(23 + Accent.R * 0.12f), (byte)(30 + Accent.G * 0.12f), (byte)(45 + Accent.B * 0.14f), (byte)253);
            Edge = Color.Lerp(new Color((int)65, (int)78, (int)96, (int)235), Accent, 0.38f);
        }

        // Recurso de interfaz de GW2 cargado de forma asíncrona por Blish HUD.
        // Nota: 155985 es una textura de superficie de ventana, no afirmamos que sea
        // la textura exacta de tooltip. Se dibuja completa y dentro del rectángulo local
        // del control; el recorte fijo anterior podía seleccionar una zona incorrecta
        // y dibujar fuera del área solicitada.
        private static AsyncTexture2D _gw2Surface;
        public static void LoadTextures() {
            try { _gw2Surface = GameService.Content.DatAssetCache.GetTextureFromAssetId(155985); }
            catch { _gw2Surface = null; }
        }

        public static void Box(SpriteBatch sb, Control c, Rectangle r, Color fill, Color edge, int t = 1) {
            Fill(sb, c, r, fill);
            if (_gw2Surface != null) {
                Color tint = fill.R > 25
                    ? new Color((int)150, (int)180, (int)215, (int)190)
                    : new Color((int)175, (int)198, (int)225, (int)190);
                sb.DrawOnCtrl(c, _gw2Surface, r, tint);
                Fill(sb, c, r, new Color((byte)5, (byte)13, (byte)25, (byte)(fill.R > 25 ? 105 : 88)));
            }
            if (t > 0) {
                Fill(sb, c, new Rectangle(r.X, r.Y, r.Width, t), edge);
                Fill(sb, c, new Rectangle(r.X, r.Bottom - t, r.Width, t), edge);
                Fill(sb, c, new Rectangle(r.X, r.Y, t, r.Height), edge);
                Fill(sb, c, new Rectangle(r.Right - t, r.Y, t, r.Height), edge);
            }
        }
        public static void Fill(SpriteBatch sb, Control c, Rectangle r, Color color) =>
            sb.DrawOnCtrl(c, ContentService.Textures.Pixel, r, color);
        public static void Text(SpriteBatch sb, Control c, string text, Rectangle r, Color color) =>
            sb.DrawStringOnCtrl(c, text ?? "", GameService.Content.DefaultFont16, r, color, false, false, 1,
                                HorizontalAlignment.Center, VerticalAlignment.Middle);
    }

    internal class FlatPanel : Container {
        public string Heading;
        public override void PaintBeforeChildren(SpriteBatch sb, Rectangle bounds) {
            Theme.Box(sb, this, bounds, Theme.Back, Theme.Edge);
            if (Heading != null) Theme.Text(sb, this, Heading, new Rectangle(0, 5, bounds.Width, 24), Theme.Accent);
        }
    }

    internal class FlatButton : Control {
        public string Text;
        public Icon Icon;
        public bool Primary;
        public bool Bold;
        public bool IconOnly;
        public bool VisualActive;
        public bool VisualDisabled;
        public float IconScale = 1f;
        public Color? IconTint;
        public event EventHandler RightClicked;
        protected override CaptureType CapturesInput() => CaptureType.Mouse;
        protected override void OnRightMouseButtonPressed(MouseEventArgs e) {
            base.OnRightMouseButtonPressed(e);
            RightClicked?.Invoke(this, e);
        }
        protected override void Paint(SpriteBatch sb, Rectangle bounds) {
            Color fill = MouseOver ? Theme.Hover : (Primary ? new Color((int)48, (int)50, (int)55, (int)250) : Theme.Button);
            if (VisualActive) fill = Color.Lerp(fill, Theme.Accent, 0.20f);
            Color edge = VisualActive || Primary ? Color.Lerp(Theme.Accent, Theme.Edge, 0.28f) : Theme.Edge;
            Theme.Box(sb, this, bounds, fill, edge, VisualActive || Primary ? 2 : 1);
            if (IconOnly && Icon != Icon.None) {
                // Baldosa oscura, marco metálico biselado y brillo superior al estilo del HUD clásico.
                Color top = MouseOver ? new Color((int)75, (int)91, (int)108, (int)250) : new Color((int)42, (int)53, (int)67, (int)248);
                Color bottom = MouseOver ? new Color((int)29, (int)42, (int)57, (int)252) : new Color((int)13, (int)20, (int)31, (int)250);
                Theme.Fill(sb, this, new Rectangle(0, 0, bounds.Width, bounds.Height), new Color((int)5, (int)8, (int)13, (int)235));
                for (int yy = 1; yy < bounds.Height - 1; yy++) {
                    float k = yy / (float)Math.Max(1, bounds.Height - 2);
                    Theme.Fill(sb, this, new Rectangle(1, yy, bounds.Width - 2, 1), Color.Lerp(top, bottom, k));
                }
                Theme.Fill(sb, this, new Rectangle(1, 1, bounds.Width - 2, 1), new Color((int)220, (int)230, (int)240, (int)150));
                Theme.Fill(sb, this, new Rectangle(1, bounds.Height - 2, bounds.Width - 2, 1), new Color((int)3, (int)5, (int)9, (int)245));
                Theme.Fill(sb, this, new Rectangle(1, 1, 1, bounds.Height - 2), new Color((int)145, (int)164, (int)183, (int)170));
                Theme.Fill(sb, this, new Rectangle(bounds.Width - 2, 1, 1, bounds.Height - 2), new Color((int)4, (int)7, (int)12, (int)240));
                Theme.Fill(sb, this, new Rectangle(3, 3, bounds.Width - 6, bounds.Height - 6), new Color((int)10, (int)17, (int)27, (int)105));
                float scale = Icon == Icon.Camera ? Math.Min(1.45f, IconScale) : Math.Max(0.35f, IconScale);
                int iconSize = (int)Math.Round(32 * scale);
                int iconX = (bounds.Width - iconSize) / 2;
                int iconY = (bounds.Height - iconSize) / 2;
                Theme.DrawIcon(sb, this, Icon, iconX, iconY, scale, VisualDisabled, IconTint);
                if (VisualActive) {
                    Theme.Fill(sb, this, new Rectangle(4, bounds.Height - 4, bounds.Width - 8, 2), new Color((int)245, (int)196, (int)91, (int)245));
                    Theme.Fill(sb, this, new Rectangle(6, bounds.Height - 2, bounds.Width - 12, 1), new Color((int)255, (int)232, (int)165, (int)190));
                }
                if (MouseOver) Theme.Fill(sb, this, new Rectangle(2, 2, bounds.Width - 4, 1), new Color((int)255, (int)245, (int)205, (int)150));
                return;
            }
            if (Icon == Icon.None) {
                string plain = Primary ? (Text ?? "").ToUpperInvariant() : Text;
                Rectangle plainBounds = new Rectangle(10, 0, Math.Max(0, bounds.Width - 20), bounds.Height);
                Theme.Text(sb, this, plain, plainBounds, Theme.Ink);
                if (Bold && !string.IsNullOrEmpty(plain)) Theme.Text(sb, this, plain, new Rectangle(plainBounds.X + 1, plainBounds.Y, plainBounds.Width, plainBounds.Height), Theme.Ink);
                return;
            }

            // Icono y etiqueta ocupan zonas independientes; el separador evita que se mezclen.
            int labelIconX = Primary ? 16 : 9;
            Theme.DrawIcon(sb, this, Icon, labelIconX, bounds.Height / 2 - 10);
            if (!string.IsNullOrEmpty(Text)) {
                int dividerX = Primary ? 38 : 32;
                Theme.Fill(sb, this, new Rectangle(dividerX, 7, 1, Math.Max(1, bounds.Height - 14)), new Color((int)105, (int)110, (int)122, (int)180));
                string label = Primary ? Text.ToUpperInvariant() : Text;
                Rectangle textBounds = new Rectangle(dividerX + 8, 0, Math.Max(0, bounds.Width - dividerX - 16), bounds.Height);
                Theme.Text(sb, this, label, textBounds, Theme.Ink);
                if (Bold) Theme.Text(sb, this, label, new Rectangle(textBounds.X + 1, textBounds.Y, textBounds.Width, textBounds.Height), Theme.Ink);
            }
        }
    }

    internal class FlagButton : Control {
        public string Language;
        public Func<bool> IsSelected;
        protected override CaptureType CapturesInput() => CaptureType.Mouse;
        protected override void Paint(SpriteBatch sb, Rectangle b) {
            bool selected = IsSelected != null && IsSelected();
            Theme.Box(sb, this, b, Theme.Button, selected ? Color.White : MouseOver ? Theme.Accent : Theme.Edge, selected ? 2 : 1);
            Rectangle r = new Rectangle(3, 3, Math.Max(1, b.Width - 6), Math.Max(1, b.Height - 6));
            if (Language == "es") { Theme.Fill(sb,this,new Rectangle(r.X,r.Y,r.Width,r.Height/4),new Color((int)190, (int)35, (int)45)); Theme.Fill(sb,this,new Rectangle(r.X,r.Y+r.Height/4,r.Width,r.Height/2),new Color((int)255, (int)205, (int)55)); Theme.Fill(sb,this,new Rectangle(r.X,r.Y+3*r.Height/4,r.Width,r.Height-r.Height*3/4),new Color((int)190, (int)35, (int)45)); }
            else if (Language == "fr") { Theme.Fill(sb,this,new Rectangle(r.X,r.Y,r.Width/3,r.Height),new Color((int)35, (int)75, (int)165)); Theme.Fill(sb,this,new Rectangle(r.X+r.Width/3,r.Y,r.Width/3,r.Height), Color.White); Theme.Fill(sb,this,new Rectangle(r.X+2*r.Width/3,r.Y,r.Width-r.Width*2/3,r.Height),new Color((int)220, (int)45, (int)55)); }
            else if (Language == "de") { Theme.Fill(sb,this,new Rectangle(r.X,r.Y,r.Width,r.Height/3),Color.Black); Theme.Fill(sb,this,new Rectangle(r.X,r.Y+r.Height/3,r.Width,r.Height/3),new Color((int)210, (int)45, (int)45)); Theme.Fill(sb,this,new Rectangle(r.X,r.Y+2*r.Height/3,r.Width,r.Height-r.Height*2/3),new Color((int)245, (int)195, (int)45)); }

            else { Theme.Fill(sb,this,r,new Color((int)30, (int)55, (int)120)); Theme.Fill(sb,this,new Rectangle(r.X,r.Y+r.Height/2-1,r.Width,3),Color.White); Theme.Fill(sb,this,new Rectangle(r.X+r.Width/2-2,r.Y,4,r.Height),Color.White); Theme.Fill(sb,this,new Rectangle(r.X,r.Y+r.Height/2,r.Width,1),new Color((int)210, (int)35, (int)45)); Theme.Fill(sb,this,new Rectangle(r.X+r.Width/2-1,r.Y,2,r.Height),new Color((int)210, (int)35, (int)45)); }
        }
    }

    internal class ColorSwatch : Control {
        public Color Color;
        public Func<bool> IsSelected;
        protected override CaptureType CapturesInput() => CaptureType.Mouse;
        protected override void Paint(SpriteBatch sb, Rectangle bounds) {
            bool selected = IsSelected();
            if (bounds.Width < 20) { Theme.Box(sb, this, bounds, Color, selected ? Microsoft.Xna.Framework.Color.White : Theme.Edge, selected ? 2 : 1); return; }
            Theme.Box(sb, this, bounds, Theme.Button, selected ? Color.White : MouseOver ? Theme.Accent : Theme.Edge, selected ? 3 : 2);
            Theme.Fill(sb, this, new Rectangle(5, 5, bounds.Width - 10, bounds.Height - 10), Color);
        }
    }

    /// <summary>Deslizador de zoom que acompaña al encuadre.</summary>
    internal class ZoomSlider : Control {
        public const float Min = 0f, Max = 1.5f;
        private const int Track = 14, TrackWidth = 180;
        public float Value = 1f;
        public bool Dragging { get; private set; }
        public Action<float> Changed;

        protected override CaptureType CapturesInput() => CaptureType.Mouse;
        protected override void OnLeftMouseButtonPressed(MouseEventArgs e) {
            base.OnLeftMouseButtonPressed(e);
            Dragging = true;
            Follow();
        }
        public void Release() => Dragging = false;
        public void Follow() {
            if (!Dragging) return;
            float k = (GameService.Input.Mouse.Position.X - AbsoluteBounds.X - Track) / (float)TrackWidth;
            Changed?.Invoke(Min + (Max - Min) * MathHelper.Clamp(k, 0f, 1f));
        }
        protected override void Paint(SpriteBatch sb, Rectangle bounds) {
            Theme.Box(sb, this, bounds, Theme.Back, Theme.Edge);
            int fill = (int)(TrackWidth * MathHelper.Clamp((Value - Min) / (Max - Min), 0f, 1f));
            int mid = bounds.Height / 2;
            Theme.Fill(sb, this, new Rectangle(Track, mid - 2, TrackWidth, 4), Theme.Edge);
            Theme.Fill(sb, this, new Rectangle(Track, mid - 2, fill, 4), Theme.Accent);
            Theme.Fill(sb, this, new Rectangle(Track + fill - 4, mid - 9, 8, 18), Color.White);
            Theme.Text(sb, this, Math.Round(Value * 100) + "%", new Rectangle(Track + TrackWidth + 8, 0, 48, bounds.Height), Color.White);
        }
    }
}
