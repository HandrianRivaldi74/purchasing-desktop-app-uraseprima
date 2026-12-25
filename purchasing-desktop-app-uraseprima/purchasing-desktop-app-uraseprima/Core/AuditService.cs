using System;
using MySql.Data.MySqlClient;

namespace PurchasingUP.Core
{
    public static class AuditService
    {
        public static void Log(
            string aksi,
            string asalGudang = null,
            string noDokumen = null,
            string ringkasan = null,
            MySqlConnection existingConn = null,
            MySqlTransaction tx = null)
        {
            const string sql = @"
                INSERT INTO pur_audit_log (username, aksi, asal_gudang, no_dokumen, ringkasan)
                VALUES (@username, @aksi, @gudang, @nodok, @ringkasan);";

            try
            {
                var parameters = new[]
                {
                    new MySqlParameter("@username", UserSession.Username),
                    new MySqlParameter("@aksi", aksi ?? "UNKNOWN"),
                    new MySqlParameter("@gudang", (object)asalGudang ?? DBNull.Value),
                    new MySqlParameter("@nodok", (object)noDokumen ?? DBNull.Value),
                    new MySqlParameter("@ringkasan", (object)ringkasan ?? DBNull.Value)
                };

                if (existingConn != null)
                {
                    DbHelper.Execute(existingConn, tx, sql, parameters);
                }
                else
                {
                    DbHelper.Execute(sql, parameters);
                }
            }
            catch
            {
                // Audit log gagal tidak boleh menjatuhkan operasi utama
            }
        }
    }
}
