using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ArSandbox.Depth;
using ArSandbox.Render;
using ArSandbox.Sim;
using Forms = System.Windows.Forms;

namespace ArSandbox
{
    public partial class MainWindow : Window
    {
        private const int ImgW = 640, ImgH = 480;

        private readonly Settings _settings;
        private readonly bool _loading = true;

        private IDepthSource _source;          // só no modo Kinect
        private SandSimulation _sim;           // só no modo Simulado
        private TerrainRenderer _renderer;
        private ProjectionWindow _projection;
        private WriteableBitmap _preview;
        private byte[] _buffer;
        private ushort[] _lastFrame;
        private readonly object _lock = new object();

        private SandTool _tool = SandTool.Elevar;
        private bool _mouseDown;
        private SandTool _dragTool;
        private Point? _hover;                 // posição na grade da simulação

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

            _loading = false;
            AtualizarTextos();
            AtualizarPaineis();

            // O simulador já começa rodando na prévia, sem precisar de projeção
            if (ModoSimulado) IniciarSimulacaoNaPrevia();
        }

        private bool ModoSimulado => Fonte.SelectedIndex != 1;

        private void AtualizarPaineis()
        {
            PainelSim.Visibility = ModoSimulado ? Visibility.Visible : Visibility.Collapsed;
            PainelKinect.Visibility = ModoSimulado ? Visibility.Collapsed : Visibility.Visible;
            Dica.Visibility = ModoSimulado ? Visibility.Visible : Visibility.Collapsed;

            if (!ModoSimulado && !KinectDepthSource.IsAvailable)
                Status.Text = "Driver do Kinect não instalado nesta máquina. Para usar o sensor, instale o Kinect for Windows Runtime 1.8.";
            else
                Status.Text = ModoSimulado ? "Molde a areia na prévia. Iniciar projeção leva a imagem para o projetor." : "";
        }

        private void Fonte_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loading) return;
            PararTudo();
            AtualizarPaineis();
            if (ModoSimulado) IniciarSimulacaoNaPrevia();
            else
            {
                Previa.Source = null;
                PreviaVazia.Visibility = Visibility.Visible;
            }
        }

        private void AtualizarTextos()
        {
            FundoTxt.Text = ((int)Fundo.Value).ToString();
            FaixaTxt.Text = ((int)Faixa.Value).ToString();
            AguaTxt.Text = ((int)Agua.Value) + "%";
            MaoTxt.Text = ((int)Mao.Value).ToString();
            ForcaTxt.Text = ((int)Forca.Value).ToString();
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
            if (_sim != null)
            {
                _sim.SeaLevel = _settings.WaterLevel;
                _sim.Erosion = Erosao.IsChecked == true;
            }
        }

        // ---------- Simulado ----------

        private void IniciarSimulacaoNaPrevia()
        {
            _sim = new SandSimulation { SeaLevel = _settings.WaterLevel, Erosion = Erosao.IsChecked == true };
            _renderer = NovoRenderer();
            PrepararPrevia();
            CompositionTarget.Rendering -= OnRendering;
            CompositionTarget.Rendering += OnRendering;
        }

        private void Ferramenta_Click(object sender, RoutedEventArgs e)
        {
            var b = (ToggleButton)sender;
            foreach (var t in new[] { TElevar, TCavar, TAlisar, TChuva }) t.IsChecked = t == b;
            _tool = b == TCavar ? SandTool.Cavar : b == TAlisar ? SandTool.Alisar : b == TChuva ? SandTool.Chuva : SandTool.Elevar;
        }

        private void Preset_Click(object sender, RoutedEventArgs e) => _sim?.Preset((string)((Button)sender).Content);
        private void Desfazer_Click(object sender, RoutedEventArgs e) => _sim?.Undo();
        private void Refazer_Click(object sender, RoutedEventArgs e) => _sim?.Redo();
        private void Drenar_Click(object sender, RoutedEventArgs e) => _sim?.Drain();

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (_sim == null || (Keyboard.Modifiers & ModifierKeys.Control) == 0 || e.Key != Key.Z) return;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) _sim.Redo(); else _sim.Undo();
            e.Handled = true;
        }

        private static Point ParaGrade(FrameworkElement el, MouseEventArgs e)
        {
            var p = e.GetPosition(el);
            double w = Math.Max(1, el.ActualWidth), h = Math.Max(1, el.ActualHeight);
            return new Point(p.X / w * SandSimulation.W, p.Y / h * SandSimulation.H);
        }

        private double Raio => Mao.Value / 4.0;

        private void Area_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_sim == null) return;
            var g = ParaGrade((FrameworkElement)sender, e);
            if (_tool == SandTool.Chuva) { _hover = g; return; }
            _mouseDown = true;
            _dragTool = e.ChangedButton == MouseButton.Right || (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? SandTool.Cavar : _tool;
            ((UIElement)sender).CaptureMouse();
            _sim.Snapshot();
            _sim.Brush(g.X, g.Y, _dragTool, Raio, Forca.Value);
            e.Handled = true;
        }

        private void Area_MouseMove(object sender, MouseEventArgs e)
        {
            if (_sim == null) return;
            var g = ParaGrade((FrameworkElement)sender, e);
            if (_tool == SandTool.Chuva) { _hover = g; return; }
            if (_mouseDown) _sim.Brush(g.X, g.Y, _dragTool, Raio, Forca.Value);
        }

        private void Area_MouseUp(object sender, MouseButtonEventArgs e)
        {
            _mouseDown = false;
            ((UIElement)sender).ReleaseMouseCapture();
        }

        private void Area_MouseLeave(object sender, MouseEventArgs e) => _hover = null;

        // ---------- Projeção ----------

        private TerrainRenderer NovoRenderer() => new TerrainRenderer(ImgW, ImgH)
        {
            FloorMm = _settings.FloorMm,
            RangeMm = _settings.RangeMm,
            WaterLevel = _settings.WaterLevel,
            ContourLines = _settings.ContourLines,
            Smoothing = _settings.Smoothing
        };

        private void PrepararPrevia()
        {
            _buffer = new byte[ImgW * ImgH * 4];
            _preview = new WriteableBitmap(ImgW, ImgH, 96, 96, PixelFormats.Bgra32, null);
            Previa.Source = _preview;
            PreviaVazia.Visibility = Visibility.Collapsed;
        }

        private void Iniciar_Click(object sender, RoutedEventArgs e)
        {
            _settings.Source = ModoSimulado ? "Simulado" : "Kinect";
            _settings.ProjectorScreen = Math.Max(0, MonitorBox.SelectedIndex);
            _settings.Save();

            try
            {
                if (!ModoSimulado)
                {
                    _source = new KinectDepthSource();
                    _renderer = NovoRenderer();
                    PrepararPrevia();
                    _source.FrameReady += OnFrame;
                    _source.Start();
                    CompositionTarget.Rendering -= OnRendering;
                    CompositionTarget.Rendering += OnRendering;
                }

                _projection = new ProjectionWindow(ImgW, ImgH, _settings.ProjectorScreen, this);
                _projection.Closed += (s2, e2) => { _projection = null; PararProjecao(); };
                if (ModoSimulado)
                {
                    _projection.FecharComCliqueDuplo = false;
                    _projection.Tela.MouseDown += Area_MouseDown;
                    _projection.Tela.MouseMove += Area_MouseMove;
                    _projection.Tela.MouseUp += Area_MouseUp;
                    _projection.Tela.MouseLeave += Area_MouseLeave;
                }
                _projection.Show();

                Iniciar.IsEnabled = false;
                Parar.IsEnabled = true;
                Status.Text = ModoSimulado
                    ? "Projetando o simulador. Dá para moldar na prévia ou na própria projeção."
                    : "Projetando (Kinect). Esc ou clique duplo na projeção também para.";
            }
            catch (Exception ex)
            {
                if (!ModoSimulado) PararTudo(); else PararProjecao();
                Status.Text = "Não foi possível iniciar: " + ex.Message;
            }
        }

        private void OnFrame(ushort[] frame)
        {
            lock (_lock) _lastFrame = frame;
        }

        private void OnRendering(object sender, EventArgs e)
        {
            if (_renderer == null) return;

            if (_sim != null)
            {
                if (_tool == SandTool.Chuva && _hover.HasValue) _sim.Rain(_hover.Value.X, _hover.Value.Y, Raio);
                for (int k = 0; k < 3; k++) _sim.Step();
                _renderer.SetFromSimulation(_sim.Height, _sim.Water, SandSimulation.W, SandSimulation.H);
            }
            else
            {
                ushort[] frame;
                lock (_lock) { frame = _lastFrame; _lastFrame = null; }
                if (frame == null) return;
                _renderer.PushDepth(frame);
            }

            _renderer.Render(_buffer);
            _preview.WritePixels(new Int32Rect(0, 0, ImgW, ImgH), _buffer, ImgW * 4, 0);
            _projection?.Update(_buffer);
        }

        private void Parar_Click(object sender, RoutedEventArgs e)
        {
            if (ModoSimulado) PararProjecao(); else PararTudo();
            Status.Text = "Projeção parada.";
        }

        private void PararProjecao()
        {
            var proj = _projection;
            _projection = null;
            if (proj != null && proj.IsLoaded) proj.Close();
            Iniciar.IsEnabled = true;
            Parar.IsEnabled = false;
        }

        /// <summary>Para sensor e simulação (troca de modo ou fechamento).</summary>
        private void PararTudo()
        {
            CompositionTarget.Rendering -= OnRendering;
            if (_source != null)
            {
                _source.FrameReady -= OnFrame;
                _source.Dispose();
                _source = null;
            }
            _sim = null;
            _renderer = null;
            PararProjecao();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            PararTudo();
            _settings.Save();
        }
    }
}
