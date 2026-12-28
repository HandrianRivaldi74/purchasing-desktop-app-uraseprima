using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using MySql.Data.MySqlClient;
using PurchasingUP.Core;
using PurchasingUP.Models;

namespace PurchasingUP.Adapters
{
    /// <summary>
    /// Adapter stok untuk Gudang Engineering (DB: gudang, tabel gudangengineering, barang_masuk, request_barang_masuk).
    /// 100% kompatibel dengan modul Engineering di erp-desktop-app-uraseprima (BarangMasuk.cs & UpdateDataBTB.cs).
    /// </summary>
    public class GudangEngineeringAdapter : IGudangStockAdapter
    {
        public GudangConfigModel Config { get; }
        public string KodeGudang => Config.KodeGudang;
        public string AdapterKey => "GUDANG_ENG";

        private string Db => string.IsNullOrWhiteSpace(Config.DbName) ? "gudang" : Config.DbName.Trim();

        public GudangEngineeringAdapter(GudangConfigModel config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public DataTable CariMasterBarang(string keyword = "", bool hanyaStokKritis = false, int limit = 500)
        {
            var sql = $@"
                SELECT
                    @kodeGudang AS kode_gudang,
                    CAST(NULL AS SIGNED) AS id_barang_gudang,
                    g.kode_barang AS kode_barang,
                    COALESCE(g.nama_barang, '') AS nama_barang,
                    COALESCE(s.satuan, '') AS satuan_dasar,
                    g.satuan AS kode_satuan_id,
                    '' AS satuan_kemasan,
                    1.00 AS qty_per_kemasan,
                    COALESCE(g.quantity, 0) AS stok_saat_ini,
                    COALESCE(g.minimal, 0) AS min_stock,
                    COALESCE(g.kode_rak, '') AS kode_rak,
                    COALESCE(g.barcode, '') AS barcode,
                    COALESCE(pg.grup, k.kategori, '') AS grup_kategori,
                    COALESCE(k.kategori, '') AS mesin_bagian,
                    CASE WHEN COALESCE(g.minimal, 0) > 0 AND COALESCE(g.quantity, 0) <= COALESCE(g.minimal, 0)
                         THEN 'KRITIS' ELSE 'AMAN' END AS status_stok
                FROM `{Db}`.`gudangengineering` g
                LEFT JOIN `{Db}`.`satuan` s ON g.satuan = s.kode_satuan
                LEFT JOIN `{Db}`.`part_grup` pg ON g.grup = pg.kode_grup
                LEFT JOIN `{Db}`.`kategori` k ON g.kategori = k.id_kategori
                WHERE 1 = 1";

            var parameters = new List<MySqlParameter>
            {
                new MySqlParameter("@kodeGudang", KodeGudang)
            };

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += @" AND (g.kode_barang LIKE @kw OR g.nama_barang LIKE @kw OR g.barcode LIKE @kw OR g.kode_rak LIKE @kw OR pg.grup LIKE @kw OR k.kategori LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            if (hanyaStokKritis)
            {
                sql += " AND COALESCE(g.minimal, 0) > 0 AND COALESCE(g.quantity, 0) <= COALESCE(g.minimal, 0)";
            }

            sql += $" ORDER BY g.nama_barang ASC LIMIT {Math.Max(1, Math.Min(limit, 2000))};";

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
                SELECT g.kode_barang, g.nama_barang, g.quantity, g.minimal, g.kode_rak, g.barcode,
                       g.satuan AS kode_satuan_id, COALESCE(s.satuan, '') AS satuan_nama,
                       COALESCE(pg.grup, '') AS grup_nama, COALESCE(k.kategori, '') AS kategori_nama
                FROM `{Db}`.`gudangengineering` g
                LEFT JOIN `{Db}`.`satuan` s ON g.satuan = s.kode_satuan
                LEFT JOIN `{Db}`.`part_grup` pg ON g.grup = pg.kode_grup
                LEFT JOIN `{Db}`.`kategori` k ON g.kategori = k.id_kategori
                WHERE g.kode_barang = @key OR g.barcode = @key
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
                    IdBarangGudang = null, // PK Engineering menggunakan kode_barang (VARCHAR)
                    KodeBarang = r["kode_barang"]?.ToString() ?? string.Empty,
                    NamaBarang = r["nama_barang"]?.ToString() ?? string.Empty,
                    SatuanDasar = r["satuan_nama"]?.ToString() ?? string.Empty,
                    KodeSatuanId = r["kode_satuan_id"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["kode_satuan_id"]),
                    QtyPerKemasan = 1m,
                    StokSaatIni = r["quantity"] == DBNull.Value ? 0m : Convert.ToDecimal(r["quantity"]),
                    MinStock = r["minimal"] == DBNull.Value ? 0m : Convert.ToDecimal(r["minimal"]),
                    KodeRak = r["kode_rak"] == DBNull.Value ? null : r["kode_rak"].ToString(),
                    Barcode = r["barcode"] == DBNull.Value ? null : r["barcode"].ToString(),
                    GrupAtauKategori = r["grup_nama"]?.ToString(),
                    MesinAtauBagian = r["kategori_nama"]?.ToString()
                };
            }
        }

        public DataTable AmbilPengajuanPendingLokal()
        {
            // Engineering tidak memiliki tabel PP lokal di DB gudang; PP Engineering langsung dicatat di DB purchasing.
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
            var sql = $@"
                SELECT
                    m.no_btb,
                    @kodeGudang AS asal_gudang,
                    m.tgl_masuk AS tanggal_btb,
                    DATE_FORMAT(m.tgl_masuk, '%d/%m/%Y') AS tgl_btb_str,
                    COALESCE(NULLIF(m.no_op, ''), '-') AS no_op,
                    COALESCE(NULLIF(m.kd_pembelian, ''), '-') AS no_pengajuan,
                    COALESCE(m.nama_supplier, '-') AS nama_supplier,
                    '-' AS no_surat_jalan,
                    COALESCE(m.grup_barang, 'ENGINEERING') AS diterima_oleh,
                    COUNT(r.id) AS jml_item,
                    'SYNCED' AS status_sync,
                    '-' AS exported_str,
                    'APP ENG' AS sumber,
                    COALESCE(m.grup_barang, '') AS keterangan
                FROM `{Db}`.`barang_masuk` m
                LEFT JOIN `{Db}`.`request_barang_masuk` r ON r.no_btb = m.no_btb
                WHERE m.tgl_masuk >= @dari AND m.tgl_masuk <= @sampai";

            var parameters = new List<MySqlParameter>
            {
                new MySqlParameter("@kodeGudang", KodeGudang),
                new MySqlParameter("@dari", dari.Date),
                new MySqlParameter("@sampai", sampai.Date)
            };

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += @" AND (m.no_btb LIKE @kw OR m.no_op LIKE @kw OR m.kd_pembelian LIKE @kw
                               OR m.nama_supplier LIKE @kw OR m.kode_barang LIKE @kw OR r.nama_barang LIKE @kw OR r.kode_barang LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            sql += @"
                GROUP BY m.no_btb, m.tgl_masuk, m.no_op, m.kd_pembelian, m.nama_supplier, m.grup_barang
                ORDER BY m.tgl_masuk DESC, m.no_btb DESC
                LIMIT 300;";

            using (var conn = DbHelper.CreateConnection(overrideDatabase: Db, overrideHost: Config.DbHost, overridePort: Config.DbPort))
            {
                conn.Open();
                return DbHelper.Query(conn, null, sql, parameters.ToArray());
            }
        }

        public DataTable AmbilDetailBtbLokal(string noBtb)
        {
            string sql = $@"
                SELECT
                    r.kode_barang,
                    COALESCE(r.nama_barang, g.nama_barang, '-') AS nama_barang,
                    COALESCE(r.jumlah, 0) AS qty_input,
                    COALESCE(s.satuan, r.satuan, 'PCS') AS satuan_input,
                    COALESCE(r.jumlah, 0) AS qty_masuk_dasar,
                    COALESCE(s.satuan, r.satuan, 'PCS') AS satuan_dasar,
                    COALESCE(g.kode_rak, '-') AS kode_rak_tujuan,
                    0.00 AS harga_satuan,
                    '-' AS no_batch_atau_sn,
                    COALESCE(r.keterangan, '') AS keterangan
                FROM `{Db}`.`request_barang_masuk` r
                LEFT JOIN `{Db}`.`gudangengineering` g ON g.kode_barang = r.kode_barang
                LEFT JOIN `{Db}`.`satuan` s ON COALESCE(r.kode_satuan, g.satuan) = s.kode_satuan
                WHERE r.no_btb = @no
                ORDER BY r.id ASC;";

            using (var conn = DbHelper.CreateConnection(overrideDatabase: Db, overrideHost: Config.DbHost, overridePort: Config.DbPort))
            {
                conn.Open();
                return DbHelper.Query(conn, null, sql, new MySqlParameter("@no", noBtb));
            }
        }

        public DataTable AmbilDaftarBkbLokal(DateTime dari, DateTime sampai, string keyword = "")
        {
            var sql = $@"
                SELECT
                    b.no_bkb,
                    @kodeGudang AS asal_gudang,
                    b.tanggal_keluar AS tanggal_bkb,
                    DATE_FORMAT(b.tanggal_keluar, '%d/%m/%Y') AS tgl_bkb_str,
                    COALESCE(NULLIF(b.departemen, ''), 'ENGINEERING') AS bagian_tujuan,
                    COALESCE(NULLIF(b.penerima, ''), '-') AS penerima,
                    COALESCE(NULLIF(b.kd_perbaikan, ''), NULLIF(b.no_permintaan, ''), '-') AS referensi,
                    COALESCE(b.keperluan, '') AS keperluan,
                    COUNT(r.kd_req) AS jml_item,
                    COALESCE(SUM(r.quantity), 0) AS total_qty,
                    'APP ENG' AS sumber,
                    '-' AS exported_str
                FROM `{Db}`.`barang_keluar` b
                LEFT JOIN `{Db}`.`request_barang` r ON r.no_bkb = b.no_bkb
                WHERE b.tanggal_keluar >= @dari AND b.tanggal_keluar <= @sampai";

            var parameters = new List<MySqlParameter>
            {
                new MySqlParameter("@kodeGudang", KodeGudang),
                new MySqlParameter("@dari", dari.Date),
                new MySqlParameter("@sampai", sampai.Date)
            };

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += @" AND (b.no_bkb LIKE @kw OR b.no_permintaan LIKE @kw OR b.kd_perbaikan LIKE @kw
                               OR b.departemen LIKE @kw OR b.penerima LIKE @kw OR b.keperluan LIKE @kw
                               OR b.kode_barang LIKE @kw OR r.kd_sparepart LIKE @kw OR r.nama_barang LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            sql += @"
                GROUP BY b.no_bkb, b.tanggal_keluar, b.departemen, b.penerima, b.kd_perbaikan, b.no_permintaan, b.keperluan
                ORDER BY b.tanggal_keluar DESC, b.no_bkb DESC
                LIMIT 500;";

            using (var conn = DbHelper.CreateConnection(overrideDatabase: Db, overrideHost: Config.DbHost, overridePort: Config.DbPort))
            {
                conn.Open();
                return DbHelper.Query(conn, null, sql, parameters.ToArray());
            }
        }

        public DataTable AmbilDetailBkbLokal(string noBkb)
        {
            string sql = $@"
                SELECT
                    COALESCE(r.kd_sparepart, '-') AS kode_barang,
                    COALESCE(NULLIF(r.nama_barang, ''), g.nama_barang, '-') AS nama_barang,
                    COALESCE(r.quantity, 0) AS qty_keluar,
                    COALESCE(NULLIF(r.satuan, ''), s.satuan, 'PCS') AS satuan,
                    COALESCE(NULLIF(g.kode_rak, ''), '-') AS kode_rak,
                    COALESCE(NULLIF(r.kd_perbaikan, ''), '') AS keterangan
                FROM `{Db}`.`request_barang` r
                LEFT JOIN `{Db}`.`gudangengineering` g ON g.kode_barang = r.kd_sparepart
                LEFT JOIN `{Db}`.`satuan` s ON g.satuan = s.kode_satuan
                WHERE r.no_bkb = @no
                ORDER BY r.kd_req ASC;";

            using (var conn = DbHelper.CreateConnection(overrideDatabase: Db, overrideHost: Config.DbHost, overridePort: Config.DbPort))
            {
                conn.Open();
                return DbHelper.Query(conn, null, sql, new MySqlParameter("@no", noBkb));
            }
        }

        public void TerapkanBarangMasuk(MySqlConnection conn, MySqlTransaction tx, BtbSyncHeaderDto btb)
        {
            if (btb == null || btb.Items == null || btb.Items.Count == 0)
                throw new ArgumentException("Data BTB Engineering tidak valid atau tidak memiliki item.");

            string noBtb = btb.NoBtb.Trim().ToUpperInvariant();
            string noOp = (btb.NoOp ?? string.Empty).Trim().ToUpperInvariant();
            string kdPembelian = !string.IsNullOrWhiteSpace(btb.NoPengajuan)
                ? btb.NoPengajuan.Trim().ToUpperInvariant()
                : noOp;

            // Gabungkan kode barang unik dipisah koma sesuai konvensi barang_masuk Engineering
            var kodeList = btb.Items
                .Select(i => (i.KodeBarang ?? string.Empty).Trim())
                .Where(k => !string.IsNullOrEmpty(k))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            string gabunganKode = string.Join(",", kodeList);
            if (gabunganKode.Length > 220) gabunganKode = gabunganKode.Substring(0, 220);

            string grupBarang = !string.IsNullOrWhiteSpace(btb.GrupBarang)
                ? btb.GrupBarang.Trim().ToUpperInvariant()
                : "ENGINEERING";

            // 1. Insert 1 baris header ke gudang.barang_masuk
            string sqlHeader = $@"
                INSERT INTO `{Db}`.`barang_masuk`
                    (no_btb, kd_pembelian, no_op, tgl_masuk, tgl_datang_akhir, nama_supplier, grup_barang, kode_barang)
                VALUES
                    (@noBtb, @kdPembelian, @noOp, @tglMasuk, @tglAkhir, @supplier, @grup, @kdList);";

            DbHelper.Execute(conn, tx, sqlHeader,
                new MySqlParameter("@noBtb", noBtb),
                new MySqlParameter("@kdPembelian", string.IsNullOrWhiteSpace(kdPembelian) ? (object)DBNull.Value : kdPembelian),
                new MySqlParameter("@noOp", string.IsNullOrWhiteSpace(noOp) ? (object)DBNull.Value : noOp),
                new MySqlParameter("@tglMasuk", btb.TanggalBtb.Date),
                new MySqlParameter("@tglAkhir", btb.TanggalBtb.Date),
                new MySqlParameter("@supplier", (btb.NamaSupplier ?? string.Empty).Trim().ToUpperInvariant()),
                new MySqlParameter("@grup", grupBarang),
                new MySqlParameter("@kdList", gabunganKode));

            // 2. Insert detail ke gudang.request_barang_masuk + tambah quantity di gudang.gudangengineering
            foreach (var item in btb.Items)
            {
                string kd = (item.KodeBarang ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(kd))
                    throw new InvalidOperationException($"Item '{item.NamaBarang}' belum memiliki kode_barang Engineering.");

                // Validasi item terdaftar di gudangengineering
                int? kodeSatuan = ResolveKodeSatuan(conn, tx, kd, item.KodeSatuanId, item.SatuanDasar);

                string sqlDetail = $@"
                    INSERT INTO `{Db}`.`request_barang_masuk`
                        (no_btb, kd_pembelian, kode_barang, nama_barang, tanggal, jumlah, satuan, kode_satuan, keterangan, no_op)
                    VALUES
                        (@noBtb, @kdPembelian, @kd, @nama, @tgl, @jml, @satuan, @idSatuan, @ket, @noOp);";

                DbHelper.Execute(conn, tx, sqlDetail,
                    new MySqlParameter("@noBtb", noBtb),
                    new MySqlParameter("@kdPembelian", string.IsNullOrWhiteSpace(kdPembelian) ? (object)DBNull.Value : kdPembelian),
                    new MySqlParameter("@kd", kd),
                    new MySqlParameter("@nama", (item.NamaBarang ?? string.Empty).Trim()),
                    new MySqlParameter("@tgl", btb.TanggalBtb.Date),
                    new MySqlParameter("@jml", item.QtyMasukDasar),
                    new MySqlParameter("@satuan", (item.SatuanDasar ?? string.Empty).Trim()),
                    new MySqlParameter("@idSatuan", kodeSatuan.HasValue ? (object)kodeSatuan.Value : DBNull.Value),
                    new MySqlParameter("@ket", string.IsNullOrWhiteSpace(item.Keterangan) ? (object)DBNull.Value : item.Keterangan.Trim()),
                    new MySqlParameter("@noOp", string.IsNullOrWhiteSpace(noOp) ? (object)DBNull.Value : noOp));

                int affected = DbHelper.Execute(conn, tx,
                    $"UPDATE `{Db}`.`gudangengineering` SET quantity = COALESCE(quantity, 0) + @jml WHERE kode_barang = @kd;",
                    new MySqlParameter("@jml", item.QtyMasukDasar),
                    new MySqlParameter("@kd", kd));

                if (affected == 0)
                {
                    throw new InvalidOperationException(
                        $"Kode barang '{kd}' ({item.NamaBarang}) tidak ditemukan pada master gudangengineering.");
                }
            }
        }

        public void BatalkanBarangMasuk(MySqlConnection conn, MySqlTransaction tx, string noBtb)
        {
            if (string.IsNullOrWhiteSpace(noBtb)) return;

            var dtOld = DbHelper.Query(conn, tx,
                $"SELECT kode_barang, COALESCE(jumlah, 0) AS jumlah FROM `{Db}`.`request_barang_masuk` WHERE no_btb = @no;",
                new MySqlParameter("@no", noBtb.Trim()));

            foreach (DataRow row in dtOld.Rows)
            {
                string kd = row["kode_barang"]?.ToString();
                decimal jml = Convert.ToDecimal(row["jumlah"]);
                if (string.IsNullOrWhiteSpace(kd)) continue;

                DbHelper.Execute(conn, tx,
                    $"UPDATE `{Db}`.`gudangengineering` SET quantity = GREATEST(COALESCE(quantity, 0) - @jml, 0) WHERE kode_barang = @kd;",
                    new MySqlParameter("@jml", jml),
                    new MySqlParameter("@kd", kd));
            }

            DbHelper.Execute(conn, tx,
                $"DELETE FROM `{Db}`.`request_barang_masuk` WHERE no_btb = @no;",
                new MySqlParameter("@no", noBtb.Trim()));

            DbHelper.Execute(conn, tx,
                $"DELETE FROM `{Db}`.`barang_masuk` WHERE no_btb = @no;",
                new MySqlParameter("@no", noBtb.Trim()));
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
                string kd = (item.KodeBarang ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(kd)) continue;

                DbHelper.Execute(conn, tx,
                    $"UPDATE `{Db}`.`gudangengineering` SET quantity = GREATEST(COALESCE(quantity, 0) - @jml, 0) WHERE kode_barang = @kd;",
                    new MySqlParameter("@jml", item.QtyMasukDasar),
                    new MySqlParameter("@kd", kd));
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
                        $"SELECT COUNT(*) FROM `{Db}`.`gudangengineering`;"));
                    var btb = Convert.ToInt32(DbHelper.ExecuteScalar(conn, null,
                        $"SELECT COUNT(*) FROM `{Db}`.`barang_masuk`;"));

                    ringkasan = $"Siap ({total:N0} sparepart engineering, {btb:N0} BTB di DB {Db}).";
                    return true;
                }
            }
            catch (Exception ex)
            {
                ringkasan = "Tabel Gudang Engineering belum siap: " + ex.Message;
                return false;
            }
        }

        private int? ResolveKodeSatuan(MySqlConnection conn, MySqlTransaction tx, string kodeBarang, int? providedId, string namaSatuan)
        {
            if (providedId.HasValue && providedId.Value > 0)
                return providedId.Value;

            var fromMaster = DbHelper.ExecuteScalar(conn, tx,
                $"SELECT satuan FROM `{Db}`.`gudangengineering` WHERE kode_barang = @kd LIMIT 1;",
                new MySqlParameter("@kd", kodeBarang));

            if (fromMaster != null && fromMaster != DBNull.Value)
                return Convert.ToInt32(fromMaster);

            if (!string.IsNullOrWhiteSpace(namaSatuan))
            {
                var fromSatuan = DbHelper.ExecuteScalar(conn, tx,
                    $"SELECT kode_satuan FROM `{Db}`.`satuan` WHERE satuan = @sat OR singkatan = @sat LIMIT 1;",
                    new MySqlParameter("@sat", namaSatuan.Trim()));

                if (fromSatuan != null && fromSatuan != DBNull.Value)
                    return Convert.ToInt32(fromSatuan);
            }

            return null;
        }
    }
}
