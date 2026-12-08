using System;
using System.Windows;

namespace O2_iPhone_Extractor;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            System.Windows.MessageBox.Show(
                "An unexpected error occurred. The application will stay open where possible.\n\n" + args.Exception,
                "O2 iPhone Extractor",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };
        base.OnStartup(e);
    }
}
