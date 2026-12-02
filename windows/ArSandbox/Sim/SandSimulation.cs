using System;
using System.Collections.Generic;

namespace ArSandbox.Sim
{
    public enum SandTool { Elevar, Cavar, Alisar, Chuva }

    /// <summary>
    /// Caixa de areia virtual: relevo moldável, chuva que escorre e empoça, e erosão.
    /// Mesma lógica do simulador web (pasta simulador/ do repositório).
    /// </summary>
    public class SandSimulation
    {
        public const int W = 240, H = 180;

        public float[] Height = new float[W * H];   // 0..1
        public float[] Water = new float[W * H];
        private float[] _next = new float[W * H];

        public double SeaLevel = 0.30;
        public bool Erosion = true;

        private readonly Stack<float[]> _undo = new Stack<float[]>();
        private readonly Stack<float[]> _redo = new Stack<float[]>();
        private readonly Random _rnd = new Random();

        public SandSimulation() { Preset("Ilhas"); _undo.Clear(); }

        public void Snapshot()
        {
            _undo.Push((float[])Height.Clone());
            if (_undo.Count > 40)
            {
                var keep = _undo.ToArray();
                _undo.Clear();
                for (int i = 39; i >= 0; i--) _undo.Push(keep[i]);
            }
            _redo.Clear();
        }

        public void Undo() { if (_undo.Count > 0) { _redo.Push(Height); Height = _undo.Pop(); } }
        public void Redo() { if (_redo.Count > 0) { _undo.Push(Height); Height = _redo.Pop(); } }
        public void Drain() => Array.Clear(Water, 0, Water.Length);

        public void Preset(string name)
        {
            Snapshot();
            Drain();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double u = (double)x / W, v = (double)y / H, h = 0.2;
                    switch (name)
                    {
                        case "Montanha":
                            h = 0.15 + 0.8 * Math.Exp(-(Sq(u - 0.5) + Sq(v - 0.5)) / 0.035); break;
                        case "Ilhas":
                            h = 0.12 + 0.55 * Math.Exp(-(Sq(u - 0.28) + Sq(v - 0.35)) / 0.012)
                                     + 0.50 * Math.Exp(-(Sq(u - 0.70) + Sq(v - 0.62)) / 0.018)
                                     + 0.35 * Math.Exp(-(Sq(u - 0.60) + Sq(v - 0.22)) / 0.006); break;
                        case "Vale":
                            h = 0.25 + 0.7 * Math.Abs(u - 0.5) * 1.6 - 0.1 * Math.Sin(v * 6) * (1 - Math.Abs(u - 0.5) * 2); break;
                    }
                    h += (Math.Sin(x * 0.37) + Math.Cos(y * 0.41)) * 0.005;
                    Height[y * W + x] = (float)Math.Max(0, Math.Min(1, h));
                }
        }

        /// <summary>Aplica a ferramenta em (cx, cy) em coordenadas da grade. radius em células, strength 1..10.</summary>
        public void Brush(double cx, double cy, SandTool tool, double radius, double strength)
        {
            if (tool == SandTool.Chuva) { Rain(cx, cy, radius); return; }
            double s = strength * 0.004;
            int x0 = Math.Max(0, (int)Math.Floor(cx - radius)), x1 = Math.Min(W - 1, (int)Math.Ceiling(cx + radius));
            int y0 = Math.Max(0, (int)Math.Floor(cy - radius)), y1 = Math.Min(H - 1, (int)Math.Ceiling(cy + radius));
            float[] src = tool == SandTool.Alisar ? (float[])Height.Clone() : null;

            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    double d = Math.Sqrt(Sq(x - cx) + Sq(y - cy));
                    if (d > radius) continue;
                    double f = Sq(1 - d / radius);
                    int i = y * W + x;
                    if (tool == SandTool.Elevar) Height[i] = (float)Math.Min(1, Height[i] + s * f);
                    else if (tool == SandTool.Cavar) Height[i] = (float)Math.Max(0, Height[i] - s * f);
                    else
                    {
                        double sum = 0; int n = 0;
                        for (int dy = -2; dy <= 2; dy++)
                            for (int dx = -2; dx <= 2; dx++)
                            {
                                int xx = x + dx, yy = y + dy;
                                if (xx >= 0 && yy >= 0 && xx < W && yy < H) { sum += src[yy * W + xx]; n++; }
                            }
                        Height[i] += (float)((sum / n - Height[i]) * f * 0.5);
                    }
                }
        }

        public void Rain(double cx, double cy, double radius)
        {
            double r = radius * 1.2;
            for (int k = 0; k < 40; k++)
            {
                double a = _rnd.NextDouble() * 6.283, d = Math.Sqrt(_rnd.NextDouble()) * r;
                int x = (int)Math.Round(cx + Math.Cos(a) * d), y = (int)Math.Round(cy + Math.Sin(a) * d);
                if (x >= 0 && y >= 0 && x < W && y < H) Water[y * W + x] += 0.0025f;
            }
        }

        /// <summary>Um passo da água: escorre para os vizinhos mais baixos, arrasta areia, evapora devagar.</summary>
        public void Step()
        {
            Array.Copy(Water, _next, Water.Length);
            var nb = new int[4];
            var df = new double[4];

            for (int y = 1; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    int i = y * W + x;
                    float w0 = Water[i];
                    if (w0 <= 1e-5f) continue;

                    double s0 = Height[i] + w0, tot = 0;
                    nb[0] = i - 1; nb[1] = i + 1; nb[2] = i - W; nb[3] = i + W;
                    for (int k = 0; k < 4; k++)
                    {
                        double dd = s0 - (Height[nb[k]] + Water[nb[k]]);
                        df[k] = dd > 0 ? dd : 0;
                        tot += df[k];
                    }
                    if (tot <= 0) continue;

                    double mv = Math.Min(w0, tot * 0.5) * 0.9;
                    for (int k = 0; k < 4; k++)
                    {
                        if (df[k] <= 0) continue;
                        double q = mv * df[k] / tot;
                        _next[i] -= (float)q;
                        _next[nb[k]] += (float)q;

                        if (Erosion && q > 2e-4)
                        {
                            double sl = Height[i] - Height[nb[k]];
                            if (sl > 0)
                            {
                                double e = Math.Min(sl * 0.25, q * sl * 1.4);
                                Height[i] -= (float)e;
                                Height[nb[k]] += (float)e;
                            }
                        }
                    }
                }

            for (int i = 0; i < _next.Length; i++)
            {
                float v = _next[i] * 0.99997f;
                int x = i % W, y = i / W;
                if (x == 0 || y == 0 || x == W - 1 || y == H - 1 || Height[i] < SeaLevel) v *= 0.6f;
                Water[i] = v < 1e-5f ? 0 : v;
            }
        }

        private static double Sq(double a) => a * a;
    }
}
