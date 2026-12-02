using System;

namespace ArSandbox.Render
{
    /// <summary>
    /// Transforma profundidade (mm) em imagem BGRA: média dos últimos quadros para tirar ruído,
    /// cor por altitude, sombra de relevo e curvas de nível. Mesma lógica do simulador web.
    /// </summary>
    public class TerrainRenderer
    {
        public int Width { get; }
        public int Height { get; }
        public int FloorMm { get; set; } = 1100;
        public int RangeMm { get; set; } = 200;
        public double WaterLevel { get; set; } = 0.30;
        public bool ContourLines { get; set; } = true;
        public int Smoothing { get; set; } = 5;

        private readonly float[] _height;     // 0..1 suavizado
        private readonly float[] _tmp;
        private readonly float[] _water;
        private double _time;
        public int BlurRadius { get; set; } = 3;
        private readonly float[][] _history;
        private int _histPos, _histCount;

        private static readonly (double t, byte r, byte g, byte b)[] Stops =
        {
            (0.00, 10, 30, 90), (0.28, 40, 110, 200), (0.34, 230, 215, 160), (0.45, 90, 170, 70),
            (0.62, 40, 120, 50), (0.78, 130, 95, 60), (0.90, 150, 150, 150), (1.00, 250, 250, 250)
        };

        public TerrainRenderer(int width, int height)
        {
            Width = width;
            Height = height;
            _height = new float[width * height];
            _tmp = new float[width * height];
            _water = new float[width * height];
            _history = new float[10][];
            for (int i = 0; i < _history.Length; i++) _history[i] = new float[width * height];
        }

        /// <summary>Recebe um quadro do sensor e atualiza o relevo suavizado.</summary>
        public void PushDepth(ushort[] depthMm)
        {
            var slot = _history[_histPos];
            float range = Math.Max(1, RangeMm);
            for (int i = 0; i < slot.Length; i++)
            {
                int d = depthMm[i];
                if (d == 0) { slot[i] = _height[i]; continue; }   // sem leitura: mantém o valor anterior
                float h = (FloorMm - d) / range;
                slot[i] = h < 0 ? 0 : h > 1 ? 1 : h;
            }

            int n = Math.Max(1, Math.Min(Smoothing, _history.Length));
            _histPos = (_histPos + 1) % _history.Length;
            _histCount = Math.Min(_histCount + 1, _history.Length);
            int use = Math.Min(n, _histCount);

            for (int i = 0; i < _height.Length; i++)
            {
                float sum = 0;
                for (int k = 1; k <= use; k++)
                    sum += _history[(_histPos - k + _history.Length) % _history.Length][i];
                _height[i] = sum / use;
            }

            Blur();
        }

        /// <summary>Média de vizinhos (horizontal e vertical) para tirar o serrilhado das curvas.</summary>
        private void Blur()
        {
            int r = BlurRadius;
            if (r <= 0) return;
            for (int y = 0; y < Height; y++)
            {
                int row = y * Width;
                float sum = 0; int n = 0;
                for (int x = 0; x <= r && x < Width; x++) { sum += _height[row + x]; n++; }
                for (int x = 0; x < Width; x++)
                {
                    _tmp[row + x] = sum / n;
                    int add = x + r + 1, rem = x - r;
                    if (add < Width) { sum += _height[row + add]; n++; }
                    if (rem >= 0) { sum -= _height[row + rem]; n--; }
                }
            }
            for (int x = 0; x < Width; x++)
            {
                float sum = 0; int n = 0;
                for (int y = 0; y <= r && y < Height; y++) { sum += _tmp[y * Width + x]; n++; }
                for (int y = 0; y < Height; y++)
                {
                    _height[y * Width + x] = sum / n;
                    int add = y + r + 1, rem = y - r;
                    if (add < Height) { sum += _tmp[add * Width + x]; n++; }
                    if (rem >= 0) { sum -= _tmp[rem * Width + x]; n--; }
                }
            }
        }

        /// <summary>Copia relevo e água do simulador (grade menor), interpolando para a resolução da imagem.</summary>
        public void SetFromSimulation(float[] h, float[] w, int sw, int sh)
        {
            for (int py = 0; py < Height; py++)
            {
                double gy = Math.Min(sh - 1.001, Math.Max(0, (py + 0.5) * sh / Height - 0.5));
                int y0 = (int)gy; double fy = gy - y0;
                for (int px = 0; px < Width; px++)
                {
                    double gx = Math.Min(sw - 1.001, Math.Max(0, (px + 0.5) * sw / Width - 0.5));
                    int x0 = (int)gx; double fx = gx - x0;
                    int i = y0 * sw + x0;
                    int o = py * Width + px;
                    _height[o] = (float)((h[i] * (1 - fx) + h[i + 1] * fx) * (1 - fy) + (h[i + sw] * (1 - fx) + h[i + sw + 1] * fx) * fy);
                    _water[o] = (float)((w[i] * (1 - fx) + w[i + 1] * fx) * (1 - fy) + (w[i + sw] * (1 - fx) + w[i + sw + 1] * fx) * fy);
                }
            }
        }

        /// <summary>Desenha no buffer BGRA (Width*Height*4 bytes).</summary>
        public void Render(byte[] bgra)
        {
            double w = WaterLevel;
            _time += 0.06;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int i = y * Width + x;
                    double h = _height[i];
                    double r, g, b;

                    if (h < w)
                    {
                        double k = w > 0 ? h / w : 0;
                        r = 20 + 40 * k; g = 60 + 90 * k; b = 140 + 90 * k;
                    }
                    else
                    {
                        double t = w >= 1 ? 1 : (h - w) / (1 - w);
                        Color(0.34 + t * 0.66, out r, out g, out b);
                    }

                    double ww = _water[i];
                    if (ww > 0.002 && h >= w)
                    {
                        double a = Math.Min(0.85, 0.35 + ww * 25);
                        double sh2 = 0.85 + 0.15 * Math.Sin(x * 0.105 + y * 0.085 + _time);
                        r = r * (1 - a) + 40 * a * sh2;
                        g = g * (1 - a) + 120 * a * sh2;
                        b = b * (1 - a) + 235 * a * sh2;
                    }

                    double hx = _height[y * Width + Math.Min(x + 2, Width - 1)] - _height[y * Width + Math.Max(x - 2, 0)];
                    double hy = _height[Math.Min(y + 2, Height - 1) * Width + x] - _height[Math.Max(y - 2, 0) * Width + x];
                    double shade = 1 - (hx + hy) * 6;

                    if (ContourLines)
                    {
                        int lvl = (int)(h * 14);
                        bool line = (int)(_height[y * Width + Math.Min(x + 1, Width - 1)] * 14) != lvl
                                 || (int)(_height[Math.Min(y + 1, Height - 1) * Width + x] * 14) != lvl;
                        if (line) shade *= 0.35;
                    }

                    int p = i * 4;
                    bgra[p] = Clamp(b * shade);
                    bgra[p + 1] = Clamp(g * shade);
                    bgra[p + 2] = Clamp(r * shade);
                    bgra[p + 3] = 255;
                }
            }
        }

        private static void Color(double t, out double r, out double g, out double b)
        {
            for (int i = 1; i < Stops.Length; i++)
            {
                if (t <= Stops[i].t)
                {
                    var a = Stops[i - 1];
                    var c = Stops[i];
                    double k = (t - a.t) / (c.t - a.t);
                    r = a.r + (c.r - a.r) * k;
                    g = a.g + (c.g - a.g) * k;
                    b = a.b + (c.b - a.b) * k;
                    return;
                }
            }
            var last = Stops[Stops.Length - 1];
            r = last.r; g = last.g; b = last.b;
        }

        private static byte Clamp(double v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : v);
    }
}
