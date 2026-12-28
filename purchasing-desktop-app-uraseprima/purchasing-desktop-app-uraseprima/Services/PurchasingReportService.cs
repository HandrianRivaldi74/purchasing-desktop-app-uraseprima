using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PurchasingUP.Models;
using PurchasingUP.Repositories;

namespace PurchasingUP.Services
{
    public class PurchasingReportService
    {
        private static readonly CultureInfo IdCulture = new CultureInfo("id-ID");
        private readonly BtbRepository _btbRepo = new BtbRepository();
        private readonly BkbRepository _bkbRepo = new BkbRepository();

        /// <summary>
        /// Mengambil seluruh BTB lengkap dengan detail untuk keperluan rekap Excel / PDF.
        /// </summary>
        public List<BtbHeaderModel> AmbilDataRekapBtb(DateTime dari, DateTime sampai, string filterGudang, string keywordSupplier = "")
        {
            var dt = _btbRepo.GetDaftarBtbTerpadu(dari, sampai, filterGudang, "SEMUA", keywordSupplier);
            var list = new List<BtbHeaderModel>();

            foreach (DataRow r in dt.Rows)
            {
                string noBtb = r["no_btb"]?.ToString();
                string gdg = r["asal_gudang"]?.ToString();
                string sumber = r["sumber"]?.ToString();
                var full = _btbRepo.GetHeaderDanDetailUntukCetak(noBtb, gdg, sumber, r);
                if (full != null) list.Add(full);
            }

            return list;
        }

        /// <summary>
        /// Export Rekap Penerimaan Barang (BTB) ke Excel (.xlsx) 2 sheet: Rincian & Ringkasan.
        /// </summary>
        public void ExportRekapExcel(List<BtbHeaderModel> data, DateTime dari, DateTime sampai, string filterGudang, string filePath, bool openAfter = true)
        {
            using (var wb = new XLWorkbook())
            {
                var navy = XLColor.FromHtml("#1A2B4C");
                var stripe = XLColor.FromHtml("#F8FAFC");

                // Sheet 1: Rincian Item
                var wsDet = wb.Worksheets.Add("Rincian BTB");
                wsDet.Cell(1, 1).Value = $"PT. URASE PRIMA — REKAP PENERIMAAN BARANG (BTB) [{filterGudang}]";
                wsDet.Cell(1, 1).Style.Font.Bold = true;
                wsDet.Cell(1, 1).Style.Font.FontSize = 13;
                wsDet.Cell(1, 1).Style.Font.FontColor = navy;

                wsDet.Cell(2, 1).Value = $"Periode: {dari.ToString("dd MMM yyyy", IdCulture)} s/d {sampai.ToString("dd MMM yyyy", IdCulture)}   |   Total Dokumen: {data.Count} BTB";
                wsDet.Cell(2, 1).Style.Font.Italic = true;
                wsDet.Cell(2, 1).Style.Font.FontColor = XLColor.DimGray;

                string[] hDet = { "No", "Tanggal", "No. BTB", "Gudang", "Sumber", "No. OP", "Surat Jalan", "Supplier", "Kode", "Nama Barang", "Qty Masuk", "Satuan", "Harga", "Subtotal" };
                for (int c = 0; c < hDet.Length; c++)
                {
                    var cell = wsDet.Cell(4, c + 1);
                    cell.Value = hDet[c];
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.FontColor = XLColor.White;
                    cell.Style.Fill.BackgroundColor = navy;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                }

                int rowIdx = 5;
                int no = 1;
                foreach (var b in data)
                {
                    foreach (var it in b.Details)
                    {
                        decimal sub = it.QtyMasukDasar * it.HargaSatuan;
                        wsDet.Cell(rowIdx, 1).Value = no++;
                        wsDet.Cell(rowIdx, 2).Value = b.TanggalBtb;
                        wsDet.Cell(rowIdx, 2).Style.DateFormat.Format = "dd/MM/yyyy";
                        wsDet.Cell(rowIdx, 3).Value = b.NoBtb;
                        wsDet.Cell(rowIdx, 4).Value = b.AsalGudang;
                        wsDet.Cell(rowIdx, 5).Value = b.Sumber;
                        wsDet.Cell(rowIdx, 6).Value = b.NoOp ?? "-";
                        wsDet.Cell(rowIdx, 7).Value = b.NoSuratJalan ?? "-";
                        wsDet.Cell(rowIdx, 8).Value = b.NamaSupplier ?? "-";
                        wsDet.Cell(rowIdx, 9).Value = it.KodeBarang ?? "-";
                        wsDet.Cell(rowIdx, 10).Value = it.NamaBarang;
                        wsDet.Cell(rowIdx, 11).Value = it.QtyMasukDasar;
                        wsDet.Cell(rowIdx, 11).Style.NumberFormat.Format = "#,##0.##";
                        wsDet.Cell(rowIdx, 12).Value = it.SatuanDasar;
                        wsDet.Cell(rowIdx, 13).Value = it.HargaSatuan;
                        wsDet.Cell(rowIdx, 13).Style.NumberFormat.Format = "#,##0.##";
                        wsDet.Cell(rowIdx, 14).Value = sub;
                        wsDet.Cell(rowIdx, 14).Style.NumberFormat.Format = "#,##0.##";

                        if (rowIdx % 2 == 0)
                            wsDet.Range(rowIdx, 1, rowIdx, hDet.Length).Style.Fill.BackgroundColor = stripe;
                        rowIdx++;
                    }
                }

                wsDet.Range(4, 1, Math.Max(4, rowIdx - 1), hDet.Length).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                wsDet.Range(4, 1, Math.Max(4, rowIdx - 1), hDet.Length).Style.Border.InsideBorder = XLBorderStyleValues.Hair;
                wsDet.Columns().AdjustToContents();

                // Sheet 2: Ringkasan per BTB
                var wsSum = wb.Worksheets.Add("Ringkasan BTB");
                wsSum.Cell(1, 1).Value = $"RINGKASAN BTB PER DOKUMEN [{filterGudang}]";
                wsSum.Cell(1, 1).Style.Font.Bold = true;
                wsSum.Cell(1, 1).Style.Font.FontSize = 12;
                wsSum.Cell(1, 1).Style.Font.FontColor = navy;

                string[] hSum = { "No", "Tanggal", "No. BTB", "Gudang", "Sumber", "No. OP", "Supplier", "Jumlah Item", "Total Nilai" };
                for (int c = 0; c < hSum.Length; c++)
                {
                    var cell = wsSum.Cell(3, c + 1);
                    cell.Value = hSum[c];
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.FontColor = XLColor.White;
                    cell.Style.Fill.BackgroundColor = navy;
                }

                int sRow = 4;
                int sNo = 1;
                foreach (var b in data)
                {
                    decimal totalNilai = b.Details.Sum(x => x.QtyMasukDasar * x.HargaSatuan);
                    wsSum.Cell(sRow, 1).Value = sNo++;
                    wsSum.Cell(sRow, 2).Value = b.TanggalBtb;
                    wsSum.Cell(sRow, 2).Style.DateFormat.Format = "dd/MM/yyyy";
                    wsSum.Cell(sRow, 3).Value = b.NoBtb;
                    wsSum.Cell(sRow, 4).Value = b.AsalGudang;
                    wsSum.Cell(sRow, 5).Value = b.Sumber;
                    wsSum.Cell(sRow, 6).Value = b.NoOp ?? "-";
                    wsSum.Cell(sRow, 7).Value = b.NamaSupplier ?? "-";
                    wsSum.Cell(sRow, 8).Value = b.Details.Count;
                    wsSum.Cell(sRow, 9).Value = totalNilai;
                    wsSum.Cell(sRow, 9).Style.NumberFormat.Format = "#,##0.##";
                    sRow++;
                }

                wsSum.Range(3, 1, Math.Max(3, sRow - 1), hSum.Length).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                wsSum.Range(3, 1, Math.Max(3, sRow - 1), hSum.Length).Style.Border.InsideBorder = XLBorderStyleValues.Hair;
                wsSum.Columns().AdjustToContents();

                wb.SaveAs(filePath);
            }

            if (openAfter)
            {
                try { Process.Start(new ProcessStartInfo { FileName = filePath, UseShellExecute = true }); } catch { }
            }
        }

        /// <summary>
        /// Export Rekap Penerimaan Barang (BTB) ke PDF Landscape siap cetak.
        /// </summary>
        public void ExportRekapPdf(List<BtbHeaderModel> data, DateTime dari, DateTime sampai, string filterGudang, string filePath, bool openAfter = true)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(22);
                    page.DefaultTextStyle(x => x.FontSize(8.5f).FontFamily("Segoe UI"));

                    page.Header().Column(col =>
                    {
                        col.Item().Text($"PT. URASE PRIMA — LAPORAN REKAP PENERIMAAN BARANG (BTB) [{filterGudang}]")
                            .Bold().FontSize(12).FontColor("#1A2B4C");
                        col.Item().Text($"Periode: {dari.ToString("dd MMMM yyyy", IdCulture)} s/d {sampai.ToString("dd MMMM yyyy", IdCulture)}   ·   Total: {data.Count} BTB")
                            .FontSize(8.5f).FontColor("#64748B");
                        col.Item().PaddingTop(6).LineHorizontal(1).LineColor("#1A2B4C");
                    });

                    page.Content().PaddingTop(10).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(24);
                            cols.ConstantColumn(60);
                            cols.ConstantColumn(96);
                            cols.ConstantColumn(44);
                            cols.ConstantColumn(64);
                            cols.RelativeColumn(1.8f);
                            cols.ConstantColumn(76);
                            cols.RelativeColumn(2.4f);
                            cols.ConstantColumn(68);
                        });

                        table.Header(h =>
                        {
                            foreach (var title in new[] { "No", "Tanggal", "No. BTB", "Gdg", "Sumber", "Supplier", "Kode", "Nama Barang", "Qty Masuk" })
                            {
                                h.Cell().Background("#1A2B4C").Padding(4).Text(title).Bold().FontColor(Colors.White).FontSize(8);
                            }
                        });

                        int no = 1;
                        foreach (var b in data)
                        {
                            foreach (var it in b.Details)
                            {
                                string bg = no % 2 == 0 ? "#F8FAFC" : "#FFFFFF";
                                AddCell(table.Cell(), no.ToString(), bg, true);
                                AddCell(table.Cell(), b.TanggalBtb.ToString("dd/MM/yyyy"), bg, true);
                                AddCell(table.Cell(), b.NoBtb, bg, false);
                                AddCell(table.Cell(), b.AsalGudang, bg, true);
                                AddCell(table.Cell(), b.Sumber, bg, true);
                                AddCell(table.Cell(), b.NamaSupplier ?? "-", bg, false);
                                AddCell(table.Cell(), it.KodeBarang ?? "-", bg, false);
                                AddCell(table.Cell(), it.NamaBarang, bg, false);
                                AddCell(table.Cell(), $"{it.QtyMasukDasar:#,##0.##} {it.SatuanDasar}", bg, true);
                                no++;
                            }
                        }
                    });

                    page.Footer().AlignRight().Text($"Dicetak {DateTime.Now:dd/MM/yyyy HH:mm} — Purchasing_UP").FontSize(7.5f).FontColor("#64748B");
                });
            }).GeneratePdf(filePath);

            if (openAfter)
            {
                try { Process.Start(new ProcessStartInfo { FileName = filePath, UseShellExecute = true }); } catch { }
            }
        }

        private static void AddCell(IContainer cell, string text, string bgHex, bool center)
        {
            var c = cell.Background(bgHex).Border(0.4f).BorderColor("#CBD5E1").Padding(4);
            if (center) c.AlignCenter().Text(text ?? "").FontSize(8);
            else c.Text(text ?? "").FontSize(8);
        }

        /// <summary>
        /// Mengambil seluruh BKB lengkap dengan detail lintas gudang untuk keperluan rekap Excel / PDF.
        /// </summary>
        public List<BkbHeaderModel> AmbilDataRekapBkb(DateTime dari, DateTime sampai, string filterGudang, string keyword = "")
        {
            var dt = _bkbRepo.GetDaftarBkbTerpadu(dari, sampai, filterGudang, keyword);
            var list = new List<BkbHeaderModel>();

            foreach (DataRow r in dt.Rows)
            {
                string noBkb = r["no_bkb"]?.ToString();
                string gdg = r["asal_gudang"]?.ToString();
                var full = _bkbRepo.GetHeaderDanDetailUntukCetak(noBkb, gdg, r);
                if (full != null) list.Add(full);
            }

            return list;
        }

        /// <summary>
        /// Export Rekap Barang Keluar (BKB) ke Excel (.xlsx) 2 sheet: Rincian BKB & Ringkasan BKB.
        /// </summary>
        public void ExportRekapBkbExcel(List<BkbHeaderModel> data, DateTime dari, DateTime sampai, string filterGudang, string filePath, bool openAfter = true)
        {
            using (var wb = new XLWorkbook())
            {
                var navy = XLColor.FromHtml("#1A2B4C");
                var stripe = XLColor.FromHtml("#F8FAFC");

                // Sheet 1: Rincian Item BKB
                var wsDet = wb.Worksheets.Add("Rincian BKB");
                wsDet.Cell(1, 1).Value = $"PT. URASE PRIMA — REKAP BARANG KELUAR (BKB) [{filterGudang}]";
                wsDet.Cell(1, 1).Style.Font.Bold = true;
                wsDet.Cell(1, 1).Style.Font.FontSize = 13;
                wsDet.Cell(1, 1).Style.Font.FontColor = navy;

                wsDet.Cell(2, 1).Value = $"Periode: {dari.ToString("dd MMM yyyy", IdCulture)} s/d {sampai.ToString("dd MMM yyyy", IdCulture)}   |   Total Dokumen: {data.Count} BKB";
                wsDet.Cell(2, 1).Style.Font.Italic = true;
                wsDet.Cell(2, 1).Style.Font.FontColor = XLColor.DimGray;

                string[] hDet = { "No", "Tanggal", "No. BKB", "Gudang", "Bagian / Dept", "Penerima", "Referensi", "Kode", "Nama Barang", "Qty Keluar", "Satuan", "Keperluan" };
                for (int c = 0; c < hDet.Length; c++)
                {
                    var cell = wsDet.Cell(4, c + 1);
                    cell.Value = hDet[c];
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.FontColor = XLColor.White;
                    cell.Style.Fill.BackgroundColor = navy;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                }

                int rowIdx = 5;
                int no = 1;
                foreach (var b in data)
                {
                    foreach (var it in b.Details)
                    {
                        wsDet.Cell(rowIdx, 1).Value = no++;
                        wsDet.Cell(rowIdx, 2).Value = b.TanggalBkb;
                        wsDet.Cell(rowIdx, 2).Style.DateFormat.Format = "dd/MM/yyyy";
                        wsDet.Cell(rowIdx, 3).Value = b.NoBkb;
                        wsDet.Cell(rowIdx, 4).Value = b.AsalGudang;
                        wsDet.Cell(rowIdx, 5).Value = b.BagianTujuan ?? "-";
                        wsDet.Cell(rowIdx, 6).Value = b.Penerima ?? "-";
                        wsDet.Cell(rowIdx, 7).Value = b.Referensi ?? "-";
                        wsDet.Cell(rowIdx, 8).Value = it.KodeBarang ?? "-";
                        wsDet.Cell(rowIdx, 9).Value = it.NamaBarang;
                        wsDet.Cell(rowIdx, 10).Value = it.QtyKeluar;
                        wsDet.Cell(rowIdx, 10).Style.NumberFormat.Format = "#,##0.##";
                        wsDet.Cell(rowIdx, 11).Value = it.Satuan;
                        wsDet.Cell(rowIdx, 12).Value = !string.IsNullOrWhiteSpace(b.Keperluan) ? b.Keperluan : it.Keterangan;

                        if (rowIdx % 2 == 0)
                            wsDet.Range(rowIdx, 1, rowIdx, hDet.Length).Style.Fill.BackgroundColor = stripe;
                        rowIdx++;
                    }
                }

                wsDet.Range(4, 1, Math.Max(4, rowIdx - 1), hDet.Length).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                wsDet.Range(4, 1, Math.Max(4, rowIdx - 1), hDet.Length).Style.Border.InsideBorder = XLBorderStyleValues.Hair;
                wsDet.Columns().AdjustToContents();

                // Sheet 2: Ringkasan per BKB
                var wsSum = wb.Worksheets.Add("Ringkasan BKB");
                wsSum.Cell(1, 1).Value = $"RINGKASAN BKB PER DOKUMEN [{filterGudang}]";
                wsSum.Cell(1, 1).Style.Font.Bold = true;
                wsSum.Cell(1, 1).Style.Font.FontSize = 12;
                wsSum.Cell(1, 1).Style.Font.FontColor = navy;

                string[] hSum = { "No", "Tanggal", "No. BKB", "Gudang", "Bagian / Dept", "Penerima", "Referensi", "Jumlah Item", "Total Qty", "Keperluan" };
                for (int c = 0; c < hSum.Length; c++)
                {
                    var cell = wsSum.Cell(3, c + 1);
                    cell.Value = hSum[c];
                    cell.Style.Font.Bold = true;
                    cell.Style.Font.FontColor = XLColor.White;
                    cell.Style.Fill.BackgroundColor = navy;
                }

                int sRow = 4;
                int sNo = 1;
                foreach (var b in data)
                {
                    wsSum.Cell(sRow, 1).Value = sNo++;
                    wsSum.Cell(sRow, 2).Value = b.TanggalBkb;
                    wsSum.Cell(sRow, 2).Style.DateFormat.Format = "dd/MM/yyyy";
                    wsSum.Cell(sRow, 3).Value = b.NoBkb;
                    wsSum.Cell(sRow, 4).Value = b.AsalGudang;
                    wsSum.Cell(sRow, 5).Value = b.BagianTujuan ?? "-";
                    wsSum.Cell(sRow, 6).Value = b.Penerima ?? "-";
                    wsSum.Cell(sRow, 7).Value = b.Referensi ?? "-";
                    wsSum.Cell(sRow, 8).Value = b.Details.Count;
                    wsSum.Cell(sRow, 9).Value = b.Details.Sum(x => x.QtyKeluar);
                    wsSum.Cell(sRow, 9).Style.NumberFormat.Format = "#,##0.##";
                    wsSum.Cell(sRow, 10).Value = b.Keperluan ?? "";
                    sRow++;
                }

                wsSum.Range(3, 1, Math.Max(3, sRow - 1), hSum.Length).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                wsSum.Range(3, 1, Math.Max(3, sRow - 1), hSum.Length).Style.Border.InsideBorder = XLBorderStyleValues.Hair;
                wsSum.Columns().AdjustToContents();

                wb.SaveAs(filePath);
            }

            if (openAfter)
            {
                try { Process.Start(new ProcessStartInfo { FileName = filePath, UseShellExecute = true }); } catch { }
            }
        }

        /// <summary>
        /// Export Rekap Barang Keluar (BKB) ke PDF Landscape siap cetak.
        /// </summary>
        public void ExportRekapBkbPdf(List<BkbHeaderModel> data, DateTime dari, DateTime sampai, string filterGudang, string filePath, bool openAfter = true)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(22);
                    page.DefaultTextStyle(x => x.FontSize(8.5f).FontFamily("Segoe UI"));

                    page.Header().Column(col =>
                    {
                        col.Item().Text($"PT. URASE PRIMA — LAPORAN REKAP BARANG KELUAR (BKB) [{filterGudang}]")
                            .Bold().FontSize(12).FontColor("#1A2B4C");
                        col.Item().Text($"Periode: {dari.ToString("dd MMMM yyyy", IdCulture)} s/d {sampai.ToString("dd MMMM yyyy", IdCulture)}   ·   Total: {data.Count} BKB")
                            .FontSize(8.5f).FontColor("#64748B");
                        col.Item().PaddingTop(6).LineHorizontal(1).LineColor("#1A2B4C");
                    });

                    page.Content().PaddingTop(10).Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(24);
                            cols.ConstantColumn(60);
                            cols.ConstantColumn(98);
                            cols.ConstantColumn(42);
                            cols.RelativeColumn(1.4f);
                            cols.RelativeColumn(1.3f);
                            cols.ConstantColumn(74);
                            cols.RelativeColumn(2.2f);
                            cols.ConstantColumn(66);
                        });

                        table.Header(h =>
                        {
                            foreach (var title in new[] { "No", "Tanggal", "No. BKB", "Gdg", "Bagian / Dept", "Penerima", "Kode", "Nama Barang", "Qty Keluar" })
                            {
                                h.Cell().Background("#1A2B4C").Padding(4).Text(title).Bold().FontColor(Colors.White).FontSize(8);
                            }
                        });

                        int no = 1;
                        foreach (var b in data)
                        {
                            foreach (var it in b.Details)
                            {
                                string bg = no % 2 == 0 ? "#F8FAFC" : "#FFFFFF";
                                AddCell(table.Cell(), no.ToString(), bg, true);
                                AddCell(table.Cell(), b.TanggalBkb.ToString("dd/MM/yyyy"), bg, true);
                                AddCell(table.Cell(), b.NoBkb, bg, false);
                                AddCell(table.Cell(), b.AsalGudang, bg, true);
                                AddCell(table.Cell(), b.BagianTujuan ?? "-", bg, false);
                                AddCell(table.Cell(), b.Penerima ?? "-", bg, false);
                                AddCell(table.Cell(), it.KodeBarang ?? "-", bg, false);
                                AddCell(table.Cell(), it.NamaBarang, bg, false);
                                AddCell(table.Cell(), $"{it.QtyKeluar:#,##0.##} {it.Satuan}", bg, true);
                                no++;
                            }
                        }
                    });

                    page.Footer().AlignRight().Text($"Dicetak {DateTime.Now:dd/MM/yyyy HH:mm} — Purchasing_UP").FontSize(7.5f).FontColor("#64748B");
                });
            }).GeneratePdf(filePath);

            if (openAfter)
            {
                try { Process.Start(new ProcessStartInfo { FileName = filePath, UseShellExecute = true }); } catch { }
            }
        }
    }
}
