using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PurchasingUP.Models;

namespace PurchasingUP.Services
{
    public static class DocumentPrintService
    {
        private static readonly CultureInfo IdCulture = new CultureInfo("id-ID");
        private static bool _licenseInitialized;

        private static void EnsureLicense()
        {
            if (_licenseInitialized) return;
            QuestPDF.Settings.License = LicenseType.Community;
            _licenseInitialized = true;
        }

        private static string ResolveBlackLogoPath()
        {
            string asmDir = Path.GetDirectoryName(typeof(DocumentPrintService).Assembly.Location) ?? AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(asmDir, "Assets", "logo_urase_black.png"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "logo_urase_black.png")
            };
            return candidates.FirstOrDefault(File.Exists);
        }

        private static string GetOutputPath(string prefix, string noDokumen)
        {
            string safeNo = (noDokumen ?? "DOC").Replace("/", "-").Replace("\\", "-").Replace(":", "-");
            string dir = Path.Combine(Path.GetTempPath(), "PurchasingUP_Prints");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, $"{prefix}_{safeNo}_{DateTime.Now:HHmmss}.pdf");
        }

        /// <summary>
        /// Mencetak Form Pengajuan Pembelian (PP) standar 12 baris PT. Urase Prima ke PDF & langsung membukanya.
        /// </summary>
        public static string CetakFormPp(PengajuanHeaderModel pp, bool openAfterGenerate = true)
        {
            if (pp == null) throw new ArgumentNullException(nameof(pp));
            EnsureLicense();

            string outPath = GetOutputPath("PP", pp.NoPengajuan);
            string logoPath = ResolveBlackLogoPath();

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(24);
                    page.DefaultTextStyle(x => x.FontSize(9).FontFamily("Segoe UI"));

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                if (!string.IsNullOrEmpty(logoPath))
                                    c.Item().Height(28).Image(logoPath);
                                else
                                    c.Item().Text("PT. URASE PRIMA").Bold().FontSize(13);

                                c.Item().PaddingTop(2).Text("FORM PENGAJUAN PEMBELIAN (PP)").Bold().FontSize(12).FontColor("#1A2B4C");
                            });

                            row.ConstantItem(220).Border(0.75f).BorderColor("#CBD5E1").Padding(6).Column(c =>
                            {
                                c.Item().Text($"No. PP     : {pp.NoPengajuan}").Bold();
                                c.Item().Text($"Tanggal    : {pp.TanggalPengajuan.ToString("dd MMMM yyyy", IdCulture)}");
                                c.Item().Text($"Gudang     : {pp.AsalGudang}   |   Prioritas: {pp.Prioritas}");
                                if (pp.TanggalDibutuhkan.HasValue)
                                    c.Item().Text($"Dibutuhkan : {pp.TanggalDibutuhkan.Value.ToString("dd/MM/yyyy", IdCulture)}");
                            });
                        });

                        col.Item().PaddingTop(8).LineHorizontal(1).LineColor("#1A2B4C");
                    });

                    page.Content().PaddingTop(10).Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Text($"Pemohon : {pp.DiajukanOleh ?? "-"}").SemiBold();
                            row.RelativeItem().AlignRight().Text($"Status : {pp.Status}").SemiBold();
                        });

                        col.Item().PaddingTop(8).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(26);   // No
                                columns.ConstantColumn(80);   // Kode
                                columns.RelativeColumn(3);    // Nama Barang
                                columns.RelativeColumn(2);    // Spesifikasi / Mesin
                                columns.ConstantColumn(68);   // Qty
                                columns.ConstantColumn(58);   // Stok
                                columns.RelativeColumn(1.8f); // Keterangan
                            });

                            table.Header(header =>
                            {
                                HeaderCell(header.Cell(), "No", true);
                                HeaderCell(header.Cell(), "Kode", false);
                                HeaderCell(header.Cell(), "Nama Barang", false);
                                HeaderCell(header.Cell(), "Spesifikasi / Mesin", false);
                                HeaderCell(header.Cell(), "Qty Diminta", true);
                                HeaderCell(header.Cell(), "Stok Kini", true);
                                HeaderCell(header.Cell(), "Keterangan", false);
                            });

                            int totalRows = Math.Max(12, pp.Details.Count);
                            for (int i = 0; i < totalRows; i++)
                            {
                                bool hasItem = i < pp.Details.Count;
                                var item = hasItem ? pp.Details[i] : null;

                                BodyCell(table.Cell(), hasItem ? (i + 1).ToString() : "", true);
                                BodyCell(table.Cell(), hasItem ? (item.KodeBarang ?? "-") : "", false);
                                BodyCell(table.Cell(), hasItem ? item.NamaBarang : "", false);

                                string spec = "";
                                if (hasItem)
                                {
                                    spec = string.Join(" / ", new[] { item.SpesifikasiTeknis, item.MesinAtauBagian }
                                        .Where(s => !string.IsNullOrWhiteSpace(s)));
                                }
                                BodyCell(table.Cell(), spec, false);

                                string qtyText = "";
                                if (hasItem)
                                {
                                    qtyText = item.KonversiKeDasar > 1m
                                        ? $"{item.QtyInput:#,##0.##} {item.SatuanInput}\n({item.QtyDiminta:#,##0.##} {item.SatuanDasar})"
                                        : $"{item.QtyDiminta:#,##0.##} {item.SatuanDasar}";
                                }
                                BodyCell(table.Cell(), qtyText, true);

                                string stokText = hasItem && item.StokSaatAjukan.HasValue
                                    ? $"{item.StokSaatAjukan.Value:#,##0.##}"
                                    : "";
                                BodyCell(table.Cell(), stokText, true);
                                BodyCell(table.Cell(), hasItem ? (item.Keterangan ?? "") : "", false);
                            }
                        });

                        if (!string.IsNullOrWhiteSpace(pp.Catatan))
                        {
                            col.Item().PaddingTop(8).Text($"Catatan: {pp.Catatan}").FontSize(8.5f).Italic();
                        }

                        // Blok tanda tangan
                        col.Item().PaddingTop(26).Row(row =>
                        {
                            SignatureBox(row.RelativeItem(), "Diajukan Oleh,", pp.DiajukanOleh ?? "( ...................... )");
                            SignatureBox(row.RelativeItem(), "Mengetahui (Kabag),", "( ...................... )");
                            SignatureBox(row.RelativeItem(), "Diterima Purchasing,", "( ...................... )");
                        });
                    });

                    page.Footer().AlignRight().Text($"Dicetak {DateTime.Now:dd/MM/yyyy HH:mm} — Purchasing_UP").FontSize(7.5f).FontColor("#64748B");
                });
            }).GeneratePdf(outPath);

            if (openAfterGenerate)
                OpenFile(outPath);

            return outPath;
        }

        /// <summary>
        /// Mencetak Dokumen Order Pembelian (OP/PO) PT. Urase Prima ke PDF & langsung membukanya.
        /// Kolom harga otomatis ditampilkan hanya bila ada harga > 0 (tetap rapi pada mode Qty saja).
        /// </summary>
        public static string CetakDokumenOp(OpHeaderModel op, bool openAfterGenerate = true)
        {
            if (op == null) throw new ArgumentNullException(nameof(op));
            EnsureLicense();

            string outPath = GetOutputPath("OP", op.NoOp);
            string logoPath = ResolveBlackLogoPath();
            bool showHarga = op.Details.Any(d => d.HargaSatuan > 0m);

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(24);
                    page.DefaultTextStyle(x => x.FontSize(9).FontFamily("Segoe UI"));

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                if (!string.IsNullOrEmpty(logoPath))
                                    c.Item().Height(28).Image(logoPath);
                                else
                                    c.Item().Text("PT. URASE PRIMA").Bold().FontSize(13);

                                c.Item().PaddingTop(2).Text("ORDER PEMBELIAN (PURCHASE ORDER)").Bold().FontSize(12).FontColor("#1A2B4C");
                            });

                            row.ConstantItem(235).Border(0.75f).BorderColor("#CBD5E1").Padding(6).Column(c =>
                            {
                                c.Item().Text($"No. OP      : {op.NoOp}").Bold();
                                if (!string.IsNullOrWhiteSpace(op.NoAntrian))
                                    c.Item().Text($"No. Antrian : {op.NoAntrian}").SemiBold();
                                c.Item().Text($"Tanggal     : {op.TanggalOp.ToString("dd MMMM yyyy", IdCulture)}");
                                if (op.EstimasiDatang.HasValue)
                                    c.Item().Text($"Est. Datang : {op.EstimasiDatang.Value.ToString("dd/MM/yyyy", IdCulture)}");
                            });
                        });

                        col.Item().PaddingTop(8).LineHorizontal(1).LineColor("#1A2B4C");
                    });

                    page.Content().PaddingTop(10).Column(col =>
                    {
                        // Info Supplier
                        col.Item().Border(0.5f).BorderColor("#E2E8F0").Background("#F8FAFC").Padding(8).Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("KEPADA SUPPLIER").FontSize(7.5f).Bold().FontColor("#64748B");
                                c.Item().Text(op.NamaSupplier).Bold().FontSize(10.5f).FontColor("#1E293B");
                            });
                            row.ConstantItem(180).Column(c =>
                            {
                                c.Item().Text($"Gudang : {op.AsalGudang}");
                                c.Item().Text($"Termin : {op.Termin ?? "C.O.D"}   |   Kurs: {op.MataUang}");
                            });
                        });

                        // Tabel Item OP
                        col.Item().PaddingTop(10).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(24);   // No
                                columns.ConstantColumn(44);   // Gdg
                                columns.ConstantColumn(78);   // Kode
                                columns.RelativeColumn(3);    // Nama
                                columns.ConstantColumn(76);   // Qty Order
                                if (showHarga)
                                {
                                    columns.ConstantColumn(74); // Harga
                                    columns.ConstantColumn(82); // Subtotal
                                }
                                columns.RelativeColumn(1.5f); // Ket
                            });

                            table.Header(header =>
                            {
                                HeaderCell(header.Cell(), "No", true);
                                HeaderCell(header.Cell(), "Gdg", true);
                                HeaderCell(header.Cell(), "Kode", false);
                                HeaderCell(header.Cell(), "Nama Barang", false);
                                HeaderCell(header.Cell(), "Qty Order", true);
                                if (showHarga)
                                {
                                    HeaderCell(header.Cell(), "Harga", true);
                                    HeaderCell(header.Cell(), "Subtotal", true);
                                }
                                HeaderCell(header.Cell(), "Keterangan", false);
                            });

                            decimal grandTotal = 0m;
                            for (int i = 0; i < op.Details.Count; i++)
                            {
                                var item = op.Details[i];
                                decimal sub = item.QtyOrderDasar * item.HargaSatuan * (1m - (item.DiskonPersen / 100m));
                                grandTotal += sub;

                                BodyCell(table.Cell(), (i + 1).ToString(), true);
                                BodyCell(table.Cell(), item.AsalGudang, true);
                                BodyCell(table.Cell(), item.KodeBarang ?? "-", false);
                                BodyCell(table.Cell(), item.NamaBarang, false);

                                string qtyText = item.KonversiKeDasar > 1m
                                    ? $"{item.QtyOrderInput:#,##0.##} {item.SatuanInput}\n({item.QtyOrderDasar:#,##0.##} {item.SatuanDasar})"
                                    : $"{item.QtyOrderDasar:#,##0.##} {item.SatuanDasar}";
                                BodyCell(table.Cell(), qtyText, true);

                                if (showHarga)
                                {
                                    BodyCell(table.Cell(), item.HargaSatuan.ToString("#,##0.##", IdCulture), true);
                                    BodyCell(table.Cell(), sub.ToString("#,##0.##", IdCulture), true);
                                }

                                string ket = item.Keterangan ?? "";
                                if (!string.IsNullOrWhiteSpace(item.NoPengajuanRef) && item.NoPengajuanRef != "-")
                                    ket = string.IsNullOrWhiteSpace(ket) ? $"PP: {item.NoPengajuanRef}" : $"{ket} (PP: {item.NoPengajuanRef})";
                                BodyCell(table.Cell(), ket, false);
                            }

                            if (showHarga)
                            {
                                table.Cell().ColumnSpan(6).Border(0.5f).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(5)
                                    .AlignRight().Text($"TOTAL ({op.MataUang})").Bold();
                                table.Cell().Border(0.5f).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(5)
                                    .AlignRight().Text(grandTotal.ToString("#,##0.##", IdCulture)).Bold();
                                table.Cell().Border(0.5f).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(5).Text("");
                            }
                        });

                        if (!string.IsNullOrWhiteSpace(op.Keterangan))
                        {
                            col.Item().PaddingTop(8).Text($"Catatan: {op.Keterangan}").FontSize(8.5f).Italic();
                        }

                        col.Item().PaddingTop(28).Row(row =>
                        {
                            SignatureBox(row.RelativeItem(), "Dibuat Oleh (Purchasing),", op.DibuatOleh ?? "( ...................... )");
                            SignatureBox(row.RelativeItem(), "Disetujui Oleh,", "( ...................... )");
                            SignatureBox(row.RelativeItem(), "Konfirmasi Supplier,", "( ...................... )");
                        });
                    });

                    page.Footer().AlignRight().Text($"Dicetak {DateTime.Now:dd/MM/yyyy HH:mm} — Purchasing_UP").FontSize(7.5f).FontColor("#64748B");
                });
            }).GeneratePdf(outPath);

            if (openAfterGenerate)
                OpenFile(outPath);

            return outPath;
        }

        private static void HeaderCell(IContainer cell, string text, bool center)
        {
            var c = cell.Background("#1A2B4C").Border(0.5f).BorderColor("#1A2B4C").PaddingVertical(5).PaddingHorizontal(4);
            if (center) c.AlignCenter().Text(text).Bold().FontColor(Colors.White).FontSize(8.5f);
            else c.Text(text).Bold().FontColor(Colors.White).FontSize(8.5f);
        }

        private static void BodyCell(IContainer cell, string text, bool center)
        {
            var c = cell.Border(0.5f).BorderColor("#CBD5E1").PaddingVertical(4).PaddingHorizontal(4).MinHeight(18);
            if (center) c.AlignCenter().Text(text ?? "").FontSize(8.5f);
            else c.Text(text ?? "").FontSize(8.5f);
        }

        private static void SignatureBox(IContainer container, string title, string name)
        {
            container.Column(c =>
            {
                c.Item().AlignCenter().Text(title).FontSize(8.5f);
                c.Item().Height(46);
                c.Item().AlignCenter().Text(name).SemiBold().FontSize(8.5f);
            });
        }

        private static void OpenFile(string filePath)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                });
            }
            catch
            {
                // Abaikan bila OS tidak memiliki PDF viewer default
            }
        }
    }
}
