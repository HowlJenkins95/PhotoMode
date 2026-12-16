using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using XnaRectangle = Microsoft.Xna.Framework.Rectangle;

namespace PhotoMode {
    /// <summary>Captura el área cliente de GW2 y recorta al ratio seleccionado.</summary>
    internal static class PhotoCapture {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", SetLastError = true)] private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hWnd, ref POINT point);
        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }

        public static string CaptureForegroundWindow(string directory, XnaRectangle crop, XnaRectangle referenceBounds, FrameRatio shape) {
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("La carpeta de destino no es válida.");
            Directory.CreateDirectory(directory);
            IntPtr hwnd = GetForegroundWindow();
            RECT client;
            if (hwnd == IntPtr.Zero || !GetClientRect(hwnd, out client))
                throw new InvalidOperationException("No se pudo identificar la ventana del juego.");
            int width = client.Right - client.Left, height = client.Bottom - client.Top;
            if (width < 64 || height < 64) throw new InvalidOperationException("El tamaño de la ventana no es válido.");
            POINT origin = new POINT { X = 0, Y = 0 };
            if (!ClientToScreen(hwnd, ref origin)) throw new InvalidOperationException("No se pudo localizar el área cliente.");

            // Convierte el rectángulo de la guía (coordenadas Blish) a píxeles reales del juego.
            int left = (int)Math.Round((crop.Left - referenceBounds.Left) * width / (double)referenceBounds.Width);
            int top = (int)Math.Round((crop.Top - referenceBounds.Top) * height / (double)referenceBounds.Height);
            int right = (int)Math.Round((crop.Right - referenceBounds.Left) * width / (double)referenceBounds.Width);
            int bottom = (int)Math.Round((crop.Bottom - referenceBounds.Top) * height / (double)referenceBounds.Height);
            left = Math.Max(0, Math.Min(width - 1, left)); top = Math.Max(0, Math.Min(height - 1, top));
            right = Math.Max(left + 1, Math.Min(width, right)); bottom = Math.Max(top + 1, Math.Min(height, bottom));
            int outWidth = right - left, outHeight = bottom - top;

            string path = Path.Combine(directory, "PhotoMode_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png");
            using (var bitmap = new Bitmap(outWidth, outHeight, PixelFormat.Format32bppArgb))
            using (var graphics = Graphics.FromImage(bitmap)) {
                // Copia píxeles 1:1 desde el escritorio: no se escala ni se interpola.
                // PNG es sin pérdida; el búfer de 32 bits evita conversiones intermedias
                // a 24 bits en la captura rectangular.
                graphics.CopyFromScreen(origin.X + left, origin.Y + top, 0, 0,
                    new Size(outWidth, outHeight), CopyPixelOperation.SourceCopy);
                if (FrameMath.IsShaped(shape)) {
                    using (var mask = new Bitmap(outWidth, outHeight, PixelFormat.Format32bppArgb))
                    using (var mg = Graphics.FromImage(mask))
                    using (var pathShape = CreateShapePath(shape, outWidth, outHeight)) {
                        mg.SmoothingMode = SmoothingMode.AntiAlias;
                        mg.Clear(System.Drawing.Color.Transparent);
                        using (var brush = new SolidBrush(System.Drawing.Color.White)) mg.FillPath(brush, pathShape);
                        using (var source = new Bitmap(bitmap)) {
                            var data = source.LockBits(new Rectangle(0, 0, outWidth, outHeight), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                            var md = mask.LockBits(new Rectangle(0, 0, outWidth, outHeight), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                            var output = new Bitmap(outWidth, outHeight, PixelFormat.Format32bppArgb);
                            var od = output.LockBits(new Rectangle(0, 0, outWidth, outHeight), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                            try {
                                int srcStride = Math.Abs(data.Stride), maskStride = Math.Abs(md.Stride), outStride = Math.Abs(od.Stride);
                                byte[] src = new byte[srcStride * outHeight], m = new byte[maskStride * outHeight], dst = new byte[outStride * outHeight];
                                Marshal.Copy(data.Scan0, src, 0, src.Length); Marshal.Copy(md.Scan0, m, 0, m.Length);
                                for (int y = 0; y < outHeight; y++) for (int x = 0; x < outWidth; x++) {
                                    int si = y * srcStride + x * 4, mi = y * maskStride + x * 4, di = y * outStride + x * 4;
                                    dst[di] = src[si]; dst[di + 1] = src[si + 1]; dst[di + 2] = src[si + 2]; dst[di + 3] = m[mi + 3];
                                }
                                Marshal.Copy(dst, 0, od.Scan0, dst.Length);
                            } finally { source.UnlockBits(data); mask.UnlockBits(md); output.UnlockBits(od); }
                            output.Save(path, ImageFormat.Png); output.Dispose();
                        }
                    }
                } else bitmap.Save(path, ImageFormat.Png);
            }
            return path;
        }
        internal static GraphicsPath CreateShapePath(FrameRatio shape, int width, int height) {
            var p = new GraphicsPath();
            float w = width, h = height;
            if (shape == FrameRatio.Circle) {
                p.AddEllipse(0, 0, width, height);
            } else if (shape == FrameRatio.Diamond) {
                p.AddPolygon(new PointF[] { new PointF(w/2f, 0), new PointF(w, h/2f), new PointF(w/2f, h), new PointF(0, h/2f) });
            } else if (shape == FrameRatio.Heart) {
                p.AddPolygon(Array.ConvertAll(FrameMath.HeartPoints(), v => new PointF(v.X * w, v.Y * h)));
            } else { // Hexágono regular
                var pts = new PointF[6];
                for (int i = 0; i < 6; i++) { double a = -Math.PI / 2 + i * Math.PI / 3; pts[i] = new PointF(w/2f + (float)Math.Cos(a) * w * .49f, h/2f + (float)Math.Sin(a) * h * .49f); }
                p.AddPolygon(pts);
            }
            return p;
        }

    }
}
