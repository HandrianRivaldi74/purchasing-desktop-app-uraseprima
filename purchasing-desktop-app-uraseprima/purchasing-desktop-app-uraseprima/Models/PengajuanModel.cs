using System;
using System.Collections.Generic;

namespace PurchasingUP.Models
{
    public class PengajuanHeaderModel
    {
        public string NoPengajuan { get; set; }
        public string AsalGudang { get; set; }
        public DateTime TanggalPengajuan { get; set; } = DateTime.Today;
        public DateTime? TanggalDibutuhkan { get; set; }
        public string DiajukanOleh { get; set; }
        public string DepartemenPemohon { get; set; }
        public string Prioritas { get; set; } = "NORMAL"; // NORMAL / URGENT
        public string Status { get; set; } = "DIAJUKAN";
        public string Catatan { get; set; }
        public List<PengajuanDetailModel> Details { get; set; } = new List<PengajuanDetailModel>();
    }

    public class PengajuanDetailModel
    {
        public int IdPpDetail { get; set; }
        public string NoPengajuan { get; set; }
        public int? IdBarangGudang { get; set; }
        public string KodeBarang { get; set; }
        public string NamaBarang { get; set; }
        public string SpesifikasiTeknis { get; set; }
        public string MesinAtauBagian { get; set; }
        public decimal QtyInput { get; set; }
        public string SatuanInput { get; set; }
        public decimal KonversiKeDasar { get; set; } = 1m;
        public decimal QtyDiminta { get; set; }
        public string SatuanDasar { get; set; }
        public decimal QtyDipesan { get; set; }
        public decimal QtyDiterima { get; set; }
        public decimal? StokSaatAjukan { get; set; }
        public DateTime? TglDatangTerakhir { get; set; }
        public string Keterangan { get; set; }
    }
}
