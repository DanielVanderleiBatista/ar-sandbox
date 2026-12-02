using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ArSandbox
{
    /// <summary>
    /// Configurações salvas em %AppData%\ArSandbox\config.ini (formato chave=valor).
    /// </summary>
    public class Settings
    {
        public string User = "";
        public string PasswordSalt = "";
        public string PasswordHash = "";
        public string RecoverySalt = "";
        public string RecoveryHash = "";

        public string Source = "Simulado";      // Simulado ou Kinect
        public int ProjectorScreen = 1;          // índice do monitor do projetor
        public int FloorMm = 1100;               // distância do Kinect até o fundo da caixa
        public int RangeMm = 200;                // altura útil de areia
        public double WaterLevel = 0.30;         // 0..1
        public bool ContourLines = true;
        public int Smoothing = 5;                // quadros usados na média

        public bool HasRecovery => RecoveryHash.Length > 0;

        public bool HasUser => User.Length > 0 && PasswordHash.Length > 0;

        private static string Folder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ArSandbox");

        private static string FilePath => Path.Combine(Folder, "config.ini");

        public static Settings Load()
        {
            var s = new Settings();
            if (!File.Exists(FilePath)) return s;

            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in File.ReadAllLines(FilePath))
            {
                int eq = line.IndexOf('=');
                if (eq > 0) map[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }

            string Get(string k, string d) => map.TryGetValue(k, out var v) ? v : d;
            var inv = CultureInfo.InvariantCulture;

            s.User = Get("User", "");
            s.PasswordSalt = Get("PasswordSalt", "");
            s.PasswordHash = Get("PasswordHash", "");
            s.RecoverySalt = Get("RecoverySalt", "");
            s.RecoveryHash = Get("RecoveryHash", "");
            s.Source = Get("Source", s.Source);
            int.TryParse(Get("ProjectorScreen", "1"), out s.ProjectorScreen);
            int.TryParse(Get("FloorMm", "1100"), out s.FloorMm);
            int.TryParse(Get("RangeMm", "200"), out s.RangeMm);
            double.TryParse(Get("WaterLevel", "0.3"), NumberStyles.Float, inv, out s.WaterLevel);
            s.ContourLines = Get("ContourLines", "true") == "true";
            int.TryParse(Get("Smoothing", "5"), out s.Smoothing);
            return s;
        }

        public void Save()
        {
            Directory.CreateDirectory(Folder);
            var inv = CultureInfo.InvariantCulture;
            File.WriteAllLines(FilePath, new[]
            {
                "User=" + User,
                "PasswordSalt=" + PasswordSalt,
                "PasswordHash=" + PasswordHash,
                "RecoverySalt=" + RecoverySalt,
                "RecoveryHash=" + RecoveryHash,
                "Source=" + Source,
                "ProjectorScreen=" + ProjectorScreen,
                "FloorMm=" + FloorMm,
                "RangeMm=" + RangeMm,
                "WaterLevel=" + WaterLevel.ToString(inv),
                "ContourLines=" + (ContourLines ? "true" : "false"),
                "Smoothing=" + Smoothing
            });
        }

        /// <summary>Troca só a senha, mantendo o usuário.</summary>
        public void SetPassword(string password) => SetUser(User, password);

        /// <summary>Gera um código de recuperação novo (ex.: K7QM-4R2X), guarda só o hash e devolve o código para mostrar uma vez.</summary>
        public string NewRecoveryCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // sem 0/O e 1/I para não confundir
            var bytes = new byte[8];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            var sb = new StringBuilder();
            for (int i = 0; i < 8; i++)
            {
                if (i == 4) sb.Append('-');
                sb.Append(chars[bytes[i] % chars.Length]);
            }
            string code = sb.ToString();

            var salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            RecoverySalt = Convert.ToBase64String(salt);
            RecoveryHash = Hash(Normalize(code), salt);
            return code;
        }

        public bool CheckRecovery(string code)
        {
            if (!HasRecovery) return false;
            return Hash(Normalize(code), Convert.FromBase64String(RecoverySalt)) == RecoveryHash;
        }

        private static string Normalize(string code) =>
            (code ?? "").Replace("-", "").Replace(" ", "").Trim().ToUpperInvariant();

        public void SetUser(string user, string password)
        {
            var salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            User = user;
            PasswordSalt = Convert.ToBase64String(salt);
            PasswordHash = Hash(password, salt);
        }

        public bool CheckUser(string user, string password)
        {
            if (!string.Equals(user, User, StringComparison.OrdinalIgnoreCase)) return false;
            return Hash(password, Convert.FromBase64String(PasswordSalt)) == PasswordHash;
        }

        private static string Hash(string password, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(password), salt, 100000))
                return Convert.ToBase64String(kdf.GetBytes(32));
        }
    }
}
