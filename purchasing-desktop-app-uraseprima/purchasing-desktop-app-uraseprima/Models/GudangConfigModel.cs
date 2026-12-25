using System;

namespace PurchasingUP.Models
{
    public class GudangConfigModel
    {
        public string KodeGudang { get; set; }
        public string NamaGudang { get; set; }
        public string SuffixDokumen { get; set; }
        public string AdapterKey { get; set; } = "STD";
        public string DbName { get; set; }
        public string DbHost { get; set; } = "192.104.30.224";
        public int DbPort { get; set; } = 3306;
        public string AccurateBranchCode { get; set; }
        public string AccurateWarehouseId { get; set; }
        public string AccurateApAccount { get; set; }
        public string AccurateTermsId { get; set; } = "C.O.D";
        public string AccurateDefaultVend { get; set; }
        public bool WajibKonversiKemasan { get; set; } = true;
        public bool WajibHargaDiOp { get; set; } = false;
        public bool Aktif { get; set; } = true;
        public DateTime? UpdatedAt { get; set; }
    }
}
