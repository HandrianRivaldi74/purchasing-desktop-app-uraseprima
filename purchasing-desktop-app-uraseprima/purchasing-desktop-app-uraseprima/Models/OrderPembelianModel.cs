using System;
using System.Collections.Generic;

namespace PurchasingUP.Models
{
    public class OpHeaderModel
    {
        public string NoOp { get; set; }
        public string NoAntrian { get; set; }
        public string AsalGudang { get; set; } // OBAT / ENG / WH / MULTI
        public DateTime TanggalOp { get; set; } = DateTime.Today;
        public DateTime? EstimasiDatang { get; set; }
        public int? IdSupplier { get; set; }
        public string NamaSupplier { get; set; }
        public string MataUang { get; set; } = "IDR";
        public string Termin { get; set; } = "C.O.D";
        public string Status { get; set; } = "DIPESAN";
        public string DibuatOleh { get; set; }
        public string Keterangan { get; set; }
        public List<OpDetailModel> Details { get; set; } = new List<OpDetailModel>();
    }

    public class OpDetailModel
    {
        public int IdOpDetail { get; set; }
        public string NoOp { get; set; }
        public int? IdPpDetail { get; set; }
        public string NoPengajuanRef { get; set; } // Untuk tampilan UI saja
        public string AsalGudang { get; set; }
        public int? IdBarangGudang { get; set; }
        public string KodeBarang { get; set; }
        public string NamaBarang { get; set; }
        public decimal QtyOrderInput { get; set; }
        public string SatuanInput { get; set; }
        public decimal KonversiKeDasar { get; set; } = 1m;
        public decimal QtyOrderDasar { get; set; }
        public string SatuanDasar { get; set; }
        public decimal QtyDiterimaDasar { get; set; }
        public decimal HargaSatuan { get; set; }
        public decimal DiskonPersen { get; set; }
        public string Keterangan { get; set; }
    }
}
