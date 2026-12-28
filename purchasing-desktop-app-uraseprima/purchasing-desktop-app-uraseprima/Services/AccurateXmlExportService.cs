using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using MySql.Data.MySqlClient;
using PurchasingUP.Core;
using PurchasingUP.Models;
using PurchasingUP.Repositories;

namespace PurchasingUP.Services
{
    public class AccurateExportResult
    {
        public string FilePath { get; set; }
        public int TotalBtb { get; set; }
        public int TotalItemLines { get; set; }
        public List<string> Warnings { get; set; } = new List<string>();
    }

    /// <summary>
    /// Generator Export XML ACCURATE Enterprise 4.2 (NMEXML -> TRANSACTIONS -> PURCHASEINVOICE)
    /// terverifikasi kompatibel dengan URASE PRIMA START JAN15.GDB dan multi-gudang (OBAT / ENG / WH).
    /// </summary>
    public class AccurateXmlExportService
    {
        private readonly GudangConfigRepository _gudangRepo = new GudangConfigRepository();
        private readonly BtbRepository _btbRepo = new BtbRepository();
        private readonly BkbRepository _bkbRepo = new BkbRepository();

        /// <summary>
        /// Mengambil daftar BTB khusus untuk 1 gudang (wajib 1 file XML = 1 file .GDB),
        /// lengkap dengan status anti-dobel export baik untuk BTB Purchasing maupun BTB aplikasi gudang.
        /// </summary>
        public DataTable GetBtbSiapExport(
            string kodeGudang,
            DateTime dari,
            DateTime sampai,
            bool hanyaBelumExport,
            string keyword = "")
        {
            var dt = _btbRepo.GetDaftarBtbTerpadu(dari, sampai, kodeGudang, "SEMUA", keyword);

            // Ambil daftar no_btb yang sudah pernah di-export via audit log (menangkap BTB dari APP OBAT / APP ENG)
            var exportedViaLog = GetExportedNosFromAuditLog(kodeGudang);

            if (!dt.Columns.Contains("sudah_export"))
                dt.Columns.Add("sudah_export", typeof(bool));
            if (!dt.Columns.Contains("pilih"))
                dt.Columns.Add("pilih", typeof(bool));

            var rowsToRemove = new List<DataRow>();
            foreach (DataRow r in dt.Rows)
            {
                string noBtb = r["no_btb"]?.ToString() ?? string.Empty;
                string expStr = r["exported_str"]?.ToString() ?? "-";
                bool sudah = (!string.IsNullOrWhiteSpace(expStr) && expStr != "-" && expStr != "BELUM")
                             || exportedViaLog.Contains(noBtb);

                if (sudah && (expStr == "-" || expStr == "BELUM"))
                    r["exported_str"] = "SUDAH";

                r["sudah_export"] = sudah;
                r["pilih"] = !sudah;

                if (hanyaBelumExport && sudah)
                    rowsToRemove.Add(r);
            }

            foreach (var rem in rowsToRemove)
                dt.Rows.Remove(rem);

            return dt;
        }

        /// <summary>
        /// Mengekspor daftar BTB milik 1 gudang ke file XML ACCURATE 4.2 dan menandai status export (anti-dobel).
        /// </summary>
        public AccurateExportResult ExportBtbListToXml(
            string kodeGudang,
            List<BtbHeaderModel> btbList,
            string filePath,
            string overrideVendorId = null)
        {
            if (btbList == null || btbList.Count == 0)
                throw new InvalidOperationException("Pilih minimal 1 BTB untuk di-export.");

            var cfg = _gudangRepo.GetByKode(kodeGudang);
            if (cfg == null)
                throw new InvalidOperationException($"Konfigurasi gudang '{kodeGudang}' tidak ditemukan.");

            if (string.IsNullOrWhiteSpace(cfg.AccurateBranchCode))
                throw new InvalidOperationException(
                    $"BranchCode ACCURATE untuk gudang {kodeGudang} belum diisi. Lengkapi terlebih dahulu di menu Gudang.");

            string whId = string.IsNullOrWhiteSpace(cfg.AccurateWarehouseId) ? kodeGudang : cfg.AccurateWarehouseId.Trim();
            string apAccount = string.IsNullOrWhiteSpace(cfg.AccurateApAccount) ? "210102" : cfg.AccurateApAccount.Trim();
            string termsId = string.IsNullOrWhiteSpace(cfg.AccurateTermsId) ? "C.O.D" : cfg.AccurateTermsId.Trim();
            string defaultVendor = !string.IsNullOrWhiteSpace(overrideVendorId)
                ? overrideVendorId.Trim()
                : (cfg.AccurateDefaultVend ?? string.Empty).Trim();

            var supplierVendorMap = LoadSupplierVendorMap(kodeGudang);
            var result = new AccurateExportResult { FilePath = filePath };

            var transactionsEl = new XElement("TRANSACTIONS",
                new XAttribute("OnError", "CONTINUE"));

            int reqId = 1;
            int transIdBase = 29500;

            foreach (var btb in btbList)
            {
                if (btb.Details == null || btb.Details.Count == 0)
                {
                    result.Warnings.Add($"BTB {btb.NoBtb} dilewati karena tidak memiliki rincian item.");
                    continue;
                }

                string vendId = ResolveVendorId(btb, supplierVendorMap, defaultVendor);
                if (string.IsNullOrWhiteSpace(vendId))
                {
                    throw new InvalidOperationException(
                        $"VendorID ACCURATE untuk supplier '{btb.NamaSupplier}' pada gudang {kodeGudang} belum diatur " +
                        "dan Default VendorID gudang kosong. Silakan isi di menu Supplier atau Gudang.");
                }

                string tglIso = btb.TanggalBtb.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                string invoiceNo = string.IsNullOrWhiteSpace(btb.NoSuratJalan) || btb.NoSuratJalan == "-"
                    ? btb.NoBtb
                    : btb.NoSuratJalan.Trim();
                string noOpClean = string.IsNullOrWhiteSpace(btb.NoOp) || btb.NoOp == "-" ? "" : btb.NoOp.Trim();
                string deskripsi = string.IsNullOrWhiteSpace(btb.Keterangan)
                    ? $"BTB {btb.NoBtb} - {btb.NamaSupplier}".Trim(' ', '-')
                    : btb.Keterangan.Trim();

                var transEl = new XElement("PURCHASEINVOICE",
                    new XAttribute("operation", "Add"),
                    new XAttribute("REQUESTID", reqId.ToString(CultureInfo.InvariantCulture)));

                transEl.Add(new XElement("TRANSACTIONID", (transIdBase + reqId).ToString(CultureInfo.InvariantCulture)));

                int keyId = 1;
                decimal invoiceAmount = 0m;

                foreach (var item in btb.Details)
                {
                    decimal qty = item.QtyMasukDasar;
                    decimal harga = item.HargaSatuan > 0m ? item.HargaSatuan : 0m;
                    invoiceAmount += qty * harga;

                    var lineEl = new XElement("ITEMLINE",
                        new XAttribute("operation", "Add"),
                        new XElement("KeyID", keyId.ToString(CultureInfo.InvariantCulture)),
                        new XElement("ITEMNO", (item.KodeBarang ?? "").Trim()),
                        new XElement("QUANTITY", qty.ToString("0.####", CultureInfo.InvariantCulture)),
                        new XElement("ITEMUNIT", (item.SatuanDasar ?? "").Trim()),
                        new XElement("UNITRATIO", "1"),
                        new XElement("ITEMRESERVED1"),
                        new XElement("ITEMRESERVED2"),
                        new XElement("ITEMRESERVED3"),
                        new XElement("ITEMRESERVED4"),
                        new XElement("ITEMRESERVED5"),
                        new XElement("ITEMRESERVED6"),
                        new XElement("ITEMRESERVED7"),
                        new XElement("ITEMRESERVED8"),
                        new XElement("ITEMRESERVED9"),
                        new XElement("ITEMRESERVED10"),
                        new XElement("ITEMOVDESC", (item.NamaBarang ?? "").Trim()),
                        harga > 0m
                            ? new XElement("UNITPRICE", harga.ToString("0.##", CultureInfo.InvariantCulture))
                            : new XElement("UNITPRICE"),
                        new XElement("ITEMDISCPC"),
                        new XElement("TAXCODES"),
                        new XElement("POSEQ"),
                        new XElement("BRUTOUNITPRICE", harga.ToString("0.##", CultureInfo.InvariantCulture)),
                        new XElement("WAREHOUSEID", whId),
                        new XElement("QTYCONTROL", "0")
                    );

                    transEl.Add(lineEl);
                    keyId++;
                    result.TotalItemLines++;
                }

                transEl.Add(
                    new XElement("INVOICENO", invoiceNo),
                    new XElement("INVOICEDATE", tglIso),
                    new XElement("TAX1CODE"),
                    new XElement("TAX2CODE"),
                    new XElement("TAX1RATE", "0"),
                    new XElement("TAX2RATE", "0"),
                    new XElement("RATE", "1"),
                    new XElement("INCLUSIVETAX", "0"),
                    new XElement("INVOICEISTAXABLE", "0"),
                    new XElement("CASHDISCOUNT", "0"),
                    new XElement("CASHDISCPC"),
                    new XElement("INVOICEAMOUNT", invoiceAmount.ToString("0.##", CultureInfo.InvariantCulture)),
                    new XElement("TERMSID", termsId),
                    new XElement("FOB"),
                    new XElement("PURCHASEORDERNO", noOpClean),
                    new XElement("WAREHOUSEID", whId),
                    new XElement("DESCRIPTION", deskripsi),
                    new XElement("SHIPDATE", tglIso),
                    new XElement("POSTED", "1"),
                    new XElement("FISCALRATE", "1"),
                    new XElement("INVFROMPR"),
                    new XElement("TAXDATE", tglIso),
                    new XElement("VENDORID", vendId),
                    new XElement("SEQUENCENO", btb.NoBtb ?? ""),
                    new XElement("APACCOUNT", apAccount),
                    new XElement("SHIPVENDID"),
                    new XElement("INVTAXNO2", invoiceNo),
                    new XElement("INVTAXNO1"),
                    new XElement("SSPDATE", tglIso),
                    new XElement("EXPENSESOFBILLID"),
                    new XElement("EXPENSESJOURNALDATETYPE", "0"),
                    new XElement("LOCKED_BY"),
                    new XElement("LOCKED_TIME")
                );

                transactionsEl.Add(transEl);
                reqId++;
                result.TotalBtb++;
            }

            if (result.TotalBtb == 0)
                throw new InvalidOperationException("Tidak ada BTB valid yang dapat di-export.");

            var doc = new XDocument(
                new XDeclaration("1.0", null, null),
                new XElement("NMEXML",
                    new XAttribute("EximID", "5"),
                    new XAttribute("BranchCode", cfg.AccurateBranchCode.Trim()),
                    new XAttribute("ACCOUNTANTCOPYID", ""),
                    transactionsEl
                )
            );

            // UTF-8 tanpa BOM sesuai syarat import ACCURATE Enterprise 4.2
            using (var writer = new StreamWriter(filePath, false, new UTF8Encoding(false)))
            {
                doc.Save(writer);
            }

            // Tandai anti-dobel di pur_btb dan pur_audit_log
            MarkAsExported(kodeGudang, btbList, Path.GetFileName(filePath));

            return result;
        }

        private void MarkAsExported(string kodeGudang, List<BtbHeaderModel> btbList, string fileName)
        {
            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var btb in btbList)
                        {
                            if (btb.Details == null || btb.Details.Count == 0) continue;

                            // Update pur_btb bila sumber dari Purchasing
                            DbHelper.Execute(conn, tx,
                                "UPDATE pur_btb SET exported_accurate_at = NOW() WHERE no_btb = @no;",
                                new MySqlParameter("@no", btb.NoBtb));

                            // Catat ke pur_audit_log (juga berfungsi sebagai penanda anti-dobel untuk BTB APP OBAT / APP ENG)
                            AuditService.Log("EXPORT_XML_ACCURATE", kodeGudang, btb.NoBtb,
                                $"Export XML ACCURATE ({fileName}) sumber {btb.Sumber}", conn, tx);
                        }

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

        private static HashSet<string> GetExportedNosFromAuditLog(string kodeGudang)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var dt = DbHelper.Query(@"
                    SELECT DISTINCT no_dokumen
                    FROM pur_audit_log
                    WHERE aksi = 'EXPORT_XML_ACCURATE'
                      AND asal_gudang = @gdg
                      AND no_dokumen IS NOT NULL;",
                    new MySqlParameter("@gdg", kodeGudang.Trim().ToUpperInvariant()));

                foreach (DataRow r in dt.Rows)
                {
                    var no = r["no_dokumen"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(no)) set.Add(no.Trim());
                }
            }
            catch { }
            return set;
        }

        private static Dictionary<string, string> LoadSupplierVendorMap(string kodeGudang)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var dt = DbHelper.Query(@"
                    SELECT s.id_supplier, s.nama_supplier, m.accurate_vendor_id
                    FROM pur_supplier_accurate_map m
                    INNER JOIN pur_supplier s ON s.id_supplier = m.id_supplier
                    WHERE m.kode_gudang = @gdg;",
                    new MySqlParameter("@gdg", kodeGudang.Trim().ToUpperInvariant()));

                foreach (DataRow r in dt.Rows)
                {
                    string vend = r["accurate_vendor_id"]?.ToString().Trim();
                    if (string.IsNullOrWhiteSpace(vend)) continue;

                    string idKey = "ID:" + r["id_supplier"];
                    string nameKey = "NAME:" + (r["nama_supplier"]?.ToString().Trim() ?? "");

                    map[idKey] = vend;
                    if (!string.IsNullOrWhiteSpace(r["nama_supplier"]?.ToString()))
                        map[nameKey] = vend;
                }
            }
            catch { }
            return map;
        }

        private static string ResolveVendorId(BtbHeaderModel btb, Dictionary<string, string> map, string defaultVendor)
        {
            if (btb.IdSupplier.HasValue && map.TryGetValue("ID:" + btb.IdSupplier.Value, out string byId))
                return byId;

            if (!string.IsNullOrWhiteSpace(btb.NamaSupplier) && map.TryGetValue("NAME:" + btb.NamaSupplier.Trim(), out string byName))
                return byName;

            return defaultVendor;
        }

        // ==================== EXPORT XML ACCURATE 4.2 — BKB (DELIVERYORDER) ====================

        /// <summary>
        /// Mengambil daftar BKB khusus untuk 1 gudang beserta status anti-dobel export ke ACCURATE.
        /// </summary>
        public DataTable GetBkbSiapExport(
            string kodeGudang,
            DateTime dari,
            DateTime sampai,
            bool hanyaBelumExport,
            string keyword = "")
        {
            var dt = _bkbRepo.GetDaftarBkbTerpadu(dari, sampai, kodeGudang, keyword);

            if (!dt.Columns.Contains("sudah_export"))
                dt.Columns.Add("sudah_export", typeof(bool));
            if (!dt.Columns.Contains("pilih"))
                dt.Columns.Add("pilih", typeof(bool));

            var rowsToRemove = new List<DataRow>();
            foreach (DataRow r in dt.Rows)
            {
                string expStr = r["exported_str"]?.ToString() ?? "BELUM";
                bool sudah = string.Equals(expStr, "SUDAH", StringComparison.OrdinalIgnoreCase);

                r["sudah_export"] = sudah;
                r["pilih"] = !sudah;

                if (hanyaBelumExport && sudah)
                    rowsToRemove.Add(r);
            }

            foreach (var rem in rowsToRemove)
                dt.Rows.Remove(rem);

            return dt;
        }

        /// <summary>
        /// Mengekspor daftar BKB milik 1 gudang ke file XML ACCURATE Enterprise 4.2
        /// (NMEXML EximID=1 -> TRANSACTIONS -> DELIVERYORDER) dan menandai anti-dobel di pur_audit_log.
        /// </summary>
        public AccurateExportResult ExportBkbListToXml(
            string kodeGudang,
            List<BkbHeaderModel> bkbList,
            string filePath,
            string customerId = "1000")
        {
            if (bkbList == null || bkbList.Count == 0)
                throw new InvalidOperationException("Pilih minimal 1 BKB untuk di-export.");

            var cfg = _gudangRepo.GetByKode(kodeGudang);
            if (cfg == null)
                throw new InvalidOperationException($"Konfigurasi gudang '{kodeGudang}' tidak ditemukan.");

            if (string.IsNullOrWhiteSpace(cfg.AccurateBranchCode))
                throw new InvalidOperationException(
                    $"BranchCode ACCURATE untuk gudang {kodeGudang} belum diisi. Lengkapi terlebih dahulu di menu Gudang.");

            string whId = string.IsNullOrWhiteSpace(cfg.AccurateWarehouseId) ? kodeGudang : cfg.AccurateWarehouseId.Trim();
            string custId = string.IsNullOrWhiteSpace(customerId) ? "1000" : customerId.Trim();

            var result = new AccurateExportResult { FilePath = filePath };
            var transactionsEl = new XElement("TRANSACTIONS",
                new XAttribute("OnError", "CONTINUE"));

            int reqId = 1;
            int transIdBase = 19500;

            foreach (var bkb in bkbList)
            {
                if (bkb.Details == null || bkb.Details.Count == 0)
                {
                    result.Warnings.Add($"BKB {bkb.NoBkb} dilewati karena tidak memiliki rincian item.");
                    continue;
                }

                string bagian = string.IsNullOrWhiteSpace(bkb.BagianTujuan) || bkb.BagianTujuan == "-"
                    ? "Pelanggan umum"
                    : bkb.BagianTujuan.Trim();
                string deskripsi = !string.IsNullOrWhiteSpace(bkb.Keperluan)
                    ? bkb.Keperluan.Trim()
                    : $"BKB Gudang {kodeGudang} - {bagian}";
                string tglIso = bkb.TanggalBkb.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                var transEl = new XElement("DELIVERYORDER",
                    new XAttribute("operation", "Add"),
                    new XAttribute("REQUESTID", reqId.ToString(CultureInfo.InvariantCulture)));

                transEl.Add(new XElement("TRANSACTIONID", (transIdBase + reqId).ToString(CultureInfo.InvariantCulture)));

                int keyId = 1;
                foreach (var item in bkb.Details)
                {
                    var lineEl = new XElement("ITEMLINE",
                        new XAttribute("operation", "Add"),
                        new XElement("KeyID", keyId.ToString(CultureInfo.InvariantCulture)),
                        new XElement("ITEMNO", (item.KodeBarang ?? "").Trim()),
                        new XElement("QUANTITY", item.QtyKeluar.ToString("0.####", CultureInfo.InvariantCulture)),
                        new XElement("ITEMUNIT", (item.Satuan ?? "").Trim()),
                        new XElement("UNITRATIO", "1"),
                        new XElement("ITEMRESERVED1"),
                        new XElement("ITEMRESERVED2"),
                        new XElement("ITEMRESERVED3"),
                        new XElement("ITEMRESERVED4"),
                        new XElement("ITEMRESERVED5"),
                        new XElement("ITEMRESERVED6"),
                        new XElement("ITEMRESERVED7"),
                        new XElement("ITEMRESERVED8"),
                        new XElement("ITEMRESERVED9"),
                        new XElement("ITEMRESERVED10"),
                        new XElement("ITEMOVDESC", (item.NamaBarang ?? "").Trim()),
                        new XElement("UNITPRICE", "0"),
                        new XElement("ITEMDISCPC"),
                        new XElement("TAXCODES"),
                        new XElement("SOSEQ"),
                        new XElement("BRUTOUNITPRICE", "0"),
                        new XElement("WAREHOUSEID", whId),
                        new XElement("QTYCONTROL", "0"),
                        new XElement("DOSEQ"),
                        new XElement("DOID")
                    );
                    transEl.Add(lineEl);
                    keyId++;
                    result.TotalItemLines++;
                }

                transEl.Add(
                    new XElement("INVOICENO", bkb.NoBkb ?? ""),
                    new XElement("INVOICEDATE", tglIso),
                    new XElement("INVOICEAMOUNT", "0"),
                    new XElement("PURCHASEORDERNO"),
                    new XElement("WAREHOUSEID", whId),
                    new XElement("DESCRIPTION", deskripsi),
                    new XElement("SHIPDATE", tglIso),
                    new XElement("DELIVERYORDER", ""),
                    new XElement("CUSTOMERID", custId),
                    new XElement("SHIPTO1", bagian),
                    new XElement("SHIPTO2", string.IsNullOrWhiteSpace(bkb.Penerima) || bkb.Penerima == "-" ? "" : bkb.Penerima.Trim()),
                    new XElement("SHIPTO3"),
                    new XElement("SHIPTO4"),
                    new XElement("SHIPTO5"),
                    new XElement("CURRENCYNAME", "IDR")
                );

                transactionsEl.Add(transEl);
                reqId++;
                result.TotalBtb++;
            }

            if (result.TotalBtb == 0)
                throw new InvalidOperationException("Tidak ada BKB valid yang dapat di-export.");

            var doc = new XDocument(
                new XDeclaration("1.0", null, null),
                new XElement("NMEXML",
                    new XAttribute("EximID", "1"),
                    new XAttribute("BranchCode", cfg.AccurateBranchCode.Trim()),
                    new XAttribute("ACCOUNTANTCOPYID", ""),
                    transactionsEl
                )
            );

            using (var writer = new StreamWriter(filePath, false, new UTF8Encoding(false)))
            {
                doc.Save(writer);
            }

            MarkBkbAsExported(kodeGudang, bkbList, Path.GetFileName(filePath));
            return result;
        }

        private void MarkBkbAsExported(string kodeGudang, List<BkbHeaderModel> bkbList, string fileName)
        {
            using (var conn = DbHelper.CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var bkb in bkbList)
                        {
                            if (bkb.Details == null || bkb.Details.Count == 0) continue;
                            AuditService.Log("EXPORT_XML_BKB_ACCURATE", kodeGudang, bkb.NoBkb,
                                $"Export XML BKB ACCURATE ({fileName}) sumber {bkb.Sumber}", conn, tx);
                        }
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
