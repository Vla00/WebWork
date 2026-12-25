using DomainComputer.Web.Models;
using System.Net.NetworkInformation;

namespace DomainComputer.Web.Services
{
    public class ComputerReachabilityService
    {
        private const int TimeoutMs = 1500;
        private const int MaxParallelChecks = 30;

        public async Task CheckComputersAsync(List<Models.DomainComputer> computers)
        {
            using var semaphore = new SemaphoreSlim(MaxParallelChecks);

            var tasks = computers.Select(async computer =>
            {
                await semaphore.WaitAsync();

                try
                {
                    var host = !string.IsNullOrWhiteSpace(computer.DnsHostName)
                        ? computer.DnsHostName
                        : computer.Name;

                    using var ping = new Ping();

                    var reply = await ping.SendPingAsync(host, TimeoutMs);

                    if (reply.Status == IPStatus.Success)
                    {
                        computer.NetworkStatus = ComputerNetworkStatus.Online;
                        computer.ResponseTimeMs = reply.RoundtripTime;
                    }
                    else
                    {
                        computer.NetworkStatus = ComputerNetworkStatus.NoResponse;
                    }
                }
                catch
                {
                    computer.NetworkStatus = ComputerNetworkStatus.NoResponse;
                }
                finally
                {
                    semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);
        }

        public async Task CheckComputerAsync(Models.DomainComputer computer)
        {
            await CheckComputersAsync(new List<Models.DomainComputer> { computer });
        }
    }
}
