using DomainComputer.Web.Models;
using System.Management;
using System.Net;

namespace DomainComputer.Web.Services
{
    public class RemoteComputerInfoService
    {
        public ComputerSystemInfo GetComputerInfo(
        string computerName,
        NetworkCredential credential)
        {
            var info = new ComputerSystemInfo
            {
                ComputerName = computerName
            };

            var options = new ConnectionOptions
            {
                Username = string.IsNullOrWhiteSpace(credential.Domain)
                    ? credential.UserName
                    : $"{credential.Domain}\\{credential.UserName}",

                Password = credential.Password,
                Impersonation = ImpersonationLevel.Impersonate,
                Authentication = AuthenticationLevel.PacketPrivacy,
                EnablePrivileges = true,
                Timeout = TimeSpan.FromSeconds(15)
            };

            var scope = new ManagementScope(
                $@"\\{computerName}\root\cimv2",
                options
            );

            scope.Connect();

            ReadComputerSystem(scope, info);
            ReadOperatingSystem(scope, info);
            ReadProcessor(scope, info);
            ReadPhysicalDisks(scope, info);
            ReadLogicalDisks(scope, info);
            ReadVideoCards(scope, info);
            ReadNetworkAdapters(scope, info);

            info.CollectedAt = DateTime.Now;

            return info;
        }

        private static void ReadComputerSystem(
            ManagementScope scope,
            ComputerSystemInfo info)
        {
            using var searcher = new ManagementObjectSearcher(
                scope,
                new ObjectQuery(
                    "SELECT Manufacturer, Model, Domain, UserName, TotalPhysicalMemory FROM Win32_ComputerSystem"
                )
            );

            using var results = searcher.Get();

            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    info.Manufacturer = GetString(item, "Manufacturer");
                    info.Model = GetString(item, "Model");
                    info.Domain = GetString(item, "Domain");
                    info.CurrentUser = GetString(item, "UserName");

                    var memory = GetUInt64(item, "TotalPhysicalMemory");

                    if (memory.HasValue)
                        info.TotalMemoryGb = BytesToGb(memory.Value);
                }

                break;
            }
        }

        private static void ReadOperatingSystem(
            ManagementScope scope,
            ComputerSystemInfo info)
        {
            using var searcher = new ManagementObjectSearcher(
                scope,
                new ObjectQuery(
                    "SELECT Caption, Version, BuildNumber, OSArchitecture, LastBootUpTime FROM Win32_OperatingSystem"
                )
            );

            using var results = searcher.Get();

            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    info.OperatingSystem = GetString(item, "Caption");
                    info.WindowsVersion = GetString(item, "Version");
                    info.WindowsBuild = GetString(item, "BuildNumber");
                    info.WindowsArchitecture = GetString(item, "OSArchitecture");

                    var bootTime = GetString(item, "LastBootUpTime");

                    if (!string.IsNullOrWhiteSpace(bootTime))
                    {
                        info.LastBootTime =
                            ManagementDateTimeConverter.ToDateTime(bootTime);
                    }
                }

                break;
            }
        }

        private static void ReadProcessor(
            ManagementScope scope,
            ComputerSystemInfo info)
        {
            using var searcher = new ManagementObjectSearcher(
                scope,
                new ObjectQuery(
                    "SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor"
                )
            );

            using var results = searcher.Get();

            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    if (string.IsNullOrWhiteSpace(info.ProcessorName))
                        info.ProcessorName = GetString(item, "Name");

                    info.ProcessorCores += GetInt(item, "NumberOfCores");
                    info.LogicalProcessors +=
                        GetInt(item, "NumberOfLogicalProcessors");
                }
            }
        }

        private static void ReadPhysicalDisks(
            ManagementScope scope,
            ComputerSystemInfo info)
        {
            using var searcher = new ManagementObjectSearcher(
                scope,
                new ObjectQuery(
                    "SELECT DeviceID, Model, InterfaceType, Size FROM Win32_DiskDrive"
                )
            );

            using var results = searcher.Get();

            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    var size = GetUInt64(item, "Size");

                    info.Disks.Add(new ComputerDiskInfo
                    {
                        Name = GetString(item, "DeviceID") ?? "",
                        Model = GetString(item, "Model"),
                        InterfaceType = GetString(item, "InterfaceType"),
                        SizeGb = size.HasValue ? BytesToGb(size.Value) : 0
                    });
                }
            }
        }

        private static void ReadLogicalDisks(
            ManagementScope scope,
            ComputerSystemInfo info)
        {
            using var searcher = new ManagementObjectSearcher(
                scope,
                new ObjectQuery(
                    "SELECT DeviceID, VolumeName, Size, FreeSpace FROM Win32_LogicalDisk WHERE DriveType = 3"
                )
            );

            using var results = searcher.Get();

            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    var size = GetUInt64(item, "Size");
                    var free = GetUInt64(item, "FreeSpace");

                    if (!size.HasValue || size.Value == 0)
                        continue;

                    var freeBytes = free ?? 0;
                    var usedBytes = size.Value - Math.Min(size.Value, freeBytes);

                    info.LogicalDisks.Add(new ComputerLogicalDiskInfo
                    {
                        Drive = GetString(item, "DeviceID") ?? "",
                        VolumeName = GetString(item, "VolumeName"),
                        SizeGb = BytesToGb(size.Value),
                        FreeSpaceGb = BytesToGb(freeBytes),
                        UsedSpaceGb = BytesToGb(usedBytes),
                        UsedPercent = Math.Round(
                            usedBytes * 100.0 / size.Value,
                            1
                        )
                    });
                }
            }
        }

        private static void ReadVideoCards(
            ManagementScope scope,
            ComputerSystemInfo info)
        {
            using var searcher = new ManagementObjectSearcher(
                scope,
                new ObjectQuery(
                    "SELECT Name, DriverVersion, VideoProcessor, AdapterRAM FROM Win32_VideoController"
                )
            );

            using var results = searcher.Get();

            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    var ram = GetUInt64(item, "AdapterRAM");

                    info.VideoCards.Add(new ComputerVideoInfo
                    {
                        Name = GetString(item, "Name") ?? "Неизвестная видеокарта",
                        DriverVersion = GetString(item, "DriverVersion"),
                        VideoProcessor = GetString(item, "VideoProcessor"),
                        AdapterRamMb = ram.HasValue
                            ? (long)(ram.Value / 1024 / 1024)
                            : null
                    });
                }
            }
        }

        private static void ReadNetworkAdapters(
            ManagementScope scope,
            ComputerSystemInfo info)
        {
            using var searcher = new ManagementObjectSearcher(
                scope,
                new ObjectQuery(
                    "SELECT Description, MACAddress, IPAddress FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled = TRUE"
                )
            );

            using var results = searcher.Get();

            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    var addresses = item["IPAddress"] as string[];

                    info.NetworkAdapters.Add(new ComputerNetworkInfo
                    {
                        Name = GetString(item, "Description") ?? "",
                        Description = GetString(item, "Description"),
                        MacAddress = GetString(item, "MACAddress"),
                        IpAddresses = addresses?.ToList() ?? new List<string>()
                    });
                }
            }
        }

        private static string? GetString(
            ManagementBaseObject item,
            string property)
        {
            return item[property]?.ToString();
        }

        private static ulong? GetUInt64(
            ManagementBaseObject item,
            string property)
        {
            try
            {
                var value = item[property];

                if (value == null)
                    return null;

                return Convert.ToUInt64(value);
            }
            catch
            {
                return null;
            }
        }

        private static int GetInt(
            ManagementBaseObject item,
            string property)
        {
            try
            {
                return Convert.ToInt32(item[property] ?? 0);
            }
            catch
            {
                return 0;
            }
        }

        private static double BytesToGb(ulong bytes)
        {
            return Math.Round(
                bytes / 1024.0 / 1024.0 / 1024.0,
                2
            );
        }
    }
}
