using System;
using System.Linq;
using PurchasingUP.Models;

namespace PurchasingUP.Core
{
    public static class UserSession
    {
        public static UserModel CurrentUser { get; private set; }

        public static bool IsLoggedIn => CurrentUser != null;

        public static string Username => CurrentUser?.Username ?? "SYSTEM";

        public static string NamaLengkap => CurrentUser?.NamaLengkap ?? "Guest";

        public static string Role => CurrentUser?.Role ?? "VIEWER";

        public static string AksesGudang => CurrentUser?.AksesGudang ?? "ALL";

        public static void Login(UserModel user)
        {
            CurrentUser = user ?? throw new ArgumentNullException(nameof(user));
        }

        public static void Logout()
        {
            CurrentUser = null;
        }

        public static bool IsSuperAdmin =>
            string.Equals(Role, "SUPERADMIN", StringComparison.OrdinalIgnoreCase);

        public static bool IsSupervisorOrAbove =>
            IsSuperAdmin || string.Equals(Role, "SUPERVISOR", StringComparison.OrdinalIgnoreCase);

        public static bool CanManageUsers => IsSupervisorOrAbove;

        public static bool CanManageGudangConfig => IsSupervisorOrAbove;

        public static bool CanManageSupplier =>
            IsSupervisorOrAbove || string.Equals(Role, "PURCHASING", StringComparison.OrdinalIgnoreCase);

        public static bool CanCreateOp =>
            IsSupervisorOrAbove || string.Equals(Role, "PURCHASING", StringComparison.OrdinalIgnoreCase);

        public static bool CanInputBtb =>
            IsSupervisorOrAbove
            || string.Equals(Role, "PURCHASING", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Role, "PENERIMAAN", StringComparison.OrdinalIgnoreCase);

        public static bool CanViewAuditLog =>
            IsSupervisorOrAbove || string.Equals(Role, "PURCHASING", StringComparison.OrdinalIgnoreCase);

        public static bool HasGudangAccess(string kodeGudang)
        {
            if (string.IsNullOrWhiteSpace(kodeGudang)) return true;
            if (string.IsNullOrWhiteSpace(AksesGudang) ||
                string.Equals(AksesGudang.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var allowed = AksesGudang
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim());

            return allowed.Any(x => string.Equals(x, kodeGudang.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }
}
