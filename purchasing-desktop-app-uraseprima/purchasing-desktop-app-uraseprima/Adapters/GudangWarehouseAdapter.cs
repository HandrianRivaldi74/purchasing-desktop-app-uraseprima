using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using PurchasingUP.Core;
using PurchasingUP.Models;

namespace PurchasingUP.Adapters
{
    /// <summary>
    /// Template adapter siap pakai (plug-and-play) untuk Gudang Warehouse (WH).
    /// Mengikuti kontrak standar wh_master_barang, wh_mutasi_stok, wh_barang_masuk, wh_riwayat_barang_masuk
    /// sesuai Database\002_template_warehouse.sql.
    /// </summary>
    public class GudangWarehouseAdapter : IGudangStockAdapter
    {
        public GudangConfigModel Config { get; }
        public string KodeGudang => Config.KodeGudang;
        public string AdapterKey => "GUDANG_WH";

        private string Db => string.IsNullOrWhiteSpace(Config.DbName) ? "warehouse" : Config.DbName.Trim();

        public GudangWarehouseAdapter(GudangConfigModel config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public DataTable CariMasterBarang(string keyword = "", bool hanyaStokKritis = false, int limit = 500)
        {
            var sql = $@"
                SELECT
                    @kodeGudang AS kode_gudang,
                    id_barang AS id_barang_gudang,
                    kode_barang,
                    nama_barang,
                    COALESCE(satuan, '') AS satuan_dasar,
                    CAST(NULL AS SIGNED) AS kode_satuan_id,
                    COALESCE(jenis_kemasan, '') AS satuan_kemasan,
                    COALESCE(qty_per_kemasan, 1) AS qty_per_kemasan,
                    COALESCE(stok_saat_ini, 0) AS stok_saat_ini,
                    COALESCE(min_stock, 0) AS min_stock,
                    COALESCE(kode_rak, '') AS kode_rak,
                    COALESCE(barcode, '') AS barcode,
                    COALESCE(kategori, '') AS grup_kategori,
                    COALESCE(keterangan, '') AS mesin_bagian,
                    CASE WHEN COALESCE(min_stock, 0) > 0 AND COALESCE(stok_saat_ini, 0) <= COALESCE(min_stock, 0)
                         THEN 'KRITIS' ELSE 'AMAN' END AS status_stok
                FROM `{Db}`.`wh_master_barang`
                WHERE 1 = 1";

            var parameters = new List<MySqlParameter>
            {
                new MySqlParameter("@kodeGudang", KodeGudang)
            };

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += " AND (kode_barang LIKE @kw OR nama_barang LIKE @kw OR barcode LIKE @kw OR kode_rak LIKE @kw OR kategori LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            if (hanyaStokKritis)
            {
                sql += " AND COALESCE(min_stock, 0) > 0 AND COALESCE(stok_saat_ini, 0) <= COALESCE(min_stock, 0)";
            }

            sql += $" ORDER BY nama_barang ASC LIMIT {Math.Max(1, Math.Min(limit, 2000))};";

            using (var conn = DbHelper.CreateConnection(overrideDatabase: Db, overrideHost: Config.DbHost, overridePort: Config.DbPort))
            {
                conn.Open();
                return DbHelper.Query(conn, null, sql, parameters.ToArray());
            }
        }

        public BarangKatalogDto CariByKodeAtauBarcode(string kodeAtauBarcode)
        {
            if (string.IsNullOrWhiteSpace(kodeAtauBarcode)) return null;

            string sql = $@"
                SELECT id_barang, kode_barang, nama_barang, satuan, jenis_kemasan, qty_per_kemasan,
                       stok_saat_ini, min_stock, kode_rak, barcode, kategori, keterangan
                FROM `{Db}`.`wh_master_barang`
                WHERE kode_barang = @key OR barcode = @key
                LIMIT 1;";

            using (var conn = DbHelper.CreateConnection(overrideDatabase: Db, overrideHost: Config.DbHost, overridePort: Config.DbPort))
            {
                conn.Open();
                var dt = DbHelper.Query(conn, null, sql, new MySqlParameter("@key", kodeAtauBarcode.Trim()));
                if (dt.Rows.Count == 0) return null;

                var r = dt.Rows[0];
                return new BarangKatalogDto
                {
                    KodeGudang = KodeGudang,
                    IdBarangGudang = Convert.ToInt32(r["id_barang"]),
                    KodeBarang = r["kode_barang"]?.ToString() ?? string.Empty,
                    NamaBarang = r["nama_barang"]?.ToString() ?? string.Empty,
                    SatuanDasar = r["satuan"]?.ToString() ?? string.Empty,
                    SatuanKemasan = r["jenis_kemasan"] == DBNull.Value ? null : r["jenis_kemasan"].ToString(),
                    QtyPerKemasan = r["qty_per_kemasan"] == DBNull.Value || Convert.ToDecimal(r["qty_per_kemasan"]) <= 0
                        ? 1m
                        : Convert.ToDecimal(r["qty_per_kemasan"]),
                    StokSaatIni = r["stok_saat_ini"] == DBNull.Value ? 0m : Convert.ToDecimal(r["stok_saat_ini"]),
                    MinStock = r["min_stock"] == DBNull.Value ? 0m : Convert.ToDecimal(r["min_stock"]),
                    KodeRak = r["kode_rak"] == DBNull.Value ? null : r["kode_rak"].ToString(),
                    Barcode = r["barcode"] == DBNull.Value ? null : r["barcode"].ToString(),
                    GrupAtauKategori = r["kategori"] == DBNull.Value ? null : r["kategori"].ToString(),
                    Keterangan = r["keterangan"] == DBNull.Value ? null : r["keterangan"].ToString()
                };
            }
        }

        public DataTable AmbilPengajuanPendingLokal()
        {
            var dt = new DataTable();
            dt.Columns.Add("asal_gudang", typeof(string));
            dt.Columns.Add("no_pengajuan", typeof(string));
            dt.Columns.Add("tanggal_pengajuan", typeof(DateTime));
            dt.Columns.Add("tanggal_dibutuhkan", typeof(DateTime));
            dt.Columns.Add("diajukan_oleh", typeof(string));
            dt.Columns.Add("status", typeof(string));
            dt.Columns.Add("no_op", typeof(string));
            dt.Columns.Add("no_antrian", typeof(string));
            dt.Columns.Add("nama_supplier", typeof(string));
            dt.Columns.Add("jumlah_item", typeof(int));
            dt.Columns.Add("catatan", typeof(string));
            return dt;
        }

        public DataTable AmbilDaftarBtbLokal(DateTime dari, DateTime sampai, string keyword = "")
        {
            var dt = new DataTable();
            dt.Columns.Add("no_btb", typeof(string));
            dt.Columns.Add("asal_gudang", typeof(string));
            dt.Columns.Add("tanggal_btb", typeof(DateTime));
            dt.Columns.Add("tgl_btb_str", typeof(string));
            dt.Columns.Add("no_op", typeof(string));
            dt.Columns.Add("no_pengajuan", typeof(string));
            dt.Columns.Add("nama_supplier", typeof(string));
            dt.Columns.Add("no_surat_jalan", typeof(string));
            dt.Columns.Add("diterima_oleh", typeof(string));
            dt.Columns.Add("jml_item", typeof(int));
            dt.Columns.Add("status_sync", typeof(string));
            dt.Columns.Add("exported_str", typeof(string));
            dt.Columns.Add("sumber", typeof(string));
            dt.Columns.Add("keterangan", typeof(string));
            return dt;
        }

        public DataTable AmbilDetailBtbLokal(string noBtb)
        {
            var dt = new DataTable();
            dt.Columns.Add("kode_barang", typeof(string));
            dt.Columns.Add("nama_barang", typeof(string));
            dt.Columns.Add("qty_input", typeof(decimal));
            dt.Columns.Add("satuan_input", typeof(string));
            dt.Columns.Add("qty_masuk_dasar", typeof(decimal));
            dt.Columns.Add("satuan_dasar", typeof(string));
            dt.Columns.Add("kode_rak_tujuan", typeof(string));
            dt.Columns.Add("harga_satuan", typeof(decimal));
            dt.Columns.Add("no_batch_atau_sn", typeof(string));
            dt.Columns.Add("keterangan", typeof(string));
            return dt;
        }

        public DataTable AmbilDaftarBkbLokal(DateTime dari, DateTime sampai, string keyword = "")
        {
            try
            {
                var sql = $@"
                    SELECT
                        b.no_bkb,
                        @kodeGudang AS asal_gudang,
                        b.tanggal AS tanggal_bkb,
                        DATE_FORMAT(b.tanggal, '%d/%m/%Y') AS tgl_bkb_str,
                        COALESCE(NULLIF(b.bagian, ''), '-') AS bagian_tujuan,
                        COALESCE(NULLIF(b.penerima, ''), '-') AS penerima,
                        COALESCE(NULLIF(b.referensi, ''), '-') AS referensi,
                        COALESCE(b.keterangan, '') AS keperluan,
                        COUNT(r.id_riwayat) AS jml_item,
                        COALESCE(SUM(r.jumlah), 0) AS total_qty,
                        'APP WH' AS sumber,
                        '-' AS exported_str
                    FROM `{Db}`.`wh_barang_keluar` b
                    LEFT JOIN `{Db}`.`wh_riwayat_barang_keluar` r ON r.no_bkb = b.no_bkb
                    WHERE b.tanggal >= @dari AND b.tanggal <= @sampai";

                var parameters = new List<MySqlParameter>
                {
                    new MySqlParameter("@kodeGudang", KodeGudang),
                    new MySqlParameter("@dari", dari.Date),
                    new MySqlParameter("@sampai", sampai.Date)
                };

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    sql += @" AND (b.no_bkb LIKE @kw OR b.bagian LIKE @kw OR b.penerima LIKE @kw
                                   OR b.keterangan LIKE @kw OR r.kode_barang LIKE @kw OR r.nama_barang LIKE @kw)";
                    parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
                }

                sql += @"
                    GROUP BY b.no_bkb, b.tanggal, b.bagian, b.penerima, b.referensi, b.keterangan
                    ORDER BY b.tanggal DESC, b.no_bkb DESC
                    LIMIT 500;";

                using (var conn = DbHelper.CreateConnection(overrideDatabase: Db, overrideHost: Config.DbHost, overridePort: Config.DbPort))
                {
                    conn.Open();
                    return DbHelper.Query(conn, null, sql, parameters.ToArray());
                }
            }
            catch
            {
                var dt = new DataTable();
                dt.Columns.Add("no_bkb", typeof(string));
                dt.Columns.Add("asal_gudang", typeof(string));
                dt.Columns.Add("tanggal_bkb", typeof(DateTime));
                dt.Columns.Add("tgl_bkb_str", typeof(string));
                dt.Columns.Add("bagian_tujuan", typeof(string));
                dt.Columns.Add("penerima", typeof(string));
                dt.Columns.Add("referensi", typeof(string));
                dt.Columns.Add("keperluan", typeof(string));
                dt.Columns.Add("jml_item", typeof(int));
                dt.Columns.Add("total_qty", typeof(decimal));
                dt.Columns.Add("sumber", typeof(string));
                dt.Columns.Add("exported_str", typeof(string));
                return dt;
            }
        }

        public DataTable AmbilDetailBkbLokal(string noBkb)
        {
            try
            {
                string sql = $@"
                    SELECT
                        COALESCE(kode_barang, '-') AS kode_barang,
                        nama_barang,
                        COALESCE(jumlah, 0) AS qty_keluar,
                        COALESCE(satuan, '') AS satuan,
                        COALESCE(kode_rak, '-') AS kode_rak,
                        COALESCE(keterangan, '') AS keterangan
                    FROM `{Db}`.`wh_riwayat_barang_keluar`
                    WHERE no_bkb = @no
                    ORDER BY id_riwayat ASC;";

                using (var conn = DbHelper.CreateConnection(overrideDatabase: Db, overrideHost: Config.DbHost, overridePort: Config.DbPort))
                {
                    conn.Open();
                    return DbHelper.Query(conn, null, sql, new MySqlParameter("@no", noBkb));
                }
            }
            catch
            {
                var dt = new DataTable();
                dt.Columns.Add("kode_barang", typeof(string));
                dt.Columns.Add("nama_barang", typeof(string));
                dt.Columns.Add("qty_keluar", typeof(decimal));
                dt.Columns.Add("satuan", typeof(string));
                dt.Columns.Add("kode_rak", typeof(string));
                dt.Columns.Add("keterangan", typeof(string));
                return dt;
            }
        }

        public void TerapkanBarangMasuk(MySqlConnection conn, MySqlTransaction tx, BtbSyncHeaderDto btb)
        {
            if (btb == null || btb.Items == null || btb.Items.Count == 0)
                throw new ArgumentException("Data BTB Warehouse tidak valid.");

            foreach (var item in btb.Items)
            {
                int idBarang = ResolveIdBarang(conn, tx, item);

                DbHelper.Execute(conn, tx,
                    $"UPDATE `{Db}`.`wh_master_barang` SET stok_saat_ini = COALESCE(stok_saat_ini, 0) + @qty WHERE id_barang = @id;",
                    new MySqlParameter("@qty", item.QtyMasukDasar),
                    new MySqlParameter("@id", idBarang));

                string ket = $"{btb.NoBtb} | {item.QtyInput:#,##0.##} {item.SatuanInput}" +
                    (string.IsNullOrWhiteSpace(btb.NamaSupplier) ? "" : $" | {btb.NamaSupplier}");
                if (ket.Length > 250) ket = ket.Substring(0, 250);

                DbHelper.Execute(conn, tx,
                    $@"INSERT INTO `{Db}`.`wh_mutasi_stok` (id_barang, no_referensi, tanggal, jenis_mutasi, qty, keterangan)
                       VALUES (@id, @noRef, @tgl, 'IN', @qty, @ket);",
                    new MySqlParameter("@id", idBarang),
                    new MySqlParameter("@noRef", btb.NoBtb),
                    new MySqlParameter("@tgl", btb.TanggalBtb.Date),
                    new MySqlParameter("@qty", item.QtyMasukDasar),
                    new MySqlParameter("@ket", ket));
            }
        }

        public void BatalkanBarangMasuk(MySqlConnection conn, MySqlTransaction tx, string noBtb)
        {
            if (string.IsNullOrWhiteSpace(noBtb)) return;

            var dt = DbHelper.Query(conn, tx,
                $"SELECT id_barang, qty FROM `{Db}`.`wh_mutasi_stok` WHERE no_referensi = @no AND jenis_mutasi = 'IN';",
                new MySqlParameter("@no", noBtb));

            foreach (DataRow r in dt.Rows)
            {
                DbHelper.Execute(conn, tx,
                    $"UPDATE `{Db}`.`wh_master_barang` SET stok_saat_ini = GREATEST(COALESCE(stok_saat_ini, 0) - @qty, 0) WHERE id_barang = @id;",
                    new MySqlParameter("@qty", Convert.ToDecimal(r["qty"])),
                    new MySqlParameter("@id", Convert.ToInt32(r["id_barang"])));
            }

            DbHelper.Execute(conn, tx,
                $"DELETE FROM `{Db}`.`wh_mutasi_stok` WHERE no_referensi = @no;",
                new MySqlParameter("@no", noBtb));
        }

        public void TerapkanReturPembelian(
            MySqlConnection conn,
            MySqlTransaction tx,
            string noRetur,
            string noBtbAsal,
            DateTime tanggalRetur,
            List<BtbSyncItemDto> items,
            string alasan)
        {
            if (items == null || items.Count == 0) return;

            foreach (var item in items)
            {
                int idBarang = ResolveIdBarang(conn, tx, item);

                DbHelper.Execute(conn, tx,
                    $"UPDATE `{Db}`.`wh_master_barang` SET stok_saat_ini = GREATEST(COALESCE(stok_saat_ini, 0) - @qty, 0) WHERE id_barang = @id;",
                    new MySqlParameter("@qty", item.QtyMasukDasar),
                    new MySqlParameter("@id", idBarang));

                string ket = $"Retur {noRetur} (BTB: {noBtbAsal}) - {alasan}";
                if (ket.Length > 250) ket = ket.Substring(0, 250);

                DbHelper.Execute(conn, tx,
                    $@"INSERT INTO `{Db}`.`wh_mutasi_stok` (id_barang, no_referensi, tanggal, jenis_mutasi, qty, keterangan)
                       VALUES (@id, @noRef, @tgl, 'OUT', @qty, @ket);",
                    new MySqlParameter("@id", idBarang),
                    new MySqlParameter("@noRef", noRetur),
                    new MySqlParameter("@tgl", tanggalRetur.Date),
                    new MySqlParameter("@qty", item.QtyMasukDasar),
                    new MySqlParameter("@ket", ket));
            }
        }

        public bool CekKesiapanTabel(out string ringkasan)
        {
            try
            {
                using (var conn = DbHelper.CreateConnection(overrideDatabase: Db, overrideHost: Config.DbHost, overridePort: Config.DbPort))
                {
                    conn.Open();
                    var total = Convert.ToInt32(DbHelper.ExecuteScalar(conn, null,
                        $"SELECT COUNT(*) FROM `{Db}`.`wh_master_barang`;"));
                    ringkasan = $"Siap ({total:N0} item Warehouse di DB {Db}).";
                    return true;
                }
            }
            catch (Exception ex)
            {
                ringkasan = $"Standby (DB `{Db}` / tabel `wh_master_barang` belum dibuat: {ex.Message})";
                return false;
            }
        }

        private int ResolveIdBarang(MySqlConnection conn, MySqlTransaction tx, BtbSyncItemDto item)
        {
            if (item.IdBarangGudang.HasValue && item.IdBarangGudang.Value > 0)
                return item.IdBarangGudang.Value;

            if (!string.IsNullOrWhiteSpace(item.KodeBarang))
            {
                var found = DbHelper.ExecuteScalar(conn, tx,
                    $"SELECT id_barang FROM `{Db}`.`wh_master_barang` WHERE kode_barang = @kode LIMIT 1;",
                    new MySqlParameter("@kode", item.KodeBarang.Trim()));

                if (found != null && found != DBNull.Value)
                    return Convert.ToInt32(found);
            }

            throw new InvalidOperationException(
                $"Barang '{item.KodeBarang} - {item.NamaBarang}' belum terdaftar di wh_master_barang.");
        }
    }
}
