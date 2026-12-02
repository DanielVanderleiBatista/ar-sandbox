using System.Windows;
using System.Windows.Input;

namespace ArSandbox
{
    /// <summary>
    /// Login local. No primeiro acesso, o usuário e a senha digitados viram o acesso de administrador
    /// (a senha é guardada só como hash, em %AppData%\ArSandbox).
    /// </summary>
    public partial class LoginWindow : Window
    {
        private readonly Settings _settings = Settings.Load();

        public LoginWindow()
        {
            InitializeComponent();
            Dica.Text = _settings.HasUser
                ? "Entre com o usuário cadastrado nesta máquina."
                : "Primeiro acesso: o usuário e a senha que você digitar agora viram o acesso desta máquina.";
            Esqueci.Visibility = _settings.HasUser ? Visibility.Visible : Visibility.Collapsed;
            if (_settings.HasUser) Usuario.Text = _settings.User;
            Usuario.Focus();
        }

        private void Esqueci_Click(object sender, RoutedEventArgs e)
        {
            var w = new ResetPasswordWindow(_settings) { Owner = this };
            if (w.ShowDialog() == true)
            {
                Erro.Text = "";
                Senha.Clear();
                Dica.Text = "Senha trocada. Entre com a nova senha.";
                Senha.Focus();
            }
        }

        private void Senha_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Entrar_Click(sender, e);
        }

        private void Entrar_Click(object sender, RoutedEventArgs e)
        {
            string user = Usuario.Text.Trim();
            string pass = Senha.Password;

            if (user.Length == 0 || pass.Length < 4)
            {
                Erro.Text = "Informe o usuário e uma senha com pelo menos 4 caracteres.";
                return;
            }

            if (!_settings.HasUser)
            {
                _settings.SetUser(user, pass);
                string code = _settings.NewRecoveryCode();
                _settings.Save();
                new RecoveryCodeWindow(code) { Owner = this }.ShowDialog();
            }
            else if (!_settings.CheckUser(user, pass))
            {
                Erro.Text = "Usuário ou senha incorretos.";
                Senha.Clear();
                return;
            }

            // Quem criou o login numa versão antiga ganha o código agora
            if (!_settings.HasRecovery)
            {
                string code = _settings.NewRecoveryCode();
                _settings.Save();
                new RecoveryCodeWindow(code) { Owner = this }.ShowDialog();
            }

            var main = new MainWindow(_settings, user);
            Application.Current.MainWindow = main;
            main.Show();
            Close();
        }
    }
}
