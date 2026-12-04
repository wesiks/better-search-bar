using System.Diagnostics;
using System.Runtime.Versioning;

namespace BetterSearchBar.Core;

public enum ServiceCommandStatus
{
    Success,
    AccessDenied,
    Failed
}

public readonly record struct ServiceCommandResult(ServiceCommandStatus Status, int ExitCode = 0);

public interface IServiceController
{
    bool IsServiceRunning(string serviceName);
    ServiceCommandResult ConfigureStartMode(string serviceName, string startMode);
    ServiceCommandResult StartService(string serviceName, TimeSpan waitTimeout);
}

[SupportedOSPlatform("windows")]
public sealed class WindowsServiceController : IServiceController
{
    private const int ErrorAccessDenied = 5;
    private const int ErrorServiceAlreadyRunning = 1056;

    public static WindowsServiceController Instance { get; } = new();

    public bool IsServiceRunning(string serviceName)
    {
        var (exitCode, output) = RunSc($"query {serviceName}");
        return exitCode == 0 && output.Contains("RUNNING", StringComparison.OrdinalIgnoreCase);
    }

    public ServiceCommandResult ConfigureStartMode(string serviceName, string startMode)
    {
        var (exitCode, _) = RunSc($"config {serviceName} start= {startMode}");
        return MapExitCode(exitCode);
    }

    public ServiceCommandResult StartService(string serviceName, TimeSpan waitTimeout)
    {
        var (exitCode, _) = RunSc($"start {serviceName}");
        if (exitCode == ErrorServiceAlreadyRunning)
        {
            return new ServiceCommandResult(ServiceCommandStatus.Success, exitCode);
        }

        var result = MapExitCode(exitCode);
        if (result.Status != ServiceCommandStatus.Success)
        {
            return result;
        }

        var deadline = DateTime.UtcNow + waitTimeout;
        while (DateTime.UtcNow < deadline)
        {
            if (IsServiceRunning(serviceName))
            {
                return new ServiceCommandResult(ServiceCommandStatus.Success, 0);
            }

            Thread.Sleep(250);
        }

        return new ServiceCommandResult(ServiceCommandStatus.Success, 0);
    }

    private static ServiceCommandResult MapExitCode(int exitCode) => exitCode switch
    {
        0 => new(ServiceCommandStatus.Success, 0),
        ErrorAccessDenied => new(ServiceCommandStatus.AccessDenied, exitCode),
        _ => new(ServiceCommandStatus.Failed, exitCode)
    };

    private static (int ExitCode, string Output) RunSc(string arguments)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "sc.exe",
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null) return (-1, string.Empty);

            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return (process.ExitCode, output);
        }
        catch
        {
            return (-1, string.Empty);
        }
    }
}
