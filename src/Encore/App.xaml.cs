using System.Threading;
using System.Windows;

namespace Encore;

public partial class App : Application
{
    private Mutex? _onlyCopy;
    private Conductor? _conductor;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _onlyCopy = new Mutex(true, "EncoreApp", out var isFirst);
        if (!isFirst) { Shutdown(); return; }

        // One failed click or animation should not take the whole app down.
        DispatcherUnhandledException += (_, args) => { Log.Error(args.Exception); args.Handled = true; };
        try
        {
            _conductor = await Conductor.CreateAsync(Settings.Load());
            _conductor.Start();
        }
        catch (Exception error)
        {
            Log.Error(error);
            MessageBox.Show($"Encore could not start.\n\n{error.Message}\n\nDetails are in {Log.FilePath}", "Encore");
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _conductor?.Dispose();
        _onlyCopy?.Dispose();
        base.OnExit(e);
    }
}
