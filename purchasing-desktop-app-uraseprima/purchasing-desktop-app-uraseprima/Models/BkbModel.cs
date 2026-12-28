using System;
using System.Collections.Generic;

namespace PurchasingUP.Models
{
    public class BkbHeaderModel
    {
        public string NoBkb { get; set; }
        public string AsalGudang { get; set; }
        public DateTime TanggalBkb { get; set; } = DateTime.Today;
        public string BagianTujuan { get; set; }
        public string Penerima { get; set; }
        public string Referensi { get; set; }
        public string Keperluan { get; set; }
        public string Sumber { get; set; }
        public List<BkbDetailModel> Details { get; set; } = new List<BkbDetailModel>();
    }

    public class BkbDetailModel
    {
        public string KodeBarang { get; set; }
        public string NamaBarang { get; set; }
        public decimal QtyKeluar { get; set; }
        public string Satuan { get; set; }
        public string KodeRak { get; set; }
        public string Keterangan { get; set; }
    }
}
