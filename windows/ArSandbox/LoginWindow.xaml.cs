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
            Usuario.Focus();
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
                _settings.Save();
            }
            else if (!_settings.CheckUser(user, pass))
            {
                Erro.Text = "Usuário ou senha incorretos.";
                Senha.Clear();
                return;
            }

            var main = new MainWindow(_settings, user);
            Application.Current.MainWindow = main;
            main.Show();
            Close();
        }
    }
}
