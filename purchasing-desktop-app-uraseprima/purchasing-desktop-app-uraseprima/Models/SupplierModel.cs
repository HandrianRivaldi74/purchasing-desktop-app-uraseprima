using System;

namespace PurchasingUP.Models
{
    public class SupplierModel
    {
        public int IdSupplier { get; set; }
        public string KodeSupplier { get; set; }
        public string NamaSupplier { get; set; }
        public string Alamat { get; set; }
        public string Telepon { get; set; }
        public string KontakPic { get; set; }
        public string Npwp { get; set; }
        public string TerminDefault { get; set; } = "C.O.D";
        public string MataUang { get; set; } = "IDR";
        public string Keterangan { get; set; }
        public bool Aktif { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class SupplierAccurateMapModel
    {
        public int IdMap { get; set; }
        public int IdSupplier { get; set; }
        public string KodeGudang { get; set; }
        public string AccurateVendorId { get; set; }
    }
}
