using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using PurchasingUP.Core;
using PurchasingUP.Models;

namespace PurchasingUP.Repositories
{
    public class GudangConfigRepository
    {
        public DataTable GetAllDataTable()
        {
            const string sql = @"
                SELECT kode_gudang, nama_gudang, suffix_dokumen, adapter_key,
                       db_name, db_host, db_port,
                       accurate_branch_code, accurate_warehouse_id, accurate_ap_account,
                       accurate_terms_id, accurate_default_vend,
                       wajib_konversi_kemasan, wajib_harga_di_op,
                       aktif,
                       CASE WHEN aktif = 1 THEN 'AKTIF' ELSE 'NONAKTIF' END AS status_label,
                       updated_at
                FROM pur_gudang_config
                ORDER BY FIELD(kode_gudang, 'OBAT', 'ENG', 'WH'), kode_gudang;";

            return DbHelper.Query(sql);
        }

        public List<GudangConfigModel> GetAll()
        {
            var dt = GetAllDataTable();
            var list = new List<GudangConfigModel>(dt.Rows.Count);
            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapRow(row));
            }
            return list;
        }

        public GudangConfigModel GetByKode(string kodeGudang)
        {
            const string sql = @"
                SELECT kode_gudang, nama_gudang, suffix_dokumen, adapter_key,
                       db_name, db_host, db_port,
                       accurate_branch_code, accurate_warehouse_id, accurate_ap_account,
                       accurate_terms_id, accurate_default_vend,
                       wajib_konversi_kemasan, wajib_harga_di_op, aktif, updated_at
                FROM pur_gudang_config
                WHERE kode_gudang = @kode
                LIMIT 1;";

            var dt = DbHelper.Query(sql, new MySqlParameter("@kode", kodeGudang));
            return dt.Rows.Count > 0 ? MapRow(dt.Rows[0]) : null;
        }

        public void Save(GudangConfigModel cfg, bool isNew)
        {
            if (cfg == null) throw new ArgumentNullException(nameof(cfg));

            if (isNew)
            {
                const string insertSql = @"
                    INSERT INTO pur_gudang_config
                        (kode_gudang, nama_gudang, suffix_dokumen, adapter_key,
                         db_name, db_host, db_port,
                         accurate_branch_code, accurate_warehouse_id, accurate_ap_account,
                         accurate_terms_id, accurate_default_vend,
                         wajib_konversi_kemasan, wajib_harga_di_op, aktif, updated_at)
                    VALUES
                        (@kode, @nama, @suffix, @adapter,
                         @dbname, @dbhost, @dbport,
                         @branch, @whid, @ap, @terms, @defvend,
                         @konv, @harga, @aktif, NOW());";

                DbHelper.Execute(insertSql, BuildParameters(cfg));
                AuditService.Log("TAMBAH_GUDANG_CONFIG", cfg.KodeGudang, cfg.KodeGudang,
                    $"Tambah konfigurasi gudang {cfg.NamaGudang} (DB: {cfg.DbName}@{cfg.DbHost}:{cfg.DbPort}, Aktif: {cfg.Aktif})");
            }
            else
            {
                const string updateSql = @"
                    UPDATE pur_gudang_config
                    SET nama_gudang            = @nama,
                        suffix_dokumen         = @suffix,
                        adapter_key            = @adapter,
                        db_name                = @dbname,
                        db_host                = @dbhost,
                        db_port                = @dbport,
                        accurate_branch_code   = @branch,
                        accurate_warehouse_id  = @whid,
                        accurate_ap_account    = @ap,
                        accurate_terms_id      = @terms,
                        accurate_default_vend  = @defvend,
                        wajib_konversi_kemasan = @konv,
                        wajib_harga_di_op      = @harga,
                        aktif                  = @aktif,
                        updated_at             = NOW()
                    WHERE kode_gudang = @kode;";

                DbHelper.Execute(updateSql, BuildParameters(cfg));
                AuditService.Log("UBAH_GUDANG_CONFIG", cfg.KodeGudang, cfg.KodeGudang,
                    $"Update konfigurasi gudang {cfg.NamaGudang} (DB: {cfg.DbName}@{cfg.DbHost}:{cfg.DbPort}, Aktif: {cfg.Aktif}, BranchCode: {cfg.AccurateBranchCode ?? "-"})");
            }
        }

        private static MySqlParameter[] BuildParameters(GudangConfigModel cfg)
        {
            return new[]
            {
                new MySqlParameter("@kode", cfg.KodeGudang.Trim().ToUpperInvariant()),
                new MySqlParameter("@nama", cfg.NamaGudang.Trim()),
                new MySqlParameter("@suffix", cfg.SuffixDokumen.Trim().ToUpperInvariant()),
                new MySqlParameter("@adapter", string.IsNullOrWhiteSpace(cfg.AdapterKey) ? "STD" : cfg.AdapterKey.Trim().ToUpperInvariant()),
                new MySqlParameter("@dbname", cfg.DbName.Trim()),
                new MySqlParameter("@dbhost", string.IsNullOrWhiteSpace(cfg.DbHost) ? "192.104.30.224" : cfg.DbHost.Trim()),
                new MySqlParameter("@dbport", cfg.DbPort > 0 ? cfg.DbPort : 3306),
                new MySqlParameter("@branch", ToDbNullIfEmpty(cfg.AccurateBranchCode)),
                new MySqlParameter("@whid", ToDbNullIfEmpty(cfg.AccurateWarehouseId)),
                new MySqlParameter("@ap", ToDbNullIfEmpty(cfg.AccurateApAccount)),
                new MySqlParameter("@terms", ToDbNullIfEmpty(cfg.AccurateTermsId)),
                new MySqlParameter("@defvend", ToDbNullIfEmpty(cfg.AccurateDefaultVend)),
                new MySqlParameter("@konv", cfg.WajibKonversiKemasan ? 1 : 0),
                new MySqlParameter("@harga", cfg.WajibHargaDiOp ? 1 : 0),
                new MySqlParameter("@aktif", cfg.Aktif ? 1 : 0)
            };
        }

        private static object ToDbNullIfEmpty(string val)
        {
            return string.IsNullOrWhiteSpace(val) ? (object)DBNull.Value : val.Trim();
        }

        private static GudangConfigModel MapRow(DataRow row)
        {
            return new GudangConfigModel
            {
                KodeGudang = row["kode_gudang"]?.ToString(),
                NamaGudang = row["nama_gudang"]?.ToString(),
                SuffixDokumen = row["suffix_dokumen"]?.ToString(),
                AdapterKey = row.Table.Columns.Contains("adapter_key") ? row["adapter_key"]?.ToString() : "STD",
                DbName = row["db_name"]?.ToString(),
                DbHost = row["db_host"]?.ToString() ?? "192.104.30.224",
                DbPort = row["db_port"] != DBNull.Value ? Convert.ToInt32(row["db_port"]) : 3306,
                AccurateBranchCode = row["accurate_branch_code"] == DBNull.Value ? null : row["accurate_branch_code"].ToString(),
                AccurateWarehouseId = row["accurate_warehouse_id"] == DBNull.Value ? null : row["accurate_warehouse_id"].ToString(),
                AccurateApAccount = row["accurate_ap_account"] == DBNull.Value ? null : row["accurate_ap_account"].ToString(),
                AccurateTermsId = row["accurate_terms_id"] == DBNull.Value ? null : row["accurate_terms_id"].ToString(),
                AccurateDefaultVend = row["accurate_default_vend"] == DBNull.Value ? null : row["accurate_default_vend"].ToString(),
                WajibKonversiKemasan = Convert.ToInt32(row["wajib_konversi_kemasan"]) == 1,
                WajibHargaDiOp = Convert.ToInt32(row["wajib_harga_di_op"]) == 1,
                Aktif = Convert.ToInt32(row["aktif"]) == 1,
                UpdatedAt = row["updated_at"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(row["updated_at"]) : null
            };
        }
    }
}
