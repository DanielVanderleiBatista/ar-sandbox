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

        public string Source = "Simulado";      // Simulado ou Kinect
        public int ProjectorScreen = 1;          // índice do monitor do projetor
        public int FloorMm = 1100;               // distância do Kinect até o fundo da caixa
        public int RangeMm = 200;                // altura útil de areia
        public double WaterLevel = 0.30;         // 0..1
        public bool ContourLines = true;
        public int Smoothing = 5;                // quadros usados na média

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
                "Source=" + Source,
                "ProjectorScreen=" + ProjectorScreen,
                "FloorMm=" + FloorMm,
                "RangeMm=" + RangeMm,
                "WaterLevel=" + WaterLevel.ToString(inv),
                "ContourLines=" + (ContourLines ? "true" : "false"),
                "Smoothing=" + Smoothing
            });
        }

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
