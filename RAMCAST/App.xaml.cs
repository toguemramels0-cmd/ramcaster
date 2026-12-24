using System.Windows;
using System.Windows.Threading;

namespace RAMCAST;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (s, args) =>
        {
            MessageBox.Show(
                "RAMCAST a rencontré une erreur inattendue :\n\n" + args.Exception.Message,
                "RAMCAST", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
    }
}
