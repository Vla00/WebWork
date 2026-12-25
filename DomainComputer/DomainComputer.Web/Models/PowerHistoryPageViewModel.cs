namespace DomainComputer.Web.Models
{
    public class PowerHistoryPageViewModel
    {
        public DateOnly SelectedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        public List<ComputerPowerHistoryViewModel> Computers { get; set; } = [];

        public int TotalComputers => Computers.Count;

        public int AvailableComputers => Computers.Count(x => x.IsAvailable);

        public int UnavailableComputers => Computers.Count(x => !x.IsAvailable);
    }
}
