using System;
using System.Data;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using MySql.Data.MySqlClient;

namespace PurchasingUP.Core
{
    public static class DbHelper
    {
        public static MySqlConnection CreateConnection(
            string overrideDatabase = null,
            string overrideHost = null,
            int? overridePort = null,
            DbConnectionSettings customSettings = null,
            bool includeDatabase = true)
        {
            var connStr = AppConfigManager.BuildConnectionString(
                customSettings: customSettings,
                overrideDatabase: overrideDatabase,
                overrideHost: overrideHost,
                overridePort: overridePort,
                includeDatabase: includeDatabase);

            return new MySqlConnection(connStr);
        }

        public static DataTable Query(string sql, params MySqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                return Query(conn, null, sql, parameters);
            }
        }

        public static DataTable Query(MySqlConnection conn, MySqlTransaction tx, string sql, params MySqlParameter[] parameters)
        {
            using (var cmd = new MySqlCommand(sql, conn, tx))
            {
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                using (var adapter = new MySqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    adapter.Fill(dt);
                    return NormalisasiTabelUntukGrid(dt);
                }
            }
        }

        public static int Execute(string sql, params MySqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                return Execute(conn, null, sql, parameters);
            }
        }

        public static int Execute(MySqlConnection conn, MySqlTransaction tx, string sql, params MySqlParameter[] parameters)
        {
            using (var cmd = new MySqlCommand(sql, conn, tx))
            {
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                return cmd.ExecuteNonQuery();
            }
        }

        public static object ExecuteScalar(string sql, params MySqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                return ExecuteScalar(conn, null, sql, parameters);
            }
        }

        public static object ExecuteScalar(MySqlConnection conn, MySqlTransaction tx, string sql, params MySqlParameter[] parameters)
        {
            using (var cmd = new MySqlCommand(sql, conn, tx))
            {
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                return cmd.ExecuteScalar();
            }
        }

        public static bool TestConnection(
            out string serverVersion,
            out string errorMessage,
            DbConnectionSettings customSettings = null,
            string overrideDatabase = null,
            string overrideHost = null,
            int? overridePort = null,
            bool includeDatabase = true)
        {
            serverVersion = string.Empty;
            errorMessage = string.Empty;

            try
            {
                using (var conn = CreateConnection(overrideDatabase, overrideHost, overridePort, customSettings, includeDatabase))
                {
                    conn.Open();
                    serverVersion = conn.ServerVersion;
                    return true;
                }
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Menjalankan skrip DDL 001_init_purchasing.sql ke database tujuan yang diisi user
        /// (default `purchasing`, atau nama DB lain seperti `gudang` bila dipilih),
        /// serta memastikan akun SUPERADMIN bawaan tersedia bila pur_user masih kosong.
        /// </summary>
        public static bool InitializePurchasingDatabase(
            DbConnectionSettings customSettings,
            out string resultMessage)
        {
            try
            {
                string targetDb = string.IsNullOrWhiteSpace(customSettings?.Database)
                    ? AppConfigManager.Current.Database
                    : customSettings.Database.Trim();

                if (string.IsNullOrWhiteSpace(targetDb))
                    targetDb = "purchasing";

                if (!Regex.IsMatch(targetDb, @"^[a-zA-Z0-9_]+$"))
                {
                    resultMessage = "Nama database hanya boleh berisi huruf, angka, dan garis bawah (_).";
                    return false;
                }

                var sqlPath = ResolveInitSqlPath();
                if (string.IsNullOrEmpty(sqlPath) || !File.Exists(sqlPath))
                {
                    resultMessage = "File skrip Database\\001_init_purchasing.sql tidak ditemukan.";
                    return false;
                }

                var rawSql = File.ReadAllText(sqlPath, Encoding.UTF8);

                // Hapus CREATE DATABASE / USE hardcoded dari skrip agar mengikuti Nama Database Pusat yang dipilih user
                var tablesSql = Regex.Replace(
                    rawSql,
                    @"CREATE\s+DATABASE\s+IF\s+NOT\s+EXISTS\s+`?purchasing`?[^;]*;",
                    string.Empty,
                    RegexOptions.IgnoreCase | RegexOptions.Singleline);

                tablesSql = Regex.Replace(
                    tablesSql,
                    @"USE\s+`?purchasing`?\s*;",
                    string.Empty,
                    RegexOptions.IgnoreCase);

                using (var conn = CreateConnection(customSettings: customSettings, includeDatabase: false))
                {
                    conn.Open();

                    // Pastikan database tujuan tersedia; jika user DB tidak punya hak CREATE DATABASE,
                    // tetap lanjut asalkan database tujuan sudah ada di server.
                    try
                    {
                        Execute(conn, null,
                            $"CREATE DATABASE IF NOT EXISTS `{targetDb}` DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;");
                    }
                    catch
                    {
                        // Akan tervalidasi pada langkah ChangeDatabase di bawah
                    }

                    conn.ChangeDatabase(targetDb);

                    var script = new MySqlScript(conn, tablesSql);
                    int executedCount = script.Execute();

                    EnsureDefaultAdminUser(conn, targetDb);

                    resultMessage = $"Inisialisasi database `{targetDb}` berhasil ({executedCount} perintah SQL dijalankan).\n" +
                                    "Jika belum ada user, akun default telah dibuat: username `admin`, password `admin123`.";
                    return true;
                }
            }
            catch (Exception ex)
            {
                resultMessage = "Gagal menginisialisasi database: " + ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Memastikan minimal 1 user SUPERADMIN ada saat aplikasi pertama kali dijalankan.
        /// </summary>
        public static void EnsureDefaultAdminUser(MySqlConnection existingConn = null, string dbName = null)
        {
            bool disposeLocal = existingConn == null;
            var conn = existingConn ?? CreateConnection(overrideDatabase: dbName);

            try
            {
                if (conn.State != ConnectionState.Open)
                    conn.Open();

                string targetDb = string.IsNullOrWhiteSpace(dbName) ? AppConfigManager.Current.Database : dbName.Trim();
                string countSql = $"SELECT COUNT(*) FROM `{targetDb}`.`pur_user`;";
                var total = Convert.ToInt32(ExecuteScalar(conn, null, countSql));

                if (total == 0)
                {
                    string defaultHash = PasswordHelper.HashPassword("admin123");
                    string insertSql = $@"
                        INSERT INTO `{targetDb}`.`pur_user`
                            (username, password_hash, nama_lengkap, role, akses_gudang, aktif)
                        VALUES
                            (@username, @hash, @nama, 'SUPERADMIN', 'ALL', 1);";

                    Execute(conn, null, insertSql,
                        new MySqlParameter("@username", "admin"),
                        new MySqlParameter("@hash", defaultHash),
                        new MySqlParameter("@nama", "Administrator Purchasing"));
                }
            }
            finally
            {
                if (disposeLocal)
                    conn.Dispose();
            }
        }

        private static string ResolveInitSqlPath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, "Database", "001_init_purchasing.sql"),
                Path.Combine(baseDir, "..", "..", "Database", "001_init_purchasing.sql"),
                Path.Combine(Directory.GetCurrentDirectory(), "Database", "001_init_purchasing.sql")
            };

            foreach (var path in candidates)
            {
                var full = Path.GetFullPath(path);
                if (File.Exists(full)) return full;
            }

            return null;
        }

        /// <summary>
        /// Mengonversi kolom bertipe byte[] (sering muncul dari CONCAT / GROUP_CONCAT di MariaDB 10.1.38)
        /// menjadi string UTF-8 agar DataGridView tidak error saat merender nilai.
        /// </summary>
        public static DataTable NormalisasiTabelUntukGrid(DataTable source)
        {
            if (source == null) return null;

            bool hasByteArrayCol = false;
            foreach (DataColumn col in source.Columns)
            {
                if (col.DataType == typeof(byte[]))
                {
                    hasByteArrayCol = true;
                    break;
                }
            }

            if (!hasByteArrayCol) return source;

            var normalized = new DataTable(source.TableName);
            foreach (DataColumn col in source.Columns)
            {
                var targetType = col.DataType == typeof(byte[]) ? typeof(string) : col.DataType;
                normalized.Columns.Add(col.ColumnName, targetType);
            }

            foreach (DataRow row in source.Rows)
            {
                var newRow = normalized.NewRow();
                for (int i = 0; i < source.Columns.Count; i++)
                {
                    var val = row[i];
                    if (val == DBNull.Value || val == null)
                    {
                        newRow[i] = DBNull.Value;
                    }
                    else if (source.Columns[i].DataType == typeof(byte[]) && val is byte[] bytes)
                    {
                        newRow[i] = Encoding.UTF8.GetString(bytes);
                    }
                    else
                    {
                        newRow[i] = val;
                    }
                }
                normalized.Rows.Add(newRow);
            }

            return normalized;
        }

        /// <summary>
        /// Melindungi filter DataView.RowFilter dari karakter khusus seperti %, *, [, ], dan '.
        /// </summary>
        public static string EscapeRowFilterLike(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return string.Empty;

            var sb = new StringBuilder(keyword.Length * 2);
            foreach (char c in keyword)
            {
                switch (c)
                {
                    case '[':
                    case ']':
                    case '*':
                    case '%':
                        sb.Append('[').Append(c).Append(']');
                        break;
                    case '\'':
                        sb.Append("''");
                        break;
                    default:
                        sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
