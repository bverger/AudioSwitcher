using System.Runtime.InteropServices;

namespace AudioSwitcher;

internal static class Program
{
    private const string MutexName = @"Local\AudioSwitcher_SingleInstance_Mutex";

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int dwProcessId);

    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length > 0 && args[0].Equals("--list", StringComparison.OrdinalIgnoreCase))
        {
            AttachConsole(-1);
            using var audio = new AudioManager();
            var devices = audio.GetPlaybackDevices();
            Console.WriteLine($"Dispositivos de salida activos ({devices.Count}):");
            foreach (var d in devices)
            {
                string mark = d.IsDefault ? "*" : " ";
                string type = d.IsHeadphones ? "Auriculares" : "Altavoces";
                Console.WriteLine($" [{mark}] {d.Name} ({type})");
            }
            var vol = audio.GetDefaultVolume();
            if (vol.HasValue)
            {
                Console.WriteLine($"Volumen actual: {vol.Value.VolumePercent}% (Mute: {vol.Value.IsMuted})");
            }
            return;
        }

        using var mutex = new Mutex(true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}
