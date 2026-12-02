using System;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ArSandbox.Depth;
using ArSandbox.Render;
using Forms = System.Windows.Forms;

namespace ArSandbox
{
    public partial class MainWindow : Window
    {
        private readonly Settings _settings;
        private readonly bool _loading = true;

        private IDepthSource _source;
        private TerrainRenderer _renderer;
        private ProjectionWindow _projection;
        private WriteableBitmap _preview;
        private byte[] _buffer;
        private ushort[] _lastFrame;
        private readonly object _lock = new object();

        public MainWindow(Settings settings, string user)
        {
            InitializeComponent();
            _settings = settings;
            Ola.Text = "Olá, " + user;

            Fonte.SelectedIndex = settings.Source == "Kinect" ? 1 : 0;
            var screens = Forms.Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
                MonitorBox.Items.Add($"Monitor {i + 1}{(screens[i].Primary ? " (principal)" : "")}, {screens[i].Bounds.Width}x{screens[i].Bounds.Height}");
            MonitorBox.SelectedIndex = Math.Min(settings.ProjectorScreen, screens.Length - 1);

            Fundo.Value = settings.FloorMm;
            Faixa.Value = settings.RangeMm;
            Agua.Value = Math.Round(settings.WaterLevel * 100);
            Curvas.IsChecked = settings.ContourLines;

            if (!KinectDepthSource.IsAvailable)
                Status.Text = "Driver do Kinect não instalado nesta máquina. O modo Simulado funciona normalmente. Para usar o sensor, instale o Kinect for Windows Runtime 1.8.";

            _loading = false;
            AtualizarTextos();
        }

        private void AtualizarTextos()
        {
            FundoTxt.Text = ((int)Fundo.Value).ToString();
            FaixaTxt.Text = ((int)Faixa.Value).ToString();
            AguaTxt.Text = ((int)Agua.Value) + "%";
        }

        private void Ajuste_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            AtualizarTextos();
            _settings.FloorMm = (int)Fundo.Value;
            _settings.RangeMm = (int)Faixa.Value;
            _settings.WaterLevel = Agua.Value / 100.0;
            _settings.ContourLines = Curvas.IsChecked == true;

            if (_renderer != null)
            {
                _renderer.FloorMm = _settings.FloorMm;
                _renderer.RangeMm = _settings.RangeMm;
                _renderer.WaterLevel = _settings.WaterLevel;
                _renderer.ContourLines = _settings.ContourLines;
            }
        }

        private void Iniciar_Click(object sender, RoutedEventArgs e)
        {
            _settings.Source = Fonte.SelectedIndex == 1 ? "Kinect" : "Simulado";
            _settings.ProjectorScreen = Math.Max(0, MonitorBox.SelectedIndex);
            _settings.Save();

            try
            {
                _source = _settings.Source == "Kinect"
                    ? (IDepthSource)new KinectDepthSource()
                    : new SimulatedDepthSource(_settings.FloorMm, _settings.RangeMm);

                _renderer = new TerrainRenderer(_source.Width, _source.Height)
                {
                    FloorMm = _settings.FloorMm,
                    RangeMm = _settings.RangeMm,
                    WaterLevel = _settings.WaterLevel,
                    ContourLines = _settings.ContourLines,
                    Smoothing = _settings.Smoothing
                };
                _buffer = new byte[_source.Width * _source.Height * 4];
                _preview = new WriteableBitmap(_source.Width, _source.Height, 96, 96, PixelFormats.Bgra32, null);
                Previa.Source = _preview;
                PreviaVazia.Visibility = Visibility.Collapsed;

                _projection = new ProjectionWindow(_source.Width, _source.Height, _settings.ProjectorScreen, this);
                _projection.Closed += (s2, e2) => { _projection = null; Parar_Click(this, null); };
                _projection.Show();

                _source.FrameReady += OnFrame;
                _source.Start();
                CompositionTarget.Rendering += OnRendering;

                Iniciar.IsEnabled = false;
                Parar.IsEnabled = true;
                Status.Text = $"Projetando ({_source.Name}). Esc na tela do projetor também para.";
            }
            catch (Exception ex)
            {
                Status.Text = "Não foi possível iniciar: " + ex.Message;
                Parar_Click(this, null);
            }
        }

        private void OnFrame(ushort[] frame)
        {
            lock (_lock) _lastFrame = frame;
        }

        private void OnRendering(object sender, EventArgs e)
        {
            ushort[] frame;
            lock (_lock) { frame = _lastFrame; _lastFrame = null; }
            if (frame == null || _renderer == null) return;

            _renderer.PushDepth(frame);
            _renderer.Render(_buffer);
            var rect = new Int32Rect(0, 0, _renderer.Width, _renderer.Height);
            _preview.WritePixels(rect, _buffer, _renderer.Width * 4, 0);
            _projection?.Update(_buffer);
        }

        private void Parar_Click(object sender, RoutedEventArgs e)
        {
            CompositionTarget.Rendering -= OnRendering;
            if (_source != null)
            {
                _source.FrameReady -= OnFrame;
                _source.Dispose();
                _source = null;
            }
            var proj = _projection;
            _projection = null;
            if (proj != null && proj.IsLoaded) proj.Close();

            Iniciar.IsEnabled = true;
            Parar.IsEnabled = false;
            if (e != null) Status.Text = "Projeção parada.";
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Parar_Click(this, null);
            _settings.Save();
        }
    }
}
