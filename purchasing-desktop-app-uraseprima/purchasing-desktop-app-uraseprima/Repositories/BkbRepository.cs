using System;
using System.Collections.Generic;
using System.Data;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Models;

namespace PurchasingUP.Repositories
{
    public class BkbRepository
    {
        /// <summary>
        /// Mengambil daftar BKB (Bukti Keluar Barang) terpadu dari seluruh gudang aktif (OBAT, ENG, WH),
        /// lengkap dengan status export XML ACCURATE (anti-dobel via pur_audit_log).
        /// </summary>
        public DataTable GetDaftarBkbTerpadu(
            DateTime dari,
            DateTime sampai,
            string filterGudang = "SEMUA",
            string keyword = "")
        {
            var merged = CreateBkbSchema();
            var exportedKeys = GetExportedBkbKeys();

            var adapters = GudangAdapterFactory.GetActiveAdapters(respectUserAccess: true);
            foreach (var adp in adapters)
            {
                if (!string.IsNullOrEmpty(filterGudang) && filterGudang != "SEMUA" &&
                    !string.Equals(adp.KodeGudang, filterGudang, StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    var dtLok = adp.AmbilDaftarBkbLokal(dari, sampai, keyword);
                    foreach (DataRow r in dtLok.Rows)
                    {
                        string noBkb = r["no_bkb"]?.ToString() ?? string.Empty;
                        string gdg = r["asal_gudang"]?.ToString() ?? adp.KodeGudang;
                        bool sudahExport = exportedKeys.Contains($"{gdg}|{noBkb}");

                        var nr = merged.NewRow();
                        nr["no_bkb"] = noBkb;
                        nr["asal_gudang"] = gdg;
                        nr["tanggal_bkb"] = r["tanggal_bkb"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(r["tanggal_bkb"]);
                        nr["tgl_bkb_str"] = r["tgl_bkb_str"]?.ToString() ?? "";
                        nr["bagian_tujuan"] = r["bagian_tujuan"]?.ToString() ?? "-";
                        nr["penerima"] = r["penerima"]?.ToString() ?? "-";
                        nr["referensi"] = r["referensi"]?.ToString() ?? "-";
                        nr["keperluan"] = r["keperluan"]?.ToString() ?? "";
                        nr["jml_item"] = r["jml_item"] == DBNull.Value ? 0 : Convert.ToInt32(r["jml_item"]);
                        nr["total_qty"] = r["total_qty"] == DBNull.Value ? 0m : Convert.ToDecimal(r["total_qty"]);
                        nr["sumber"] = r["sumber"]?.ToString() ?? ("APP " + gdg);
                        nr["exported_str"] = sudahExport ? "SUDAH" : "BELUM";
                        merged.Rows.Add(nr);
                    }
                }
                catch
                {
                    // Gudang yang belum siap / sedang offline tidak memblokir gudang lain
                }
            }

            if (merged.Rows.Count > 1)
            {
                var dv = merged.DefaultView;
                dv.Sort = "tanggal_bkb DESC, no_bkb DESC";
                return dv.ToTable();
            }

            return merged;
        }

        /// <summary>
        /// Mengambil rincian item barang keluar (BKB) dari gudang asal.
        /// </summary>
        public DataTable GetDetailBkbTerpadu(string noBkb, string asalGudang)
        {
            var adp = GudangAdapterFactory.GetAdapter(asalGudang);
            return adp.AmbilDetailBkbLokal(noBkb);
        }

        /// <summary>
        /// Mengambil objek lengkap BKB (header + details) untuk cetak PDF, rekap Excel, maupun Export XML ACCURATE.
        /// </summary>
        public BkbHeaderModel GetHeaderDanDetailUntukCetak(string noBkb, string asalGudang, DataRow headerRow = null)
        {
            var model = new BkbHeaderModel
            {
                NoBkb = noBkb,
                AsalGudang = asalGudang,
                TanggalBkb = headerRow != null && headerRow.Table.Columns.Contains("tanggal_bkb") && headerRow["tanggal_bkb"] != DBNull.Value
                    ? Convert.ToDateTime(headerRow["tanggal_bkb"])
                    : DateTime.Today,
                BagianTujuan = headerRow != null && headerRow.Table.Columns.Contains("bagian_tujuan")
                    ? headerRow["bagian_tujuan"]?.ToString()
                    : "-",
                Penerima = headerRow != null && headerRow.Table.Columns.Contains("penerima")
                    ? headerRow["penerima"]?.ToString()
                    : "-",
                Referensi = headerRow != null && headerRow.Table.Columns.Contains("referensi")
                    ? headerRow["referensi"]?.ToString()
                    : "-",
                Keperluan = headerRow != null && headerRow.Table.Columns.Contains("keperluan")
                    ? headerRow["keperluan"]?.ToString()
                    : "",
                Sumber = headerRow != null && headerRow.Table.Columns.Contains("sumber")
                    ? headerRow["sumber"]?.ToString()
                    : ("APP " + asalGudang)
            };

            var dtDet = GetDetailBkbTerpadu(noBkb, asalGudang);
            foreach (DataRow d in dtDet.Rows)
            {
                model.Details.Add(new BkbDetailModel
                {
                    KodeBarang = d["kode_barang"]?.ToString() ?? "-",
                    NamaBarang = d["nama_barang"]?.ToString() ?? "-",
                    QtyKeluar = d["qty_keluar"] == DBNull.Value ? 0m : Convert.ToDecimal(d["qty_keluar"]),
                    Satuan = d["satuan"]?.ToString() ?? "",
                    KodeRak = d["kode_rak"]?.ToString() ?? "-",
                    Keterangan = d["keterangan"]?.ToString() ?? ""
                });
            }

            return model;
        }

        private static HashSet<string> GetExportedBkbKeys()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var dt = DbHelper.Query(@"
                    SELECT DISTINCT asal_gudang, no_dokumen
                    FROM pur_audit_log
                    WHERE aksi = 'EXPORT_XML_BKB_ACCURATE'
                      AND no_dokumen IS NOT NULL;");

                foreach (DataRow r in dt.Rows)
                {
                    string gdg = r["asal_gudang"]?.ToString().Trim() ?? "";
                    string no = r["no_dokumen"]?.ToString().Trim() ?? "";
                    if (!string.IsNullOrEmpty(no)) set.Add($"{gdg}|{no}");
                }
            }
            catch { }
            return set;
        }

        private static DataTable CreateBkbSchema()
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
}
