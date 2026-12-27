using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using PurchasingUP.Core;

namespace PurchasingUP.Repositories
{
    public class DashboardTahap0Stats
    {
        public int TotalPpMenunggu { get; set; }
        public int TotalPpUrgent { get; set; }
        public int TotalOpAktif { get; set; }
        public int TotalOpTelat { get; set; }
        public int TotalBtbBulanIni { get; set; }
        public int TotalBtbHariIni { get; set; }
        public int TotalBtbBelumExport { get; set; }
        public int TotalSupplierAktif { get; set; }
        public int TotalSupplierMapping { get; set; }
        public int TotalGudangAktif { get; set; }
        public int TotalGudangTerdaftar { get; set; }
        public int TotalUserAktif { get; set; }
        public int TotalAuditHariIni { get; set; }
    }

    public class AuditLogRepository
    {
        public DataTable GetLogs(DateTime dari, DateTime sampai, string aksi = null, string gudang = null, string keyword = null, int limit = 300)
        {
            var sql = @"
                SELECT id_log,
                       DATE_FORMAT(waktu, '%Y-%m-%d %H:%i:%s') AS waktu_str,
                       username,
                       aksi,
                       COALESCE(asal_gudang, '-') AS asal_gudang,
                       COALESCE(no_dokumen, '-') AS no_dokumen,
                       COALESCE(ringkasan, '') AS ringkasan
                FROM pur_audit_log
                WHERE waktu >= @dari AND waktu < @sampai";

            var parameters = new List<MySqlParameter>
            {
                new MySqlParameter("@dari", dari.Date),
                new MySqlParameter("@sampai", sampai.Date.AddDays(1))
            };

            if (!string.IsNullOrWhiteSpace(aksi) && !string.Equals(aksi, "SEMUA", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND aksi = @aksi";
                parameters.Add(new MySqlParameter("@aksi", aksi.Trim()));
            }

            if (!string.IsNullOrWhiteSpace(gudang) && !string.Equals(gudang, "SEMUA", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND asal_gudang = @gudang";
                parameters.Add(new MySqlParameter("@gudang", gudang.Trim()));
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += " AND (username LIKE @kw OR no_dokumen LIKE @kw OR ringkasan LIKE @kw OR aksi LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            sql += $" ORDER BY id_log DESC LIMIT {Math.Max(1, Math.Min(limit, 1000))};";

            return DbHelper.Query(sql, parameters.ToArray());
        }

        public DataTable GetRecentLogs(int limit = 15)
        {
            string sql = $@"
                SELECT DATE_FORMAT(waktu, '%d/%m %H:%i') AS waktu_str,
                       username,
                       aksi,
                       COALESCE(asal_gudang, '-') AS asal_gudang,
                       COALESCE(no_dokumen, '-') AS no_dokumen,
                       COALESCE(ringkasan, '') AS ringkasan
                FROM pur_audit_log
                ORDER BY id_log DESC
                LIMIT {Math.Max(1, Math.Min(limit, 100))};";

            return DbHelper.Query(sql);
        }

        public DataTable GetOpMonitoringAktif(int limit = 15)
        {
            string sql = $@"
                SELECT
                    o.no_op,
                    o.asal_gudang,
                    o.nama_supplier,
                    CASE WHEN o.estimasi_datang IS NULL THEN '-' ELSE DATE_FORMAT(o.estimasi_datang, '%d/%m/%Y') END AS est_datang,
                    CASE
                        WHEN o.estimasi_datang IS NOT NULL AND o.estimasi_datang < CURDATE()
                             THEN CONCAT('TELAT ', DATEDIFF(CURDATE(), o.estimasi_datang), ' HR')
                        ELSE o.status
                    END AS status_monitor,
                    CASE WHEN o.estimasi_datang IS NOT NULL AND o.estimasi_datang < CURDATE() THEN 1 ELSE 0 END AS is_telat
                FROM pur_op o
                WHERE o.status IN ('DIPESAN', 'PARSIAL')
                ORDER BY is_telat DESC, COALESCE(o.estimasi_datang, '2099-12-31') ASC, o.tanggal_op ASC
                LIMIT {Math.Max(1, Math.Min(limit, 100))};";

            return DbHelper.Query(sql);
        }

        public DataTable GetRingkasanPerGudang()
        {
            const string sql = @"
                SELECT
                    g.kode_gudang,
                    g.nama_gudang,
                    CASE WHEN g.aktif = 1 THEN 'AKTIF' ELSE 'STANDBY' END AS status_label,
                    (SELECT COUNT(*) FROM pur_pengajuan p
                     WHERE p.asal_gudang = g.kode_gudang AND p.status IN ('DIAJUKAN','DIREVIEW')) AS pp_aktif,
                    (SELECT COUNT(DISTINCT od.no_op)
                     FROM pur_op_detail od
                     INNER JOIN pur_op o ON o.no_op = od.no_op
                     WHERE od.asal_gudang = g.kode_gudang AND o.status IN ('DIPESAN','PARSIAL')) AS op_aktif,
                    (SELECT COUNT(*) FROM pur_btb b
                     WHERE b.asal_gudang = g.kode_gudang
                       AND YEAR(b.tanggal_btb) = YEAR(CURDATE())
                       AND MONTH(b.tanggal_btb) = MONTH(CURDATE())) AS btb_bulan,
                    COALESCE(g.accurate_branch_code, '-') AS accurate_branch_code
                FROM pur_gudang_config g
                ORDER BY FIELD(g.kode_gudang, 'OBAT', 'ENG', 'WH'), g.kode_gudang;";

            return DbHelper.Query(sql);
        }

        public List<string> GetDistinctAksi()
        {
            const string sql = "SELECT DISTINCT aksi FROM pur_audit_log ORDER BY aksi;";
            var dt = DbHelper.Query(sql);
            var list = new List<string> { "SEMUA" };
            foreach (DataRow row in dt.Rows)
            {
                var val = row["aksi"]?.ToString();
                if (!string.IsNullOrWhiteSpace(val))
                    list.Add(val);
            }
            return list;
        }

        public DashboardTahap0Stats GetDashboardStats()
        {
            var stats = new DashboardTahap0Stats();
            const string sql = @"
                SELECT
                    (SELECT COUNT(*) FROM pur_pengajuan WHERE status IN ('DIAJUKAN', 'DIREVIEW')) AS pp_wait,
                    (SELECT COUNT(*) FROM pur_pengajuan WHERE status IN ('DIAJUKAN', 'DIREVIEW') AND prioritas = 'URGENT') AS pp_urgent,
                    (SELECT COUNT(*) FROM pur_op WHERE status IN ('DIPESAN', 'PARSIAL')) AS op_aktif,
                    (SELECT COUNT(*) FROM pur_op WHERE status IN ('DIPESAN', 'PARSIAL') AND estimasi_datang IS NOT NULL AND estimasi_datang < CURDATE()) AS op_telat,
                    (SELECT COUNT(*) FROM pur_btb WHERE YEAR(tanggal_btb) = YEAR(CURDATE()) AND MONTH(tanggal_btb) = MONTH(CURDATE())) AS btb_bulan,
                    (SELECT COUNT(*) FROM pur_btb WHERE tanggal_btb = CURDATE()) AS btb_hari,
                    (SELECT COUNT(*) FROM pur_btb WHERE exported_accurate_at IS NULL) AS btb_belum_exp,
                    (SELECT COUNT(*) FROM pur_supplier WHERE aktif = 1) AS supp_aktif,
                    (SELECT COUNT(DISTINCT id_supplier) FROM pur_supplier_accurate_map) AS supp_map,
                    (SELECT COUNT(*) FROM pur_gudang_config WHERE aktif = 1) AS gudang_aktif,
                    (SELECT COUNT(*) FROM pur_gudang_config) AS gudang_total,
                    (SELECT COUNT(*) FROM pur_user WHERE aktif = 1) AS user_aktif,
                    (SELECT COUNT(*) FROM pur_audit_log WHERE DATE(waktu) = CURDATE()) AS audit_today;";

            var dt = DbHelper.Query(sql);
            if (dt.Rows.Count > 0)
            {
                var r = dt.Rows[0];
                stats.TotalPpMenunggu = Convert.ToInt32(r["pp_wait"]);
                stats.TotalPpUrgent = Convert.ToInt32(r["pp_urgent"]);
                stats.TotalOpAktif = Convert.ToInt32(r["op_aktif"]);
                stats.TotalOpTelat = Convert.ToInt32(r["op_telat"]);
                stats.TotalBtbBulanIni = Convert.ToInt32(r["btb_bulan"]);
                stats.TotalBtbHariIni = Convert.ToInt32(r["btb_hari"]);
                stats.TotalBtbBelumExport = Convert.ToInt32(r["btb_belum_exp"]);
                stats.TotalSupplierAktif = Convert.ToInt32(r["supp_aktif"]);
                stats.TotalSupplierMapping = Convert.ToInt32(r["supp_map"]);
                stats.TotalGudangAktif = Convert.ToInt32(r["gudang_aktif"]);
                stats.TotalGudangTerdaftar = Convert.ToInt32(r["gudang_total"]);
                stats.TotalUserAktif = Convert.ToInt32(r["user_aktif"]);
                stats.TotalAuditHariIni = Convert.ToInt32(r["audit_today"]);
            }

            return stats;
        }
    }
}
