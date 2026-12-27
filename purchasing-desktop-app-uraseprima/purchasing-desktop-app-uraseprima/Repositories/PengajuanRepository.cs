using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Models;

namespace PurchasingUP.Repositories
{
    public class PengajuanRepository
    {
        private readonly GudangConfigRepository _gudangRepo = new GudangConfigRepository();

        /// <summary>
        /// Format nomor PP standar PT. Urase Prima: PP-YYM-NNN-SUFFIX (mis. PP-26L-001-OBT).
        /// Huruf bulan M: A=Jan .. L=Des.
        /// </summary>
        public string GenerateNextNoPengajuan(string kodeGudang, DateTime tanggal)
        {
            var cfg = _gudangRepo.GetByKode(kodeGudang);
            string suffix = cfg?.SuffixDokumen ?? kodeGudang.Trim().ToUpperInvariant();
            char bulanCode = (char)('A' + (tanggal.Month - 1));
            string prefix = $"PP-{tanggal:yy}{bulanCode}-";
            string pattern = $"{prefix}%-{suffix}";

            const string sql = @"
                SELECT no_pengajuan
                FROM pur_pengajuan
                WHERE no_pengajuan LIKE @pat
                ORDER BY no_pengajuan DESC
                LIMIT 1;";

            var last = DbHelper.ExecuteScalar(sql, new MySqlParameter("@pat", pattern))?.ToString();
            int nextSeq = 1;

            if (!string.IsNullOrWhiteSpace(last))
            {
                // PP-26L-001-OBT -> ambil segmen ke-3 (001)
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

        public bool Exists(string noPengajuan)
        {
            var cnt = Convert.ToInt32(DbHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM pur_pengajuan WHERE no_pengajuan = @no;",
                new MySqlParameter("@no", noPengajuan)));
            return cnt > 0;
        }

        public DataTable GetList(string filterGudang = "SEMUA", string filterStatus = "AKTIF", string keyword = "")
        {
            var sql = @"
                SELECT
                    p.no_pengajuan,
                    p.asal_gudang,
                    DATE_FORMAT(p.tanggal_pengajuan, '%d/%m/%Y') AS tgl_pp,
                    CASE WHEN p.tanggal_dibutuhkan IS NULL THEN '-' ELSE DATE_FORMAT(p.tanggal_dibutuhkan, '%d/%m/%Y') END AS tgl_butuh,
                    COALESCE(p.diajukan_oleh, '-') AS diajukan_oleh,
                    p.prioritas,
                    p.status,
                    COUNT(d.id_pp_detail) AS jml_item,
                    COALESCE(SUM(GREATEST(d.qty_diminta - d.qty_dipesan, 0)), 0) AS sisa_belum_op,
                    COALESCE(GROUP_CONCAT(DISTINCT o.no_op ORDER BY o.no_op SEPARATOR ', '), '-') AS daftar_op,
                    COALESCE(p.catatan, '') AS catatan
                FROM pur_pengajuan p
                LEFT JOIN pur_pengajuan_detail d ON d.no_pengajuan = p.no_pengajuan
                LEFT JOIN pur_op_detail od ON od.id_pp_detail = d.id_pp_detail
                LEFT JOIN pur_op o ON o.no_op = od.no_op AND o.status <> 'DIBATALKAN'
                WHERE 1 = 1";

            var parameters = new List<MySqlParameter>();

            if (!string.IsNullOrWhiteSpace(filterGudang) && !string.Equals(filterGudang, "SEMUA", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND p.asal_gudang = @gdg";
                parameters.Add(new MySqlParameter("@gdg", filterGudang.Trim().ToUpperInvariant()));
            }

            if (string.Equals(filterStatus, "AKTIF", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND p.status IN ('DIAJUKAN', 'DIREVIEW', 'DIPESAN', 'PARSIAL')";
            }
            else if (!string.IsNullOrWhiteSpace(filterStatus) && !string.Equals(filterStatus, "SEMUA", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND p.status = @st";
                parameters.Add(new MySqlParameter("@st", filterStatus.Trim().ToUpperInvariant()));
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += @" AND (p.no_pengajuan LIKE @kw OR p.diajukan_oleh LIKE @kw OR p.catatan LIKE @kw
                               OR d.kode_barang LIKE @kw OR d.nama_barang LIKE @kw OR o.no_op LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            sql += @"
                GROUP BY p.no_pengajuan, p.asal_gudang, p.tanggal_pengajuan, p.tanggal_dibutuhkan,
                         p.diajukan_oleh, p.prioritas, p.status, p.catatan
                ORDER BY FIELD(p.prioritas, 'URGENT', 'NORMAL'), p.tanggal_pengajuan DESC, p.no_pengajuan DESC
                LIMIT 300;";

            return DbHelper.Query(sql, parameters.ToArray());
        }

        public PengajuanHeaderModel GetByNo(string noPengajuan)
        {
            const string sqlH = @"
                SELECT no_pengajuan, asal_gudang, tanggal_pengajuan, tanggal_dibutuhkan,
                       diajukan_oleh, departemen_pemohon, prioritas, status, catatan
                FROM pur_pengajuan
                WHERE no_pengajuan = @no
                LIMIT 1;";

            var dtH = DbHelper.Query(sqlH, new MySqlParameter("@no", noPengajuan));
            if (dtH.Rows.Count == 0) return null;

            var r = dtH.Rows[0];
            var model = new PengajuanHeaderModel
            {
                NoPengajuan = r["no_pengajuan"]?.ToString(),
                AsalGudang = r["asal_gudang"]?.ToString(),
                TanggalPengajuan = Convert.ToDateTime(r["tanggal_pengajuan"]),
                TanggalDibutuhkan = r["tanggal_dibutuhkan"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["tanggal_dibutuhkan"]),
                DiajukanOleh = r["diajukan_oleh"] == DBNull.Value ? null : r["diajukan_oleh"].ToString(),
                DepartemenPemohon = r["departemen_pemohon"] == DBNull.Value ? null : r["departemen_pemohon"].ToString(),
                Prioritas = r["prioritas"]?.ToString() ?? "NORMAL",
                Status = r["status"]?.ToString() ?? "DIAJUKAN",
                Catatan = r["catatan"] == DBNull.Value ? null : r["catatan"].ToString()
            };

            var dtD = GetDetailsDataTable(noPengajuan);
            foreach (DataRow dr in dtD.Rows)
            {
                model.Details.Add(new PengajuanDetailModel
                {
                    IdPpDetail = Convert.ToInt32(dr["id_pp_detail"]),
                    NoPengajuan = model.NoPengajuan,
                    IdBarangGudang = dr["id_barang_gudang"] == DBNull.Value ? (int?)null : Convert.ToInt32(dr["id_barang_gudang"]),
                    KodeBarang = dr["kode_barang"]?.ToString(),
                    NamaBarang = dr["nama_barang"]?.ToString(),
                    SpesifikasiTeknis = dr["spesifikasi_teknis"] == DBNull.Value ? null : dr["spesifikasi_teknis"].ToString(),
                    MesinAtauBagian = dr["mesin_atau_bagian"] == DBNull.Value ? null : dr["mesin_atau_bagian"].ToString(),
                    QtyInput = Convert.ToDecimal(dr["qty_input"]),
                    SatuanInput = dr["satuan_input"]?.ToString(),
                    KonversiKeDasar = Convert.ToDecimal(dr["konversi_ke_dasar"]),
                    QtyDiminta = Convert.ToDecimal(dr["qty_diminta"]),
                    SatuanDasar = dr["satuan_dasar"]?.ToString(),
                    QtyDipesan = Convert.ToDecimal(dr["qty_dipesan"]),
                    QtyDiterima = Convert.ToDecimal(dr["qty_diterima"]),
                    StokSaatAjukan = dr["stok_saat_ajukan"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(dr["stok_saat_ajukan"]),
                    TglDatangTerakhir = dr["tgl_datang_terakhir"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dr["tgl_datang_terakhir"]),
                    Keterangan = dr["keterangan"] == DBNull.Value ? null : dr["keterangan"].ToString()
                });
            }

            return model;
        }

        public DataTable GetDetailsDataTable(string noPengajuan)
        {
            const string sql = @"
                SELECT id_pp_detail, no_pengajuan, id_barang_gudang, kode_barang, nama_barang,
                       COALESCE(spesifikasi_teknis, '') AS spesifikasi_teknis,
                       COALESCE(mesin_atau_bagian, '') AS mesin_atau_bagian,
                       qty_input, satuan_input, konversi_ke_dasar,
                       qty_diminta, satuan_dasar, qty_dipesan, qty_diterima,
                       GREATEST(qty_diminta - qty_dipesan, 0) AS sisa_order,
                       stok_saat_ajukan, tgl_datang_terakhir,
                       COALESCE(keterangan, '') AS keterangan
                FROM pur_pengajuan_detail
                WHERE no_pengajuan = @no
                ORDER BY id_pp_detail ASC;";

            return DbHelper.Query(sql, new MySqlParameter("@no", noPengajuan));
        }

        /// <summary>
        /// Mengambil seluruh item PP yang masih memiliki sisa qty untuk dibuatkan OP.
        /// </summary>
        public DataTable GetItemsSiapOrder(string filterGudang = "SEMUA", string specificNoPp = null)
        {
            var sql = @"
                SELECT
                    d.id_pp_detail,
                    p.no_pengajuan,
                    p.asal_gudang,
                    p.prioritas,
                    DATE_FORMAT(p.tanggal_pengajuan, '%d/%m/%Y') AS tgl_pp,
                    d.id_barang_gudang,
                    d.kode_barang,
                    d.nama_barang,
                    COALESCE(d.spesifikasi_teknis, '') AS spesifikasi_teknis,
                    d.qty_input,
                    d.satuan_input,
                    d.konversi_ke_dasar,
                    d.qty_diminta,
                    d.qty_dipesan,
                    GREATEST(d.qty_diminta - d.qty_dipesan, 0) AS sisa_dasar,
                    d.satuan_dasar,
                    COALESCE(d.keterangan, '') AS keterangan
                FROM pur_pengajuan_detail d
                INNER JOIN pur_pengajuan p ON p.no_pengajuan = d.no_pengajuan
                WHERE p.status IN ('DIAJUKAN', 'DIREVIEW', 'DIPESAN', 'PARSIAL')
                  AND (d.qty_diminta - d.qty_dipesan) > 0.001";

            var parameters = new List<MySqlParameter>();

            if (!string.IsNullOrWhiteSpace(specificNoPp))
            {
                sql += " AND p.no_pengajuan = @noPp";
                parameters.Add(new MySqlParameter("@noPp", specificNoPp.Trim()));
            }
            else if (!string.IsNullOrWhiteSpace(filterGudang) && !string.Equals(filterGudang, "SEMUA", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND p.asal_gudang = @gdg";
                parameters.Add(new MySqlParameter("@gdg", filterGudang.Trim().ToUpperInvariant()));
            }

            sql += " ORDER BY FIELD(p.prioritas, 'URGENT', 'NORMAL'), p.tanggal_pengajuan ASC, d.id_pp_detail ASC;";
            return DbHelper.Query(sql, parameters.ToArray());
        }

        public string Create(PengajuanHeaderModel header)
        {
            if (header == null) throw new ArgumentNullException(nameof(header));
            if (header.Details == null || header.Details.Count == 0)
                throw new InvalidOperationException("Minimal harus ada 1 item barang dalam pengajuan.");

            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        if (string.IsNullOrWhiteSpace(header.NoPengajuan))
                            header.NoPengajuan = GenerateNextNoPengajuan(header.AsalGudang, header.TanggalPengajuan);

                        const string sqlH = @"
                            INSERT INTO pur_pengajuan
                                (no_pengajuan, asal_gudang, tanggal_pengajuan, tanggal_dibutuhkan,
                                 diajukan_oleh, departemen_pemohon, prioritas, status, catatan)
                            VALUES
                                (@no, @gdg, @tgl, @tglButuh, @oleh, @dept, @prio, 'DIAJUKAN', @catatan);";

                        DbHelper.Execute(conn, tx, sqlH,
                            new MySqlParameter("@no", header.NoPengajuan.Trim()),
                            new MySqlParameter("@gdg", header.AsalGudang.Trim().ToUpperInvariant()),
                            new MySqlParameter("@tgl", header.TanggalPengajuan.Date),
                            new MySqlParameter("@tglButuh", header.TanggalDibutuhkan.HasValue ? (object)header.TanggalDibutuhkan.Value.Date : DBNull.Value),
                            new MySqlParameter("@oleh", string.IsNullOrWhiteSpace(header.DiajukanOleh) ? UserSession.NamaLengkap : header.DiajukanOleh.Trim()),
                            new MySqlParameter("@dept", string.IsNullOrWhiteSpace(header.DepartemenPemohon) ? (object)DBNull.Value : header.DepartemenPemohon.Trim()),
                            new MySqlParameter("@prio", string.IsNullOrWhiteSpace(header.Prioritas) ? "NORMAL" : header.Prioritas.Trim().ToUpperInvariant()),
                            new MySqlParameter("@catatan", string.IsNullOrWhiteSpace(header.Catatan) ? (object)DBNull.Value : header.Catatan.Trim()));

                        const string sqlD = @"
                            INSERT INTO pur_pengajuan_detail
                                (no_pengajuan, id_barang_gudang, kode_barang, nama_barang,
                                 spesifikasi_teknis, mesin_atau_bagian,
                                 qty_input, satuan_input, konversi_ke_dasar, qty_diminta, satuan_dasar,
                                 stok_saat_ajukan, tgl_datang_terakhir, keterangan)
                            VALUES
                                (@no, @idBrg, @kode, @nama,
                                 @spek, @mesin,
                                 @qIn, @satIn, @konv, @qDiminta, @satDasar,
                                 @stok, @tglAkhir, @ket);";

                        foreach (var item in header.Details)
                        {
                            DbHelper.Execute(conn, tx, sqlD,
                                new MySqlParameter("@no", header.NoPengajuan.Trim()),
                                new MySqlParameter("@idBrg", item.IdBarangGudang.HasValue ? (object)item.IdBarangGudang.Value : DBNull.Value),
                                new MySqlParameter("@kode", (item.KodeBarang ?? "-").Trim()),
                                new MySqlParameter("@nama", item.NamaBarang.Trim()),
                                new MySqlParameter("@spek", string.IsNullOrWhiteSpace(item.SpesifikasiTeknis) ? (object)DBNull.Value : item.SpesifikasiTeknis.Trim()),
                                new MySqlParameter("@mesin", string.IsNullOrWhiteSpace(item.MesinAtauBagian) ? (object)DBNull.Value : item.MesinAtauBagian.Trim()),
                                new MySqlParameter("@qIn", item.QtyInput),
                                new MySqlParameter("@satIn", string.IsNullOrWhiteSpace(item.SatuanInput) ? item.SatuanDasar : item.SatuanInput.Trim()),
                                new MySqlParameter("@konv", item.KonversiKeDasar <= 0m ? 1m : item.KonversiKeDasar),
                                new MySqlParameter("@qDiminta", item.QtyDiminta),
                                new MySqlParameter("@satDasar", item.SatuanDasar.Trim()),
                                new MySqlParameter("@stok", item.StokSaatAjukan.HasValue ? (object)item.StokSaatAjukan.Value : DBNull.Value),
                                new MySqlParameter("@tglAkhir", item.TglDatangTerakhir.HasValue ? (object)item.TglDatangTerakhir.Value.Date : DBNull.Value),
                                new MySqlParameter("@ket", string.IsNullOrWhiteSpace(item.Keterangan) ? (object)DBNull.Value : item.Keterangan.Trim()));
                        }

                        AuditService.Log("BUAT_PP", header.AsalGudang, header.NoPengajuan,
                            $"Buat PP {header.NoPengajuan} ({header.Details.Count} item, {header.Prioritas})", conn, tx);

                        tx.Commit();
                        return header.NoPengajuan;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void Batalkan(string noPengajuan)
        {
            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        var cek = DbHelper.Query(conn, tx, @"
                            SELECT COALESCE(SUM(qty_dipesan), 0) AS tot_pesan, COALESCE(SUM(qty_diterima), 0) AS tot_terima
                            FROM pur_pengajuan_detail
                            WHERE no_pengajuan = @no;",
                            new MySqlParameter("@no", noPengajuan));

                        if (cek.Rows.Count > 0)
                        {
                            decimal pesan = Convert.ToDecimal(cek.Rows[0]["tot_pesan"]);
                            decimal terima = Convert.ToDecimal(cek.Rows[0]["tot_terima"]);
                            if (pesan > 0m || terima > 0m)
                                throw new InvalidOperationException("PP tidak dapat dibatalkan karena sudah memiliki OP atau BTB aktif.");
                        }

                        var gdg = DbHelper.ExecuteScalar(conn, tx,
                            "SELECT asal_gudang FROM pur_pengajuan WHERE no_pengajuan = @no;",
                            new MySqlParameter("@no", noPengajuan))?.ToString();

                        DbHelper.Execute(conn, tx,
                            "UPDATE pur_pengajuan SET status = 'DIBATALKAN', updated_at = NOW() WHERE no_pengajuan = @no;",
                            new MySqlParameter("@no", noPengajuan));

                        AuditService.Log("BATAL_PP", gdg, noPengajuan, $"Batalkan PP {noPengajuan}", conn, tx);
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
        /// Menarik PP pending yang dibuat dari aplikasi Gudang Obat (gudang.go_pengajuan_barang)
        /// ke database pusat purchasing agar langsung muncul di Inbox Purchasing.
        /// </summary>
        public int TarikPpLokalGudangObat(out int totalSudahAda)
        {
            totalSudahAda = 0;
            var cfgObat = _gudangRepo.GetByKode("OBAT");
            if (cfgObat == null || !cfgObat.Aktif) return 0;

            string dbObat = string.IsNullOrWhiteSpace(cfgObat.DbName) ? "gudang" : cfgObat.DbName.Trim();
            int imported = 0;

            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();

                var dtHeaders = DbHelper.Query(conn, null, $@"
                    SELECT no_pengajuan, tanggal_pengajuan, tanggal_dibutuhkan, diajukan_oleh, status, keterangan
                    FROM `{dbObat}`.`go_pengajuan_barang`
                    WHERE status IN ('DIAJUKAN', 'DIPESAN', 'PARSIAL')
                    ORDER BY tanggal_pengajuan ASC;");

                foreach (DataRow hr in dtHeaders.Rows)
                {
                    string noPp = hr["no_pengajuan"]?.ToString();
                    if (string.IsNullOrWhiteSpace(noPp)) continue;

                    if (Exists(noPp))
                    {
                        totalSudahAda++;
                        continue;
                    }

                    var dtDetails = DbHelper.Query(conn, null, $@"
                        SELECT d.id_obat, COALESCE(d.kode_obat, m.kode_obat, '-') AS kode_obat,
                               d.nama_obat, d.qty_input, COALESCE(d.satuan_input, d.satuan) AS satuan_input,
                               d.qty_diminta, d.qty_diterima, d.satuan,
                               COALESCE(m.qty_per_kemasan, 1) AS qty_per_kemasan,
                               COALESCE(m.stok_saat_ini, 0) AS stok_saat_ini,
                               COALESCE(m.mesin, '') AS mesin,
                               COALESCE(d.keterangan, '') AS keterangan
                        FROM `{dbObat}`.`go_pengajuan_detail` d
                        LEFT JOIN `{dbObat}`.`go_master_obat` m ON m.id_obat = d.id_obat
                        WHERE d.no_pengajuan = @no
                        ORDER BY d.id_detail ASC;",
                        new MySqlParameter("@no", noPp));

                    if (dtDetails.Rows.Count == 0) continue;

                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            DbHelper.Execute(conn, tx, @"
                                INSERT INTO pur_pengajuan
                                    (no_pengajuan, asal_gudang, tanggal_pengajuan, tanggal_dibutuhkan,
                                     diajukan_oleh, departemen_pemohon, prioritas, status, catatan)
                                VALUES
                                    (@no, 'OBAT', @tgl, @tglButuh, @oleh, 'GUDANG OBAT', 'NORMAL', @status, @catatan);",
                                new MySqlParameter("@no", noPp),
                                new MySqlParameter("@tgl", Convert.ToDateTime(hr["tanggal_pengajuan"]).Date),
                                new MySqlParameter("@tglButuh", hr["tanggal_dibutuhkan"] == DBNull.Value ? (object)DBNull.Value : Convert.ToDateTime(hr["tanggal_dibutuhkan"]).Date),
                                new MySqlParameter("@oleh", hr["diajukan_oleh"] == DBNull.Value ? "Gudang Obat" : hr["diajukan_oleh"].ToString()),
                                new MySqlParameter("@status", hr["status"]?.ToString() ?? "DIAJUKAN"),
                                new MySqlParameter("@catatan", hr["keterangan"] == DBNull.Value ? (object)DBNull.Value : hr["keterangan"].ToString()));

                            foreach (DataRow dr in dtDetails.Rows)
                            {
                                decimal qIn = Convert.ToDecimal(dr["qty_input"]);
                                decimal qDiminta = Convert.ToDecimal(dr["qty_diminta"]);
                                decimal qTerima = Convert.ToDecimal(dr["qty_diterima"]);
                                decimal konv = qIn > 0m ? Math.Round(qDiminta / qIn, 4) : 1m;
                                if (konv <= 0m) konv = 1m;

                                DbHelper.Execute(conn, tx, @"
                                    INSERT INTO pur_pengajuan_detail
                                        (no_pengajuan, id_barang_gudang, kode_barang, nama_barang,
                                         mesin_atau_bagian, qty_input, satuan_input, konversi_ke_dasar,
                                         qty_diminta, satuan_dasar, qty_dipesan, qty_diterima,
                                         stok_saat_ajukan, keterangan)
                                    VALUES
                                        (@no, @idObat, @kode, @nama,
                                         @mesin, @qIn, @satIn, @konv,
                                         @qDiminta, @satDasar, @qPesan, @qTerima,
                                         @stok, @ket);",
                                    new MySqlParameter("@no", noPp),
                                    new MySqlParameter("@idObat", Convert.ToInt32(dr["id_obat"])),
                                    new MySqlParameter("@kode", dr["kode_obat"]?.ToString() ?? "-"),
                                    new MySqlParameter("@nama", dr["nama_obat"]?.ToString() ?? "-"),
                                    new MySqlParameter("@mesin", string.IsNullOrWhiteSpace(dr["mesin"]?.ToString()) ? (object)DBNull.Value : dr["mesin"].ToString()),
                                    new MySqlParameter("@qIn", qIn > 0m ? qIn : qDiminta),
                                    new MySqlParameter("@satIn", dr["satuan_input"]?.ToString() ?? dr["satuan"]?.ToString()),
                                    new MySqlParameter("@konv", konv),
                                    new MySqlParameter("@qDiminta", qDiminta),
                                    new MySqlParameter("@satDasar", dr["satuan"]?.ToString() ?? "KG"),
                                    new MySqlParameter("@qPesan", qTerima),
                                    new MySqlParameter("@qTerima", qTerima),
                                    new MySqlParameter("@stok", Convert.ToDecimal(dr["stok_saat_ini"])),
                                    new MySqlParameter("@ket", string.IsNullOrWhiteSpace(dr["keterangan"]?.ToString()) ? (object)DBNull.Value : dr["keterangan"].ToString()));
                            }

                            AuditService.Log("TARIK_PP_OBAT", "OBAT", noPp,
                                $"Impor PP lokal Gudang Obat {noPp} ({dtDetails.Rows.Count} item)", conn, tx);

                            tx.Commit();
                            imported++;
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }
            }

            return imported;
        }

        /// <summary>
        /// Menarik PP aktif dari aplikasi Engineering (sip3.pembelian + sip3.barang_dibeli)
        /// ke database pusat purchasing.
        /// </summary>
        public int TarikPpLokalEngineering(out int totalSudahAda)
        {
            totalSudahAda = 0;
            var cfgEng = _gudangRepo.GetByKode("ENG");
            if (cfgEng == null || !cfgEng.Aktif) return 0;

            string dbGudang = string.IsNullOrWhiteSpace(cfgEng.DbName) ? "gudang" : cfgEng.DbName.Trim();
            int imported = 0;

            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();

                DataTable dtHeaders;
                try
                {
                    dtHeaders = DbHelper.Query(conn, null, @"
                        SELECT p.kd_pembelian, p.tgl_pembelian, p.kd_divisi,
                               COALESCE(d.divisi, p.kd_divisi, 'ENGINEERING') AS nama_divisi,
                               COALESCE(p.status, 'BARU') AS status_eng,
                               COALESCE(p.keterangan, '') AS keterangan
                        FROM `sip3`.`pembelian` p
                        LEFT JOIN `sip3`.`divisi` d ON d.kd_divisi = p.kd_divisi
                        WHERE COALESCE(p.status, '') NOT IN ('SELESAI', 'BATAL', 'DIBATALKAN')
                          AND p.kd_pembelian IS NOT NULL AND p.kd_pembelian <> ''
                        ORDER BY p.tgl_pembelian ASC;");
                }
                catch
                {
                    // DB sip3 tidak tersedia / tidak memiliki akses
                    return 0;
                }

                foreach (DataRow hr in dtHeaders.Rows)
                {
                    string noPp = hr["kd_pembelian"]?.ToString().Trim();
                    if (string.IsNullOrWhiteSpace(noPp)) continue;

                    if (Exists(noPp))
                    {
                        totalSudahAda++;
                        continue;
                    }

                    var dtDetails = DbHelper.Query(conn, null, $@"
                        SELECT bd.kd_barang, bd.nama_barang,
                               COALESCE(bd.jumlah, 0) AS jumlah,
                               COALESCE(bd.jumlah_datang, 0) AS jumlah_datang,
                               COALESCE(s.satuan, 'PCS') AS satuan_nama,
                               COALESCE(g.quantity, 0) AS stok_kini,
                               COALESCE(bd.keterangan, '') AS keterangan
                        FROM `sip3`.`barang_dibeli` bd
                        LEFT JOIN `{dbGudang}`.`satuan` s ON bd.satuan = s.kode_satuan
                        LEFT JOIN `{dbGudang}`.`gudangengineering` g ON g.kode_barang = bd.kd_barang
                        WHERE bd.kd_pembelian = @no
                        ORDER BY bd.id ASC;",
                        new MySqlParameter("@no", noPp));

                    if (dtDetails.Rows.Count == 0) continue;

                    DateTime tglPp = hr["tgl_pembelian"] == DBNull.Value
                        ? DateTime.Today
                        : Convert.ToDateTime(hr["tgl_pembelian"]).Date;

                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            DbHelper.Execute(conn, tx, @"
                                INSERT INTO pur_pengajuan
                                    (no_pengajuan, asal_gudang, tanggal_pengajuan,
                                     diajukan_oleh, departemen_pemohon, prioritas, status, catatan)
                                VALUES
                                    (@no, 'ENG', @tgl, @oleh, @dept, 'NORMAL', 'DIAJUKAN', @catatan);",
                                new MySqlParameter("@no", noPp),
                                new MySqlParameter("@tgl", tglPp),
                                new MySqlParameter("@oleh", hr["nama_divisi"]?.ToString() ?? "Engineering"),
                                new MySqlParameter("@dept", hr["nama_divisi"]?.ToString() ?? "ENGINEERING"),
                                new MySqlParameter("@catatan", string.IsNullOrWhiteSpace(hr["keterangan"]?.ToString()) ? (object)DBNull.Value : hr["keterangan"].ToString()));

                            foreach (DataRow dr in dtDetails.Rows)
                            {
                                decimal qty = Convert.ToDecimal(dr["jumlah"]);
                                decimal datang = Convert.ToDecimal(dr["jumlah_datang"]);
                                string sat = dr["satuan_nama"]?.ToString() ?? "PCS";

                                DbHelper.Execute(conn, tx, @"
                                    INSERT INTO pur_pengajuan_detail
                                        (no_pengajuan, id_barang_gudang, kode_barang, nama_barang,
                                         qty_input, satuan_input, konversi_ke_dasar,
                                         qty_diminta, satuan_dasar, qty_dipesan, qty_diterima,
                                         stok_saat_ajukan, keterangan)
                                    VALUES
                                        (@no, NULL, @kode, @nama,
                                         @qty, @sat, 1.0000,
                                         @qty, @sat, @datang, @datang,
                                         @stok, @ket);",
                                    new MySqlParameter("@no", noPp),
                                    new MySqlParameter("@kode", string.IsNullOrWhiteSpace(dr["kd_barang"]?.ToString()) ? "-" : dr["kd_barang"].ToString().Trim()),
                                    new MySqlParameter("@nama", dr["nama_barang"]?.ToString() ?? "-"),
                                    new MySqlParameter("@qty", qty),
                                    new MySqlParameter("@sat", sat),
                                    new MySqlParameter("@datang", datang),
                                    new MySqlParameter("@stok", Convert.ToDecimal(dr["stok_kini"])),
                                    new MySqlParameter("@ket", string.IsNullOrWhiteSpace(dr["keterangan"]?.ToString()) ? (object)DBNull.Value : dr["keterangan"].ToString()));
                            }

                            RecalcStatusPp(conn, tx, noPp);
                            AuditService.Log("TARIK_PP_ENG", "ENG", noPp,
                                $"Impor PP Engineering {noPp} ({dtDetails.Rows.Count} item)", conn, tx);

                            tx.Commit();
                            imported++;
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }
            }

            return imported;
        }

        public int SinkronSemuaPpLokal(out int obatBaru, out int engBaru, out int totalSudahAda)
        {
            obatBaru = TarikPpLokalGudangObat(out int sudahObat);
            engBaru = TarikPpLokalEngineering(out int sudahEng);
            totalSudahAda = sudahObat + sudahEng;
            return obatBaru + engBaru;
        }

        public static void RecalcStatusPp(MySqlConnection conn, MySqlTransaction tx, string noPengajuan)
        {
            if (string.IsNullOrWhiteSpace(noPengajuan)) return;

            var dt = DbHelper.Query(conn, tx, @"
                SELECT
                    COALESCE(SUM(qty_diminta), 0) AS tot_minta,
                    COALESCE(SUM(qty_dipesan), 0) AS tot_pesan,
                    COALESCE(SUM(qty_diterima), 0) AS tot_terima,
                    COALESCE(SUM(CASE WHEN qty_diterima < qty_diminta THEN 1 ELSE 0 END), 0) AS belum_terima,
                    COALESCE(SUM(CASE WHEN qty_dipesan < qty_diminta THEN 1 ELSE 0 END), 0) AS belum_pesan
                FROM pur_pengajuan_detail
                WHERE no_pengajuan = @no;",
                new MySqlParameter("@no", noPengajuan));

            if (dt.Rows.Count == 0) return;
            var r = dt.Rows[0];

            decimal totPesan = Convert.ToDecimal(r["tot_pesan"]);
            decimal totTerima = Convert.ToDecimal(r["tot_terima"]);
            int belumTerima = Convert.ToInt32(r["belum_terima"]);
            int belumPesan = Convert.ToInt32(r["belum_pesan"]);

            string newStatus;
            if (totTerima > 0m)
                newStatus = belumTerima == 0 ? "SELESAI" : "PARSIAL";
            else if (totPesan > 0m)
                newStatus = belumPesan == 0 ? "DIPESAN" : "DIREVIEW";
            else
                newStatus = "DIAJUKAN";

            DbHelper.Execute(conn, tx,
                "UPDATE pur_pengajuan SET status = @st, updated_at = NOW() WHERE no_pengajuan = @no AND status <> 'DIBATALKAN';",
                new MySqlParameter("@st", newStatus),
                new MySqlParameter("@no", noPengajuan));
        }
    }
}
