using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using MySql.Data.MySqlClient;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Models;

namespace PurchasingUP.Repositories
{
    public class BtbRepository
    {
        private readonly GudangConfigRepository _gudangRepo = new GudangConfigRepository();

        /// <summary>
        /// Format nomor BTB standar: BTB-YYM-NNN-SUFFIX (mis. BTB-26L-001-OBT / -ENG / -WH).
        /// </summary>
        public string GenerateNextNoBtb(string kodeGudang, DateTime tanggal)
        {
            var cfg = _gudangRepo.GetByKode(kodeGudang);
            string suffix = cfg?.SuffixDokumen ?? kodeGudang.Trim().ToUpperInvariant();
            char bulanCode = (char)('A' + (tanggal.Month - 1));
            string prefix = $"BTB-{tanggal:yy}{bulanCode}-";
            string pattern = $"{prefix}%-{suffix}";

            const string sql = @"
                SELECT no_btb
                FROM pur_btb
                WHERE no_btb LIKE @pat
                ORDER BY no_btb DESC
                LIMIT 1;";

            var last = DbHelper.ExecuteScalar(sql, new MySqlParameter("@pat", pattern))?.ToString();
            int nextSeq = 1;

            if (!string.IsNullOrWhiteSpace(last))
            {
                var parts = last.Split('-');
                if (parts.Length >= 3 && int.TryParse(parts[2], out int parsed))
                    nextSeq = parsed + 1;
            }

            string candidate;
            do
            {
                candidate = $"{prefix}{nextSeq:D3}-{suffix}";
                nextSeq++;
            } while (Exists(candidate));

            return candidate;
        }

        public bool Exists(string noBtb)
        {
            var cnt = Convert.ToInt32(DbHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM pur_btb WHERE no_btb = @no;",
                new MySqlParameter("@no", noBtb)));
            return cnt > 0;
        }

        /// <summary>
        /// Mengambil daftar BTB terpadu lintas aplikasi:
        /// 1) BTB yang diinput di Purchasing_UP (pur_btb)
        /// 2) BTB yang diinput langsung di Aplikasi Gudang Obat (go_barang_masuk)
        /// 3) BTB yang diinput langsung di Aplikasi Gudang Engineering (barang_masuk)
        /// Otomatis dideduplikasi berdasarkan no_btb agar hasil mirror tidak tampil dobel.
        /// </summary>
        public DataTable GetDaftarBtbTerpadu(
            DateTime dari,
            DateTime sampai,
            string filterGudang = "SEMUA",
            string filterSumber = "SEMUA",
            string keyword = "")
        {
            var result = CreateUnifiedBtbSchema();
            var seenNoBtb = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            bool includePurchasing = string.Equals(filterSumber, "SEMUA", StringComparison.OrdinalIgnoreCase)
                                     || string.Equals(filterSumber, "PURCHASING", StringComparison.OrdinalIgnoreCase);
            bool includeGudangApp = string.Equals(filterSumber, "SEMUA", StringComparison.OrdinalIgnoreCase)
                                    || string.Equals(filterSumber, "APLIKASI GUDANG", StringComparison.OrdinalIgnoreCase);

            // 1. Ambil dari DB purchasing (pur_btb)
            if (includePurchasing)
            {
                var dtPur = QueryBtbPurchasing(dari, sampai, filterGudang, keyword);
                foreach (DataRow r in dtPur.Rows)
                {
                    string noBtb = r["no_btb"]?.ToString().Trim() ?? string.Empty;
                    if (string.IsNullOrEmpty(noBtb) || !seenNoBtb.Add(noBtb)) continue;
                    ImportUnifiedRow(result, r);
                }
            }

            // 2. Ambil dari masing-masing adapter gudang aktif (OBAT, ENG, WH)
            if (includeGudangApp)
            {
                var adapters = string.Equals(filterGudang, "SEMUA", StringComparison.OrdinalIgnoreCase)
                    ? GudangAdapterFactory.GetActiveAdapters(respectUserAccess: true)
                    : new List<IGudangStockAdapter> { GudangAdapterFactory.GetAdapter(filterGudang) };

                foreach (var adp in adapters)
                {
                    try
                    {
                        var dtLokal = adp.AmbilDaftarBtbLokal(dari, sampai, keyword);
                        foreach (DataRow r in dtLokal.Rows)
                        {
                            string noBtb = r["no_btb"]?.ToString().Trim() ?? string.Empty;
                            if (string.IsNullOrEmpty(noBtb)) continue;

                            // Skip jika sudah ada di pur_btb (hasil mirror dari Purchasing)
                            if (!seenNoBtb.Add(noBtb)) continue;
                            ImportUnifiedRow(result, r);
                        }
                    }
                    catch
                    {
                        // Gudang tertentu gagal dibaca tidak menghentikan gudang lain
                    }
                }
            }

            // Urutkan terbaru ke terlama
            var dv = result.DefaultView;
            dv.Sort = "tanggal_btb DESC, no_btb DESC";
            return dv.ToTable();
        }

        private DataTable QueryBtbPurchasing(DateTime dari, DateTime sampai, string filterGudang, string keyword)
        {
            var sql = @"
                SELECT
                    b.no_btb,
                    b.asal_gudang,
                    b.tanggal_btb,
                    DATE_FORMAT(b.tanggal_btb, '%d/%m/%Y') AS tgl_btb_str,
                    COALESCE(NULLIF(b.no_op, ''), '-') AS no_op,
                    COALESCE(NULLIF(b.no_pengajuan, ''), '-') AS no_pengajuan,
                    b.nama_supplier,
                    COALESCE(NULLIF(b.no_surat_jalan, ''), '-') AS no_surat_jalan,
                    COALESCE(NULLIF(b.diterima_oleh, ''), '-') AS diterima_oleh,
                    COUNT(d.id_btb_detail) AS jml_item,
                    b.status_sync_gudang AS status_sync,
                    CASE WHEN b.exported_accurate_at IS NULL THEN 'BELUM' ELSE DATE_FORMAT(b.exported_accurate_at, '%d/%m/%Y') END AS exported_str,
                    'PURCHASING' AS sumber,
                    COALESCE(b.keterangan, '') AS keterangan
                FROM pur_btb b
                LEFT JOIN pur_btb_detail d ON d.no_btb = b.no_btb
                WHERE b.tanggal_btb >= @dari AND b.tanggal_btb <= @sampai";

            var parameters = new List<MySqlParameter>
            {
                new MySqlParameter("@dari", dari.Date),
                new MySqlParameter("@sampai", sampai.Date)
            };

            if (!string.IsNullOrWhiteSpace(filterGudang) && !string.Equals(filterGudang, "SEMUA", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND b.asal_gudang = @gdg";
                parameters.Add(new MySqlParameter("@gdg", filterGudang.Trim().ToUpperInvariant()));
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += @" AND (b.no_btb LIKE @kw OR b.no_op LIKE @kw OR b.no_pengajuan LIKE @kw
                               OR b.nama_supplier LIKE @kw OR b.no_surat_jalan LIKE @kw
                               OR d.kode_barang LIKE @kw OR d.nama_barang LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            sql += @"
                GROUP BY b.no_btb, b.asal_gudang, b.tanggal_btb, b.no_op, b.no_pengajuan,
                         b.nama_supplier, b.no_surat_jalan, b.diterima_oleh, b.status_sync_gudang,
                         b.exported_accurate_at, b.keterangan
                ORDER BY b.tanggal_btb DESC, b.no_btb DESC
                LIMIT 300;";

            return DbHelper.Query(sql, parameters.ToArray());
        }

        public DataTable GetDetailBtbTerpadu(string noBtb, string asalGudang, string sumber)
        {
            if (string.Equals(sumber, "PURCHASING", StringComparison.OrdinalIgnoreCase))
            {
                const string sql = @"
                    SELECT
                        kode_barang,
                        nama_barang,
                        qty_input,
                        satuan_input,
                        qty_masuk_dasar,
                        satuan_dasar,
                        COALESCE(NULLIF(kode_rak_tujuan, ''), '-') AS kode_rak_tujuan,
                        harga_satuan,
                        COALESCE(NULLIF(no_batch_atau_sn, ''), '-') AS no_batch_atau_sn,
                        COALESCE(keterangan, '') AS keterangan
                    FROM pur_btb_detail
                    WHERE no_btb = @no
                    ORDER BY id_btb_detail ASC;";

                return DbHelper.Query(sql, new MySqlParameter("@no", noBtb));
            }

            var adapter = GudangAdapterFactory.GetAdapter(asalGudang);
            return adapter.AmbilDetailBtbLokal(noBtb);
        }

        public BtbHeaderModel GetHeaderDanDetailUntukCetak(string noBtb, string asalGudang, string sumber, DataRow fallbackRow = null)
        {
            BtbHeaderModel header = null;

            if (string.Equals(sumber, "PURCHASING", StringComparison.OrdinalIgnoreCase))
            {
                var dtH = DbHelper.Query(@"
                    SELECT no_btb, asal_gudang, tanggal_btb, no_op, no_pengajuan, id_supplier,
                           nama_supplier, no_surat_jalan, gudang_tujuan_label, diterima_oleh,
                           status_sync_gudang, exported_accurate_at, keterangan
                    FROM pur_btb WHERE no_btb = @no LIMIT 1;",
                    new MySqlParameter("@no", noBtb));

                if (dtH.Rows.Count > 0)
                {
                    var r = dtH.Rows[0];
                    header = new BtbHeaderModel
                    {
                        NoBtb = r["no_btb"]?.ToString(),
                        AsalGudang = r["asal_gudang"]?.ToString(),
                        TanggalBtb = Convert.ToDateTime(r["tanggal_btb"]),
                        NoOp = r["no_op"] == DBNull.Value ? null : r["no_op"].ToString(),
                        NoPengajuan = r["no_pengajuan"] == DBNull.Value ? null : r["no_pengajuan"].ToString(),
                        NamaSupplier = r["nama_supplier"]?.ToString(),
                        NoSuratJalan = r["no_surat_jalan"] == DBNull.Value ? null : r["no_surat_jalan"].ToString(),
                        DiterimaOleh = r["diterima_oleh"] == DBNull.Value ? null : r["diterima_oleh"].ToString(),
                        Keterangan = r["keterangan"] == DBNull.Value ? null : r["keterangan"].ToString(),
                        Sumber = "PURCHASING"
                    };
                }
            }

            if (header == null && fallbackRow != null)
            {
                header = new BtbHeaderModel
                {
                    NoBtb = fallbackRow["no_btb"]?.ToString(),
                    AsalGudang = fallbackRow["asal_gudang"]?.ToString(),
                    TanggalBtb = Convert.ToDateTime(fallbackRow["tanggal_btb"]),
                    NoOp = fallbackRow["no_op"]?.ToString(),
                    NoPengajuan = fallbackRow["no_pengajuan"]?.ToString(),
                    NamaSupplier = fallbackRow["nama_supplier"]?.ToString(),
                    NoSuratJalan = fallbackRow["no_surat_jalan"]?.ToString(),
                    DiterimaOleh = fallbackRow["diterima_oleh"]?.ToString(),
                    Keterangan = fallbackRow["keterangan"]?.ToString(),
                    Sumber = sumber
                };
            }

            if (header == null) return null;

            var dtDet = GetDetailBtbTerpadu(noBtb, asalGudang, sumber);
            foreach (DataRow dr in dtDet.Rows)
            {
                header.Details.Add(new BtbDetailModel
                {
                    NoBtb = header.NoBtb,
                    KodeBarang = dr["kode_barang"]?.ToString(),
                    NamaBarang = dr["nama_barang"]?.ToString(),
                    QtyInput = Convert.ToDecimal(dr["qty_input"]),
                    SatuanInput = dr["satuan_input"]?.ToString(),
                    QtyMasukDasar = Convert.ToDecimal(dr["qty_masuk_dasar"]),
                    SatuanDasar = dr["satuan_dasar"]?.ToString(),
                    KodeRakTujuan = dr["kode_rak_tujuan"]?.ToString(),
                    HargaSatuan = Convert.ToDecimal(dr["harga_satuan"]),
                    NoBatchAtauSn = dr["no_batch_atau_sn"]?.ToString(),
                    Keterangan = dr["keterangan"]?.ToString()
                });
            }

            return header;
        }

        public DataTable GetOpAktifUntukGudang(string kodeGudang)
        {
            const string sql = @"
                SELECT DISTINCT
                    o.no_op,
                    COALESCE(o.no_antrian, '') AS no_antrian,
                    o.id_supplier,
                    o.nama_supplier,
                    DATE_FORMAT(o.tanggal_op, '%d/%m/%Y') AS tgl_op,
                    o.status
                FROM pur_op o
                INNER JOIN pur_op_detail d ON d.no_op = o.no_op
                WHERE o.status IN ('DIPESAN', 'PARSIAL')
                  AND d.asal_gudang = @gdg
                  AND (d.qty_order_dasar - d.qty_diterima_dasar) > 0.001
                ORDER BY o.tanggal_op DESC, o.no_op DESC;";

            return DbHelper.Query(sql, new MySqlParameter("@gdg", kodeGudang.Trim().ToUpperInvariant()));
        }

        public DataTable GetItemOpSiapTerima(string noOp, string kodeGudang)
        {
            const string sql = @"
                SELECT
                    d.id_op_detail,
                    d.id_pp_detail,
                    COALESCE(pd.no_pengajuan, '') AS no_pengajuan,
                    d.id_barang_gudang,
                    d.kode_barang,
                    d.nama_barang,
                    d.qty_order_input,
                    d.satuan_input,
                    d.konversi_ke_dasar,
                    d.qty_order_dasar,
                    d.qty_diterima_dasar,
                    GREATEST(d.qty_order_dasar - d.qty_diterima_dasar, 0) AS sisa_dasar,
                    d.satuan_dasar,
                    d.harga_satuan
                FROM pur_op_detail d
                LEFT JOIN pur_pengajuan_detail pd ON pd.id_pp_detail = d.id_pp_detail
                WHERE d.no_op = @noOp
                  AND d.asal_gudang = @gdg
                  AND (d.qty_order_dasar - d.qty_diterima_dasar) > 0.001
                ORDER BY d.id_op_detail ASC;";

            return DbHelper.Query(sql,
                new MySqlParameter("@noOp", noOp.Trim()),
                new MySqlParameter("@gdg", kodeGudang.Trim().ToUpperInvariant()));
        }

        /// <summary>
        /// Menyimpan BTB secara ATOMIK lintas database:
        /// 1. Simpan header & detail ke purchasing (pur_btb, pur_btb_detail)
        /// 2. Tambah stok + mutasi IN + mirror header/detail ke DB gudang via IGudangStockAdapter
        /// 3. Update qty_diterima & status pada pur_op & pur_pengajuan
        /// Jika ada error di mana pun -> ROLLBACK penuh.
        /// </summary>
        public string SimpanBtbAtomik(BtbHeaderModel header)
        {
            if (header == null) throw new ArgumentNullException(nameof(header));
            if (header.Details == null || header.Details.Count == 0)
                throw new InvalidOperationException("Minimal harus ada 1 item barang diterima.");
            if (string.IsNullOrWhiteSpace(header.AsalGudang))
                throw new InvalidOperationException("Gudang penerima wajib dipilih.");
            if (string.IsNullOrWhiteSpace(header.NamaSupplier))
                throw new InvalidOperationException("Nama supplier wajib diisi.");

            var adapter = GudangAdapterFactory.GetAdapter(header.AsalGudang);

            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        if (string.IsNullOrWhiteSpace(header.NoBtb))
                            header.NoBtb = GenerateNextNoBtb(header.AsalGudang, header.TanggalBtb);

                        string noBtb = header.NoBtb.Trim().ToUpperInvariant();
                        string kodeGudang = header.AsalGudang.Trim().ToUpperInvariant();

                        // 1. Insert pur_btb
                        const string sqlH = @"
                            INSERT INTO pur_btb
                                (no_btb, asal_gudang, tanggal_btb, no_op, no_pengajuan,
                                 id_supplier, nama_supplier, no_surat_jalan, gudang_tujuan_label,
                                 diterima_oleh, status_sync_gudang, keterangan)
                            VALUES
                                (@noBtb, @gdg, @tgl, @noOp, @noPp,
                                 @idSupp, @namaSupp, @sj, @labelGdg,
                                 @oleh, 'SYNCED', @ket);";

                        DbHelper.Execute(conn, tx, sqlH,
                            new MySqlParameter("@noBtb", noBtb),
                            new MySqlParameter("@gdg", kodeGudang),
                            new MySqlParameter("@tgl", header.TanggalBtb.Date),
                            new MySqlParameter("@noOp", string.IsNullOrWhiteSpace(header.NoOp) ? (object)DBNull.Value : header.NoOp.Trim()),
                            new MySqlParameter("@noPp", string.IsNullOrWhiteSpace(header.NoPengajuan) ? (object)DBNull.Value : header.NoPengajuan.Trim()),
                            new MySqlParameter("@idSupp", header.IdSupplier.HasValue ? (object)header.IdSupplier.Value : DBNull.Value),
                            new MySqlParameter("@namaSupp", header.NamaSupplier.Trim()),
                            new MySqlParameter("@sj", string.IsNullOrWhiteSpace(header.NoSuratJalan) ? (object)DBNull.Value : header.NoSuratJalan.Trim()),
                            new MySqlParameter("@labelGdg", string.IsNullOrWhiteSpace(header.GudangTujuanLabel) ? kodeGudang : header.GudangTujuanLabel.Trim()),
                            new MySqlParameter("@oleh", string.IsNullOrWhiteSpace(header.DiterimaOleh) ? UserSession.NamaLengkap : header.DiterimaOleh.Trim()),
                            new MySqlParameter("@ket", string.IsNullOrWhiteSpace(header.Keterangan) ? (object)DBNull.Value : header.Keterangan.Trim()));

                        // 2. Insert pur_btb_detail + update OP/PP + kumpulkan DTO untuk adapter gudang
                        const string sqlD = @"
                            INSERT INTO pur_btb_detail
                                (no_btb, id_op_detail, id_pp_detail, id_barang_gudang, kode_barang, nama_barang,
                                 kode_rak_tujuan, qty_input, satuan_input, konversi_ke_dasar, qty_masuk_dasar,
                                 satuan_dasar, harga_satuan, no_batch_atau_sn, tgl_expired, keterangan)
                            VALUES
                                (@noBtb, @idOpDet, @idPpDet, @idBrg, @kode, @nama,
                                 @rak, @qIn, @satIn, @konv, @qDasar,
                                 @satDasar, @harga, @batch, @exp, @ket);";

                        var syncDto = new BtbSyncHeaderDto
                        {
                            NoBtb = noBtb,
                            AsalGudang = kodeGudang,
                            TanggalBtb = header.TanggalBtb.Date,
                            NoOp = header.NoOp,
                            NoPengajuan = header.NoPengajuan,
                            NoSuratJalan = header.NoSuratJalan,
                            NamaSupplier = header.NamaSupplier.Trim(),
                            GudangTujuanLabel = string.IsNullOrWhiteSpace(header.GudangTujuanLabel) ? kodeGudang : header.GudangTujuanLabel.Trim(),
                            GrupBarang = kodeGudang == "ENG" ? "ENGINEERING" : kodeGudang,
                            DiterimaOleh = string.IsNullOrWhiteSpace(header.DiterimaOleh) ? UserSession.NamaLengkap : header.DiterimaOleh.Trim(),
                            Keterangan = header.Keterangan
                        };

                        var affectedOps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        var affectedPps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        if (!string.IsNullOrWhiteSpace(header.NoOp)) affectedOps.Add(header.NoOp.Trim());
                        if (!string.IsNullOrWhiteSpace(header.NoPengajuan)) affectedPps.Add(header.NoPengajuan.Trim());

                        foreach (var item in header.Details)
                        {
                            decimal konv = item.KonversiKeDasar <= 0m ? 1m : item.KonversiKeDasar;
                            decimal qtyDasar = item.QtyMasukDasar > 0m ? item.QtyMasukDasar : Math.Round(item.QtyInput * konv, 2);

                            DbHelper.Execute(conn, tx, sqlD,
                                new MySqlParameter("@noBtb", noBtb),
                                new MySqlParameter("@idOpDet", item.IdOpDetail.HasValue ? (object)item.IdOpDetail.Value : DBNull.Value),
                                new MySqlParameter("@idPpDet", item.IdPpDetail.HasValue ? (object)item.IdPpDetail.Value : DBNull.Value),
                                new MySqlParameter("@idBrg", item.IdBarangGudang.HasValue ? (object)item.IdBarangGudang.Value : DBNull.Value),
                                new MySqlParameter("@kode", (item.KodeBarang ?? "-").Trim()),
                                new MySqlParameter("@nama", item.NamaBarang.Trim()),
                                new MySqlParameter("@rak", string.IsNullOrWhiteSpace(item.KodeRakTujuan) ? (object)DBNull.Value : item.KodeRakTujuan.Trim()),
                                new MySqlParameter("@qIn", item.QtyInput),
                                new MySqlParameter("@satIn", string.IsNullOrWhiteSpace(item.SatuanInput) ? item.SatuanDasar : item.SatuanInput.Trim()),
                                new MySqlParameter("@konv", konv),
                                new MySqlParameter("@qDasar", qtyDasar),
                                new MySqlParameter("@satDasar", item.SatuanDasar.Trim()),
                                new MySqlParameter("@harga", item.HargaSatuan),
                                new MySqlParameter("@batch", string.IsNullOrWhiteSpace(item.NoBatchAtauSn) ? (object)DBNull.Value : item.NoBatchAtauSn.Trim()),
                                new MySqlParameter("@exp", item.TglExpired.HasValue ? (object)item.TglExpired.Value.Date : DBNull.Value),
                                new MySqlParameter("@ket", string.IsNullOrWhiteSpace(item.Keterangan) ? (object)DBNull.Value : item.Keterangan.Trim()));

                            if (item.IdOpDetail.HasValue)
                            {
                                DbHelper.Execute(conn, tx,
                                    "UPDATE pur_op_detail SET qty_diterima_dasar = qty_diterima_dasar + @qty WHERE id_op_detail = @id;",
                                    new MySqlParameter("@qty", qtyDasar),
                                    new MySqlParameter("@id", item.IdOpDetail.Value));

                                var noOpRef = DbHelper.ExecuteScalar(conn, tx,
                                    "SELECT no_op FROM pur_op_detail WHERE id_op_detail = @id;",
                                    new MySqlParameter("@id", item.IdOpDetail.Value))?.ToString();
                                if (!string.IsNullOrWhiteSpace(noOpRef)) affectedOps.Add(noOpRef);
                            }

                            if (item.IdPpDetail.HasValue)
                            {
                                DbHelper.Execute(conn, tx,
                                    "UPDATE pur_pengajuan_detail SET qty_diterima = qty_diterima + @qty WHERE id_pp_detail = @id;",
                                    new MySqlParameter("@qty", qtyDasar),
                                    new MySqlParameter("@id", item.IdPpDetail.Value));

                                var noPpRef = DbHelper.ExecuteScalar(conn, tx,
                                    "SELECT no_pengajuan FROM pur_pengajuan_detail WHERE id_pp_detail = @id;",
                                    new MySqlParameter("@id", item.IdPpDetail.Value))?.ToString();
                                if (!string.IsNullOrWhiteSpace(noPpRef)) affectedPps.Add(noPpRef);
                            }

                            syncDto.Items.Add(new BtbSyncItemDto
                            {
                                IdBarangGudang = item.IdBarangGudang,
                                KodeBarang = item.KodeBarang,
                                NamaBarang = item.NamaBarang,
                                KodeRakTujuan = item.KodeRakTujuan,
                                QtyInput = item.QtyInput,
                                SatuanInput = string.IsNullOrWhiteSpace(item.SatuanInput) ? item.SatuanDasar : item.SatuanInput,
                                KonversiKeDasar = konv,
                                QtyMasukDasar = qtyDasar,
                                SatuanDasar = item.SatuanDasar,
                                KodeSatuanId = item.KodeSatuanId,
                                Keterangan = item.Keterangan
                            });
                        }

                        // 3. Sinkronisasi ATOMIK ke Database Gudang (Stok + Mutasi IN + Mirror BTB)
                        adapter.TerapkanBarangMasuk(conn, tx, syncDto);

                        // 4. Recalc status OP & PP (+ mirror progres penerimaan ke sip3.pembelian/barang_dibeli bila ENG)
                        foreach (var opNo in affectedOps) RecalcStatusOp(conn, tx, opNo);
                        foreach (var ppNo in affectedPps)
                        {
                            PengajuanRepository.RecalcStatusPp(conn, tx, ppNo);
                            if (string.Equals(kodeGudang, "ENG", StringComparison.OrdinalIgnoreCase))
                                SyncProgresBtbKeSip3(conn, tx, ppNo, header.TanggalBtb.Date);
                        }

                        AuditService.Log("SIMPAN_BTB", kodeGudang, noBtb,
                            $"Terima barang {noBtb} dari {header.NamaSupplier.Trim()} ({header.Details.Count} item, OP: {header.NoOp ?? "-"})",
                            conn, tx);

                        tx.Commit();
                        return noBtb;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void HapusBtbAtomik(string noBtb)
        {
            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        var dtH = DbHelper.Query(conn, tx,
                            "SELECT asal_gudang, no_op, no_pengajuan, exported_accurate_at FROM pur_btb WHERE no_btb = @no LIMIT 1;",
                            new MySqlParameter("@no", noBtb));

                        if (dtH.Rows.Count == 0)
                            throw new InvalidOperationException("BTB tidak ditemukan di database Purchasing.");

                        if (dtH.Rows[0]["exported_accurate_at"] != DBNull.Value)
                            throw new InvalidOperationException("BTB yang sudah di-export ke ACCURATE tidak dapat dihapus.");

                        string asalGudang = dtH.Rows[0]["asal_gudang"]?.ToString();

                        var dtDet = DbHelper.Query(conn, tx, @"
                            SELECT d.id_op_detail, d.id_pp_detail, d.qty_masuk_dasar,
                                   od.no_op, pd.no_pengajuan
                            FROM pur_btb_detail d
                            LEFT JOIN pur_op_detail od ON od.id_op_detail = d.id_op_detail
                            LEFT JOIN pur_pengajuan_detail pd ON pd.id_pp_detail = d.id_pp_detail
                            WHERE d.no_btb = @no;",
                            new MySqlParameter("@no", noBtb));

                        var affectedOps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        var affectedPps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        foreach (DataRow r in dtDet.Rows)
                        {
                            decimal qty = Convert.ToDecimal(r["qty_masuk_dasar"]);
                            if (r["id_op_detail"] != DBNull.Value)
                            {
                                DbHelper.Execute(conn, tx,
                                    "UPDATE pur_op_detail SET qty_diterima_dasar = GREATEST(qty_diterima_dasar - @qty, 0) WHERE id_op_detail = @id;",
                                    new MySqlParameter("@qty", qty),
                                    new MySqlParameter("@id", Convert.ToInt32(r["id_op_detail"])));
                                if (r["no_op"] != DBNull.Value) affectedOps.Add(r["no_op"].ToString());
                            }
                            if (r["id_pp_detail"] != DBNull.Value)
                            {
                                DbHelper.Execute(conn, tx,
                                    "UPDATE pur_pengajuan_detail SET qty_diterima = GREATEST(qty_diterima - @qty, 0) WHERE id_pp_detail = @id;",
                                    new MySqlParameter("@qty", qty),
                                    new MySqlParameter("@id", Convert.ToInt32(r["id_pp_detail"])));
                                if (r["no_pengajuan"] != DBNull.Value) affectedPps.Add(r["no_pengajuan"].ToString());
                            }
                        }

                        // Rollback stok & mirror di gudang tujuan
                        var adapter = GudangAdapterFactory.GetAdapter(asalGudang);
                        adapter.BatalkanBarangMasuk(conn, tx, noBtb);

                        // Hapus header & detail BTB di purchasing
                        DbHelper.Execute(conn, tx, "DELETE FROM pur_btb WHERE no_btb = @no;",
                            new MySqlParameter("@no", noBtb));

                        foreach (var opNo in affectedOps) RecalcStatusOp(conn, tx, opNo);
                        foreach (var ppNo in affectedPps)
                        {
                            PengajuanRepository.RecalcStatusPp(conn, tx, ppNo);
                            if (string.Equals(asalGudang, "ENG", StringComparison.OrdinalIgnoreCase))
                                SyncProgresBtbKeSip3(conn, tx, ppNo, null);
                        }

                        AuditService.Log("HAPUS_BTB", asalGudang, noBtb,
                            $"Hapus BTB {noBtb} & rollback stok gudang {asalGudang}", conn, tx);

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        private static void RecalcStatusOp(MySqlConnection conn, MySqlTransaction tx, string noOp)
        {
            if (string.IsNullOrWhiteSpace(noOp)) return;

            var dt = DbHelper.Query(conn, tx, @"
                SELECT
                    COALESCE(SUM(qty_diterima_dasar), 0) AS tot_terima,
                    COALESCE(SUM(CASE WHEN qty_diterima_dasar < qty_order_dasar THEN 1 ELSE 0 END), 0) AS belum_lunas
                FROM pur_op_detail
                WHERE no_op = @no;",
                new MySqlParameter("@no", noOp));

            if (dt.Rows.Count == 0) return;

            decimal totTerima = Convert.ToDecimal(dt.Rows[0]["tot_terima"]);
            int belumLunas = Convert.ToInt32(dt.Rows[0]["belum_lunas"]);

            string newStatus = totTerima <= 0m
                ? "DIPESAN"
                : (belumLunas == 0 ? "SELESAI" : "PARSIAL");

            DbHelper.Execute(conn, tx,
                "UPDATE pur_op SET status = @st, updated_at = NOW() WHERE no_op = @no AND status <> 'DIBATALKAN';",
                new MySqlParameter("@st", newStatus),
                new MySqlParameter("@no", noOp));
        }

        /// <summary>
        /// Sinkronisasi balik progres penerimaan BTB Engineering ke sip3.barang_dibeli & sip3.pembelian
        /// agar tim Engineering langsung melihat status barang datang / siap diambil di aplikasi SIP3.
        /// </summary>
        private static void SyncProgresBtbKeSip3(MySqlConnection conn, MySqlTransaction tx, string noPengajuan, DateTime? tglDatang)
        {
            if (string.IsNullOrWhiteSpace(noPengajuan)) return;
            try
            {
                var dtPpDet = DbHelper.Query(conn, tx, @"
                    SELECT kode_barang, qty_diminta, qty_diterima
                    FROM pur_pengajuan_detail
                    WHERE no_pengajuan = @no;",
                    new MySqlParameter("@no", noPengajuan));

                if (dtPpDet.Rows.Count == 0) return;

                bool semuaLunas = true;
                foreach (DataRow r in dtPpDet.Rows)
                {
                    string kd = r["kode_barang"]?.ToString().Trim();
                    decimal minta = Convert.ToDecimal(r["qty_diminta"]);
                    decimal terima = Convert.ToDecimal(r["qty_diterima"]);
                    decimal sisa = Math.Max(minta - terima, 0m);
                    bool lunas = terima >= minta && minta > 0m;
                    if (!lunas) semuaLunas = false;

                    if (string.IsNullOrEmpty(kd) || kd == "-") continue;

                    DbHelper.Execute(conn, tx, @"
                        UPDATE `sip3`.`barang_dibeli`
                        SET jumlah_datang = @terima,
                            jumlah_sisa = @sisa,
                            tgl_datang = CASE WHEN @terima > 0 THEN COALESCE(@tgl, tgl_datang) ELSE NULL END,
                            status = @st,
                            tgl_selesai = CASE WHEN @lunas = 1 THEN NOW() ELSE NULL END,
                            label = @lbl
                        WHERE kd_pembelian = @noPp AND kd_barang = @kd;",
                        new MySqlParameter("@terima", terima),
                        new MySqlParameter("@sisa", sisa),
                        new MySqlParameter("@tgl", tglDatang.HasValue ? (object)tglDatang.Value.Date : DBNull.Value),
                        new MySqlParameter("@st", lunas ? "SELESAI" : "MENUNGGU"),
                        new MySqlParameter("@lunas", lunas ? 1 : 0),
                        new MySqlParameter("@lbl", lunas ? "BARANG SUDAH SIAP" : "MENUNGGU PENGIRIMAN"),
                        new MySqlParameter("@noPp", noPengajuan),
                        new MySqlParameter("@kd", kd));
                }

                DbHelper.Execute(conn, tx, @"
                    UPDATE `sip3`.`pembelian`
                    SET status = @st,
                        tgl_selesai = CASE WHEN @lunas = 1 THEN CURDATE() ELSE NULL END
                    WHERE kd_pembelian = @noPp;",
                    new MySqlParameter("@st", semuaLunas ? "SELESAI" : "MENUNGGU"),
                    new MySqlParameter("@lunas", semuaLunas ? 1 : 0),
                    new MySqlParameter("@noPp", noPengajuan));
            }
            catch
            {
                // Abaikan bila DB sip3 tidak tersedia atau PP Engineering bukan berasal dari sip3
            }
        }

        private static DataTable CreateUnifiedBtbSchema()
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

        private static void ImportUnifiedRow(DataTable target, DataRow r)
        {
            target.Rows.Add(
                r["no_btb"]?.ToString() ?? "",
                r["asal_gudang"]?.ToString() ?? "",
                r["tanggal_btb"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(r["tanggal_btb"]),
                r["tgl_btb_str"]?.ToString() ?? "",
                r["no_op"]?.ToString() ?? "-",
                r["no_pengajuan"]?.ToString() ?? "-",
                r["nama_supplier"]?.ToString() ?? "-",
                r["no_surat_jalan"]?.ToString() ?? "-",
                r["diterima_oleh"]?.ToString() ?? "-",
                r["jml_item"] == DBNull.Value ? 0 : Convert.ToInt32(r["jml_item"]),
                r["status_sync"]?.ToString() ?? "SYNCED",
                r["exported_str"]?.ToString() ?? "-",
                r["sumber"]?.ToString() ?? "PURCHASING",
                r["keterangan"]?.ToString() ?? "");
        }
    }
}
