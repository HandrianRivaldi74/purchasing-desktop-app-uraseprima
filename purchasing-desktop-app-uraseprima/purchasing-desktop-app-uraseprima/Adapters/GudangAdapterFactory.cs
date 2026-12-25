using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using PurchasingUP.Core;
using PurchasingUP.Models;
using PurchasingUP.Repositories;

namespace PurchasingUP.Adapters
{
    public static class GudangAdapterFactory
    {
        private static readonly GudangConfigRepository ConfigRepo = new GudangConfigRepository();

        public static IGudangStockAdapter Create(GudangConfigModel cfg)
        {
            if (cfg == null) throw new ArgumentNullException(nameof(cfg));

            switch ((cfg.AdapterKey ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "GUDANG_OBAT":
                    return new GudangObatAdapter(cfg);

                case "GUDANG_ENG":
                    return new GudangEngineeringAdapter(cfg);

                case "GUDANG_WH":
                default:
                    return new GudangWarehouseAdapter(cfg);
            }
        }

        public static IGudangStockAdapter GetAdapter(string kodeGudang)
        {
            if (string.IsNullOrWhiteSpace(kodeGudang))
                throw new ArgumentException("Kode gudang wajib diisi.", nameof(kodeGudang));

            var cfg = ConfigRepo.GetByKode(kodeGudang.Trim().ToUpperInvariant());
            if (cfg == null)
                throw new InvalidOperationException($"Konfigurasi gudang '{kodeGudang}' tidak ditemukan.");

            return Create(cfg);
        }

        public static List<IGudangStockAdapter> GetActiveAdapters(bool respectUserAccess = true)
        {
            var all = ConfigRepo.GetAll()
                .Where(g => g.Aktif)
                .Where(g => !respectUserAccess || UserSession.HasGudangAccess(g.KodeGudang))
                .ToList();

            return all.Select(Create).ToList();
        }

        /// <summary>
        /// Menggabungkan hasil pencarian katalog master barang dari 1 atau semua gudang aktif.
        /// </summary>
        public static DataTable CariKatalogGabungan(
            string filterGudang = "SEMUA",
            string keyword = "",
            bool hanyaStokKritis = false,
            int limitPerGudang = 400,
            List<string> warnings = null)
        {
            DataTable merged = null;

            var adapters = string.Equals(filterGudang, "SEMUA", StringComparison.OrdinalIgnoreCase)
                ? GetActiveAdapters(respectUserAccess: true)
                : new List<IGudangStockAdapter> { GetAdapter(filterGudang) };

            foreach (var adapter in adapters)
            {
                try
                {
                    var dt = adapter.CariMasterBarang(keyword, hanyaStokKritis, limitPerGudang);
                    if (merged == null)
                    {
                        merged = dt.Clone();
                    }
                    foreach (DataRow row in dt.Rows)
                    {
                        merged.ImportRow(row);
                    }
                }
                catch (Exception ex)
                {
                    warnings?.Add($"{adapter.KodeGudang}: {ex.Message}");
                }
            }

            return merged ?? CreateEmptyCatalogSchema();
        }

        private static DataTable CreateEmptyCatalogSchema()
        {
            var dt = new DataTable();
            dt.Columns.Add("kode_gudang", typeof(string));
            dt.Columns.Add("id_barang_gudang", typeof(int));
            dt.Columns.Add("kode_barang", typeof(string));
            dt.Columns.Add("nama_barang", typeof(string));
            dt.Columns.Add("satuan_dasar", typeof(string));
            dt.Columns.Add("kode_satuan_id", typeof(int));
            dt.Columns.Add("satuan_kemasan", typeof(string));
            dt.Columns.Add("qty_per_kemasan", typeof(decimal));
            dt.Columns.Add("stok_saat_ini", typeof(decimal));
            dt.Columns.Add("min_stock", typeof(decimal));
            dt.Columns.Add("kode_rak", typeof(string));
            dt.Columns.Add("barcode", typeof(string));
            dt.Columns.Add("grup_kategori", typeof(string));
            dt.Columns.Add("mesin_bagian", typeof(string));
            dt.Columns.Add("status_stok", typeof(string));
            return dt;
        }
    }
}
