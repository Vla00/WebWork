namespace DomainComputer.Web.Models
{
    public class ComputerUserSession
    {
        public string ComputerName { get; set; } = "";

        public string UserName { get; set; } = "";

        public string? Domain { get; set; }

        public string? FullName { get; set; }

        public ulong LogonId { get; set; }

        public int LogonType { get; set; }

        public string LogonTypeName { get; set; } = "";

        public string? AuthenticationPackage { get; set; }

        public DateTime? StartTime { get; set; }

        public string? SessionName { get; set; }
        public string? ClientName { get; set; }
        public string? ClientAddress { get; set; }
    }
}
