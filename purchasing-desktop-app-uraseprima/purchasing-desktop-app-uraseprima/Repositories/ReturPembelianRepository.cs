using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Models;

namespace PurchasingUP.Repositories
{
    public class ReturPembelianRepository
    {
        private readonly GudangConfigRepository _gudangRepo = new GudangConfigRepository();

        public string GenerateNextNoRetur(string kodeGudang, DateTime tanggal)
        {
            var cfg = _gudangRepo.GetByKode(kodeGudang);
            string suffix = cfg?.SuffixDokumen ?? kodeGudang.Trim().ToUpperInvariant();
            char bulanCode = (char)('A' + (tanggal.Month - 1));
            string prefix = $"RTR-{tanggal:yy}{bulanCode}-";
            string pattern = $"{prefix}%-{suffix}";

            var last = DbHelper.ExecuteScalar(
                "SELECT no_retur FROM pur_retur_pembelian WHERE no_retur LIKE @pat ORDER BY no_retur DESC LIMIT 1;",
                new MySqlParameter("@pat", pattern))?.ToString();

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

        public bool Exists(string noRetur)
        {
            var cnt = Convert.ToInt32(DbHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM pur_retur_pembelian WHERE no_retur = @no;",
                new MySqlParameter("@no", noRetur)));
            return cnt > 0;
        }

        public DataTable GetList(string filterGudang = "SEMUA", string keyword = "")
        {
            var sql = @"
                SELECT
                    r.no_retur,
                    r.no_btb,
                    r.asal_gudang,
                    DATE_FORMAT(r.tanggal_retur, '%d/%m/%Y') AS tgl_retur,
                    r.nama_supplier,
                    r.alasan_retur,
                    CASE WHEN r.buka_sisa_op = 1 THEN 'YA' ELSE 'TIDAK' END AS buka_op_label,
                    COUNT(d.id_retur_detail) AS jml_item,
                    COALESCE(r.dibuat_oleh, '-') AS dibuat_oleh
                FROM pur_retur_pembelian r
                LEFT JOIN pur_retur_pembelian_detail d ON d.no_retur = r.no_retur
                WHERE 1 = 1";

            var parameters = new List<MySqlParameter>();
            if (!string.IsNullOrWhiteSpace(filterGudang) && !string.Equals(filterGudang, "SEMUA", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND r.asal_gudang = @gdg";
                parameters.Add(new MySqlParameter("@gdg", filterGudang.Trim().ToUpperInvariant()));
            }
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                sql += " AND (r.no_retur LIKE @kw OR r.no_btb LIKE @kw OR r.nama_supplier LIKE @kw OR r.alasan_retur LIKE @kw)";
                parameters.Add(new MySqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            sql += @"
                GROUP BY r.no_retur, r.no_btb, r.asal_gudang, r.tanggal_retur, r.nama_supplier,
                         r.alasan_retur, r.buka_sisa_op, r.dibuat_oleh
                ORDER BY r.tanggal_retur DESC, r.no_retur DESC
                LIMIT 200;";

            return DbHelper.Query(sql, parameters.ToArray());
        }

        public DataTable GetDetails(string noRetur)
        {
            const string sql = @"
                SELECT kode_barang, nama_barang, qty_retur_dasar, satuan_dasar,
                       COALESCE(kondisi_barang, '-') AS kondisi_barang
                FROM pur_retur_pembelian_detail
                WHERE no_retur = @no
                ORDER BY id_retur_detail ASC;";

            return DbHelper.Query(sql, new MySqlParameter("@no", noRetur));
        }

        public ReturHeaderModel GetByNo(string noRetur)
        {
            var dtH = DbHelper.Query(@"
                SELECT no_retur, no_btb, asal_gudang, tanggal_retur, id_supplier,
                       nama_supplier, alasan_retur, buka_sisa_op, dibuat_oleh
                FROM pur_retur_pembelian
                WHERE no_retur = @no LIMIT 1;",
                new MySqlParameter("@no", noRetur));

            if (dtH.Rows.Count == 0) return null;
            var r = dtH.Rows[0];
            var model = new ReturHeaderModel
            {
                NoRetur = r["no_retur"]?.ToString(),
                NoBtb = r["no_btb"]?.ToString(),
                AsalGudang = r["asal_gudang"]?.ToString(),
                TanggalRetur = Convert.ToDateTime(r["tanggal_retur"]),
                IdSupplier = r["id_supplier"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["id_supplier"]),
                NamaSupplier = r["nama_supplier"]?.ToString(),
                AlasanRetur = r["alasan_retur"]?.ToString(),
                BukaSisaOp = Convert.ToInt32(r["buka_sisa_op"]) == 1,
                DibuatOleh = r["dibuat_oleh"]?.ToString()
            };

            var dtD = GetDetails(noRetur);
            foreach (DataRow dr in dtD.Rows)
            {
                model.Details.Add(new ReturDetailModel
                {
                    NoRetur = model.NoRetur,
                    KodeBarang = dr["kode_barang"]?.ToString(),
                    NamaBarang = dr["nama_barang"]?.ToString(),
                    QtyReturDasar = Convert.ToDecimal(dr["qty_retur_dasar"]),
                    SatuanDasar = dr["satuan_dasar"]?.ToString(),
                    KondisiBarang = dr["kondisi_barang"]?.ToString()
                });
            }

            return model;
        }

        public DataTable GetDaftarBtbBisaRetur(string kodeGudang = "SEMUA")
        {
            var sql = @"
                SELECT b.no_btb, b.asal_gudang, DATE_FORMAT(b.tanggal_btb, '%d/%m/%Y') AS tgl_btb,
                       b.id_supplier, b.nama_supplier, COALESCE(b.no_op, '-') AS no_op
                FROM pur_btb b
                WHERE 1 = 1";

            var p = new List<MySqlParameter>();
            if (!string.IsNullOrWhiteSpace(kodeGudang) && !string.Equals(kodeGudang, "SEMUA", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND b.asal_gudang = @gdg";
                p.Add(new MySqlParameter("@gdg", kodeGudang.Trim().ToUpperInvariant()));
            }
            sql += " ORDER BY b.tanggal_btb DESC, b.no_btb DESC LIMIT 100;";
            return DbHelper.Query(sql, p.ToArray());
        }

        public DataTable GetItemBtbUntukRetur(string noBtb)
        {
            const string sql = @"
                SELECT
                    d.id_btb_detail,
                    d.id_op_detail,
                    d.id_pp_detail,
                    d.id_barang_gudang,
                    d.kode_barang,
                    d.nama_barang,
                    d.qty_masuk_dasar,
                    COALESCE(SUM(rd.qty_retur_dasar), 0) AS sudah_retur,
                    GREATEST(d.qty_masuk_dasar - COALESCE(SUM(rd.qty_retur_dasar), 0), 0) AS sisa_bisa_retur,
                    d.satuan_dasar
                FROM pur_btb_detail d
                LEFT JOIN pur_retur_pembelian_detail rd ON rd.id_btb_detail = d.id_btb_detail
                WHERE d.no_btb = @no
                GROUP BY d.id_btb_detail, d.id_op_detail, d.id_pp_detail, d.id_barang_gudang,
                         d.kode_barang, d.nama_barang, d.qty_masuk_dasar, d.satuan_dasar
                HAVING sisa_bisa_retur > 0.001
                ORDER BY d.id_btb_detail ASC;";

            return DbHelper.Query(sql, new MySqlParameter("@no", noBtb));
        }

        /// <summary>
        /// Menyimpan Retur Pembelian secara atomik:
        /// 1. Insert pur_retur_pembelian + detail
        /// 2. Kurangi stok di DB gudang asal + catat mutasi OUT via adapter
        /// 3. Jika BukaSisaOp = true -> buka kembali sisa qty OP & PP agar supplier kirim pengganti
        /// </summary>
        public string SimpanReturAtomik(ReturHeaderModel header)
        {
            if (header == null) throw new ArgumentNullException(nameof(header));
            if (header.Details == null || header.Details.Count == 0)
                throw new InvalidOperationException("Minimal 1 item barang diretur.");
            if (string.IsNullOrWhiteSpace(header.AlasanRetur))
                throw new InvalidOperationException("Alasan retur wajib diisi.");

            var adapter = GudangAdapterFactory.GetAdapter(header.AsalGudang);

            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        if (string.IsNullOrWhiteSpace(header.NoRetur))
                            header.NoRetur = GenerateNextNoRetur(header.AsalGudang, header.TanggalRetur);

                        string noRetur = header.NoRetur.Trim().ToUpperInvariant();

                        DbHelper.Execute(conn, tx, @"
                            INSERT INTO pur_retur_pembelian
                                (no_retur, no_btb, asal_gudang, tanggal_retur, id_supplier, nama_supplier,
                                 alasan_retur, buka_sisa_op, dibuat_oleh)
                            VALUES
                                (@noRtr, @noBtb, @gdg, @tgl, @idSupp, @namaSupp, @alasan, @bukaOp, @oleh);",
                            new MySqlParameter("@noRtr", noRetur),
                            new MySqlParameter("@noBtb", header.NoBtb),
                            new MySqlParameter("@gdg", header.AsalGudang.Trim().ToUpperInvariant()),
                            new MySqlParameter("@tgl", header.TanggalRetur.Date),
                            new MySqlParameter("@idSupp", header.IdSupplier.HasValue ? (object)header.IdSupplier.Value : DBNull.Value),
                            new MySqlParameter("@namaSupp", header.NamaSupplier.Trim()),
                            new MySqlParameter("@alasan", header.AlasanRetur.Trim()),
                            new MySqlParameter("@bukaOp", header.BukaSisaOp ? 1 : 0),
                            new MySqlParameter("@oleh", string.IsNullOrWhiteSpace(header.DibuatOleh) ? UserSession.NamaLengkap : header.DibuatOleh.Trim()));

                        var syncItems = new List<BtbSyncItemDto>();
                        var affectedOps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        var affectedPps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        foreach (var it in header.Details)
                        {
                            DbHelper.Execute(conn, tx, @"
                                INSERT INTO pur_retur_pembelian_detail
                                    (no_retur, id_btb_detail, id_barang_gudang, kode_barang, nama_barang,
                                     qty_retur_dasar, satuan_dasar, kondisi_barang)
                                VALUES
                                    (@noRtr, @idBtbDet, @idBrg, @kode, @nama, @qty, @sat, @kondisi);",
                                new MySqlParameter("@noRtr", noRetur),
                                new MySqlParameter("@idBtbDet", it.IdBtbDetail.HasValue ? (object)it.IdBtbDetail.Value : DBNull.Value),
                                new MySqlParameter("@idBrg", it.IdBarangGudang.HasValue ? (object)it.IdBarangGudang.Value : DBNull.Value),
                                new MySqlParameter("@kode", it.KodeBarang),
                                new MySqlParameter("@nama", it.NamaBarang),
                                new MySqlParameter("@qty", it.QtyReturDasar),
                                new MySqlParameter("@sat", it.SatuanDasar),
                                new MySqlParameter("@kondisi", string.IsNullOrWhiteSpace(it.KondisiBarang) ? "CACAT" : it.KondisiBarang.Trim()));

                            syncItems.Add(new BtbSyncItemDto
                            {
                                IdBarangGudang = it.IdBarangGudang,
                                KodeBarang = it.KodeBarang,
                                NamaBarang = it.NamaBarang,
                                QtyMasukDasar = it.QtyReturDasar,
                                SatuanDasar = it.SatuanDasar
                            });

                            if (header.BukaSisaOp)
                            {
                                if (it.IdOpDetail.HasValue)
                                {
                                    DbHelper.Execute(conn, tx,
                                        "UPDATE pur_op_detail SET qty_diterima_dasar = GREATEST(qty_diterima_dasar - @qty, 0) WHERE id_op_detail = @id;",
                                        new MySqlParameter("@qty", it.QtyReturDasar),
                                        new MySqlParameter("@id", it.IdOpDetail.Value));

                                    var noOp = DbHelper.ExecuteScalar(conn, tx,
                                        "SELECT no_op FROM pur_op_detail WHERE id_op_detail = @id;",
                                        new MySqlParameter("@id", it.IdOpDetail.Value))?.ToString();
                                    if (!string.IsNullOrWhiteSpace(noOp)) affectedOps.Add(noOp);
                                }

                                if (it.IdPpDetail.HasValue)
                                {
                                    DbHelper.Execute(conn, tx,
                                        "UPDATE pur_pengajuan_detail SET qty_diterima = GREATEST(qty_diterima - @qty, 0) WHERE id_pp_detail = @id;",
                                        new MySqlParameter("@qty", it.QtyReturDasar),
                                        new MySqlParameter("@id", it.IdPpDetail.Value));

                                    var noPp = DbHelper.ExecuteScalar(conn, tx,
                                        "SELECT no_pengajuan FROM pur_pengajuan_detail WHERE id_pp_detail = @id;",
                                        new MySqlParameter("@id", it.IdPpDetail.Value))?.ToString();
                                    if (!string.IsNullOrWhiteSpace(noPp)) affectedPps.Add(noPp);
                                }
                            }
                        }

                        // Kurangi stok fisik & catat mutasi OUT di gudang asal
                        adapter.TerapkanReturPembelian(conn, tx, noRetur, header.NoBtb, header.TanggalRetur, syncItems, header.AlasanRetur);

                        // Hitung ulang status OP & PP bila sisa OP dibuka kembali
                        foreach (var opNo in affectedOps)
                        {
                            var dtOp = DbHelper.Query(conn, tx, @"
                                SELECT COALESCE(SUM(qty_diterima_dasar), 0) AS tot_terima,
                                       COALESCE(SUM(CASE WHEN qty_diterima_dasar < qty_order_dasar THEN 1 ELSE 0 END), 0) AS belum
                                FROM pur_op_detail WHERE no_op = @no;",
                                new MySqlParameter("@no", opNo));

                            if (dtOp.Rows.Count > 0)
                            {
                                decimal t = Convert.ToDecimal(dtOp.Rows[0]["tot_terima"]);
                                int b = Convert.ToInt32(dtOp.Rows[0]["belum"]);
                                string st = t <= 0m ? "DIPESAN" : (b == 0 ? "SELESAI" : "PARSIAL");
                                DbHelper.Execute(conn, tx,
                                    "UPDATE pur_op SET status = @st, updated_at = NOW() WHERE no_op = @no AND status <> 'DIBATALKAN';",
                                    new MySqlParameter("@st", st),
                                    new MySqlParameter("@no", opNo));
                            }
                        }

                        foreach (var ppNo in affectedPps)
                            PengajuanRepository.RecalcStatusPp(conn, tx, ppNo);

                        AuditService.Log("RETUR_PEMBELIAN", header.AsalGudang, noRetur,
                            $"Retur {noRetur} atas BTB {header.NoBtb} ({header.Details.Count} item, buka OP: {header.BukaSisaOp})",
                            conn, tx);

                        tx.Commit();
                        return noRetur;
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
