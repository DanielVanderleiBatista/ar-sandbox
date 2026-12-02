using System.Windows;

namespace ArSandbox
{
    /// <summary>Mostra o código de recuperação uma única vez.</summary>
    public partial class RecoveryCodeWindow : Window
    {
        public RecoveryCodeWindow(string code)
        {
            InitializeComponent();
            Codigo.Text = code;
        }

        private void Copiar_Click(object sender, RoutedEventArgs e)
        {
            try { Clipboard.SetText(Codigo.Text); } catch { }
        }

        private void Anotei_Changed(object sender, RoutedEventArgs e)
        {
            Continuar.IsEnabled = Anotei.IsChecked == true;
        }

        private void Continuar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}
