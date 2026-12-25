namespace DomainComputer.Web.Models
{
    public class ActiveDirectory
    {
    }

    public class DomainUser
    {
        public string Name { get; set; } = "";

        public string SamAccountName { get; set; } = "";

        public string? UserPrincipalName { get; set; }

        public string? Email { get; set; }

        public string? Department { get; set; }

        public string? Title { get; set; }

        public string? Office { get; set; }

        public string? OrganizationalUnit { get; set; }

        public string? DistinguishedName { get; set; }

        public DateTime? Created { get; set; }

        public DateTime? LastLogon { get; set; }

        public bool Enabled { get; set; }
    }

    public class DomainComputer
    {
        public string Name { get; set; } = "";

        public string? SamAccountName { get; set; }

        public string? DnsHostName { get; set; }

        public string? OperatingSystem { get; set; }

        public string? OperatingSystemVersion { get; set; }

        public string? ServicePack { get; set; }

        public string? Description { get; set; }

        public string? DistinguishedName { get; set; }

        public string? OrganizationalUnit { get; set; }

        public DateTime? Created { get; set; }

        public DateTime? LastLogon { get; set; }

        public bool Enabled { get; set; }

        public ComputerNetworkStatus NetworkStatus { get; set; }
            = ComputerNetworkStatus.Unknown;

        public long? ResponseTimeMs { get; set; }
    }

    public enum ComputerNetworkStatus
    {
        Unknown,
        Online,
        NoResponse
    }
}
