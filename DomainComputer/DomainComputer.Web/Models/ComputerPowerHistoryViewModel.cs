namespace DomainComputer.Web.Models
{
    public class ComputerPowerHistoryViewModel
    {
        public string ComputerName { get; set; } = "";

        public bool IsAvailable { get; set; }

        public string? ErrorMessage { get; set; }

        public List<ComputerPowerPeriodViewModel> Periods { get; set; } = new();

        public int StartupCount => Periods.Count;

        public TimeSpan TotalWorkingTime =>
            TimeSpan.FromTicks(
                Periods.Sum(x => x.Duration?.Ticks ?? 0));
    }

    public class ComputerPowerPeriodViewModel
    {
        public DateTime StartTime { get; set; }

        public DateTime? EndTime { get; set; }

        public bool IsUnexpectedShutdown { get; set; }

        public string? ShutdownDescription { get; set; }

        public TimeSpan? Duration =>
            EndTime.HasValue
                ? EndTime.Value - StartTime
                : null;

        public bool StartedBeforeDay { get; set; }
    }
}
