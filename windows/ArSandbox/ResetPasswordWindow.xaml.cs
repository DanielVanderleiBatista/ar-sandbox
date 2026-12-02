using System.Windows;

namespace ArSandbox
{
    /// <summary>Troca a senha usando o código de recuperação. Depois gera um código novo.</summary>
    public partial class ResetPasswordWindow : Window
    {
        private readonly Settings _settings;

        public ResetPasswordWindow(Settings settings)
        {
            InitializeComponent();
            _settings = settings;
            UsuarioTxt.Text = "Usuário: " + settings.User;
            Codigo.Focus();
        }

        private void Salvar_Click(object sender, RoutedEventArgs e)
        {
            if (!_settings.HasRecovery)
            {
                Erro.Text = "Esta máquina ainda não tem código de recuperação. Peça ao técnico para redefinir o acesso.";
                return;
            }
            if (!_settings.CheckRecovery(Codigo.Text))
            {
                Erro.Text = "Código de recuperação incorreto.";
                return;
            }
            if (Nova.Password.Length < 4)
            {
                Erro.Text = "A nova senha precisa ter pelo menos 4 caracteres.";
                return;
            }
            if (Nova.Password != Repete.Password)
            {
                Erro.Text = "As duas senhas não são iguais.";
                return;
            }

            _settings.SetPassword(Nova.Password);
            string novoCodigo = _settings.NewRecoveryCode();   // o código usado deixa de valer
            _settings.Save();

            new RecoveryCodeWindow(novoCodigo) { Owner = this }.ShowDialog();
            DialogResult = true;
        }
    }
}
