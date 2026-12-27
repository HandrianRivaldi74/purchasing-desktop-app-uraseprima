using System;
using System.Collections.Generic;

namespace PurchasingUP.Models
{
    public class BtbHeaderModel
    {
        public string NoBtb { get; set; }
        public string AsalGudang { get; set; }
        public DateTime TanggalBtb { get; set; } = DateTime.Today;
        public string NoOp { get; set; }
        public string NoPengajuan { get; set; }
        public int? IdSupplier { get; set; }
        public string NamaSupplier { get; set; }
        public string NoSuratJalan { get; set; }
        public string GudangTujuanLabel { get; set; }
        public string DiterimaOleh { get; set; }
        public string StatusSyncGudang { get; set; } = "SYNCED";
        public DateTime? ExportedAccurateAt { get; set; }
        public string Sumber { get; set; } = "PURCHASING";
        public string Keterangan { get; set; }
        public List<BtbDetailModel> Details { get; set; } = new List<BtbDetailModel>();
    }

    public class BtbDetailModel
    {
        public int IdBtbDetail { get; set; }
        public string NoBtb { get; set; }
        public int? IdOpDetail { get; set; }
        public int? IdPpDetail { get; set; }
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
        public decimal HargaSatuan { get; set; }
        public string NoBatchAtauSn { get; set; }
        public DateTime? TglExpired { get; set; }
        public string Keterangan { get; set; }
    }
}
