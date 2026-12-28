using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using MySql.Data.MySqlClient;
using PurchasingUP.Core;
using PurchasingUP.Models;

namespace PurchasingUP.Repositories
{
    public class OrderPembelianRepository
    {
        private readonly GudangConfigRepository _gudangRepo = new GudangConfigRepository();

        public string GenerateNextNoOp(string kodeGudang, DateTime tanggal)
        {
            string suffix;
            if (string.Equals(kodeGudang, "MULTI", StringComparison.OrdinalIgnoreCase))
            {
                suffix = "MLT";
            }
            else
            {
                var cfg = _gudangRepo.GetByKode(kodeGudang);
                suffix = cfg?.SuffixDokumen ?? kodeGudang.Trim().ToUpperInvariant();
            }

            char bulanCode = (char)('A' + (tanggal.Month - 1));
            string prefix = $"OP-{tanggal:yy}{bulanCode}-";
            string pattern = $"{prefix}%-{suffix}";

            const string sql = @"
                SELECT no_op
                FROM pur_op
                WHERE no_op LIKE @pat
                ORDER BY no_op DESC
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

        /// <summary>
        /// Format No. Antrian sesuai kebiasaan tim Purchasing: YYMMNNN (mis. 2612001).
        /// </summary>
        public string GenerateNextNoAntrian(DateTime tanggal)
        {
            string prefix = tanggal.ToString("yyMM");
            const string sql = @"
                SELECT no_antrian
                FROM pur_op
                WHERE no_antrian LIKE @pat
                ORDER BY no_antrian DESC
                LIMIT 1;";

            var last = DbHelper.ExecuteScalar(sql, new MySqlParameter("@pat", prefix + "%"))?.ToString();
            int nextSeq = 1;

            if (!string.IsNullOrWhiteSpace(last) && last.Length >= 7 && int.TryParse(last.Substring(4), out int parsed))
            {
                nextSeq = parsed + 1;
            }

            return $"{prefix}{nextSeq:D3}";
        }

        public bool Exists(string noOp)
        {
            var cnt = Convert.ToInt32(DbHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM pur_op WHERE no_op = @no;",
                new MySqlParameter("@no", noOp)));
            return cnt > 0;
        }

        public DataTable GetList(string filterGudang = "SEMUA", string filterStatus = "AKTIF", string keyword = "")
        {
            var sql = @"
                SELECT
                    o.no_op,
                    COALESCE(o.no_antrian, '-') AS no_antrian,
                    o.asal_gudang,
                    DATE_FORMAT(o.tanggal_op, '%d/%m/%Y') AS tgl_op,
                    CASE WHEN o.estimasi_datang IS NULL THEN '-' ELSE DATE_FORMAT(o.estimasi_datang, '%d/%m/%Y') END AS est_datang,
                    o.nama_supplier,
                    o.mata_uang,
                    o.status,
                    COUNT(d.id_op_detail) AS jml_item,
                    COALESCE(SUM(d.qty_order_dasar * d.harga_satuan * (1 - d.diskon_persen / 100)), 0) AS total_nilai,
                    COALESCE(o.dibuat_oleh, '-') AS dibuat_oleh
                FROM pur_op o
                LEFT JOIN pur_op_detail d ON d.no_op = o.no_op
                WHERE 1 = 1";

            var parameters = new List<MySqlParameter>();

            if (!string.IsNullOrWhiteSpace(filterGudang) && !string.Equals(filterGudang, "SEMUA", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND (o.asal_gudang = @gdg OR EXISTS (SELECT 1 FROM pur_op_detail d2 WHERE d2.no_op = o.no_op AND d2.asal_gudang = @gdg))";
                parameters.Add(new MySqlParameter("@gdg", filterGudang.Trim().ToUpperInvariant()));
            }

            if (string.Equals(filterStatus, "AKTIF", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND o.status IN ('DIPESAN', 'PARSIAL')";
            }
            else if (!string.IsNullOrWhiteSpace(filterStatus) && !string.Equals(filterStatus, "SEMUA", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND o.status = @st";
                parameters.Add(new MySqlParameter("@st", filterStatus.Trim().ToUpperInvariant()));
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += @" AND (o.no_op LIKE @kw OR o.no_antrian LIKE @kw OR o.nama_supplier LIKE @kw
                               OR d.kode_barang LIKE @kw OR d.nama_barang LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            sql += @"
                GROUP BY o.no_op, o.no_antrian, o.asal_gudang, o.tanggal_op, o.estimasi_datang,
                         o.nama_supplier, o.mata_uang, o.status, o.dibuat_oleh
                ORDER BY o.tanggal_op DESC, o.no_op DESC
                LIMIT 300;";

            return DbHelper.Query(sql, parameters.ToArray());
        }

        public DataTable GetDetailsDataTable(string noOp)
        {
            const string sql = @"
                SELECT
                    d.id_op_detail,
                    d.no_op,
                    d.id_pp_detail,
                    COALESCE(pd.no_pengajuan, '-') AS no_pengajuan,
                    d.asal_gudang,
                    d.id_barang_gudang,
                    d.kode_barang,
                    d.nama_barang,
                    d.qty_order_input,
                    d.satuan_input,
                    d.konversi_ke_dasar,
                    d.qty_order_dasar,
                    d.qty_diterima_dasar,
                    GREATEST(d.qty_order_dasar - d.qty_diterima_dasar, 0) AS sisa_terima,
                    d.satuan_dasar,
                    d.harga_satuan,
                    d.diskon_persen,
                    (d.qty_order_dasar * d.harga_satuan * (1 - d.diskon_persen / 100)) AS subtotal,
                    COALESCE(d.keterangan, '') AS keterangan
                FROM pur_op_detail d
                LEFT JOIN pur_pengajuan_detail pd ON pd.id_pp_detail = d.id_pp_detail
                WHERE d.no_op = @no
                ORDER BY d.id_op_detail ASC;";

            return DbHelper.Query(sql, new MySqlParameter("@no", noOp));
        }

        public OpHeaderModel GetByNo(string noOp)
        {
            const string sqlH = @"
                SELECT no_op, no_antrian, asal_gudang, tanggal_op, estimasi_datang,
                       id_supplier, nama_supplier, mata_uang, termin, status, dibuat_oleh, keterangan
                FROM pur_op
                WHERE no_op = @no
                LIMIT 1;";

            var dtH = DbHelper.Query(sqlH, new MySqlParameter("@no", noOp));
            if (dtH.Rows.Count == 0) return null;

            var r = dtH.Rows[0];
            var model = new OpHeaderModel
            {
                NoOp = r["no_op"]?.ToString(),
                NoAntrian = r["no_antrian"] == DBNull.Value ? null : r["no_antrian"].ToString(),
                AsalGudang = r["asal_gudang"]?.ToString(),
                TanggalOp = Convert.ToDateTime(r["tanggal_op"]),
                EstimasiDatang = r["estimasi_datang"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["estimasi_datang"]),
                IdSupplier = r["id_supplier"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["id_supplier"]),
                NamaSupplier = r["nama_supplier"]?.ToString(),
                MataUang = r["mata_uang"]?.ToString() ?? "IDR",
                Termin = r["termin"] == DBNull.Value ? "C.O.D" : r["termin"].ToString(),
                Status = r["status"]?.ToString() ?? "DIPESAN",
                DibuatOleh = r["dibuat_oleh"] == DBNull.Value ? null : r["dibuat_oleh"].ToString(),
                Keterangan = r["keterangan"] == DBNull.Value ? null : r["keterangan"].ToString()
            };

            var dtD = GetDetailsDataTable(noOp);
            foreach (DataRow dr in dtD.Rows)
            {
                model.Details.Add(new OpDetailModel
                {
                    IdOpDetail = Convert.ToInt32(dr["id_op_detail"]),
                    NoOp = model.NoOp,
                    IdPpDetail = dr["id_pp_detail"] == DBNull.Value ? (int?)null : Convert.ToInt32(dr["id_pp_detail"]),
                    NoPengajuanRef = dr["no_pengajuan"]?.ToString(),
                    AsalGudang = dr["asal_gudang"]?.ToString(),
                    IdBarangGudang = dr["id_barang_gudang"] == DBNull.Value ? (int?)null : Convert.ToInt32(dr["id_barang_gudang"]),
                    KodeBarang = dr["kode_barang"]?.ToString(),
                    NamaBarang = dr["nama_barang"]?.ToString(),
                    QtyOrderInput = Convert.ToDecimal(dr["qty_order_input"]),
                    SatuanInput = dr["satuan_input"]?.ToString(),
                    KonversiKeDasar = Convert.ToDecimal(dr["konversi_ke_dasar"]),
                    QtyOrderDasar = Convert.ToDecimal(dr["qty_order_dasar"]),
                    QtyDiterimaDasar = Convert.ToDecimal(dr["qty_diterima_dasar"]),
                    SatuanDasar = dr["satuan_dasar"]?.ToString(),
                    HargaSatuan = Convert.ToDecimal(dr["harga_satuan"]),
                    DiskonPersen = Convert.ToDecimal(dr["diskon_persen"]),
                    Keterangan = dr["keterangan"] == DBNull.Value ? null : dr["keterangan"].ToString()
                });
            }

            return model;
        }

        public string Create(OpHeaderModel header)
        {
            if (header == null) throw new ArgumentNullException(nameof(header));
            if (header.Details == null || header.Details.Count == 0)
                throw new InvalidOperationException("Minimal harus ada 1 item pada Order Pembelian.");
            if (string.IsNullOrWhiteSpace(header.NamaSupplier))
                throw new InvalidOperationException("Supplier wajib dipilih.");

            // Tentukan asal_gudang header (1 gudang atau MULTI jika konsolidasi lintas gudang)
            var distinctGudang = header.Details
                .Select(d => (d.AsalGudang ?? string.Empty).Trim().ToUpperInvariant())
                .Where(g => !string.IsNullOrEmpty(g))
                .Distinct()
                .ToList();

            header.AsalGudang = distinctGudang.Count == 1 ? distinctGudang[0] : "MULTI";

            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        if (string.IsNullOrWhiteSpace(header.NoOp))
                            header.NoOp = GenerateNextNoOp(header.AsalGudang, header.TanggalOp);

                        const string sqlH = @"
                            INSERT INTO pur_op
                                (no_op, no_antrian, asal_gudang, tanggal_op, estimasi_datang,
                                 id_supplier, nama_supplier, mata_uang, termin, status, dibuat_oleh, keterangan)
                            VALUES
                                (@noOp, @antrian, @gdg, @tgl, @est,
                                 @idSupp, @namaSupp, @curr, @termin, 'DIPESAN', @oleh, @ket);";

                        DbHelper.Execute(conn, tx, sqlH,
                            new MySqlParameter("@noOp", header.NoOp.Trim()),
                            new MySqlParameter("@antrian", string.IsNullOrWhiteSpace(header.NoAntrian) ? (object)DBNull.Value : header.NoAntrian.Trim()),
                            new MySqlParameter("@gdg", header.AsalGudang),
                            new MySqlParameter("@tgl", header.TanggalOp.Date),
                            new MySqlParameter("@est", header.EstimasiDatang.HasValue ? (object)header.EstimasiDatang.Value.Date : DBNull.Value),
                            new MySqlParameter("@idSupp", header.IdSupplier.HasValue ? (object)header.IdSupplier.Value : DBNull.Value),
                            new MySqlParameter("@namaSupp", header.NamaSupplier.Trim()),
                            new MySqlParameter("@curr", string.IsNullOrWhiteSpace(header.MataUang) ? "IDR" : header.MataUang.Trim().ToUpperInvariant()),
                            new MySqlParameter("@termin", string.IsNullOrWhiteSpace(header.Termin) ? "C.O.D" : header.Termin.Trim()),
                            new MySqlParameter("@oleh", string.IsNullOrWhiteSpace(header.DibuatOleh) ? UserSession.NamaLengkap : header.DibuatOleh.Trim()),
                            new MySqlParameter("@ket", string.IsNullOrWhiteSpace(header.Keterangan) ? (object)DBNull.Value : header.Keterangan.Trim()));

                        const string sqlD = @"
                            INSERT INTO pur_op_detail
                                (no_op, id_pp_detail, asal_gudang, id_barang_gudang, kode_barang, nama_barang,
                                 qty_order_input, satuan_input, konversi_ke_dasar, qty_order_dasar, satuan_dasar,
                                 harga_satuan, diskon_persen, keterangan)
                            VALUES
                                (@noOp, @idPpDet, @gdg, @idBrg, @kode, @nama,
                                 @qIn, @satIn, @konv, @qDasar, @satDasar,
                                 @harga, @diskon, @ket);";

                        var affectedPpNos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        foreach (var item in header.Details)
                        {
                            DbHelper.Execute(conn, tx, sqlD,
                                new MySqlParameter("@noOp", header.NoOp.Trim()),
                                new MySqlParameter("@idPpDet", item.IdPpDetail.HasValue ? (object)item.IdPpDetail.Value : DBNull.Value),
                                new MySqlParameter("@gdg", item.AsalGudang.Trim().ToUpperInvariant()),
                                new MySqlParameter("@idBrg", item.IdBarangGudang.HasValue ? (object)item.IdBarangGudang.Value : DBNull.Value),
                                new MySqlParameter("@kode", (item.KodeBarang ?? "-").Trim()),
                                new MySqlParameter("@nama", item.NamaBarang.Trim()),
                                new MySqlParameter("@qIn", item.QtyOrderInput),
                                new MySqlParameter("@satIn", string.IsNullOrWhiteSpace(item.SatuanInput) ? item.SatuanDasar : item.SatuanInput.Trim()),
                                new MySqlParameter("@konv", item.KonversiKeDasar <= 0m ? 1m : item.KonversiKeDasar),
                                new MySqlParameter("@qDasar", item.QtyOrderDasar),
                                new MySqlParameter("@satDasar", item.SatuanDasar.Trim()),
                                new MySqlParameter("@harga", item.HargaSatuan),
                                new MySqlParameter("@diskon", item.DiskonPersen),
                                new MySqlParameter("@ket", string.IsNullOrWhiteSpace(item.Keterangan) ? (object)DBNull.Value : item.Keterangan.Trim()));

                            if (item.IdPpDetail.HasValue)
                            {
                                DbHelper.Execute(conn, tx,
                                    "UPDATE pur_pengajuan_detail SET qty_dipesan = qty_dipesan + @qty WHERE id_pp_detail = @id;",
                                    new MySqlParameter("@qty", item.QtyOrderDasar),
                                    new MySqlParameter("@id", item.IdPpDetail.Value));

                                var noPp = DbHelper.ExecuteScalar(conn, tx,
                                    "SELECT no_pengajuan FROM pur_pengajuan_detail WHERE id_pp_detail = @id;",
                                    new MySqlParameter("@id", item.IdPpDetail.Value))?.ToString();

                                if (!string.IsNullOrWhiteSpace(noPp))
                                    affectedPpNos.Add(noPp);
                            }
                        }

                        // Perbarui status PP di purchasing & mirror ke Gudang Obat (go_pengajuan_barang) serta Engineering (sip3.pembelian)
                        var cfgObat = _gudangRepo.GetByKode("OBAT");
                        string dbObat = cfgObat != null && !string.IsNullOrWhiteSpace(cfgObat.DbName) ? cfgObat.DbName.Trim() : "gudang";
                        string noOpClean = header.NoOp.Trim();
                        string noOpShort24 = noOpClean.Length > 24 ? noOpClean.Substring(0, 24) : noOpClean;

                        foreach (var noPp in affectedPpNos)
                        {
                            PengajuanRepository.RecalcStatusPp(conn, tx, noPp);

                            // 1) Mirror aman ke Gudang Obat (go_pengajuan_barang)
                            try
                            {
                                DbHelper.Execute(conn, tx, $@"
                                    UPDATE `{dbObat}`.`go_pengajuan_barang`
                                    SET status = CASE WHEN status = 'DIAJUKAN' THEN 'DIPESAN' ELSE status END,
                                        no_op = COALESCE(NULLIF(no_op, ''), @noOp),
                                        no_antrian = COALESCE(NULLIF(no_antrian, ''), @antrian),
                                        tanggal_op = COALESCE(tanggal_op, @tglOp),
                                        nama_supplier = COALESCE(NULLIF(nama_supplier, ''), @supp)
                                    WHERE no_pengajuan = @noPp;",
                                    new MySqlParameter("@noOp", noOpClean),
                                    new MySqlParameter("@antrian", string.IsNullOrWhiteSpace(header.NoAntrian) ? (object)DBNull.Value : header.NoAntrian.Trim()),
                                    new MySqlParameter("@tglOp", header.TanggalOp.Date),
                                    new MySqlParameter("@supp", header.NamaSupplier.Trim()),
                                    new MySqlParameter("@noPp", noPp));
                            }
                            catch
                            {
                                // Abaikan bila tabel mirror tidak berlaku untuk gudang ini
                            }

                            // 2) Mirror aman ke Engineering (sip3.pembelian & sip3.barang_dibeli)
                            try
                            {
                                DbHelper.Execute(conn, tx, @"
                                    UPDATE `sip3`.`pembelian`
                                    SET no_po = COALESCE(NULLIF(no_po, ''), @noOp),
                                        kd_antrian = COALESCE(NULLIF(kd_antrian, ''), @antrian),
                                        tgl_antrian = COALESCE(tgl_antrian, @tglOp),
                                        status = CASE WHEN UPPER(COALESCE(status, '')) IN ('', 'BARU', 'DIAJUKAN') THEN 'MENUNGGU' ELSE status END
                                    WHERE kd_pembelian = @noPp;",
                                    new MySqlParameter("@noOp", noOpClean),
                                    new MySqlParameter("@antrian", string.IsNullOrWhiteSpace(header.NoAntrian) ? (object)DBNull.Value : header.NoAntrian.Trim()),
                                    new MySqlParameter("@tglOp", header.TanggalOp.Date),
                                    new MySqlParameter("@noPp", noPp));

                                foreach (var item in header.Details.Where(d => string.Equals(d.AsalGudang, "ENG", StringComparison.OrdinalIgnoreCase)))
                                {
                                    if (string.IsNullOrWhiteSpace(item.KodeBarang) || item.KodeBarang == "-") continue;
                                    DbHelper.Execute(conn, tx, @"
                                        UPDATE `sip3`.`barang_dibeli`
                                        SET no_po = COALESCE(NULLIF(no_po, ''), @noOp),
                                            op = COALESCE(NULLIF(op, ''), @noOpShort),
                                            estimasi = COALESCE(estimasi, @est),
                                            status = CASE WHEN UPPER(COALESCE(status, '')) IN ('', 'BARU', 'DIAJUKAN') THEN 'MENUNGGU' ELSE status END,
                                            label = CASE WHEN COALESCE(label, '') = '' THEN 'MENUNGGU PENGIRIMAN' ELSE label END
                                        WHERE kd_pembelian = @noPp AND kd_barang = @kd;",
                                        new MySqlParameter("@noOp", noOpClean),
                                        new MySqlParameter("@noOpShort", noOpShort24),
                                        new MySqlParameter("@est", header.EstimasiDatang.HasValue ? (object)header.EstimasiDatang.Value.Date : DBNull.Value),
                                        new MySqlParameter("@noPp", noPp),
                                        new MySqlParameter("@kd", item.KodeBarang.Trim()));
                                }
                            }
                            catch
                            {
                                // Abaikan bila DB sip3 tidak tersedia / PP bukan berasal dari sip3
                            }
                        }

                        AuditService.Log("BUAT_OP", header.AsalGudang, header.NoOp,
                            $"Terbitkan OP {header.NoOp} (Antrian: {header.NoAntrian ?? "-"}) ke {header.NamaSupplier} ({header.Details.Count} item)",
                            conn, tx);

                        tx.Commit();
                        return header.NoOp;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void Batalkan(string noOp)
        {
            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        var dtDet = DbHelper.Query(conn, tx, @"
                            SELECT d.id_pp_detail, d.qty_order_dasar, d.qty_diterima_dasar, pd.no_pengajuan
                            FROM pur_op_detail d
                            LEFT JOIN pur_pengajuan_detail pd ON pd.id_pp_detail = d.id_pp_detail
                            WHERE d.no_op = @no;",
                            new MySqlParameter("@no", noOp));

                        foreach (DataRow r in dtDet.Rows)
                        {
                            if (Convert.ToDecimal(r["qty_diterima_dasar"]) > 0m)
                                throw new InvalidOperationException("OP tidak dapat dibatalkan karena sebagian/seluruh barang sudah diterima (BTB).");
                        }

                        var affectedPps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach (DataRow r in dtDet.Rows)
                        {
                            if (r["id_pp_detail"] != DBNull.Value)
                            {
                                int idPpDet = Convert.ToInt32(r["id_pp_detail"]);
                                decimal qtyOrder = Convert.ToDecimal(r["qty_order_dasar"]);
                                DbHelper.Execute(conn, tx,
                                    "UPDATE pur_pengajuan_detail SET qty_dipesan = GREATEST(qty_dipesan - @qty, 0) WHERE id_pp_detail = @id;",
                                    new MySqlParameter("@qty", qtyOrder),
                                    new MySqlParameter("@id", idPpDet));

                                var noPp = r["no_pengajuan"]?.ToString();
                                if (!string.IsNullOrWhiteSpace(noPp))
                                    affectedPps.Add(noPp);
                            }
                        }

                        var gdg = DbHelper.ExecuteScalar(conn, tx,
                            "SELECT asal_gudang FROM pur_op WHERE no_op = @no;",
                            new MySqlParameter("@no", noOp))?.ToString();

                        DbHelper.Execute(conn, tx,
                            "UPDATE pur_op SET status = 'DIBATALKAN', updated_at = NOW() WHERE no_op = @no;",
                            new MySqlParameter("@no", noOp));

                        var cfgObat = _gudangRepo.GetByKode("OBAT");
                        string dbObat = cfgObat != null && !string.IsNullOrWhiteSpace(cfgObat.DbName) ? cfgObat.DbName.Trim() : "gudang";

                        foreach (var noPp in affectedPps)
                        {
                            PengajuanRepository.RecalcStatusPp(conn, tx, noPp);

                            // Bersihkan mirror no_op bila OP yang dibatalkan tercatat pada go_pengajuan_barang / sip3.pembelian
                            try
                            {
                                DbHelper.Execute(conn, tx, $@"
                                    UPDATE `{dbObat}`.`go_pengajuan_barang`
                                    SET no_op = NULL, no_antrian = NULL, status = 'DIAJUKAN'
                                    WHERE no_pengajuan = @noPp AND no_op = @noOp;",
                                    new MySqlParameter("@noPp", noPp),
                                    new MySqlParameter("@noOp", noOp));
                            }
                            catch { }

                            try
                            {
                                DbHelper.Execute(conn, tx, @"
                                    UPDATE `sip3`.`pembelian`
                                    SET no_po = NULL, kd_antrian = NULL, tgl_antrian = NULL
                                    WHERE kd_pembelian = @noPp AND no_po = @noOp;",
                                    new MySqlParameter("@noPp", noPp),
                                    new MySqlParameter("@noOp", noOp));

                                DbHelper.Execute(conn, tx, @"
                                    UPDATE `sip3`.`barang_dibeli`
                                    SET no_po = NULL, op = NULL, estimasi = NULL
                                    WHERE kd_pembelian = @noPp AND no_po = @noOp;",
                                    new MySqlParameter("@noPp", noPp),
                                    new MySqlParameter("@noOp", noOp));
                            }
                            catch { }
                        }

                        AuditService.Log("BATAL_OP", gdg, noOp, $"Batalkan OP {noOp}", conn, tx);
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

        /// <summary>
        /// Mengubah cepat data header OP (Supplier, Antrian, Estimasi Datang, Mata Uang, Termin, Catatan)
        /// beserta Harga Satuan & Diskon item tanpa membatalkan OP.
        /// </summary>
        public void UpdateHeaderDanHarga(OpHeaderModel header)
        {
            if (header == null || string.IsNullOrWhiteSpace(header.NoOp))
                throw new ArgumentException("Nomor OP tidak valid.");
            if (string.IsNullOrWhiteSpace(header.NamaSupplier))
                throw new InvalidOperationException("Nama supplier wajib diisi.");

            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        var stObj = DbHelper.ExecuteScalar(conn, tx,
                            "SELECT status FROM pur_op WHERE no_op = @no LIMIT 1;",
                            new MySqlParameter("@no", header.NoOp.Trim()));

                        string st = stObj?.ToString() ?? "";
                        if (st == "SELESAI" || st == "DIBATALKAN")
                            throw new InvalidOperationException($"OP berstatus {st} tidak dapat diubah.");

                        DbHelper.Execute(conn, tx, @"
                            UPDATE pur_op
                            SET no_antrian = @antrian,
                                estimasi_datang = @est,
                                id_supplier = @idSupp,
                                nama_supplier = @namaSupp,
                                mata_uang = @curr,
                                termin = @termin,
                                keterangan = @ket,
                                updated_at = NOW()
                            WHERE no_op = @no;",
                            new MySqlParameter("@antrian", string.IsNullOrWhiteSpace(header.NoAntrian) ? (object)DBNull.Value : header.NoAntrian.Trim()),
                            new MySqlParameter("@est", header.EstimasiDatang.HasValue ? (object)header.EstimasiDatang.Value.Date : DBNull.Value),
                            new MySqlParameter("@idSupp", header.IdSupplier.HasValue ? (object)header.IdSupplier.Value : DBNull.Value),
                            new MySqlParameter("@namaSupp", header.NamaSupplier.Trim()),
                            new MySqlParameter("@curr", string.IsNullOrWhiteSpace(header.MataUang) ? "IDR" : header.MataUang.Trim().ToUpperInvariant()),
                            new MySqlParameter("@termin", string.IsNullOrWhiteSpace(header.Termin) ? "C.O.D" : header.Termin.Trim()),
                            new MySqlParameter("@ket", string.IsNullOrWhiteSpace(header.Keterangan) ? (object)DBNull.Value : header.Keterangan.Trim()),
                            new MySqlParameter("@no", header.NoOp.Trim()));

                        if (header.Details != null)
                        {
                            foreach (var d in header.Details)
                            {
                                if (d.IdOpDetail <= 0) continue;
                                DbHelper.Execute(conn, tx, @"
                                    UPDATE pur_op_detail
                                    SET harga_satuan = @harga,
                                        diskon_persen = @diskon
                                    WHERE id_op_detail = @id;",
                                    new MySqlParameter("@harga", Math.Max(0m, d.HargaSatuan)),
                                    new MySqlParameter("@diskon", Math.Max(0m, Math.Min(100m, d.DiskonPersen))),
                                    new MySqlParameter("@id", d.IdOpDetail));
                            }
                        }

                        // Sinkronkan perubahan supplier/antrian/estimasi ke mirror Gudang Obat & Engineering (sip3)
                        var cfgObat = _gudangRepo.GetByKode("OBAT");
                        string dbObat = cfgObat != null && !string.IsNullOrWhiteSpace(cfgObat.DbName) ? cfgObat.DbName.Trim() : "gudang";

                        try
                        {
                            DbHelper.Execute(conn, tx, $@"
                                UPDATE `{dbObat}`.`go_pengajuan_barang`
                                SET no_antrian = @antrian,
                                    nama_supplier = @supp
                                WHERE no_op = @noOp;",
                                new MySqlParameter("@antrian", string.IsNullOrWhiteSpace(header.NoAntrian) ? (object)DBNull.Value : header.NoAntrian.Trim()),
                                new MySqlParameter("@supp", header.NamaSupplier.Trim()),
                                new MySqlParameter("@noOp", header.NoOp.Trim()));
                        }
                        catch { }

                        try
                        {
                            DbHelper.Execute(conn, tx, @"
                                UPDATE `sip3`.`pembelian`
                                SET kd_antrian = @antrian
                                WHERE no_po = @noOp;",
                                new MySqlParameter("@antrian", string.IsNullOrWhiteSpace(header.NoAntrian) ? (object)DBNull.Value : header.NoAntrian.Trim()),
                                new MySqlParameter("@noOp", header.NoOp.Trim()));

                            if (header.EstimasiDatang.HasValue)
                            {
                                DbHelper.Execute(conn, tx, @"
                                    UPDATE `sip3`.`barang_dibeli`
                                    SET estimasi = @est
                                    WHERE no_po = @noOp;",
                                    new MySqlParameter("@est", header.EstimasiDatang.Value.Date),
                                    new MySqlParameter("@noOp", header.NoOp.Trim()));
                            }
                        }
                        catch { }

                        AuditService.Log("EDIT_OP", header.AsalGudang, header.NoOp,
                            $"Ubah OP {header.NoOp} (Supplier: {header.NamaSupplier.Trim()}, Est: {(header.EstimasiDatang.HasValue ? header.EstimasiDatang.Value.ToString("dd/MM/yyyy") : "-")})",
                            conn, tx);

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
    }
}
