using System;
using System.Runtime.InteropServices;

namespace PhotoMode {
    /// <summary>
    /// Vista previa del filtro con la matriz de color de Windows (Magnification API).
    /// La aplica la GPU al componer la pantalla: no copia imágenes. Afecta a toda la pantalla.
    /// </summary>
    internal static class ScreenTint {
        [StructLayout(LayoutKind.Sequential)]
        private struct Effect { [MarshalAs(UnmanagedType.ByValArray, SizeConst = 25)] public float[] M; }
        [DllImport("Magnification.dll")] private static extern bool MagInitialize();
        [DllImport("Magnification.dll")] private static extern bool MagUninitialize();
        [DllImport("Magnification.dll")] private static extern bool MagSetFullscreenColorEffect(ref Effect effect);

        private static bool _ready;
        private static PhotoFilter _current;
        public static bool Failed { get; private set; }

        public static void Set(PhotoFilter filter) {
            if (filter == _current || Failed) return;
            try {
                if (!_ready && !(_ready = MagInitialize())) { Failed = true; return; }
                var m = new float[25];
                for (int i = 0; i < 3; i++) {
                    double r = i == 0 ? 1 : 0, g = i == 1 ? 1 : 0, b = i == 2 ? 1 : 0;
                    PhotoFilters.Transform(filter, ref r, ref g, ref b);
                    m[i * 5] = (float)r; m[i * 5 + 1] = (float)g; m[i * 5 + 2] = (float)b;
                }
                m[18] = m[24] = 1f;
                var effect = new Effect { M = m };
                if (MagSetFullscreenColorEffect(ref effect)) _current = filter;
                else Failed = true;
            } catch (Exception) { Failed = true; }
        }

        public static void Shutdown() {
            Set(PhotoFilter.None);
            if (_ready) MagUninitialize();
            _ready = false; Failed = false; _current = PhotoFilter.None;
        }
    }
}
