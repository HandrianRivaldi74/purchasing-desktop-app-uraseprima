using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Microsoft.Reporting.WinForms;
using PurchasingUP.Models;

namespace PurchasingUP.Services
{
    /// <summary>
    /// Layanan cetak dokumen resmi PT. Urase Prima menggunakan template RDLC (ReportViewer)
    /// yang diselaraskan dengan aplikasi Gudang Obat & Gudang Engineering.
    /// </summary>
    public static class RdlcPrintService
    {
        private static readonly CultureInfo IdCulture = new CultureInfo("id-ID");

        private static string ResolveRdlcPath(string fileName)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, "Reports", fileName),
                Path.Combine(baseDir, "..", "..", "Reports", fileName)
            };

            foreach (var p in candidates)
            {
                string full = Path.GetFullPath(p);
                if (File.Exists(full)) return full;
            }
            return null;
        }

        public static bool CetakFormPp(PengajuanHeaderModel pp)
        {
            if (pp == null) return false;
            string rdlcPath = ResolveRdlcPath("FormPermintaanPembelian.rdlc");
            if (rdlcPath == null) return false;

            // Skema kolom DataTable disamakan persis dengan DataSetPembelian di FormPermintaanPembelian.rdlc
            var dt = new DataTable("DataSetPembelian");
            string[] cols =
            {
                "id_pembelian", "kd_pembelian", "tgl_pembelian", "divisi",
                "kd_barang", "nama_barang", "datang_akhir", "jumlah",
                "satuan", "op", "estimasi", "tanggal_datang",
                "diulang", "departemen", "no", "keterangan",
                "tglDikirim", "tglDatang", "Status"
            };
            foreach (var col in cols) dt.Columns.Add(col, typeof(string));

            string divisiLabel = MapNamaGudang(pp.AsalGudang);
            string deptLabel = !string.IsNullOrWhiteSpace(pp.DepartemenPemohon)
                ? pp.DepartemenPemohon.Trim().ToUpperInvariant()
                : (pp.AsalGudang == "OBAT" ? "PRODUKSI" : pp.AsalGudang == "ENG" ? "ENGINEERING" : "WAREHOUSE");

            string tglPpStr = pp.TanggalPengajuan.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            string tglButuhStr = pp.TanggalDibutuhkan.HasValue
                ? pp.TanggalDibutuhkan.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                : "";
            string statusStr = pp.Status ?? "DIAJUKAN";

            int noUrut = 1;
            if (pp.Details != null)
            {
                foreach (var it in pp.Details)
                {
                    decimal qtyTampil = it.QtyInput > 0m ? it.QtyInput : it.QtyDiminta;
                    string satTampil = !string.IsNullOrWhiteSpace(it.SatuanInput) ? it.SatuanInput : (it.SatuanDasar ?? "");
                    string ketFinal = !string.IsNullOrWhiteSpace(it.Keterangan)
                        ? it.Keterangan.Trim()
                        : (!string.IsNullOrWhiteSpace(it.SpesifikasiTeknis) ? it.SpesifikasiTeknis.Trim() : (pp.Catatan ?? ""));

                    if (!string.IsNullOrWhiteSpace(satTampil) &&
                        !string.IsNullOrWhiteSpace(it.SatuanDasar) &&
                        !string.Equals(satTampil, it.SatuanDasar, StringComparison.OrdinalIgnoreCase) &&
                        it.QtyDiminta > 0m)
                    {
                        string infoKonv = $"({it.QtyDiminta:#,##0.##} {it.SatuanDasar})";
                        ketFinal = string.IsNullOrEmpty(ketFinal) ? infoKonv : $"{ketFinal} {infoKonv}";
                    }

                    string tglDatangAkhir = it.TglDatangTerakhir.HasValue
                        ? it.TglDatangTerakhir.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                        : "";

                    var r = dt.NewRow();
                    r["id_pembelian"] = it.IdPpDetail.ToString(CultureInfo.InvariantCulture);
                    r["kd_pembelian"] = pp.NoPengajuan ?? "";
                    r["tgl_pembelian"] = tglPpStr;
                    r["divisi"] = divisiLabel;
                    r["departemen"] = deptLabel;
                    r["no"] = noUrut.ToString(CultureInfo.InvariantCulture);
                    r["kd_barang"] = it.KodeBarang ?? "";
                    r["nama_barang"] = it.NamaBarang ?? "";
                    r["op"] = "";
                    r["datang_akhir"] = tglDatangAkhir;
                    r["jumlah"] = qtyTampil.ToString("#,##0.##", IdCulture);
                    r["satuan"] = satTampil;
                    r["estimasi"] = tglButuhStr;
                    r["tanggal_datang"] = "";
                    r["diulang"] = "";
                    r["keterangan"] = ketFinal;
                    r["tglDikirim"] = "";
                    r["tglDatang"] = tglDatangAkhir;
                    r["Status"] = statusStr;
                    dt.Rows.Add(r);
                    noUrut++;
                }
            }

            // Padding tepat 12 baris per halaman sesuai desain resmi FormPermintaanPembelian.rdlc
            const int barisPerHalaman = 12;
            int jumlahAsli = dt.Rows.Count;
            int kosongDibutuhkan = jumlahAsli == 0
                ? barisPerHalaman
                : (barisPerHalaman - (jumlahAsli % barisPerHalaman)) % barisPerHalaman;

            for (int i = 0; i < kosongDibutuhkan; i++)
            {
                var rk = dt.NewRow();
                foreach (var col in cols) rk[col] = "";
                rk["kd_pembelian"] = pp.NoPengajuan ?? "";
                rk["tgl_pembelian"] = tglPpStr;
                rk["divisi"] = divisiLabel;
                rk["departemen"] = deptLabel;
                rk["estimasi"] = tglButuhStr;
                rk["Status"] = statusStr;
                dt.Rows.Add(rk);
            }

            ShowReportDialog($"Form Permintaan Pembelian (PP) — {pp.NoPengajuan}", rdlcPath, "DataSetPembelian", dt, 1020, 760);
            return true;
        }

        public static bool CetakBtb(BtbHeaderModel btb)
        {
            if (btb == null) return false;
            string rdlcPath = ResolveRdlcPath("BuktiTerimaBarang.rdlc");
            if (rdlcPath == null) return false;

            var dt = new DataTable("ListGudang");
            dt.Columns.Add("no", typeof(int));
            dt.Columns.Add("no_btb", typeof(string));
            dt.Columns.Add("tgl_masuk", typeof(DateTime));
            dt.Columns.Add("no_op", typeof(string));
            dt.Columns.Add("tipe_barang", typeof(string));
            dt.Columns.Add("nama_supplier", typeof(string));
            dt.Columns.Add("kode_barang", typeof(string));
            dt.Columns.Add("nama_barang", typeof(string));
            dt.Columns.Add("jumlah1", typeof(decimal));
            dt.Columns.Add("satuan", typeof(string));

            string tipeBarang = MapNamaGudang(btb.AsalGudang);
            string noOp = string.IsNullOrWhiteSpace(btb.NoOp) ? "-" : btb.NoOp.Trim().ToUpperInvariant();
            string supplier = string.IsNullOrWhiteSpace(btb.NamaSupplier) ? "-" : btb.NamaSupplier.Trim().ToUpperInvariant();

            int no = 1;
            if (btb.Details != null)
            {
                foreach (var it in btb.Details)
                {
                    dt.Rows.Add(
                        no++,
                        (btb.NoBtb ?? "").Trim().ToUpperInvariant(),
                        btb.TanggalBtb.Date,
                        noOp,
                        tipeBarang,
                        supplier,
                        (it.KodeBarang ?? "-").Trim().ToUpperInvariant(),
                        (it.NamaBarang ?? "-").Trim().ToUpperInvariant(),
                        it.QtyMasukDasar,
                        (it.SatuanDasar ?? "-").Trim().ToUpperInvariant());
                }
            }

            ShowReportDialog($"Bukti Terima Barang (BTB) — {btb.NoBtb}", rdlcPath, "ListGudang", dt, 940, 700);
            return true;
        }

        public static bool CetakBkb(BkbHeaderModel bkb)
        {
            if (bkb == null) return false;

            bool isObat = string.Equals(bkb.AsalGudang, "OBAT", StringComparison.OrdinalIgnoreCase);
            if (isObat)
            {
                string rdlcObat = ResolveRdlcPath("BuktiKeluarBarang_Obat.rdlc");
                if (rdlcObat == null) return false;

                var dt = new DataTable("DataSetBKB");
                dt.Columns.Add("no_bkb", typeof(string));
                dt.Columns.Add("tanggal_keluar", typeof(string));
                dt.Columns.Add("penerima", typeof(string));
                dt.Columns.Add("bagian", typeof(string));
                dt.Columns.Add("kode_barang", typeof(string));
                dt.Columns.Add("nama_barang", typeof(string));
                dt.Columns.Add("jumlah", typeof(object));
                dt.Columns.Add("satuan", typeof(string));
                dt.Columns.Add("keperluan", typeof(string));

                string tglStr = bkb.TanggalBkb.ToString("dd MMM yyyy", IdCulture);
                string gudangLbl = string.IsNullOrWhiteSpace(bkb.Referensi) || bkb.Referensi == "-" ? "OBAT" : bkb.Referensi;
                string bagian = bkb.BagianTujuan ?? "-";
                string keperluan = bkb.Keperluan ?? "";

                if (bkb.Details != null)
                {
                    foreach (var it in bkb.Details)
                    {
                        dt.Rows.Add(
                            bkb.NoBkb ?? "",
                            tglStr,
                            gudangLbl,
                            bagian,
                            it.KodeBarang ?? "",
                            it.NamaBarang ?? "",
                            it.QtyKeluar,
                            it.Satuan ?? "",
                            keperluan);
                    }
                }

                // Padding 13 baris per halaman sesuai desain BuktiKeluarBarang.rdlc Gudang Obat
                const int barisPerHalaman = 13;
                int sisa = dt.Rows.Count % barisPerHalaman;
                if (dt.Rows.Count == 0 || sisa > 0)
                {
                    int tambah = dt.Rows.Count == 0 ? barisPerHalaman : (barisPerHalaman - sisa);
                    for (int i = 0; i < tambah; i++)
                    {
                        dt.Rows.Add(bkb.NoBkb ?? "", tglStr, gudangLbl, bagian, "", "", DBNull.Value, "", keperluan);
                    }
                }

                ShowReportDialog($"Bukti Keluar Barang (BKB) — {bkb.NoBkb}", rdlcObat, "bkb_gudang_obat", dt, 940, 740);
                return true;
            }
            else
            {
                string rdlcEng = ResolveRdlcPath("BuktiKeluarBarang_Eng.rdlc");
                if (rdlcEng == null) return false;

                var dt = new DataTable("ListGudang");
                dt.Columns.Add("no_bkb", typeof(string));
                dt.Columns.Add("no_permintaan", typeof(string));
                dt.Columns.Add("tipe_barang", typeof(string));
                dt.Columns.Add("kode_barang", typeof(string));
                dt.Columns.Add("nama_barang", typeof(string));
                dt.Columns.Add("satuan", typeof(string));
                dt.Columns.Add("jumlah2", typeof(decimal));
                dt.Columns.Add("tanggal_keluar", typeof(DateTime));
                dt.Columns.Add("penerima", typeof(string));
                dt.Columns.Add("keperluan", typeof(string));

                string penerimaGabung = string.IsNullOrWhiteSpace(bkb.Penerima) || bkb.Penerima == "-"
                    ? (bkb.BagianTujuan ?? "-").ToUpperInvariant()
                    : $"{(bkb.BagianTujuan ?? "-").ToUpperInvariant()} - {bkb.Penerima.ToUpperInvariant()}";

                string tipe = MapNamaGudang(bkb.AsalGudang);

                if (bkb.Details != null)
                {
                    foreach (var it in bkb.Details)
                    {
                        dt.Rows.Add(
                            (bkb.NoBkb ?? "").ToUpperInvariant(),
                            (bkb.Referensi ?? "-").ToUpperInvariant(),
                            tipe,
                            (it.KodeBarang ?? "-").ToUpperInvariant(),
                            (it.NamaBarang ?? "-").ToUpperInvariant(),
                            (it.Satuan ?? "-").ToUpperInvariant(),
                            it.QtyKeluar,
                            bkb.TanggalBkb.Date,
                            penerimaGabung,
                            (bkb.Keperluan ?? "").ToUpperInvariant());
                    }
                }

                ShowReportDialog($"Bukti Keluar Barang (BKB) — {bkb.NoBkb}", rdlcEng, "ListGudang", dt, 960, 700);
                return true;
            }
        }

        private static void ShowReportDialog(string title, string rdlcPath, string dataSetName, DataTable data, int width, int height)
        {
            var viewer = new ReportViewer
            {
                ProcessingMode = ProcessingMode.Local,
                Dock = DockStyle.Fill
            };
            viewer.LocalReport.ReportPath = rdlcPath;
            viewer.LocalReport.DataSources.Clear();
            viewer.LocalReport.DataSources.Add(new ReportDataSource(dataSetName, data));
            viewer.SetDisplayMode(DisplayMode.PrintLayout);
            viewer.ZoomMode = ZoomMode.Percent;
            viewer.ZoomPercent = 100;
            viewer.RefreshReport();

            using (var frm = new Form
            {
                Text = title,
                Size = new Size(width, height),
                StartPosition = FormStartPosition.CenterScreen
            })
            {
                frm.Controls.Add(viewer);
                frm.ShowDialog();
            }
        }

        private static string MapNamaGudang(string kode)
        {
            switch ((kode ?? "").Trim().ToUpperInvariant())
            {
                case "OBAT": return "GUDANG OBAT";
                case "ENG": return "GUDANG ENGINEERING";
                case "WH": return "GUDANG WAREHOUSE";
                default: return (kode ?? "GUDANG").Trim().ToUpperInvariant();
            }
        }
    }
}
