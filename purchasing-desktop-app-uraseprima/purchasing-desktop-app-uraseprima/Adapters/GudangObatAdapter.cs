using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using PurchasingUP.Core;
using PurchasingUP.Models;

namespace PurchasingUP.Adapters
{
    /// <summary>
    /// Adapter stok untuk Gudang Obat (DB: gudang, tabel go_*).
    /// 100% kompatibel dengan modul Gudang Obat pada Produksi_UP.
    /// </summary>
    public class GudangObatAdapter : IGudangStockAdapter
    {
        public GudangConfigModel Config { get; }
        public string KodeGudang => Config.KodeGudang;
        public string AdapterKey => "GUDANG_OBAT";

        private string Db => string.IsNullOrWhiteSpace(Config.DbName) ? "gudang" : Config.DbName.Trim();

        public GudangObatAdapter(GudangConfigModel config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public DataTable CariMasterBarang(string keyword = "", bool hanyaStokKritis = false, int limit = 500)
        {
            var sql = $@"
                SELECT
                    @kodeGudang AS kode_gudang,
                    id_obat AS id_barang_gudang,
                    COALESCE(kode_obat, '') AS kode_barang,
                    nama_obat AS nama_barang,
                    COALESCE(satuan, '') AS satuan_dasar,
                    CAST(NULL AS SIGNED) AS kode_satuan_id,
                    COALESCE(jenis_kemasan, '') AS satuan_kemasan,
                    COALESCE(qty_per_kemasan, 1) AS qty_per_kemasan,
                    COALESCE(stok_saat_ini, 0) AS stok_saat_ini,
                    COALESCE(min_stock, 0) AS min_stock,
                    COALESCE(kode_rak, '') AS kode_rak,
                    COALESCE(barcode, '') AS barcode,
                    COALESCE(keterangan_pemakaian, '') AS grup_kategori,
                    COALESCE(mesin, '') AS mesin_bagian,
                    CASE WHEN COALESCE(min_stock, 0) > 0 AND COALESCE(stok_saat_ini, 0) <= COALESCE(min_stock, 0)
                         THEN 'KRITIS' ELSE 'AMAN' END AS status_stok
                FROM `{Db}`.`go_master_obat`
                WHERE 1 = 1";

            var parameters = new List<MySqlParameter>
            {
                new MySqlParameter("@kodeGudang", KodeGudang)
            };

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += @" AND (kode_obat LIKE @kw OR nama_obat LIKE @kw OR barcode LIKE @kw OR kode_rak LIKE @kw OR mesin LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            if (hanyaStokKritis)
            {
                sql += " AND COALESCE(min_stock, 0) > 0 AND COALESCE(stok_saat_ini, 0) <= COALESCE(min_stock, 0)";
            }

            sql += $" ORDER BY nama_obat ASC LIMIT {Math.Max(1, Math.Min(limit, 2000))};";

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
                SELECT id_obat, kode_obat, nama_obat, satuan, qty_per_kemasan, jenis_kemasan,
                       stok_saat_ini, min_stock, kode_rak, barcode, mesin, keterangan_pemakaian
                FROM `{Db}`.`go_master_obat`
                WHERE kode_obat = @key OR barcode = @key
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
                    IdBarangGudang = Convert.ToInt32(r["id_obat"]),
                    KodeBarang = r["kode_obat"]?.ToString() ?? string.Empty,
                    NamaBarang = r["nama_obat"]?.ToString() ?? string.Empty,
                    SatuanDasar = r["satuan"]?.ToString() ?? string.Empty,
                    SatuanKemasan = r["jenis_kemasan"] == DBNull.Value ? null : r["jenis_kemasan"].ToString(),
                    QtyPerKemasan = r["qty_per_kemasan"] == DBNull.Value || Convert.ToDecimal(r["qty_per_kemasan"]) <= 0
                        ? 1m
                        : Convert.ToDecimal(r["qty_per_kemasan"]),
                    StokSaatIni = r["stok_saat_ini"] == DBNull.Value ? 0m : Convert.ToDecimal(r["stok_saat_ini"]),
                    MinStock = r["min_stock"] == DBNull.Value ? 0m : Convert.ToDecimal(r["min_stock"]),
                    KodeRak = r["kode_rak"] == DBNull.Value ? null : r["kode_rak"].ToString(),
                    Barcode = r["barcode"] == DBNull.Value ? null : r["barcode"].ToString(),
                    GrupAtauKategori = r["keterangan_pemakaian"] == DBNull.Value ? null : r["keterangan_pemakaian"].ToString(),
                    MesinAtauBagian = r["mesin"] == DBNull.Value ? null : r["mesin"].ToString()
                };
            }
        }

        public DataTable AmbilPengajuanPendingLokal()
        {
            string sql = $@"
                SELECT
                    @kodeGudang AS asal_gudang,
                    p.no_pengajuan,
                    p.tanggal_pengajuan,
                    p.tanggal_dibutuhkan,
                    COALESCE(p.diajukan_oleh, '') AS diajukan_oleh,
                    p.status,
                    COALESCE(p.no_op, '') AS no_op,
                    COALESCE(p.no_antrian, '') AS no_antrian,
                    COALESCE(p.nama_supplier, '') AS nama_supplier,
                    COUNT(d.id_detail) AS jumlah_item,
                    COALESCE(p.keterangan, '') AS catatan
                FROM `{Db}`.`go_pengajuan_barang` p
                LEFT JOIN `{Db}`.`go_pengajuan_detail` d ON d.no_pengajuan = p.no_pengajuan
                WHERE p.status IN ('DIAJUKAN', 'DIPESAN', 'PARSIAL')
                GROUP BY p.no_pengajuan, p.tanggal_pengajuan, p.tanggal_dibutuhkan,
                         p.diajukan_oleh, p.status, p.no_op, p.no_antrian, p.nama_supplier, p.keterangan
                ORDER BY p.tanggal_pengajuan DESC, p.no_pengajuan DESC;";

            using (var conn = DbHelper.CreateConnection(overrideDatabase: Db, overrideHost: Config.DbHost, overridePort: Config.DbPort))
            {
                conn.Open();
                return DbHelper.Query(conn, null, sql, new MySqlParameter("@kodeGudang", KodeGudang));
            }
        }

        public DataTable AmbilDaftarBtbLokal(DateTime dari, DateTime sampai, string keyword = "")
        {
            var sql = $@"
                SELECT
                    m.no_btb,
                    @kodeGudang AS asal_gudang,
                    m.tanggal AS tanggal_btb,
                    DATE_FORMAT(m.tanggal, '%d/%m/%Y') AS tgl_btb_str,
                    COALESCE(m.no_op, '-') AS no_op,
                    COALESCE(m.no_pengajuan, '-') AS no_pengajuan,
                    COALESCE(m.nama_supplier, '-') AS nama_supplier,
                    COALESCE(m.no_surat_jalan, '-') AS no_surat_jalan,
                    COALESCE(m.created_by, '-') AS diterima_oleh,
                    COUNT(r.id_riwayat_masuk) AS jml_item,
                    'SYNCED' AS status_sync,
                    '-' AS exported_str,
                    'APP OBAT' AS sumber,
                    COALESCE(m.keterangan, '') AS keterangan
                FROM `{Db}`.`go_barang_masuk` m
                LEFT JOIN `{Db}`.`go_riwayat_barang_masuk` r ON r.no_btb = m.no_btb
                WHERE m.tanggal >= @dari AND m.tanggal <= @sampai";

            var parameters = new List<MySqlParameter>
            {
                new MySqlParameter("@kodeGudang", KodeGudang),
                new MySqlParameter("@dari", dari.Date),
                new MySqlParameter("@sampai", sampai.Date)
            };

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += @" AND (m.no_btb LIKE @kw OR m.no_op LIKE @kw OR m.no_pengajuan LIKE @kw
                               OR m.nama_supplier LIKE @kw OR m.no_surat_jalan LIKE @kw OR r.nama_obat LIKE @kw OR r.kode_obat LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            sql += @"
                GROUP BY m.no_btb, m.tanggal, m.no_op, m.no_pengajuan, m.nama_supplier,
                         m.no_surat_jalan, m.created_by, m.keterangan
                ORDER BY m.tanggal DESC, m.no_btb DESC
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
                    COALESCE(kode_obat, '-') AS kode_barang,
                    nama_obat AS nama_barang,
                    COALESCE(qty_input, jumlah) AS qty_input,
                    COALESCE(satuan_input, satuan) AS satuan_input,
                    jumlah AS qty_masuk_dasar,
                    satuan AS satuan_dasar,
                    COALESCE(kode_rak, '-') AS kode_rak_tujuan,
                    0.00 AS harga_satuan,
                    '-' AS no_batch_atau_sn,
                    COALESCE(keterangan, '') AS keterangan
                FROM `{Db}`.`go_riwayat_barang_masuk`
                WHERE no_btb = @no
                ORDER BY id_riwayat_masuk ASC;";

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
                    b.tanggal AS tanggal_bkb,
                    DATE_FORMAT(b.tanggal, '%d/%m/%Y') AS tgl_bkb_str,
                    COALESCE(NULLIF(b.bagian, ''), '-') AS bagian_tujuan,
                    COALESCE(NULLIF(b.sn, ''), '-') AS penerima,
                    COALESCE(NULLIF(b.gudang, ''), 'OBAT') AS referensi,
                    COALESCE(b.keterangan, '') AS keperluan,
                    COUNT(r.id_riwayat) AS jml_item,
                    COALESCE(SUM(r.jumlah), 0) AS total_qty,
                    'APP OBAT' AS sumber,
                    '-' AS exported_str
                FROM `{Db}`.`go_barang_keluar` b
                LEFT JOIN `{Db}`.`go_riwayat_barang_keluar` r ON r.no_bkb = b.no_bkb
                WHERE b.tanggal >= @dari AND b.tanggal <= @sampai";

            var parameters = new List<MySqlParameter>
            {
                new MySqlParameter("@kodeGudang", KodeGudang),
                new MySqlParameter("@dari", dari.Date),
                new MySqlParameter("@sampai", sampai.Date)
            };

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += @" AND (b.no_bkb LIKE @kw OR b.bagian LIKE @kw OR b.keterangan LIKE @kw
                               OR b.sn LIKE @kw OR r.kode_obat LIKE @kw OR r.nama_obat LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            sql += @"
                GROUP BY b.no_bkb, b.tanggal, b.bagian, b.sn, b.gudang, b.keterangan
                ORDER BY b.tanggal DESC, b.no_bkb DESC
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
                    COALESCE(r.kode_obat, '-') AS kode_barang,
                    r.nama_obat AS nama_barang,
                    COALESCE(r.jumlah, 0) AS qty_keluar,
                    COALESCE(NULLIF(r.satuan, ''), m.satuan, '') AS satuan,
                    COALESCE(NULLIF(r.kode_rak, ''), m.kode_rak, '-') AS kode_rak,
                    COALESCE(b.keterangan, '') AS keterangan
                FROM `{Db}`.`go_riwayat_barang_keluar` r
                LEFT JOIN `{Db}`.`go_barang_keluar` b ON b.no_bkb = r.no_bkb
                LEFT JOIN `{Db}`.`go_master_obat` m ON m.kode_obat = r.kode_obat
                WHERE r.no_bkb = @no
                ORDER BY r.id_riwayat ASC;";

            using (var conn = DbHelper.CreateConnection(overrideDatabase: Db, overrideHost: Config.DbHost, overridePort: Config.DbPort))
            {
                conn.Open();
                return DbHelper.Query(conn, null, sql, new MySqlParameter("@no", noBkb));
            }
        }

        public void TerapkanBarangMasuk(MySqlConnection conn, MySqlTransaction tx, BtbSyncHeaderDto btb)
        {
            if (btb == null || btb.Items == null || btb.Items.Count == 0)
                throw new ArgumentException("Data BTB tidak valid atau tidak memiliki item.");

            // Cek apakah no_pengajuan ada di go_pengajuan_barang (agar aman terhadap FK fk_btb_pengajuan)
            string ppLokal = null;
            if (!string.IsNullOrWhiteSpace(btb.NoPengajuan))
            {
                var exists = Convert.ToInt32(DbHelper.ExecuteScalar(conn, tx,
                    $"SELECT COUNT(*) FROM `{Db}`.`go_pengajuan_barang` WHERE no_pengajuan = @no;",
                    new MySqlParameter("@no", btb.NoPengajuan.Trim())));

                if (exists > 0) ppLokal = btb.NoPengajuan.Trim();
            }

            // 1. Mirror Header BTB ke go_barang_masuk agar Kartu Stok & Dashboard Gudang Obat tetap sinkron
            string qHeader = $@"
                INSERT INTO `{Db}`.`go_barang_masuk`
                    (no_btb, tanggal, no_pengajuan, no_op, no_surat_jalan, nama_supplier, gudang_tujuan, keterangan, created_by)
                VALUES
                    (@noBtb, @tgl, @noPp, @noOp, @sj, @sup, @gudang, @ket, @by);";

            DbHelper.Execute(conn, tx, qHeader,
                new MySqlParameter("@noBtb", btb.NoBtb),
                new MySqlParameter("@tgl", btb.TanggalBtb.Date),
                new MySqlParameter("@noPp", (object)ppLokal ?? DBNull.Value),
                new MySqlParameter("@noOp", string.IsNullOrWhiteSpace(btb.NoOp) ? (object)DBNull.Value : btb.NoOp.Trim()),
                new MySqlParameter("@sj", string.IsNullOrWhiteSpace(btb.NoSuratJalan) ? (object)DBNull.Value : btb.NoSuratJalan.Trim()),
                new MySqlParameter("@sup", string.IsNullOrWhiteSpace(btb.NamaSupplier) ? (object)DBNull.Value : btb.NamaSupplier.Trim()),
                new MySqlParameter("@gudang", string.IsNullOrWhiteSpace(btb.GudangTujuanLabel) ? "OBAT" : btb.GudangTujuanLabel.Trim()),
                new MySqlParameter("@ket", string.IsNullOrWhiteSpace(btb.Keterangan) ? (object)DBNull.Value : btb.Keterangan.Trim()),
                new MySqlParameter("@by", string.IsNullOrWhiteSpace(btb.DiterimaOleh) ? (object)DBNull.Value : btb.DiterimaOleh.Trim()));

            // 2. Proses per item: riwayat masuk + update stok + mutasi IN (+ update PP lokal bila terkait)
            foreach (var item in btb.Items)
            {
                int idObat = ResolveIdObat(conn, tx, item);

                string qDet = $@"
                    INSERT INTO `{Db}`.`go_riwayat_barang_masuk`
                        (no_btb, id_pengajuan_detail, id_obat, kode_obat, nama_obat,
                         qty_input, satuan_input, jumlah, satuan, kode_rak, keterangan)
                    VALUES
                        (@noBtb, @idPpDet, @idObat, @kode, @nama,
                         @qtyIn, @satIn, @jumlah, @satuan, @rak, @ket);";

                DbHelper.Execute(conn, tx, qDet,
                    new MySqlParameter("@noBtb", btb.NoBtb),
                    new MySqlParameter("@idPpDet", item.IdPengajuanDetailLokal.HasValue ? (object)item.IdPengajuanDetailLokal.Value : DBNull.Value),
                    new MySqlParameter("@idObat", idObat),
                    new MySqlParameter("@kode", string.IsNullOrWhiteSpace(item.KodeBarang) ? (object)DBNull.Value : item.KodeBarang.Trim()),
                    new MySqlParameter("@nama", item.NamaBarang.Trim()),
                    new MySqlParameter("@qtyIn", item.QtyInput),
                    new MySqlParameter("@satIn", string.IsNullOrWhiteSpace(item.SatuanInput) ? item.SatuanDasar : item.SatuanInput.Trim()),
                    new MySqlParameter("@jumlah", item.QtyMasukDasar),
                    new MySqlParameter("@satuan", item.SatuanDasar.Trim()),
                    new MySqlParameter("@rak", string.IsNullOrWhiteSpace(item.KodeRakTujuan) ? (object)DBNull.Value : item.KodeRakTujuan.Trim()),
                    new MySqlParameter("@ket", string.IsNullOrWhiteSpace(item.Keterangan) ? (object)DBNull.Value : item.Keterangan.Trim()));

                DbHelper.Execute(conn, tx,
                    $"UPDATE `{Db}`.`go_master_obat` SET stok_saat_ini = COALESCE(stok_saat_ini, 0) + @qty WHERE id_obat = @id;",
                    new MySqlParameter("@qty", item.QtyMasukDasar),
                    new MySqlParameter("@id", idObat));

                string ketMutasi = $"{btb.NoBtb} | {item.QtyInput:#,##0.##} {item.SatuanInput}" +
                    (string.IsNullOrWhiteSpace(btb.NoOp) ? "" : $" | OP: {btb.NoOp}") +
                    (string.IsNullOrWhiteSpace(btb.NamaSupplier) ? "" : $" | {btb.NamaSupplier}");
                if (ketMutasi.Length > 250) ketMutasi = ketMutasi.Substring(0, 250);

                DbHelper.Execute(conn, tx,
                    $@"INSERT INTO `{Db}`.`go_mutasi_stok` (id_obat, no_referensi, tanggal, jenis_mutasi, qty, keterangan)
                       VALUES (@idObat, @noRef, @tgl, 'IN', @qty, @ket);",
                    new MySqlParameter("@idObat", idObat),
                    new MySqlParameter("@noRef", btb.NoBtb),
                    new MySqlParameter("@tgl", btb.TanggalBtb.Date),
                    new MySqlParameter("@qty", item.QtyMasukDasar),
                    new MySqlParameter("@ket", ketMutasi));

                if (item.IdPengajuanDetailLokal.HasValue)
                {
                    DbHelper.Execute(conn, tx,
                        $"UPDATE `{Db}`.`go_pengajuan_detail` SET qty_diterima = qty_diterima + @qty WHERE id_detail = @idDet;",
                        new MySqlParameter("@qty", item.QtyMasukDasar),
                        new MySqlParameter("@idDet", item.IdPengajuanDetailLokal.Value));
                }
            }

            if (!string.IsNullOrEmpty(ppLokal))
            {
                RecalcStatusPpLokal(conn, tx, ppLokal, btb.NoOp, btb.NamaSupplier);
            }
        }

        public void BatalkanBarangMasuk(MySqlConnection conn, MySqlTransaction tx, string noBtb)
        {
            if (string.IsNullOrWhiteSpace(noBtb)) return;

            var noPpObj = DbHelper.ExecuteScalar(conn, tx,
                $"SELECT no_pengajuan FROM `{Db}`.`go_barang_masuk` WHERE no_btb = @no LIMIT 1;",
                new MySqlParameter("@no", noBtb));
            string noPp = noPpObj == null || noPpObj == DBNull.Value ? null : noPpObj.ToString();

            var dtItems = DbHelper.Query(conn, tx,
                $"SELECT id_obat, id_pengajuan_detail, jumlah FROM `{Db}`.`go_riwayat_barang_masuk` WHERE no_btb = @no;",
                new MySqlParameter("@no", noBtb));

            foreach (DataRow r in dtItems.Rows)
            {
                int idObat = Convert.ToInt32(r["id_obat"]);
                decimal qty = Convert.ToDecimal(r["jumlah"]);

                DbHelper.Execute(conn, tx,
                    $"UPDATE `{Db}`.`go_master_obat` SET stok_saat_ini = GREATEST(COALESCE(stok_saat_ini, 0) - @qty, 0) WHERE id_obat = @id;",
                    new MySqlParameter("@qty", qty),
                    new MySqlParameter("@id", idObat));

                if (r["id_pengajuan_detail"] != DBNull.Value)
                {
                    int idPpDet = Convert.ToInt32(r["id_pengajuan_detail"]);
                    DbHelper.Execute(conn, tx,
                        $"UPDATE `{Db}`.`go_pengajuan_detail` SET qty_diterima = GREATEST(qty_diterima - @qty, 0) WHERE id_detail = @idDet;",
                        new MySqlParameter("@qty", qty),
                        new MySqlParameter("@idDet", idPpDet));
                }
            }

            DbHelper.Execute(conn, tx,
                $"DELETE FROM `{Db}`.`go_mutasi_stok` WHERE no_referensi = @no;",
                new MySqlParameter("@no", noBtb));

            DbHelper.Execute(conn, tx,
                $"DELETE FROM `{Db}`.`go_barang_masuk` WHERE no_btb = @no;",
                new MySqlParameter("@no", noBtb));

            if (!string.IsNullOrEmpty(noPp))
            {
                RecalcStatusPpLokal(conn, tx, noPp, null, null);
            }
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
                int idObat = ResolveIdObat(conn, tx, item);

                DbHelper.Execute(conn, tx,
                    $"UPDATE `{Db}`.`go_master_obat` SET stok_saat_ini = GREATEST(COALESCE(stok_saat_ini, 0) - @qty, 0) WHERE id_obat = @id;",
                    new MySqlParameter("@qty", item.QtyMasukDasar),
                    new MySqlParameter("@id", idObat));

                string ket = $"Retur {noRetur} (BTB: {noBtbAsal}) - {alasan}";
                if (ket.Length > 250) ket = ket.Substring(0, 250);

                DbHelper.Execute(conn, tx,
                    $@"INSERT INTO `{Db}`.`go_mutasi_stok` (id_obat, no_referensi, tanggal, jenis_mutasi, qty, keterangan)
                       VALUES (@idObat, @noRef, @tgl, 'OUT', @qty, @ket);",
                    new MySqlParameter("@idObat", idObat),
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
                        $"SELECT COUNT(*) FROM `{Db}`.`go_master_obat`;"));
                    var mutasi = Convert.ToInt32(DbHelper.ExecuteScalar(conn, null,
                        $"SELECT COUNT(*) FROM `{Db}`.`go_mutasi_stok`;"));

                    ringkasan = $"Siap ({total:N0} item master obat, {mutasi:N0} riwayat mutasi di DB {Db}).";
                    return true;
                }
            }
            catch (Exception ex)
            {
                ringkasan = "Tabel Gudang Obat belum siap: " + ex.Message;
                return false;
            }
        }

        private int ResolveIdObat(MySqlConnection conn, MySqlTransaction tx, BtbSyncItemDto item)
        {
            if (item.IdBarangGudang.HasValue && item.IdBarangGudang.Value > 0)
                return item.IdBarangGudang.Value;

            if (!string.IsNullOrWhiteSpace(item.KodeBarang))
            {
                var found = DbHelper.ExecuteScalar(conn, tx,
                    $"SELECT id_obat FROM `{Db}`.`go_master_obat` WHERE kode_obat = @kode LIMIT 1;",
                    new MySqlParameter("@kode", item.KodeBarang.Trim()));

                if (found != null && found != DBNull.Value)
                    return Convert.ToInt32(found);
            }

            throw new InvalidOperationException(
                $"Barang '{item.KodeBarang} - {item.NamaBarang}' belum terdaftar di master Gudang Obat (go_master_obat).");
        }

        private void RecalcStatusPpLokal(MySqlConnection conn, MySqlTransaction tx, string noPp, string noOp, string supplier)
        {
            var dt = DbHelper.Query(conn, tx, $@"
                SELECT
                    COALESCE(SUM(CASE WHEN qty_diterima < qty_diminta THEN 1 ELSE 0 END), 0) AS belum_lunas,
                    COALESCE(SUM(qty_diterima), 0) AS total_terima
                FROM `{Db}`.`go_pengajuan_detail`
                WHERE no_pengajuan = @no;",
                new MySqlParameter("@no", noPp));

            if (dt.Rows.Count == 0) return;

            int belumLunas = Convert.ToInt32(dt.Rows[0]["belum_lunas"]);
            decimal totalTerima = Convert.ToDecimal(dt.Rows[0]["total_terima"]);

            string statusBaru = totalTerima <= 0m
                ? (string.IsNullOrWhiteSpace(noOp) ? "DIAJUKAN" : "DIPESAN")
                : (belumLunas == 0 ? "SELESAI" : "PARSIAL");

            DbHelper.Execute(conn, tx, $@"
                UPDATE `{Db}`.`go_pengajuan_barang`
                SET status = @status,
                    no_op = COALESCE(NULLIF(no_op, ''), @noOp),
                    nama_supplier = COALESCE(NULLIF(nama_supplier, ''), @sup)
                WHERE no_pengajuan = @no;",
                new MySqlParameter("@status", statusBaru),
                new MySqlParameter("@noOp", string.IsNullOrWhiteSpace(noOp) ? (object)DBNull.Value : noOp.Trim()),
                new MySqlParameter("@sup", string.IsNullOrWhiteSpace(supplier) ? (object)DBNull.Value : supplier.Trim()),
                new MySqlParameter("@no", noPp));
        }
    }
}
