using Velosiped;

namespace Velosiped
{
    public static class Session
    {
        public static Users CurrentUser { get; set; }
        public static string RoleName => CurrentUser != null && CurrentUser.Roles != null ? CurrentUser.Roles.RoleName : "Гость";
        public static string DisplayName => CurrentUser != null ? CurrentUser.FullName : "Гость";
        public static bool IsGuest => CurrentUser == null;
        public static bool IsClient => RoleName == "Авторизированный клиент";
        public static bool IsManager => RoleName == "Менеджер";
        public static bool IsAdmin => RoleName == "Администратор";
    }
}
