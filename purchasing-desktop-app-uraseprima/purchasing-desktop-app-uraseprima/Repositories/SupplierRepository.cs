using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using PurchasingUP.Core;
using PurchasingUP.Models;

namespace PurchasingUP.Repositories
{
    public class SupplierRepository
    {
        public DataTable GetAllDataTable()
        {
            const string sql = @"
                SELECT s.id_supplier,
                       s.kode_supplier,
                       s.nama_supplier,
                       COALESCE(s.telepon, '') AS telepon,
                       COALESCE(s.kontak_pic, '') AS kontak_pic,
                       COALESCE(s.termin_default, 'C.O.D') AS termin_default,
                       s.mata_uang,
                       COALESCE(GROUP_CONCAT(CONCAT(m.kode_gudang, ':', m.accurate_vendor_id) ORDER BY m.kode_gudang SEPARATOR ' | '), '-') AS accurate_mapping,
                       CASE WHEN s.aktif = 1 THEN 'AKTIF' ELSE 'NONAKTIF' END AS status_label,
                       s.aktif
                FROM pur_supplier s
                LEFT JOIN pur_supplier_accurate_map m ON m.id_supplier = s.id_supplier
                GROUP BY s.id_supplier, s.kode_supplier, s.nama_supplier, s.telepon, s.kontak_pic,
                         s.termin_default, s.mata_uang, s.aktif
                ORDER BY s.aktif DESC, s.nama_supplier ASC;";

            return DbHelper.Query(sql);
        }

        public List<string> GetDaftarNamaSupplierUntukAutocomplete()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list = new List<string>();

            void AddFromQuery(string sql)
            {
                try
                {
                    var dt = DbHelper.Query(sql);
                    foreach (DataRow r in dt.Rows)
                    {
                        string nama = r[0]?.ToString().Trim();
                        if (!string.IsNullOrWhiteSpace(nama) && nama != "-" && set.Add(nama))
                            list.Add(nama);
                    }
                }
                catch { }
            }

            AddFromQuery("SELECT nama_supplier FROM pur_supplier WHERE aktif = 1 ORDER BY nama_supplier ASC;");
            AddFromQuery("SELECT DISTINCT nama_supplier FROM pur_op WHERE nama_supplier IS NOT NULL AND TRIM(nama_supplier) <> '' ORDER BY nama_supplier ASC;");
            AddFromQuery("SELECT DISTINCT nama_supplier FROM `gudang`.`go_barang_masuk` WHERE nama_supplier IS NOT NULL AND TRIM(nama_supplier) <> '' ORDER BY nama_supplier ASC;");
            AddFromQuery("SELECT DISTINCT nama_supplier FROM `gudang`.`barang_masuk` WHERE nama_supplier IS NOT NULL AND TRIM(nama_supplier) <> '' ORDER BY nama_supplier ASC;");

            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        /// <summary>
        /// Mencari id_supplier berdasarkan nama (case-insensitive); jika belum terdaftar di pur_supplier,
        /// otomatis mendaftarkannya agar langsung tersedia di Master Supplier & autocomplete berikutnya.
        /// </summary>
        public int EnsureExistsByName(string namaSupplier, string terminDefault = "C.O.D", string mataUang = "IDR")
        {
            if (string.IsNullOrWhiteSpace(namaSupplier))
                throw new ArgumentException("Nama supplier wajib diisi.", nameof(namaSupplier));

            string clean = namaSupplier.Trim();
            var existing = DbHelper.ExecuteScalar(
                "SELECT id_supplier FROM pur_supplier WHERE UPPER(TRIM(nama_supplier)) = UPPER(@nama) LIMIT 1;",
                new MySqlParameter("@nama", clean));

            if (existing != null && existing != DBNull.Value)
                return Convert.ToInt32(existing);

            string kode = GenerateNextKode();
            return Save(new SupplierModel
            {
                KodeSupplier = kode,
                NamaSupplier = clean,
                TerminDefault = string.IsNullOrWhiteSpace(terminDefault) ? "C.O.D" : terminDefault.Trim(),
                MataUang = string.IsNullOrWhiteSpace(mataUang) ? "IDR" : mataUang.Trim().ToUpperInvariant(),
                Aktif = true
            }, null);
        }

        public SupplierModel GetById(int idSupplier)
        {
            const string sql = @"
                SELECT id_supplier, kode_supplier, nama_supplier, alamat, telepon, kontak_pic,
                       npwp, termin_default, mata_uang, keterangan, aktif, created_at, updated_at
                FROM pur_supplier
                WHERE id_supplier = @id
                LIMIT 1;";

            var dt = DbHelper.Query(sql, new MySqlParameter("@id", idSupplier));
            if (dt.Rows.Count == 0) return null;

            var r = dt.Rows[0];
            return new SupplierModel
            {
                IdSupplier = Convert.ToInt32(r["id_supplier"]),
                KodeSupplier = r["kode_supplier"]?.ToString(),
                NamaSupplier = r["nama_supplier"]?.ToString(),
                Alamat = r["alamat"] == DBNull.Value ? null : r["alamat"].ToString(),
                Telepon = r["telepon"] == DBNull.Value ? null : r["telepon"].ToString(),
                KontakPic = r["kontak_pic"] == DBNull.Value ? null : r["kontak_pic"].ToString(),
                Npwp = r["npwp"] == DBNull.Value ? null : r["npwp"].ToString(),
                TerminDefault = r["termin_default"] == DBNull.Value ? "C.O.D" : r["termin_default"].ToString(),
                MataUang = r["mata_uang"]?.ToString() ?? "IDR",
                Keterangan = r["keterangan"] == DBNull.Value ? null : r["keterangan"].ToString(),
                Aktif = Convert.ToInt32(r["aktif"]) == 1,
                CreatedAt = r["created_at"] != DBNull.Value ? Convert.ToDateTime(r["created_at"]) : DateTime.MinValue,
                UpdatedAt = r["updated_at"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r["updated_at"]) : null
            };
        }

        public List<SupplierAccurateMapModel> GetAccurateMaps(int idSupplier)
        {
            const string sql = @"
                SELECT id_map, id_supplier, kode_gudang, accurate_vendor_id
                FROM pur_supplier_accurate_map
                WHERE id_supplier = @id
                ORDER BY kode_gudang;";

            var dt = DbHelper.Query(sql, new MySqlParameter("@id", idSupplier));
            var list = new List<SupplierAccurateMapModel>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new SupplierAccurateMapModel
                {
                    IdMap = Convert.ToInt32(r["id_map"]),
                    IdSupplier = Convert.ToInt32(r["id_supplier"]),
                    KodeGudang = r["kode_gudang"]?.ToString(),
                    AccurateVendorId = r["accurate_vendor_id"]?.ToString()
                });
            }
            return list;
        }

        public string GenerateNextKode()
        {
            const string sql = @"
                SELECT kode_supplier
                FROM pur_supplier
                WHERE kode_supplier LIKE 'SUP-%'
                ORDER BY id_supplier DESC
                LIMIT 1;";

            var last = DbHelper.ExecuteScalar(sql)?.ToString();
            int nextNumber = 1;

            if (!string.IsNullOrWhiteSpace(last) && last.StartsWith("SUP-", StringComparison.OrdinalIgnoreCase))
            {
                var numPart = last.Substring(4);
                if (int.TryParse(numPart, out int parsed))
                    nextNumber = parsed + 1;
            }

            while (KodeExists($"SUP-{nextNumber:D3}"))
            {
                nextNumber++;
            }

            return $"SUP-{nextNumber:D3}";
        }

        public bool KodeExists(string kodeSupplier, int? excludeId = null)
        {
            string sql = "SELECT COUNT(*) FROM pur_supplier WHERE kode_supplier = @kode" +
                         (excludeId.HasValue ? " AND id_supplier <> @id" : "") + ";";

            var count = Convert.ToInt32(DbHelper.ExecuteScalar(sql,
                new MySqlParameter("@kode", kodeSupplier.Trim()),
                new MySqlParameter("@id", excludeId ?? 0)));

            return count > 0;
        }

        public int Save(SupplierModel supp, List<SupplierAccurateMapModel> accurateMaps)
        {
            if (supp == null) throw new ArgumentNullException(nameof(supp));

            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        int supplierId = supp.IdSupplier;
                        bool isNew = supplierId == 0;

                        if (isNew)
                        {
                            const string insertSql = @"
                                INSERT INTO pur_supplier
                                    (kode_supplier, nama_supplier, alamat, telepon, kontak_pic, npwp,
                                     termin_default, mata_uang, keterangan, aktif)
                                VALUES
                                    (@kode, @nama, @alamat, @telp, @pic, @npwp,
                                     @termin, @curr, @ket, @aktif);
                                SELECT LAST_INSERT_ID();";

                            supplierId = Convert.ToInt32(DbHelper.ExecuteScalar(conn, tx, insertSql, BuildParams(supp)));
                        }
                        else
                        {
                            const string updateSql = @"
                                UPDATE pur_supplier
                                SET kode_supplier  = @kode,
                                    nama_supplier  = @nama,
                                    alamat         = @alamat,
                                    telepon        = @telp,
                                    kontak_pic     = @pic,
                                    npwp           = @npwp,
                                    termin_default = @termin,
                                    mata_uang      = @curr,
                                    keterangan     = @ket,
                                    aktif          = @aktif,
                                    updated_at     = NOW()
                                WHERE id_supplier = @id;";

                            var p = BuildParams(supp);
                            var allParams = new MySqlParameter[p.Length + 1];
                            Array.Copy(p, allParams, p.Length);
                            allParams[p.Length] = new MySqlParameter("@id", supplierId);

                            DbHelper.Execute(conn, tx, updateSql, allParams);
                        }

                        // Sinkronisasi mapping Vendor ACCURATE per gudang secara atomik
                        DbHelper.Execute(conn, tx,
                            "DELETE FROM pur_supplier_accurate_map WHERE id_supplier = @id;",
                            new MySqlParameter("@id", supplierId));

                        if (accurateMaps != null)
                        {
                            const string mapSql = @"
                                INSERT INTO pur_supplier_accurate_map (id_supplier, kode_gudang, accurate_vendor_id, updated_at)
                                VALUES (@id, @gudang, @vendorId, NOW());";

                            foreach (var map in accurateMaps)
                            {
                                if (string.IsNullOrWhiteSpace(map.KodeGudang) || string.IsNullOrWhiteSpace(map.AccurateVendorId))
                                    continue;

                                DbHelper.Execute(conn, tx, mapSql,
                                    new MySqlParameter("@id", supplierId),
                                    new MySqlParameter("@gudang", map.KodeGudang.Trim().ToUpperInvariant()),
                                    new MySqlParameter("@vendorId", map.AccurateVendorId.Trim()));
                            }
                        }

                        AuditService.Log(
                            isNew ? "TAMBAH_SUPPLIER" : "UBAH_SUPPLIER",
                            null,
                            supp.KodeSupplier.Trim().ToUpperInvariant(),
                            $"{(isNew ? "Tambah" : "Update")} supplier {supp.NamaSupplier.Trim()} (Aktif: {supp.Aktif}, Mapping ACCURATE: {accurateMaps?.Count ?? 0} gudang)",
                            conn, tx);

                        tx.Commit();
                        return supplierId;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void Delete(int idSupplier, string kodeSupplier, string namaSupplier)
        {
            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        DbHelper.Execute(conn, tx,
                            "DELETE FROM pur_supplier WHERE id_supplier = @id;",
                            new MySqlParameter("@id", idSupplier));

                        AuditService.Log("HAPUS_SUPPLIER", null, kodeSupplier,
                            $"Hapus supplier {kodeSupplier} - {namaSupplier}", conn, tx);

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

        private static MySqlParameter[] BuildParams(SupplierModel s)
        {
            return new[]
            {
                new MySqlParameter("@kode", s.KodeSupplier.Trim().ToUpperInvariant()),
                new MySqlParameter("@nama", s.NamaSupplier.Trim()),
                new MySqlParameter("@alamat", string.IsNullOrWhiteSpace(s.Alamat) ? (object)DBNull.Value : s.Alamat.Trim()),
                new MySqlParameter("@telp", string.IsNullOrWhiteSpace(s.Telepon) ? (object)DBNull.Value : s.Telepon.Trim()),
                new MySqlParameter("@pic", string.IsNullOrWhiteSpace(s.KontakPic) ? (object)DBNull.Value : s.KontakPic.Trim()),
                new MySqlParameter("@npwp", string.IsNullOrWhiteSpace(s.Npwp) ? (object)DBNull.Value : s.Npwp.Trim()),
                new MySqlParameter("@termin", string.IsNullOrWhiteSpace(s.TerminDefault) ? "C.O.D" : s.TerminDefault.Trim()),
                new MySqlParameter("@curr", string.IsNullOrWhiteSpace(s.MataUang) ? "IDR" : s.MataUang.Trim().ToUpperInvariant()),
                new MySqlParameter("@ket", string.IsNullOrWhiteSpace(s.Keterangan) ? (object)DBNull.Value : s.Keterangan.Trim()),
                new MySqlParameter("@aktif", s.Aktif ? 1 : 0)
            };
        }
    }
}
