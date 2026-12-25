using System;

namespace PurchasingUP.Models
{
    public class UserModel
    {
        public int IdUser { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string NamaLengkap { get; set; }
        public string Role { get; set; } = "PURCHASING";
        public string AksesGudang { get; set; } = "ALL";
        public bool Aktif { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
