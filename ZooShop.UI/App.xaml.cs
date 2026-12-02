using System.Windows;
using System.Windows.Threading;
using ZooShop.Core.Logging;

namespace ZooShop.UI;

public partial class App : Application
{
    /// <summary>
    /// Останній рубіж: будь-яка неперехоплена помилка записується в журнал,
    /// а програма не закривається аварійно.
    /// </summary>
    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Logger.Error("Неперехоплена помилка", e.Exception);
        MessageBox.Show("Сталася непередбачена помилка:\n" + e.Exception.Message,
                        "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
