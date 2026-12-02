using System;
#if KINECT
using System.Linq;
using Microsoft.Kinect;
#endif

namespace ArSandbox.Depth
{
    /// <summary>
    /// Kinect do Xbox 360 (v1) pelo Kinect for Windows SDK 1.8.
    /// Só é compilado com o SDK instalado; sem ele, avisa como instalar.
    /// </summary>
    public class KinectDepthSource : IDepthSource
    {
        public int Width => 640;
        public int Height => 480;
        public string Name => "Kinect";
        public event Action<ushort[]> FrameReady;

#if KINECT
        private KinectSensor _sensor;
        private DepthImagePixel[] _pixels;

        public static bool IsAvailable => true;

        public void Start()
        {
            _sensor = KinectSensor.KinectSensors.FirstOrDefault(s => s.Status == KinectStatus.Connected);
            if (_sensor == null)
                throw new InvalidOperationException("Nenhum Kinect conectado. Confira o USB e a fonte do Kinect.");

            _sensor.DepthStream.Enable(DepthImageFormat.Resolution640x480Fps30);
            _pixels = new DepthImagePixel[_sensor.DepthStream.FramePixelDataLength];
            _sensor.DepthFrameReady += OnDepthFrame;
            _sensor.Start();
        }

        private void OnDepthFrame(object sender, DepthImageFrameReadyEventArgs e)
        {
            using (var f = e.OpenDepthImageFrame())
            {
                if (f == null) return;
                f.CopyDepthImagePixelDataTo(_pixels);
                var frame = new ushort[_pixels.Length];
                for (int i = 0; i < _pixels.Length; i++)
                {
                    var p = _pixels[i];
                    frame[i] = p.IsKnownDepth ? (ushort)p.Depth : (ushort)0;
                }
                FrameReady?.Invoke(frame);
            }
        }

        public void Stop()
        {
            if (_sensor == null) return;
            _sensor.DepthFrameReady -= OnDepthFrame;
            if (_sensor.IsRunning) _sensor.Stop();
            _sensor = null;
        }
#else
        public static bool IsAvailable => false;

        public void Start()
        {
            throw new InvalidOperationException(
                "Este programa foi compilado sem o Kinect for Windows SDK 1.8. " +
                "Instale o SDK 1.8 e compile de novo para usar o sensor.");
        }

        public void Stop() { }
#endif

        public void Dispose() => Stop();
    }
}
