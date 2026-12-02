using System;
using System.Threading;

namespace ArSandbox.Depth
{
    /// <summary>
    /// Fonte falsa para testar sem Kinect: um relevo de ilhas que se move devagar,
    /// com um pouco de ruído parecido com o do sensor.
    /// </summary>
    public class SimulatedDepthSource : IDepthSource
    {
        public int Width => 640;
        public int Height => 480;
        public string Name => "Simulado";
        public event Action<ushort[]> FrameReady;

        private readonly int _floorMm;
        private readonly int _rangeMm;
        private Timer _timer;
        private double _t;
        private readonly Random _rnd = new Random();

        public SimulatedDepthSource(int floorMm, int rangeMm)
        {
            _floorMm = floorMm;
            _rangeMm = rangeMm;
        }

        public void Start()
        {
            _timer = new Timer(_ => Tick(), null, 0, 33);
        }

        public void Stop()
        {
            _timer?.Dispose();
            _timer = null;
        }

        private void Tick()
        {
            _t += 0.01;
            var frame = new ushort[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                double v = (double)y / Height;
                for (int x = 0; x < Width; x++)
                {
                    double u = (double)x / Width;
                    double h = 0.12
                        + 0.55 * Math.Exp(-(Sq(u - 0.3 - 0.05 * Math.Sin(_t)) + Sq(v - 0.35)) / 0.012)
                        + 0.50 * Math.Exp(-(Sq(u - 0.7) + Sq(v - 0.62 - 0.04 * Math.Cos(_t))) / 0.018)
                        + 0.35 * Math.Exp(-(Sq(u - 0.6) + Sq(v - 0.22)) / 0.006);
                    if (h > 1) h = 1;
                    double mm = _floorMm - h * _rangeMm + (_rnd.NextDouble() - 0.5) * 4;
                    frame[y * Width + x] = (ushort)mm;
                }
            }
            FrameReady?.Invoke(frame);
        }

        private static double Sq(double a) => a * a;

        public void Dispose() => Stop();
    }
}
