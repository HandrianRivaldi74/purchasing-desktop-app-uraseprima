using System;
using System.Collections.Generic;

namespace PurchasingUP.Models
{
    public class ReturHeaderModel
    {
        public string NoRetur { get; set; }
        public string NoBtb { get; set; }
        public string AsalGudang { get; set; }
        public DateTime TanggalRetur { get; set; } = DateTime.Today;
        public int? IdSupplier { get; set; }
        public string NamaSupplier { get; set; }
        public string AlasanRetur { get; set; }
        public bool BukaSisaOp { get; set; } = true;
        public string DibuatOleh { get; set; }
        public List<ReturDetailModel> Details { get; set; } = new List<ReturDetailModel>();
    }

    public class ReturDetailModel
    {
        public int IdReturDetail { get; set; }
        public string NoRetur { get; set; }
        public int? IdBtbDetail { get; set; }
        public int? IdOpDetail { get; set; }
        public int? IdPpDetail { get; set; }
        public int? IdBarangGudang { get; set; }
        public string KodeBarang { get; set; }
        public string NamaBarang { get; set; }
        public decimal QtyReturDasar { get; set; }
        public string SatuanDasar { get; set; }
        public string KondisiBarang { get; set; } = "CACAT";
    }
}
