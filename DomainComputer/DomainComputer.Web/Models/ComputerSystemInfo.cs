namespace DomainComputer.Web.Models
{
    public class ComputerSystemInfo
    {
        public string ComputerName { get; set; } = "";

        public string? Manufacturer { get; set; }

        public string? Model { get; set; }

        public string? Domain { get; set; }

        public string? CurrentUser { get; set; }

        public string? OperatingSystem { get; set; }

        public string? WindowsVersion { get; set; }

        public string? WindowsBuild { get; set; }

        public DateTime? LastBootTime { get; set; }

        public string? WindowsArchitecture { get; set; }

        public string? ProcessorName { get; set; }

        public int ProcessorCores { get; set; }

        public int LogicalProcessors { get; set; }

        public double TotalMemoryGb { get; set; }

        public List<ComputerDiskInfo> Disks { get; set; } = [];

        public List<ComputerVideoInfo> VideoCards { get; set; } = [];

        public List<ComputerNetworkInfo> NetworkAdapters { get; set; } = [];

        public DateTime CollectedAt { get; set; } = DateTime.Now;

        public List<ComputerLogicalDiskInfo> LogicalDisks { get; set; } = [];
    }

    public class ComputerDiskInfo
    {
        public string Name { get; set; } = "";

        public string? Model { get; set; }

        public string? InterfaceType { get; set; }

        public double SizeGb { get; set; }
    }

    public class ComputerLogicalDiskInfo
    {
        public string Drive { get; set; } = "";

        public string? VolumeName { get; set; }

        public double SizeGb { get; set; }

        public double FreeSpaceGb { get; set; }

        public double UsedSpaceGb { get; set; }

        public double UsedPercent { get; set; }
    }

    public class ComputerVideoInfo
    {
        public string Name { get; set; } = "";

        public string? DriverVersion { get; set; }

        public string? VideoProcessor { get; set; }

        public long? AdapterRamMb { get; set; }
    }

    public class ComputerNetworkInfo
    {
        public string Name { get; set; } = "";

        public string? Description { get; set; }

        public string? MacAddress { get; set; }

        public List<string> IpAddresses { get; set; } = [];
    }
}
