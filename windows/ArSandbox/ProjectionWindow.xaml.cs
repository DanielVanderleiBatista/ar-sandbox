using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace ArSandbox
{
    /// <summary>Janela sem borda em tela cheia no monitor do projetor.</summary>
    public partial class ProjectionWindow : Window
    {
        public WriteableBitmap Bitmap { get; }

        public ProjectionWindow(int width, int height, int screenIndex)
        {
            InitializeComponent();
            Bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            Tela.Source = Bitmap;

            var screens = Forms.Screen.AllScreens;
            var screen = screens[screenIndex >= 0 && screenIndex < screens.Length ? screenIndex : screens.Length - 1];
            var b = screen.Bounds;

            // Converte pixels físicos em unidades do WPF (considera escala do Windows)
            var source = PresentationSource.FromVisual(Application.Current.MainWindow);
            double sx = source?.CompositionTarget.TransformFromDevice.M11 ?? 1;
            double sy = source?.CompositionTarget.TransformFromDevice.M22 ?? 1;

            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = b.Left * sx;
            Top = b.Top * sy;
            Width = b.Width * sx;
            Height = b.Height * sy;
            Topmost = true;
        }

        public void Update(byte[] bgra)
        {
            Bitmap.WritePixels(new Int32Rect(0, 0, Bitmap.PixelWidth, Bitmap.PixelHeight), bgra, Bitmap.PixelWidth * 4, 0);
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) Close();
        }
    }
}
