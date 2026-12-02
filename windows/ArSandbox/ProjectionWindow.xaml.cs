using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace ArSandbox
{
    /// <summary>Janela sem borda em tela cheia no monitor do projetor.</summary>
    public partial class ProjectionWindow : Window
    {
        public WriteableBitmap Bitmap { get; }

        public ProjectionWindow(int width, int height, int screenIndex, Window owner)
        {
            InitializeComponent();
            Bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            Tela.Source = Bitmap;

            var screens = Forms.Screen.AllScreens;
            var screen = screens[screenIndex >= 0 && screenIndex < screens.Length ? screenIndex : screens.Length - 1];
            var b = screen.Bounds;

            // Converte pixels físicos em unidades do WPF (considera escala do Windows)
            var source = PresentationSource.FromVisual(owner);
            double sx = source?.CompositionTarget.TransformFromDevice.M11 ?? 1;
            double sy = source?.CompositionTarget.TransformFromDevice.M22 ?? 1;

            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = b.Left * sx;
            Top = b.Top * sy;
            Width = b.Width * sx;
            Height = b.Height * sy;

            // No mesmo monitor do painel: não fica "sempre por cima" e aparece na barra de tarefas,
            // assim Alt+Tab volta para o painel. Em monitor separado (projetor): fica por cima.
            var ownerScreen = Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(owner).Handle);
            bool sameScreen = ownerScreen.DeviceName == screen.DeviceName;
            Topmost = !sameScreen;
            ShowInTaskbar = sameScreen;

            // Aviso some depois de 4 segundos
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            t.Tick += (s, e) => { Aviso.Visibility = Visibility.Collapsed; t.Stop(); };
            t.Start();
        }

        public void Update(byte[] bgra)
        {
            Bitmap.WritePixels(new Int32Rect(0, 0, Bitmap.PixelWidth, Bitmap.PixelHeight), bgra, Bitmap.PixelWidth * 4, 0);
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Activate();
            Focus();
            Keyboard.Focus(this);
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { e.Handled = true; Close(); }
        }

        /// <summary>No simulador o clique é usado para moldar, então o clique duplo não fecha.</summary>
        public bool FecharComCliqueDuplo { get; set; } = true;

        private void Window_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (FecharComCliqueDuplo) Close();
        }
    }
}
