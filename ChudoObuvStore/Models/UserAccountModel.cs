namespace ChudoObuvStore.Models
{
    public class UserAccountModel
    {
        public int UserId { get; set; }
        public string LastName { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string MiddleName { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;

        public string FullName
        {
            get
            {
                string combined = $"{LastName} {FirstName} {MiddleName}";
                return combined.Trim();
            }
        }

        public bool IsAdmin
        {
            get
            {
                return RoleName == "Администратор";
            }
        }

        public bool IsManagerOrAdmin
        {
            get
            {
                bool isManager = RoleName == "Менеджер";
                bool isAdmin = RoleName == "Администратор";
                return isManager || isAdmin;
            }
        }
    }
}
