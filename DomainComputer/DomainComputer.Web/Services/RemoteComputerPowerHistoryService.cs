using DomainComputer.Web.Models;
using System.Diagnostics.Eventing.Reader;
using System.Net;
using System.Security;

namespace DomainComputer.Web.Services
{
    public class RemoteComputerPowerHistoryService
    {
        private sealed class PowerEvent
        {
            public int Id { get; set; }
            public DateTime Time { get; set; }
        }

        public ComputerPowerHistoryViewModel GetHistory(
            string computerName,
            NetworkCredential credential,
            DateOnly date)
        {
            var result = new ComputerPowerHistoryViewModel
            {
                ComputerName = computerName
            };

            try
            {
                using var securePassword = new SecureString();

                foreach (var character in credential.Password)
                {
                    securePassword.AppendChar(character);
                }

                securePassword.MakeReadOnly();

                using var session = new EventLogSession(
                    computerName,
                    credential.Domain,
                    credential.UserName,
                    securePassword,
                    SessionAuthentication.Negotiate);

                var dayStart = date.ToDateTime(
                    TimeOnly.MinValue,
                    DateTimeKind.Local);

                var dayEnd = dayStart.AddDays(1);

                // Последнее известное состояние до начала выбранного дня.
                var previousEvent = GetPreviousStateEvent(
                    session,
                    dayStart);

                // Все события за выбранный день.
                var events = GetEvents(
                    session,
                    dayStart,
                    dayEnd);

                var periods = new List<ComputerPowerPeriodViewModel>();

                ComputerPowerPeriodViewModel? currentPeriod = null;

                // Если последним событием до полуночи был запуск,
                // считаем, что компьютер уже работал в начале дня.
                if (previousEvent?.Id == 12)
                {
                    currentPeriod = new ComputerPowerPeriodViewModel
                    {
                        StartTime = dayStart,
                        StartedBeforeDay = true
                    };

                    periods.Add(currentPeriod);
                }

                foreach (var powerEvent in events)
                {
                    switch (powerEvent.Id)
                    {
                        case 12:
                            // Запуск Windows.
                            if (currentPeriod == null)
                            {
                                currentPeriod = new ComputerPowerPeriodViewModel
                                {
                                    StartTime = powerEvent.Time
                                };

                                periods.Add(currentPeriod);
                            }
                            break;

                        case 13:
                            // Штатное завершение работы.
                            if (currentPeriod != null)
                            {
                                currentPeriod.EndTime = powerEvent.Time;
                                currentPeriod = null;
                            }
                            break;

                        case 41:
                        case 6008:
                            // Обнаружено неожиданное завершение работы.
                            if (currentPeriod != null)
                            {
                                currentPeriod.IsUnexpectedShutdown = true;
                                currentPeriod.ShutdownDescription =
                                    "Обнаружено неожиданное завершение работы. " +
                                    "Точное время выключения неизвестно.";

                                currentPeriod = null;
                            }
                            break;
                    }
                }

                result.Periods = periods;
                result.IsAvailable = true;
            }
            catch (Exception ex)
            {
                result.IsAvailable = false;
                result.ErrorMessage = ex.Message;
            }

            return result;
        }

        private static PowerEvent? GetPreviousStateEvent(
            EventLogSession session,
            DateTime dayStart)
        {
            var utc = dayStart.ToUniversalTime().ToString(
                "yyyy-MM-ddTHH:mm:ss.fffZ");

            var xpath =
                $"*[System[(EventID=12 or EventID=13) " +
                $"and TimeCreated[@SystemTime <= '{utc}']]]";

            var query = new EventLogQuery(
                "System",
                PathType.LogName,
                xpath)
            {
                Session = session,
                ReverseDirection = true
            };

            using var reader = new EventLogReader(query);

            EventRecord? record;

            while ((record = reader.ReadEvent()) != null)
            {
                using (record)
                {
                    if (record.TimeCreated == null)
                        continue;

                    if (record.Id == 12 &&
                        record.ProviderName ==
                        "Microsoft-Windows-Kernel-General")
                    {
                        return new PowerEvent
                        {
                            Id = 12,
                            Time = record.TimeCreated.Value
                        };
                    }

                    if (record.Id == 13 &&
                        record.ProviderName ==
                        "Microsoft-Windows-Kernel-General")
                    {
                        return new PowerEvent
                        {
                            Id = 13,
                            Time = record.TimeCreated.Value
                        };
                    }
                }
            }

            return null;
        }

        private static List<PowerEvent> GetEvents(
            EventLogSession session,
            DateTime dayStart,
            DateTime dayEnd)
        {
            var startUtc = dayStart.ToUniversalTime().ToString(
                "yyyy-MM-ddTHH:mm:ss.fffZ");

            var endUtc = dayEnd.ToUniversalTime().ToString(
                "yyyy-MM-ddTHH:mm:ss.fffZ");

            var xpath =
                $"*[System[(EventID=12 or EventID=13 or " +
                $"EventID=41 or EventID=6008) " +
                $"and TimeCreated[@SystemTime >= '{startUtc}' " +
                $"and @SystemTime < '{endUtc}']]]";

            var query = new EventLogQuery(
                "System",
                PathType.LogName,
                xpath)
            {
                Session = session
            };

            var events = new List<PowerEvent>();

            using var reader = new EventLogReader(query);

            EventRecord? record;

            while ((record = reader.ReadEvent()) != null)
            {
                using (record)
                {
                    if (record.TimeCreated == null)
                        continue;

                    var isKernelGeneral =
                        record.ProviderName ==
                        "Microsoft-Windows-Kernel-General";

                    var isKernelPower =
                        record.ProviderName ==
                        "Microsoft-Windows-Kernel-Power";

                    var isEventLog =
                        record.ProviderName == "EventLog";

                    var isValid =
                        (isKernelGeneral &&
                         (record.Id == 12 || record.Id == 13))
                        ||
                        (isKernelPower && record.Id == 41)
                        ||
                        (isEventLog && record.Id == 6008);

                    if (!isValid)
                        continue;

                    events.Add(new PowerEvent
                    {
                        Id = record.Id,
                        Time = record.TimeCreated.Value
                    });
                }
            }

            return events
                .OrderBy(x => x.Time)
                .ToList();
        }
    }
}
