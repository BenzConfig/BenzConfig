using System.Threading;
using System.Windows;

namespace benzconfig
{
    public partial class App : Application
    {
        private static Mutex? _mutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            const string mutexName = "BENZCONFIG_MUTEX";

            _mutex = new Mutex(true, mutexName, out bool createdNew);

            if (!createdNew)
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;

                var alert = new AlertWindow("Программа уже запущена.");
                alert.ShowDialog();

                Shutdown();
                return;
            }

            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _mutex?.ReleaseMutex();
            _mutex?.Dispose();
            base.OnExit(e);
        }
    }
}
