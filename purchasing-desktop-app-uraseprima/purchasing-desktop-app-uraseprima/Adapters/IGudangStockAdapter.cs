using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using PurchasingUP.Models;

namespace PurchasingUP.Adapters
{
    public class BarangKatalogDto
    {
        public string KodeGudang { get; set; }
        public int? IdBarangGudang { get; set; }
        public string KodeBarang { get; set; }
        public string NamaBarang { get; set; }
        public string SatuanDasar { get; set; }
        public int? KodeSatuanId { get; set; }
        public string SatuanKemasan { get; set; }
        public decimal QtyPerKemasan { get; set; } = 1m;
        public decimal StokSaatIni { get; set; }
        public decimal MinStock { get; set; }
        public string KodeRak { get; set; }
        public string Barcode { get; set; }
        public string GrupAtauKategori { get; set; }
        public string MesinAtauBagian { get; set; }
        public string Keterangan { get; set; }
    }

    public class BtbSyncHeaderDto
    {
        public string NoBtb { get; set; }
        public string AsalGudang { get; set; }
        public DateTime TanggalBtb { get; set; }
        public string NoPengajuan { get; set; }
        public string NoOp { get; set; }
        public string NoSuratJalan { get; set; }
        public string NamaSupplier { get; set; }
        public string GudangTujuanLabel { get; set; }
        public string GrupBarang { get; set; }
        public string DiterimaOleh { get; set; }
        public string Keterangan { get; set; }
        public List<BtbSyncItemDto> Items { get; set; } = new List<BtbSyncItemDto>();
    }

    public class BtbSyncItemDto
    {
        public int? IdPengajuanDetailLokal { get; set; }
        public int? IdBarangGudang { get; set; }
        public string KodeBarang { get; set; }
        public string NamaBarang { get; set; }
        public string KodeRakTujuan { get; set; }
        public decimal QtyInput { get; set; }
        public string SatuanInput { get; set; }
        public decimal KonversiKeDasar { get; set; } = 1m;
        public decimal QtyMasukDasar { get; set; }
        public string SatuanDasar { get; set; }
        public int? KodeSatuanId { get; set; }
        public string Keterangan { get; set; }
    }

    /// <summary>
    /// Kontrak tunggal integrasi stok lintas gudang (OBAT, ENG, WH).
    /// Mengisolasi perbedaan struktur tabel di masing-masing gudang dari logika inti Purchasing.
    /// </summary>
    public interface IGudangStockAdapter
    {
        string KodeGudang { get; }
        string AdapterKey { get; }
        GudangConfigModel Config { get; }

        /// <summary>
        /// Mengambil katalog master barang gudang dalam skema kolom terstandarisasi.
        /// </summary>
        DataTable CariMasterBarang(string keyword = "", bool hanyaStokKritis = false, int limit = 500);

        /// <summary>
        /// Mencari 1 item barang berdasarkan kode barang atau barcode (mendukung scan barcode).
        /// </summary>
        BarangKatalogDto CariByKodeAtauBarcode(string kodeAtauBarcode);

        /// <summary>
        /// Mengambil daftar pengajuan pembelian (PP) lokal gudang pada fase transisi.
        /// </summary>
        DataTable AmbilPengajuanPendingLokal();

        /// <summary>
        /// Mengambil daftar BTB yang tersimpan di database lokal gudang (termasuk yang diinput dari aplikasi gudang).
        /// </summary>
        DataTable AmbilDaftarBtbLokal(DateTime dari, DateTime sampai, string keyword = "");

        /// <summary>
        /// Mengambil rincian item BTB dari database lokal gudang berdasarkan no_btb.
        /// </summary>
        DataTable AmbilDetailBtbLokal(string noBtb);

        /// <summary>
        /// Mengambil daftar BKB (Bukti Keluar Barang) dari database lokal gudang.
        /// </summary>
        DataTable AmbilDaftarBkbLokal(DateTime dari, DateTime sampai, string keyword = "");

        /// <summary>
        /// Mengambil rincian item BKB dari database lokal gudang berdasarkan no_bkb.
        /// </summary>
        DataTable AmbilDetailBkbLokal(string noBkb);

        /// <summary>
        /// Menerapkan barang masuk (BTB) secara atomik di dalam transaksi MariaDB lintas database.
        /// </summary>
        void TerapkanBarangMasuk(MySqlConnection conn, MySqlTransaction tx, BtbSyncHeaderDto btb);

        /// <summary>
        /// Membatalkan/rollback BTB secara atomik (mengurangi stok & menghapus jejak BTB di DB gudang).
        /// </summary>
        void BatalkanBarangMasuk(MySqlConnection conn, MySqlTransaction tx, string noBtb);

        /// <summary>
        /// Menerapkan retur pembelian ke supplier secara atomik (mengurangi stok & mencatat mutasi keluar).
        /// </summary>
        void TerapkanReturPembelian(
            MySqlConnection conn,
            MySqlTransaction tx,
            string noRetur,
            string noBtbAsal,
            DateTime tanggalRetur,
            List<BtbSyncItemDto> items,
            string alasan);

        /// <summary>
        /// Memverifikasi kesiapan tabel target pada database gudang.
        /// </summary>
        bool CekKesiapanTabel(out string ringkasan);
    }
}
