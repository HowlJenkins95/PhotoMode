using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace PhotoMode {
    public enum PhotoFilter { None, BlackAndWhite, Sepia, Warm, Cool, Vivid }

    /// <summary>Aplica filtros píxel a píxel y sustituye la captura para conservar un único archivo.</summary>
    internal static class PhotoFilters {
        public static string Apply(string sourcePath, PhotoFilter filter) {
            if (filter == PhotoFilter.None) return sourcePath;
            // El filtro sustituye la captura original: nunca deja una segunda imagen en la carpeta.
            string tempPath = sourcePath + ".filtering.tmp.png";
            try {
                using (var source = new Bitmap(sourcePath))
                using (var output = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb)) {
                    for (int y = 0; y < source.Height; y++) {
                        for (int x = 0; x < source.Width; x++) {
                            Color c = source.GetPixel(x, y);
                            double r = c.R, g = c.G, b = c.B;
                            Transform(filter, ref r, ref g, ref b);
                            output.SetPixel(x, y, Color.FromArgb(c.A, Clamp(r), Clamp(g), Clamp(b)));
                        }
                    }
                    output.Save(tempPath, ImageFormat.Png);
                }
                if (File.Exists(sourcePath)) File.Replace(tempPath, sourcePath, null);
                else File.Move(tempPath, sourcePath);
                return sourcePath;
            } finally {
                if (File.Exists(tempPath)) { try { File.Delete(tempPath); } catch { } }
            }
        }

        internal static void Transform(PhotoFilter filter, ref double r, ref double g, ref double b) {
                        switch (filter) {
                            case PhotoFilter.BlackAndWhite:
                                double gray = 0.299 * r + 0.587 * g + 0.114 * b; r = g = b = gray; break;
                            case PhotoFilter.Sepia:
                                double sr = 0.393*r + 0.769*g + 0.189*b;
                                double sg = 0.349*r + 0.686*g + 0.168*b;
                                double sb = 0.272*r + 0.534*g + 0.131*b;
                                r = sr; g = sg; b = sb; break;
                            case PhotoFilter.Warm: r *= 1.16; g *= 1.02; b *= 0.82; break;
                            case PhotoFilter.Cool: r *= 0.82; g *= 1.02; b *= 1.16; break;
                            case PhotoFilter.Vivid:
                                double lum = 0.299*r + 0.587*g + 0.114*b;
                                r = lum + (r-lum)*1.55; g = lum + (g-lum)*1.55; b = lum + (b-lum)*1.55; break;
                        }
        }

        internal static int Clamp(double value) => (int)Math.Max(0, Math.Min(255, Math.Round(value)));
    }
}
