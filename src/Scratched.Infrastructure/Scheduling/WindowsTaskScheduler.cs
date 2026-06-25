using System.Diagnostics;
using Scratched.Core;

namespace Scratched.Infrastructure.Scheduling;

public sealed class WindowsTaskScheduler : IScheduler
{
    private const string TaskName = "Scratched Daily Sweep";
    private readonly string _executablePath;

    public WindowsTaskScheduler(string executablePath)
    {
        _executablePath = executablePath;
    }

    public Task InstallAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        var days = string.Join(",", settings.ScheduleDays.Select(ToSchtasksDay));
        var time = $"{settings.ScheduleHour:00}:{settings.ScheduleMinute:00}";
        return RunSchtasksAsync(
            $"/Create /F /SC WEEKLY /D {days} /TN \"{TaskName}\" /TR \"\\\"{_executablePath}\\\" --run-scheduled\" /ST {time}",
            cancellationToken);
    }

    public Task RemoveAsync(CancellationToken cancellationToken)
    {
        return RunSchtasksAsync($"/Delete /F /TN \"{TaskName}\"", cancellationToken);
    }

    private static string ToSchtasksDay(DayOfWeek day)
    {
        return day switch
        {
            DayOfWeek.Monday => "MON",
            DayOfWeek.Tuesday => "TUE",
            DayOfWeek.Wednesday => "WED",
            DayOfWeek.Thursday => "THU",
            DayOfWeek.Friday => "FRI",
            DayOfWeek.Saturday => "SAT",
            DayOfWeek.Sunday => "SUN",
            _ => throw new ArgumentOutOfRangeException(nameof(day), day, null)
        };
    }

    private static async Task RunSchtasksAsync(string arguments, CancellationToken cancellationToken)
    {
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = "schtasks.exe",
            Arguments = arguments,
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        });

        if (process is null)
        {
            throw new InvalidOperationException("Could not start schtasks.exe.");
        }

        await process.WaitForExitAsync(cancellationToken);
        if (process.ExitCode != 0)
        {
            var error = await process.StandardError.ReadToEndAsync(cancellationToken);
            throw new InvalidOperationException(error);
        }
    }
}

