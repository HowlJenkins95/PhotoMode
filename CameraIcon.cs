using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PhotoMode {
    /// <summary>
    /// Genera un icono de cámara sencillo en memoria para evitar depender
    /// de recursos externos o de archivos de imagen no incluidos en el módulo.
    /// </summary>
    internal static class CameraIcon {
        public static Texture2D Create(GraphicsDevice graphicsDevice) {
            const int size = 32;
            var texture = new Texture2D(graphicsDevice, size, size, false, SurfaceFormat.Color);
            var pixels = new Color[size * size];

            // Fondo transparente.
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.Transparent;

            // Cuerpo de la cámara (silueta blanca).
            Fill(pixels, size, 4, 10, 28, 27, new Color((int)245, (int)245, (int)245));
            // Parte superior y zapata.
            Fill(pixels, size, 9, 6, 19, 11, new Color((int)245, (int)245, (int)245));
            Fill(pixels, size, 12, 4, 17, 7, new Color((int)245, (int)245, (int)245));

            // Objetivo: aro oscuro y centro azul.
            FillCircle(pixels, size, 16, 18, 7, new Color((int)45, (int)50, (int)58));
            FillCircle(pixels, size, 16, 18, 4, new Color((int)80, (int)165, (int)235));
            FillCircle(pixels, size, 15, 17, 1, Color.White);

            // Indicador superior derecho.
            FillCircle(pixels, size, 24, 13, 1, new Color((int)80, (int)190, (int)120));

            texture.SetData(pixels);
            return texture;
        }

        private static void Fill(Color[] pixels, int size, int left, int top, int right, int bottom, Color color) {
            for (int y = top; y < bottom; y++)
                for (int x = left; x < right; x++)
                    pixels[y * size + x] = color;
        }

        private static void FillCircle(Color[] pixels, int size, int cx, int cy, int radius, Color color) {
            int r2 = radius * radius;
            for (int y = cy - radius; y <= cy + radius; y++)
                for (int x = cx - radius; x <= cx + radius; x++)
                    if (x >= 0 && x < size && y >= 0 && y < size) {
                        int dx = x - cx, dy = y - cy;
                        if (dx * dx + dy * dy <= r2) pixels[y * size + x] = color;
                    }
        }
    }
}
