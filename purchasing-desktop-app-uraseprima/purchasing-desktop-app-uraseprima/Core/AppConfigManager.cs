using System;
using System.Configuration;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using MySql.Data.MySqlClient;

namespace PurchasingUP.Core
{
    public class DbConnectionSettings
    {
        public string Server { get; set; } = "192.104.30.224";
        public int Port { get; set; } = 3306;
        public string Database { get; set; } = "purchasing";
        public string Username { get; set; } = "root";
        public string Password { get; set; } = string.Empty;
    }

    public static class AppConfigManager
    {
        private static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "PurchasingUP");

        private static readonly string ConfigFilePath = Path.Combine(ConfigDir, "db_config.xml");

        private static DbConnectionSettings _current;

        public static DbConnectionSettings Current
        {
            get
            {
                if (_current == null)
                {
                    _current = Load();
                }
                return _current;
            }
        }

        public static DbConnectionSettings Load()
        {
            var settings = LoadDefaultsFromAppConfig();

            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    var doc = XDocument.Load(ConfigFilePath);
                    var root = doc.Root;
                    if (root != null)
                    {
                        settings.Server = (string)root.Element("Server") ?? settings.Server;
                        if (int.TryParse((string)root.Element("Port"), out int port) && port > 0)
                            settings.Port = port;
                        settings.Database = (string)root.Element("Database") ?? settings.Database;
                        settings.Username = (string)root.Element("Username") ?? settings.Username;

                        var encPwd = (string)root.Element("PasswordProtected");
                        if (!string.IsNullOrEmpty(encPwd))
                        {
                            settings.Password = UnprotectString(encPwd);
                        }
                        else if (root.Element("Password") != null)
                        {
                            settings.Password = (string)root.Element("Password") ?? string.Empty;
                        }
                    }
                }
            }
            catch
            {
                // Fallback ke default App.config bila file lokal korup
            }

            _current = settings;
            return settings;
        }

        public static void Save(DbConnectionSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            if (!Directory.Exists(ConfigDir))
                Directory.CreateDirectory(ConfigDir);

            var doc = new XDocument(
                new XElement("DbConfig",
                    new XElement("Server", settings.Server?.Trim() ?? "192.104.30.224"),
                    new XElement("Port", settings.Port > 0 ? settings.Port : 3306),
                    new XElement("Database", settings.Database?.Trim() ?? "purchasing"),
                    new XElement("Username", settings.Username?.Trim() ?? "root"),
                    new XElement("PasswordProtected", ProtectString(settings.Password ?? string.Empty))
                ));

            doc.Save(ConfigFilePath);
            _current = settings;
        }

        public static string BuildConnectionString(
            DbConnectionSettings customSettings = null,
            string overrideDatabase = null,
            string overrideHost = null,
            int? overridePort = null,
            bool includeDatabase = true)
        {
            var cfg = customSettings ?? Current;
            var builder = new MySqlConnectionStringBuilder
            {
                Server = string.IsNullOrWhiteSpace(overrideHost) ? cfg.Server : overrideHost.Trim(),
                Port = (uint)(overridePort.HasValue && overridePort.Value > 0 ? overridePort.Value : cfg.Port),
                UserID = cfg.Username,
                Password = cfg.Password ?? string.Empty,
                SslMode = MySqlSslMode.Disabled,
                AllowUserVariables = true,
                ConvertZeroDateTime = true,
                CharacterSet = "utf8mb4",
                ConnectionTimeout = 10,
                DefaultCommandTimeout = 30
            };

            if (includeDatabase)
            {
                var db = string.IsNullOrWhiteSpace(overrideDatabase) ? cfg.Database : overrideDatabase.Trim();
                if (!string.IsNullOrWhiteSpace(db))
                    builder.Database = db;
            }

            return builder.ConnectionString;
        }

        private static DbConnectionSettings LoadDefaultsFromAppConfig()
        {
            var settings = new DbConnectionSettings();
            try
            {
                var srv = ConfigurationManager.AppSettings["DbServer"];
                var portStr = ConfigurationManager.AppSettings["DbPort"];
                var db = ConfigurationManager.AppSettings["DbName"];
                var uid = ConfigurationManager.AppSettings["DbUser"];
                var pwd = ConfigurationManager.AppSettings["DbPassword"];

                if (!string.IsNullOrWhiteSpace(srv)) settings.Server = srv.Trim();
                if (int.TryParse(portStr, out int p) && p > 0) settings.Port = p;
                if (!string.IsNullOrWhiteSpace(db)) settings.Database = db.Trim();
                if (!string.IsNullOrWhiteSpace(uid)) settings.Username = uid.Trim();
                if (pwd != null) settings.Password = pwd;
            }
            catch
            {
                // Gunakan nilai default bawaan
            }
            return settings;
        }

        private static string ProtectString(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return string.Empty;
            var bytes = Encoding.UTF8.GetBytes(plain);
            var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(protectedBytes);
        }

        private static string UnprotectString(string protectedBase64)
        {
            try
            {
                var protectedBytes = Convert.FromBase64String(protectedBase64);
                var bytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
