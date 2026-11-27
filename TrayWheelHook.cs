using System.Reflection;
using System.Runtime.InteropServices;

namespace AudioSwitcher;

/// <summary>
/// Listens for mouse wheel scrolling while the cursor is hovering over our NotifyIcon
/// using Windows Raw Input (WM_INPUT), without installing global hooks.
/// </summary>
public sealed class TrayWheelHook : IDisposable
{
    private const int WM_INPUT = 0x00FF;
    private const uint RID_INPUT = 0x10000003;
    private const uint RIM_TYPEMOUSE = 0;
    private const ushort RI_MOUSE_WHEEL = 0x0400;
    private const uint RIDEV_INPUTSINK = 0x00000100;

    private readonly NotifyIcon _notifyIcon;
    private readonly RawInputWindow _inputWindow;
    private DateTime _lastHoverUtc = DateTime.MinValue;
    private Point _lastHoverPoint;
    private bool _disposed;

    public event Action<int>? WheelScrolled;

    public TrayWheelHook(NotifyIcon notifyIcon)
    {
        _notifyIcon = notifyIcon;
        _notifyIcon.MouseMove += OnNotifyIconMouseMove;
        _inputWindow = new RawInputWindow(OnRawMouseWheel);
    }

    private void OnNotifyIconMouseMove(object? sender, MouseEventArgs e)
    {
        _lastHoverUtc = DateTime.UtcNow;
        _lastHoverPoint = Cursor.Position;
    }

    private void OnRawMouseWheel(int delta)
    {
        if (delta == 0)
        {
            return;
        }

        Point cursor = Cursor.Position;
        if (IsCursorOverTrayIcon(cursor))
        {
            WheelScrolled?.Invoke(delta);
        }
    }

    private bool IsCursorOverTrayIcon(Point pt)
    {
        // Primary: exact icon rectangle from Shell_NotifyIconGetRect
        if (TryGetNotifyIconRect(out RECT rect))
        {
            if (pt.X >= rect.Left - 2 && pt.X <= rect.Right + 2 &&
                pt.Y >= rect.Top - 2 && pt.Y <= rect.Bottom + 2)
            {
                return true;
            }
        }

        // Fallback: recent MouseMove directly on our NotifyIcon at nearby coordinates
        if ((DateTime.UtcNow - _lastHoverUtc).TotalMilliseconds <= 1500)
        {
            int dx = Math.Abs(pt.X - _lastHoverPoint.X);
            int dy = Math.Abs(pt.Y - _lastHoverPoint.Y);
            if (dx <= 18 && dy <= 18)
            {
                return true;
            }
        }

        return false;
    }

    private bool TryGetNotifyIconRect(out RECT rect)
    {
        rect = default;
        try
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(NotifyIcon);

            var windowField = type.GetField("_window", flags) ?? type.GetField("window", flags);
            var idField = type.GetField("_id", flags) ?? type.GetField("id", flags);
            if (windowField == null || idField == null)
            {
                return false;
            }

            if (windowField.GetValue(_notifyIcon) is not NativeWindow nativeWindow || nativeWindow.Handle == IntPtr.Zero)
            {
                return false;
            }

            object? idObj = idField.GetValue(_notifyIcon);
            if (idObj == null)
            {
                return false;
            }

            uint id = Convert.ToUInt32(idObj);
            var identifier = new NOTIFYICONIDENTIFIER
            {
                cbSize = (uint)Marshal.SizeOf<NOTIFYICONIDENTIFIER>(),
                hWnd = nativeWindow.Handle,
                uID = id,
                guidItem = Guid.Empty
            };

            return Shell_NotifyIconGetRect(ref identifier, out rect) == 0;
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;

        _notifyIcon.MouseMove -= OnNotifyIconMouseMove;
        _inputWindow.DestroyHandle();
    }

    private sealed class RawInputWindow : NativeWindow
    {
        private readonly Action<int> _onWheel;

        public RawInputWindow(Action<int> onWheel)
        {
            _onWheel = onWheel;
            CreateHandle(new CreateParams());

            var devices = new RAWINPUTDEVICE[]
            {
                new()
                {
                    usUsagePage = 0x01, // Generic Desktop Controls
                    usUsage = 0x02,     // Mouse
                    dwFlags = RIDEV_INPUTSINK,
                    hwndTarget = Handle
                }
            };

            RegisterRawInputDevices(devices, (uint)devices.Length, (uint)Marshal.SizeOf<RAWINPUTDEVICE>());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_INPUT)
            {
                ProcessRawInput(m.LParam);
            }
            base.WndProc(ref m);
        }

        private void ProcessRawInput(IntPtr hRawInput)
        {
            uint size = 0;
            uint headerSize = (uint)Marshal.SizeOf<RAWINPUTHEADER>();
            if (GetRawInputData(hRawInput, RID_INPUT, IntPtr.Zero, ref size, headerSize) != 0 || size == 0)
            {
                return;
            }

            IntPtr buffer = Marshal.AllocHGlobal((int)size);
            try
            {
                if (GetRawInputData(hRawInput, RID_INPUT, buffer, ref size, headerSize) != size)
                {
                    return;
                }

                var raw = Marshal.PtrToStructure<RAWINPUT>(buffer);
                if (raw.header.dwType == RIM_TYPEMOUSE && (raw.mouse.usButtonFlags & RI_MOUSE_WHEEL) != 0)
                {
                    int wheelDelta = (short)raw.mouse.usButtonData;
                    _onWheel(wheelDelta);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NOTIFYICONIDENTIFIER
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public Guid guidItem;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICE
    {
        public ushort usUsagePage;
        public ushort usUsage;
        public uint dwFlags;
        public IntPtr hwndTarget;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTHEADER
    {
        public uint dwType;
        public uint dwSize;
        public IntPtr hDevice;
        public IntPtr wParam;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct RAWMOUSE
    {
        [FieldOffset(0)] public ushort usFlags;
        [FieldOffset(4)] public uint ulButtons;
        [FieldOffset(4)] public ushort usButtonFlags;
        [FieldOffset(6)] public ushort usButtonData;
        [FieldOffset(8)] public uint ulRawButtons;
        [FieldOffset(12)] public int lLastX;
        [FieldOffset(16)] public int lLastY;
        [FieldOffset(20)] public uint ulExtraInformation;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUT
    {
        public RAWINPUTHEADER header;
        public RAWMOUSE mouse;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterRawInputDevices(
        [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] RAWINPUTDEVICE[] pRawInputDevices,
        uint uiNumDevices,
        uint cbSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetRawInputData(
        IntPtr hRawInput,
        uint uiCommand,
        IntPtr pData,
        ref uint pcbSize,
        uint cbSizeHeader);

    [DllImport("shell32.dll")]
    private static extern int Shell_NotifyIconGetRect(ref NOTIFYICONIDENTIFIER identifier, out RECT iconLocation);
}
