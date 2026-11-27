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
            Console.WriteLine($"Active playback devices ({devices.Count}):");
            foreach (var d in devices)
            {
                string mark = d.IsDefault ? "*" : " ";
                string type = d.IsHeadphones ? Strings.Headphones : Strings.Speakers;
                Console.WriteLine($" [{mark}] {d.Name} ({type})");
            }
            var vol = audio.GetDefaultVolume();
            if (vol.HasValue)
            {
                Console.WriteLine($"Current volume: {vol.Value.VolumePercent}% (Muted: {vol.Value.IsMuted})");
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
