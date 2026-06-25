using System.Windows;
using Scratched.App.Services;
using Scratched.Core;
using WpfMessageBox = System.Windows.MessageBox;

namespace Scratched.App;

public partial class App : System.Windows.Application
{
    private AppBootstrapper? _bootstrapper;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _bootstrapper = new AppBootstrapper();

        try
        {
            var command = e.Args.FirstOrDefault(arg => arg.StartsWith("--", StringComparison.OrdinalIgnoreCase));
            if (string.Equals(command, "--smoke-test", StringComparison.OrdinalIgnoreCase))
            {
                await _bootstrapper.SmokeTestAsync();
                Shutdown(0);
                return;
            }

            if (string.Equals(command, "--run-now", StringComparison.OrdinalIgnoreCase)
                || string.Equals(command, "--run-scheduled", StringComparison.OrdinalIgnoreCase)
                || string.Equals(command, "--dry-run", StringComparison.OrdinalIgnoreCase))
            {
                var mode = string.Equals(command, "--dry-run", StringComparison.OrdinalIgnoreCase)
                    ? RunMode.DryRun
                    : RunMode.Live;
                await _bootstrapper.SweepService.RunAsync(mode, null, CancellationToken.None);
                Shutdown(0);
                return;
            }

            var window = new MainWindow(_bootstrapper);
            window.Show();
            if (string.Equals(command, "--open-settings", StringComparison.OrdinalIgnoreCase))
            {
                window.OpenSettings();
            }
        }
        catch (Exception ex)
        {
            WpfMessageBox.Show(ex.Message, "Scratched startup", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
