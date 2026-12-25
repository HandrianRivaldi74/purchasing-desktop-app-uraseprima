using System;
using System.Data;
using MySql.Data.MySqlClient;
using PurchasingUP.Core;
using PurchasingUP.Models;

namespace PurchasingUP.Repositories
{
    public class UserRepository
    {
        public UserModel Authenticate(string username, string plainPassword, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(plainPassword))
            {
                errorMessage = "Username dan password wajib diisi.";
                return null;
            }

            const string sql = @"
                SELECT id_user, username, password_hash, nama_lengkap, role, akses_gudang, aktif, created_at, updated_at
                FROM pur_user
                WHERE username = @username
                LIMIT 1;";

            var dt = DbHelper.Query(sql, new MySqlParameter("@username", username.Trim()));
            if (dt.Rows.Count == 0)
            {
                errorMessage = "Username atau password tidak sesuai.";
                return null;
            }

            var row = dt.Rows[0];
            bool aktif = Convert.ToInt32(row["aktif"]) == 1;
            if (!aktif)
            {
                errorMessage = "Akun ini sedang dinonaktifkan. Hubungi Supervisor atau Superadmin.";
                return null;
            }

            string storedHash = row["password_hash"]?.ToString() ?? string.Empty;
            if (!PasswordHelper.VerifyPassword(plainPassword, storedHash))
            {
                errorMessage = "Username atau password tidak sesuai.";
                return null;
            }

            return MapRow(row);
        }

        public DataTable GetAllDataTable()
        {
            const string sql = @"
                SELECT id_user, username, nama_lengkap, role, akses_gudang,
                       CASE WHEN aktif = 1 THEN 'AKTIF' ELSE 'NONAKTIF' END AS status_label,
                       aktif, created_at, updated_at
                FROM pur_user
                ORDER BY aktif DESC, role ASC, username ASC;";

            return DbHelper.Query(sql);
        }

        public UserModel GetById(int idUser)
        {
            const string sql = @"
                SELECT id_user, username, password_hash, nama_lengkap, role, akses_gudang, aktif, created_at, updated_at
                FROM pur_user
                WHERE id_user = @id
                LIMIT 1;";

            var dt = DbHelper.Query(sql, new MySqlParameter("@id", idUser));
            return dt.Rows.Count > 0 ? MapRow(dt.Rows[0]) : null;
        }

        public bool UsernameExists(string username, int? excludeId = null)
        {
            string sql = "SELECT COUNT(*) FROM pur_user WHERE username = @u" +
                         (excludeId.HasValue ? " AND id_user <> @id" : "") + ";";

            var count = Convert.ToInt32(DbHelper.ExecuteScalar(sql,
                new MySqlParameter("@u", username.Trim()),
                new MySqlParameter("@id", excludeId ?? 0)));

            return count > 0;
        }

        public int Save(UserModel user, string newPlainPassword = null)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));

            if (user.IdUser == 0)
            {
                if (string.IsNullOrWhiteSpace(newPlainPassword))
                    throw new InvalidOperationException("Password wajib diisi untuk user baru.");

                string hash = PasswordHelper.HashPassword(newPlainPassword);
                const string insertSql = @"
                    INSERT INTO pur_user (username, password_hash, nama_lengkap, role, akses_gudang, aktif)
                    VALUES (@username, @hash, @nama, @role, @akses, @aktif);
                    SELECT LAST_INSERT_ID();";

                int newId = Convert.ToInt32(DbHelper.ExecuteScalar(insertSql,
                    new MySqlParameter("@username", user.Username.Trim()),
                    new MySqlParameter("@hash", hash),
                    new MySqlParameter("@nama", user.NamaLengkap.Trim()),
                    new MySqlParameter("@role", user.Role),
                    new MySqlParameter("@akses", string.IsNullOrWhiteSpace(user.AksesGudang) ? "ALL" : user.AksesGudang.Trim()),
                    new MySqlParameter("@aktif", user.Aktif ? 1 : 0)));

                AuditService.Log("TAMBAH_USER", null, user.Username.Trim(),
                    $"Tambah user `{user.Username}` ({user.NamaLengkap}), Role: {user.Role}, Akses: {user.AksesGudang}");
                return newId;
            }
            else
            {
                string updateSql;
                if (!string.IsNullOrEmpty(newPlainPassword))
                {
                    string hash = PasswordHelper.HashPassword(newPlainPassword);
                    updateSql = @"
                        UPDATE pur_user
                        SET username = @username,
                            password_hash = @hash,
                            nama_lengkap = @nama,
                            role = @role,
                            akses_gudang = @akses,
                            aktif = @aktif,
                            updated_at = NOW()
                        WHERE id_user = @id;";

                    DbHelper.Execute(updateSql,
                        new MySqlParameter("@username", user.Username.Trim()),
                        new MySqlParameter("@hash", hash),
                        new MySqlParameter("@nama", user.NamaLengkap.Trim()),
                        new MySqlParameter("@role", user.Role),
                        new MySqlParameter("@akses", string.IsNullOrWhiteSpace(user.AksesGudang) ? "ALL" : user.AksesGudang.Trim()),
                        new MySqlParameter("@aktif", user.Aktif ? 1 : 0),
                        new MySqlParameter("@id", user.IdUser));

                    AuditService.Log("UBAH_USER_PASSWORD", null, user.Username.Trim(),
                        $"Update user & reset password `{user.Username}`, Role: {user.Role}, Akses: {user.AksesGudang}, Aktif: {user.Aktif}");
                }
                else
                {
                    updateSql = @"
                        UPDATE pur_user
                        SET username = @username,
                            nama_lengkap = @nama,
                            role = @role,
                            akses_gudang = @akses,
                            aktif = @aktif,
                            updated_at = NOW()
                        WHERE id_user = @id;";

                    DbHelper.Execute(updateSql,
                        new MySqlParameter("@username", user.Username.Trim()),
                        new MySqlParameter("@nama", user.NamaLengkap.Trim()),
                        new MySqlParameter("@role", user.Role),
                        new MySqlParameter("@akses", string.IsNullOrWhiteSpace(user.AksesGudang) ? "ALL" : user.AksesGudang.Trim()),
                        new MySqlParameter("@aktif", user.Aktif ? 1 : 0),
                        new MySqlParameter("@id", user.IdUser));

                    AuditService.Log("UBAH_USER", null, user.Username.Trim(),
                        $"Update user `{user.Username}`, Role: {user.Role}, Akses: {user.AksesGudang}, Aktif: {user.Aktif}");
                }

                return user.IdUser;
            }
        }

        private static UserModel MapRow(DataRow row)
        {
            return new UserModel
            {
                IdUser = Convert.ToInt32(row["id_user"]),
                Username = row["username"]?.ToString(),
                PasswordHash = row.Table.Columns.Contains("password_hash") ? row["password_hash"]?.ToString() : null,
                NamaLengkap = row["nama_lengkap"]?.ToString(),
                Role = row["role"]?.ToString() ?? "PURCHASING",
                AksesGudang = row["akses_gudang"]?.ToString() ?? "ALL",
                Aktif = Convert.ToInt32(row["aktif"]) == 1,
                CreatedAt = row["created_at"] != DBNull.Value ? Convert.ToDateTime(row["created_at"]) : DateTime.MinValue,
                UpdatedAt = row["updated_at"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(row["updated_at"]) : null
            };
        }
    }
}
