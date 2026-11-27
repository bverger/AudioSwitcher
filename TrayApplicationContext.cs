using Microsoft.Win32;

namespace AudioSwitcher;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly AudioManager _audioManager;
    private readonly AppConfig _config;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _contextMenu;
    private readonly OsdForm _osdForm;
    private readonly TrayWheelHook _wheelHook;
    private readonly SynchronizationContext _uiContext;
    private Icon? _currentIcon;

    public TrayApplicationContext()
    {
        _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _config = AppConfig.Load();
        _audioManager = new AudioManager();
        _osdForm = new OsdForm();

        _contextMenu = new ContextMenuStrip
        {
            ShowImageMargin = true,
            ShowCheckMargin = true
        };
        _contextMenu.Opening += (_, _) => RebuildContextMenu();

        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = _contextMenu,
            Visible = true
        };
        _notifyIcon.MouseClick += OnTrayMouseClick;

        _wheelHook = new TrayWheelHook(_notifyIcon);
        _wheelHook.WheelScrolled += OnTrayWheelScrolled;

        _audioManager.DevicesChanged += OnDevicesChanged;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        UpdateTrayVisuals();
    }

    private void OnTrayWheelScrolled(int wheelDelta)
    {
        // Post to UI thread immediately so the low-level mouse hook never blocks
        _uiContext.Post(_ =>
        {
            try
            {
                int step = wheelDelta > 0 ? 2 : -2;
                var result = _audioManager.AdjustDefaultVolume(step);
                if (result.HasValue)
                {
                    var currentDevice = _audioManager.GetDefaultPlaybackDevice();
                    UpdateTrayVisuals(currentDevice, result.Value.VolumePercent, result.Value.IsMuted);
                    if (_config.ShowPopupOnSwitch)
                    {
                        _osdForm.ShowVolume(currentDevice, result.Value.VolumePercent, result.Value.IsMuted);
                    }
                }
            }
            catch
            {
                // Ignore transient COM errors
            }
        }, null);
    }

    private void OnTrayMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Middle)
        {
            try
            {
                var result = _audioManager.ToggleDefaultMute();
                if (result.HasValue)
                {
                    var currentDevice = _audioManager.GetDefaultPlaybackDevice();
                    UpdateTrayVisuals(currentDevice, result.Value.VolumePercent, result.Value.IsMuted);
                    if (_config.ShowPopupOnSwitch)
                    {
                        _osdForm.ShowVolume(currentDevice, result.Value.VolumePercent, result.Value.IsMuted);
                    }
                }
            }
            catch
            {
                // Ignore errors
            }
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        try
        {
            var nextDevice = _audioManager.SwitchToNextDevice(_config.ExcludedDeviceIds);
            UpdateTrayVisuals(nextDevice);

            if (nextDevice != null && _config.ShowPopupOnSwitch)
            {
                _osdForm.ShowDevice(nextDevice);
            }
        }
        catch (Exception ex)
        {
            _notifyIcon.ShowBalloonTip(2500, "AudioSwitcher", $"No se pudo cambiar el audio: {ex.Message}", ToolTipIcon.Error);
        }
    }

    private void OnDevicesChanged()
    {
        _uiContext.Post(_ => UpdateTrayVisuals(), null);
    }

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General)
        {
            _uiContext.Post(_ => UpdateTrayVisuals(), null);
        }
    }

    private void UpdateTrayVisuals(AudioDeviceInfo? knownDefault = null, int? knownVolume = null, bool? knownMuted = null)
    {
        try
        {
            var current = knownDefault ?? _audioManager.GetDefaultPlaybackDevice();
            bool isHeadphones = current?.IsHeadphones ?? false;

            var newIcon = IconRenderer.CreateTrayIcon(isHeadphones);
            var oldIcon = _currentIcon;
            _currentIcon = newIcon;
            _notifyIcon.Icon = newIcon;
            oldIcon?.Dispose();

            int? vol = knownVolume;
            bool muted = knownMuted ?? false;
            if (!vol.HasValue)
            {
                var volInfo = _audioManager.GetDefaultVolume();
                if (volInfo.HasValue)
                {
                    vol = volInfo.Value.VolumePercent;
                    muted = volInfo.Value.IsMuted;
                }
            }

            string volSuffix = vol.HasValue ? (muted ? " [Mute]" : $" ({vol.Value}%)") : "";
            string tooltip = current != null
                ? $"{current.Name}{volSuffix}"
                : "AudioSwitcher (sin dispositivos)";

            // NotifyIcon.Text limit is 63 characters in WinForms
            _notifyIcon.Text = tooltip.Length > 63 ? tooltip[..(60 - volSuffix.Length)] + "..." + volSuffix : tooltip;
        }
        catch
        {
            // Ignore transient audio service errors
        }
    }

    private void RebuildContextMenu()
    {
        _contextMenu.Items.Clear();

        List<AudioDeviceInfo> devices;
        try
        {
            devices = _audioManager.GetPlaybackDevices();
        }
        catch
        {
            devices = new List<AudioDeviceInfo>();
        }

        var header = new ToolStripMenuItem("Salidas de audio (clic izq. para cambiar)")
        {
            Enabled = false
        };
        _contextMenu.Items.Add(header);

        if (devices.Count == 0)
        {
            _contextMenu.Items.Add(new ToolStripMenuItem("(No hay dispositivos activos)") { Enabled = false });
        }
        else
        {
            foreach (var device in devices)
            {
                var item = new ToolStripMenuItem(device.Name)
                {
                    Checked = device.IsDefault
                };
                item.Click += (_, _) =>
                {
                    try
                    {
                        _audioManager.SetDefaultPlaybackDevice(device.Id);
                        var updated = device with { IsDefault = true };
                        UpdateTrayVisuals(updated);
                        if (_config.ShowPopupOnSwitch)
                        {
                            _osdForm.ShowDevice(updated);
                        }
                    }
                    catch
                    {
                        // Ignore errors
                    }
                };
                _contextMenu.Items.Add(item);
            }
        }

        _contextMenu.Items.Add(new ToolStripSeparator());

        // Submenu to choose which devices participate in 1-click cycle
        var cycleMenu = new ToolStripMenuItem("Dispositivos en el ciclo (1 clic)");
        if (devices.Count == 0)
        {
            cycleMenu.DropDownItems.Add(new ToolStripMenuItem("(Ninguno)") { Enabled = false });
        }
        else
        {
            foreach (var device in devices)
            {
                bool included = !_config.ExcludedDeviceIds.Contains(device.Id);
                var toggleItem = new ToolStripMenuItem(device.Name)
                {
                    Checked = included,
                    CheckOnClick = true
                };
                toggleItem.Click += (_, _) =>
                {
                    if (toggleItem.Checked)
                    {
                        _config.ExcludedDeviceIds.Remove(device.Id);
                    }
                    else
                    {
                        _config.ExcludedDeviceIds.Add(device.Id);
                    }
                    _config.Save();
                };
                cycleMenu.DropDownItems.Add(toggleItem);
            }
        }
        _contextMenu.Items.Add(cycleMenu);

        var popupItem = new ToolStripMenuItem("Mostrar aviso al cambiar")
        {
            Checked = _config.ShowPopupOnSwitch,
            CheckOnClick = true
        };
        popupItem.Click += (_, _) =>
        {
            _config.ShowPopupOnSwitch = popupItem.Checked;
            _config.Save();
        };
        _contextMenu.Items.Add(popupItem);

        var startupItem = new ToolStripMenuItem("Iniciar con Windows")
        {
            Checked = AppConfig.IsStartupEnabled(),
            CheckOnClick = true
        };
        startupItem.Click += (_, _) =>
        {
            AppConfig.SetStartupEnabled(startupItem.Checked);
        };
        _contextMenu.Items.Add(startupItem);

        _contextMenu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("Salir");
        exitItem.Click += (_, _) => ExitThread();
        _contextMenu.Items.Add(exitItem);
    }

    protected override void ExitThreadCore()
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _audioManager.DevicesChanged -= OnDevicesChanged;
        _wheelHook.WheelScrolled -= OnTrayWheelScrolled;
        _wheelHook.Dispose();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _contextMenu.Dispose();
        _osdForm.Dispose();
        _currentIcon?.Dispose();
        _audioManager.Dispose();
        base.ExitThreadCore();
    }
}
