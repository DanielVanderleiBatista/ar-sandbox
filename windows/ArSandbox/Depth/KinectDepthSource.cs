using System;
using System.Collections;
using System.Reflection;
using System.Threading;

namespace ArSandbox.Depth
{
    /// <summary>
    /// Kinect do Xbox 360 (v1). Carrega o Microsoft.Kinect do driver instalado no Windows
    /// (Kinect for Windows Runtime ou SDK 1.8) na hora de usar, então o programa
    /// compila e instala sem precisar do SDK.
    /// </summary>
    public class KinectDepthSource : IDepthSource
    {
        public int Width => 640;
        public int Height => 480;
        public string Name => "Kinect";
        public event Action<ushort[]> FrameReady;

        private const string AssemblyName =
            "Microsoft.Kinect, Version=1.8.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";

        public const string DriverUrl = "https://www.microsoft.com/en-us/download/details.aspx?id=40277";

        private dynamic _sensor;
        private Thread _thread;
        private volatile bool _running;

        /// <summary>True se o driver do Kinect (Runtime 1.8) está instalado nesta máquina.</summary>
        public static bool IsAvailable
        {
            get
            {
                try { Assembly.Load(AssemblyName); return true; }
                catch { return false; }
            }
        }

        public void Start()
        {
            Assembly asm;
            try { asm = Assembly.Load(AssemblyName); }
            catch
            {
                throw new InvalidOperationException(
                    "Driver do Kinect não encontrado. Instale o Kinect for Windows Runtime 1.8 e tente de novo.");
            }

            var sensorType = asm.GetType("Microsoft.Kinect.KinectSensor");
            var all = (IEnumerable)sensorType.GetProperty("KinectSensors").GetValue(null);
            foreach (dynamic s in all)
            {
                if (s.Status.ToString() == "Connected") { _sensor = s; break; }
            }
            if (_sensor == null)
                throw new InvalidOperationException("Nenhum Kinect conectado. Confira o USB e a fonte do Kinect.");

            var formatType = asm.GetType("Microsoft.Kinect.DepthImageFormat");
            dynamic format = Enum.Parse(formatType, "Resolution640x480Fps30");
            _sensor.DepthStream.Enable(format);
            _sensor.Start();

            _running = true;
            _thread = new Thread(ReadLoop) { IsBackground = true, Name = "Kinect" };
            _thread.Start();
        }

        private void ReadLoop()
        {
            var raw = new short[Width * Height];
            while (_running)
            {
                try
                {
                    dynamic frame = _sensor.DepthStream.OpenNextFrame(100);
                    if (frame == null) continue;
                    using (frame)
                    {
                        frame.CopyPixelDataTo(raw);
                    }

                    var mm = new ushort[raw.Length];
                    for (int i = 0; i < raw.Length; i++)
                    {
                        // Os 3 bits mais baixos são o índice de jogador; o resto é a distância em mm
                        int d = (ushort)raw[i] >> 3;
                        mm[i] = d >= 400 && d <= 4000 ? (ushort)d : (ushort)0;
                    }
                    FrameReady?.Invoke(mm);
                }
                catch
                {
                    if (!_running) break;
                    Thread.Sleep(50);
                }
            }
        }

        public void Stop()
        {
            _running = false;
            _thread?.Join(500);
            _thread = null;
            if (_sensor != null)
            {
                try { _sensor.Stop(); } catch { }
                _sensor = null;
            }
        }

        public void Dispose() => Stop();
    }
}
