using DomainComputer.Web.Models;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace DomainComputer.Web.Services
{
    public class GroupPolicyService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public Task<List<GroupPolicyItemViewModel>> GetAllAsync(
    string domain,
    CancellationToken cancellationToken = default)
        {
            var body = @"
$items = @(Get-GPO -All -Domain $domain -ErrorAction Stop)

$result = @(
    foreach ($item in $items) {
        [PSCustomObject]@{
            Name = [string]$item.DisplayName
            Id = [string]$item.Id
            DomainName = [string]$item.DomainName
            Owner = [string]$item.Owner
            Status = [string]$item.GpoStatus
            Description = [string]$item.Description
            CreationTime = if ($null -ne $item.CreationTime) { $item.CreationTime.ToString('o') } else { $null }
            ModificationTime = if ($null -ne $item.ModificationTime) { $item.ModificationTime.ToString('o') } else { $null }
            ComputerVersion = if ($null -ne $item.Computer -and $null -ne $item.Computer.DSVersion) { [string]$item.Computer.DSVersion } else { '0' }
            UserVersion = if ($null -ne $item.User -and $null -ne $item.User.DSVersion) { [string]$item.User.DSVersion } else { '0' }
        }
    }
)
";

            return ExecuteAsync<List<GroupPolicyItemViewModel>>(
                domain, body, cancellationToken);
        }

        public Task<GroupPolicyItemViewModel?> GetByIdAsync(
    string domain,
    Guid id,
    CancellationToken cancellationToken = default)
        {
            var body = $@"
$gpo = Get-GPO -Guid ([Guid]'{id}') -Domain $domain -ErrorAction Stop

$result = [PSCustomObject]@{{
    Name = [string]$gpo.DisplayName
    Id = [string]$gpo.Id
    DomainName = [string]$gpo.DomainName
    Owner = [string]$gpo.Owner
    Status = [string]$gpo.GpoStatus
    Description = [string]$gpo.Description
    CreationTime = if ($null -ne $gpo.CreationTime) {{ $gpo.CreationTime.ToString('o') }} else {{ $null }}
    ModificationTime = if ($null -ne $gpo.ModificationTime) {{ $gpo.ModificationTime.ToString('o') }} else {{ $null }}
    ComputerVersion = if ($null -ne $gpo.Computer -and $null -ne $gpo.Computer.DSVersion) {{ [string]$gpo.Computer.DSVersion }} else {{ '0' }}
    UserVersion = if ($null -ne $gpo.User -and $null -ne $gpo.User.DSVersion) {{ [string]$gpo.User.DSVersion }} else {{ '0' }}
}}
";

            return ExecuteAsync<GroupPolicyItemViewModel>(
                domain, body, cancellationToken);
        }

        public async Task CreateAsync(
            string domain,
            string name,
            string description,
            CancellationToken cancellationToken = default)
        {
            var safeName = EscapePowerShell(name.Trim());
            var safeDescription = EscapePowerShell(description.Trim());

            var body = $@"
New-GPO `
    -Name '{safeName}' `
    -Domain $domain `
    -Comment '{safeDescription}' `
    -ErrorAction Stop | Out-Null

$result = [PSCustomObject]@{{ Success = $true }}
";

            await ExecuteAsync<JsonElement>(
                domain, body, cancellationToken);
        }

        public async Task UpdateAsync(
            string domain,
            Guid id,
            string name,
            string description,
            CancellationToken cancellationToken = default)
        {
            var safeName = EscapePowerShell(name.Trim());
            var safeDescription = EscapePowerShell(description.Trim());

            var body = $@"
$guid = [Guid]'{id}'

$gpo = Get-GPO -Guid $guid -Domain $domain -ErrorAction Stop

if ($gpo.DisplayName -ne '{safeName}') {{
    Rename-GPO `
        -Guid $guid `
        -TargetName '{safeName}' `
        -Domain $domain `
        -ErrorAction Stop | Out-Null
}}

Set-GPO `
    -Guid $guid `
    -Domain $domain `
    -Comment '{safeDescription}' `
    -ErrorAction Stop | Out-Null

$result = [PSCustomObject]@{{ Success = $true }}
";

            await ExecuteAsync<JsonElement>(
                domain, body, cancellationToken);
        }

        public async Task DeleteAsync(
            string domain,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var body = $@"
Remove-GPO `
    -Guid ([Guid]'{id}') `
    -Domain $domain `
    -ErrorAction Stop

$result = [PSCustomObject]@{{ Success = $true }}
";

            await ExecuteAsync<JsonElement>(
                domain, body, cancellationToken);
        }

        private static string EscapePowerShell(string value)
        {
            return value.Replace("'", "''");
        }

        private static async Task<T?> ExecuteAsync<T>(
            string domain,
            string command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(domain))
                throw new ArgumentException("Не указан домен.");

            var safeDomain = EscapePowerShell(domain);

            var script = $@"
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

try {{
    Import-Module GroupPolicy -ErrorAction Stop

    $domain = '{safeDomain}'

    {command}

    $json = ConvertTo-Json -InputObject $result -Depth 8 -Compress
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)
    [Console]::Out.Write([Convert]::ToBase64String($bytes))
}}
catch {{
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}}
";

            var encodedScript = Convert.ToBase64String(
                Encoding.Unicode.GetBytes(script));

            using var process = new Process();

            process.StartInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments =
                    $"-NoLogo -NoProfile -NonInteractive -EncodedCommand {encodedScript}",

                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,

                // Вывод Base64 состоит только из ASCII-символов.
                StandardOutputEncoding = Encoding.ASCII,
                StandardErrorEncoding = Encoding.UTF8
            };

            process.Start();

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();

            using var timeout =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken);

            timeout.CancelAfter(TimeSpan.FromSeconds(60));

            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                try
                {
                    if (!process.HasExited)
                        process.Kill(true);
                }
                catch
                {
                    // Процесс уже мог завершиться.
                }

                if (cancellationToken.IsCancellationRequested)
                    throw;

                throw new TimeoutException(
                    "Превышено время ожидания ответа PowerShell (60 секунд).");
            }

            var output = (await outputTask).Trim();
            var error = await errorTask;

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    string.IsNullOrWhiteSpace(error)
                        ? "Ошибка выполнения PowerShell."
                        : error.Trim());
            }

            if (string.IsNullOrWhiteSpace(output))
                return default;

            try
            {
                var bytes = Convert.FromBase64String(output);
                var json = Encoding.UTF8.GetString(bytes);

                return JsonSerializer.Deserialize<T>(json, JsonOptions);
            }
            catch (FormatException ex)
            {
                var preview = output.Length > 500
                    ? output[..500]
                    : output;

                throw new InvalidOperationException(
                    $"PowerShell вернул данные в неожиданном формате. " +
                    $"Длина ответа: {output.Length}. " +
                    $"Начало ответа: [{preview}]. " +
                    $"Ошибка декодирования: {ex.Message}");
            }
            catch (JsonException)
            {
                throw new InvalidOperationException(
                    "Не удалось обработать ответ PowerShell.");
            }
        }
    }
}
