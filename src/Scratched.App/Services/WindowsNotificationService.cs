using Forms = System.Windows.Forms;
using Scratched.Core;

namespace Scratched.App.Services;

public sealed class WindowsNotificationService : INotificationService
{
    public async Task NotifyRunCompleteAsync(RunRecord run, CancellationToken cancellationToken)
    {
        try
        {
            using var icon = new Forms.NotifyIcon
            {
                Icon = System.Drawing.SystemIcons.Application,
                Text = "Scratched",
                Visible = true
            };

            icon.ShowBalloonTip(
                5000,
                "Scratched finished",
                run.Summary,
                Forms.ToolTipIcon.Info);

            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            icon.Visible = false;
        }
        catch
        {
            // Notifications should never turn a completed sweep into a failed sweep.
        }
    }
}
