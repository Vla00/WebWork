using DomainComputer.Web.Models;
using System.DirectoryServices;
using System.Net;


namespace DomainComputer.Web.Services
{
    public class ActiveDirectoryService
    {
        private static DirectoryEntry CreateDirectoryEntry(
        string domain,
        NetworkCredential credential)
        {
            var username = string.IsNullOrWhiteSpace(credential.Domain)
                ? credential.UserName
                : $"{credential.Domain}\\{credential.UserName}";

            return new DirectoryEntry(
                $"LDAP://{domain}",
                username,
                credential.Password,
                AuthenticationTypes.Secure
            );
        }

        public List<Models.DomainComputer> GetComputers(
            string domain,
            NetworkCredential credential)
        {
            var computers = new List<Models.DomainComputer>();

            using var entry = CreateDirectoryEntry(domain, credential);

            using var searcher = new DirectorySearcher(entry)
            {
                Filter = "(&(objectCategory=computer)(objectClass=computer))",
                PageSize = 500,
                SizeLimit = 0,
                ClientTimeout = TimeSpan.FromSeconds(30)
            };

            string[] properties =
            {
            "name",
            "sAMAccountName",
            "dNSHostName",
            "operatingSystem",
            "operatingSystemVersion",
            "operatingSystemServicePack",
            "description",
            "distinguishedName",
            "whenCreated",
            "lastLogonTimestamp",
            "userAccountControl"
        };

            foreach (var property in properties)
                searcher.PropertiesToLoad.Add(property);

            using var results = searcher.FindAll();

            foreach (SearchResult result in results)
            {
                var name = GetString(result, "name");

                if (string.IsNullOrWhiteSpace(name))
                    continue;

                computers.Add(new Models.DomainComputer
                {
                    Name = name,
                    SamAccountName = GetString(result, "sAMAccountName"),
                    DnsHostName = GetString(result, "dNSHostName"),
                    OperatingSystem = GetString(result, "operatingSystem"),
                    OperatingSystemVersion = GetString(result, "operatingSystemVersion"),
                    ServicePack = GetString(result, "operatingSystemServicePack"),
                    Description = GetString(result, "description"),
                    DistinguishedName = GetString(result, "distinguishedName"),
                    OrganizationalUnit = GetOrganizationalUnit(
                        GetString(result, "distinguishedName")),
                    Created = GetDateTime(result, "whenCreated"),
                    LastLogon = GetFileTime(result, "lastLogonTimestamp"),
                    Enabled = IsEnabled(result)
                });
            }

            return computers
                .OrderBy(x => x.Name)
                .ToList();
        }

        public List<DomainUser> GetUsers(
            string domain,
            NetworkCredential credential)
        {
            var users = new List<DomainUser>();

            using var entry = CreateDirectoryEntry(domain, credential);

            using var searcher = new DirectorySearcher(entry)
            {
                Filter = "(&(objectCategory=person)(objectClass=user))",
                PageSize = 500,
                SizeLimit = 0,
                ClientTimeout = TimeSpan.FromSeconds(30)
            };

            string[] properties =
            {
            "displayName",
            "name",
            "sAMAccountName",
            "userPrincipalName",
            "mail",
            "department",
            "title",
            "physicalDeliveryOfficeName",
            "distinguishedName",
            "whenCreated",
            "lastLogonTimestamp",
            "userAccountControl"
        };

            foreach (var property in properties)
                searcher.PropertiesToLoad.Add(property);

            using var results = searcher.FindAll();

            foreach (SearchResult result in results)
            {
                var login = GetString(result, "sAMAccountName");

                if (string.IsNullOrWhiteSpace(login))
                    continue;

                users.Add(new DomainUser
                {
                    Name = GetString(result, "displayName")
                           ?? GetString(result, "name")
                           ?? login,

                    SamAccountName = login,

                    UserPrincipalName = GetString(result, "userPrincipalName"),

                    Email = GetString(result, "mail"),

                    Department = GetString(result, "department"),

                    Title = GetString(result, "title"),

                    Office = GetString(result, "physicalDeliveryOfficeName"),

                    DistinguishedName = GetString(result, "distinguishedName"),

                    OrganizationalUnit = GetOrganizationalUnit(
                        GetString(result, "distinguishedName")),

                    Created = GetDateTime(result, "whenCreated"),

                    LastLogon = GetFileTime(result, "lastLogonTimestamp"),

                    Enabled = IsEnabled(result)
                });
            }

            return users
                .OrderBy(x => x.Name)
                .ToList();
        }

        public Models.DomainComputer? GetComputer(
            string domain,
            NetworkCredential credential,
            string computerName)
        {
            using var entry = CreateDirectoryEntry(domain, credential);

            using var searcher = new DirectorySearcher(entry)
            {
                Filter =
                    "(&(objectCategory=computer)(objectClass=computer)" +
                    $"(sAMAccountName={EscapeLdapFilter(computerName)}))",

                PageSize = 1,
                SizeLimit = 1,
                ClientTimeout = TimeSpan.FromSeconds(15)
            };

            string[] properties =
            {
            "name",
            "sAMAccountName",
            "dNSHostName",
            "operatingSystem",
            "operatingSystemVersion",
            "operatingSystemServicePack",
            "description",
            "distinguishedName",
            "whenCreated",
            "lastLogonTimestamp",
            "userAccountControl"
        };

            foreach (var property in properties)
                searcher.PropertiesToLoad.Add(property);

            var result = searcher.FindOne();

            if (result == null)
                return null;

            return new Models.DomainComputer
            {
                Name = GetString(result, "name") ?? "",
                SamAccountName = GetString(result, "sAMAccountName"),
                DnsHostName = GetString(result, "dNSHostName"),
                OperatingSystem = GetString(result, "operatingSystem"),
                OperatingSystemVersion = GetString(result, "operatingSystemVersion"),
                ServicePack = GetString(result, "operatingSystemServicePack"),
                Description = GetString(result, "description"),
                DistinguishedName = GetString(result, "distinguishedName"),
                OrganizationalUnit = GetOrganizationalUnit(
                    GetString(result, "distinguishedName")),
                Created = GetDateTime(result, "whenCreated"),
                LastLogon = GetFileTime(result, "lastLogonTimestamp"),
                Enabled = IsEnabled(result)
            };
        }

        private static string? GetString(
            SearchResult result,
            string property)
        {
            if (!result.Properties.Contains(property) ||
                result.Properties[property].Count == 0)
                return null;

            return result.Properties[property][0]?.ToString();
        }

        private static DateTime? GetDateTime(
            SearchResult result,
            string property)
        {
            if (!result.Properties.Contains(property) ||
                result.Properties[property].Count == 0)
                return null;

            if (result.Properties[property][0] is DateTime date)
                return date;

            return null;
        }

        private static DateTime? GetFileTime(
            SearchResult result,
            string property)
        {
            if (!result.Properties.Contains(property) ||
                result.Properties[property].Count == 0)
                return null;

            try
            {
                var value = Convert.ToInt64(result.Properties[property][0]);

                if (value <= 0)
                    return null;

                return DateTime.FromFileTimeUtc(value).ToLocalTime();
            }
            catch
            {
                return null;
            }
        }

        private static bool IsEnabled(SearchResult result)
        {
            try
            {
                if (!result.Properties.Contains("userAccountControl") ||
                    result.Properties["userAccountControl"].Count == 0)
                    return true;

                var value = Convert.ToInt32(
                    result.Properties["userAccountControl"][0]);

                // Флаг ACCOUNTDISABLE = 2
                return (value & 2) == 0;
            }
            catch
            {
                return true;
            }
        }

        private static string? GetOrganizationalUnit(string? distinguishedName)
        {
            if (string.IsNullOrWhiteSpace(distinguishedName))
                return null;

            var parts = distinguishedName.Split(',');

            var organizationalUnits = parts
                .Where(x => x.StartsWith(
                    "OU=",
                    StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Substring(3));

            var result = string.Join(" / ", organizationalUnits);

            return string.IsNullOrWhiteSpace(result)
                ? "Корень домена"
                : result;
        }

        private static string EscapeLdapFilter(string value)
        {
            return value
                .Replace("\\", "\\5c")
                .Replace("*", "\\2a")
                .Replace("(", "\\28")
                .Replace(")", "\\29")
                .Replace("\0", "\\00");
        }
    }
}
