// L3 Debloat by soybean_alien
// GPL-3.0 License
namespace L3Debloat;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args is [Autostart.OnArgument]) // from the installer
        {
            if (!Autostart.Available) return 1;
            Autostart.IsOn = true;
            return 0;
        }
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, "L3Debloat.Show");
        using var single = new Mutex(true, "L3Debloat.SingleInstance", out bool first);
        if (!first)
        {
            show.Set(); // the running copy opens its window
            return 0;
        }
        ApplicationConfiguration.Initialize();
        var form = new MainForm(startInTray: args.Contains(Autostart.TrayArgument));
        var waiting = ThreadPool.RegisterWaitForSingleObject(show, (_, _) =>
        {
            try { form.BeginInvoke(form.Restore); }
            catch (InvalidOperationException) { } // it is closing
        }, null, Timeout.Infinite, executeOnlyOnce: false);
        Application.Run(form);
        waiting.Unregister(null);
        return 0;
    }
}
