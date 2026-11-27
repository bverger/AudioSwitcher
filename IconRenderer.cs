using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace AudioSwitcher;

public static class IconRenderer
{
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);

    public static bool IsLightTaskbar()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("SystemUsesLightTheme") is int value)
            {
                return value == 1;
            }
        }
        catch
        {
            // Default to dark taskbar
        }
        return false;
    }

    public static Icon CreateTrayIcon(bool isHeadphones)
    {
        bool lightTaskbar = IsLightTaskbar();
        Color primaryColor = lightTaskbar ? Color.FromArgb(24, 24, 28) : Color.FromArgb(245, 245, 250);
        Color accentColor = isHeadphones
            ? Color.FromArgb(56, 189, 248)   // Sky blue for headphones
            : Color.FromArgb(52, 211, 153);  // Emerald green for speakers

        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            if (isHeadphones)
            {
                DrawHeadphones(g, primaryColor, accentColor);
            }
            else
            {
                DrawSpeaker(g, primaryColor, accentColor);
            }
        }

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static void DrawSpeaker(Graphics g, Color primary, Color accent)
    {
        using var fillBrush = new SolidBrush(primary);
        var speakerPoly = new PointF[]
        {
            new(4, 12),
            new(10, 12),
            new(18, 5),
            new(18, 27),
            new(10, 20),
            new(4, 20)
        };
        g.FillPolygon(fillBrush, speakerPoly);

        using var wavePen = new Pen(accent, 2.6f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawArc(wavePen, 16, 10, 8, 12, -55, 110);
        g.DrawArc(wavePen, 19, 6, 10, 20, -55, 110);
    }

    private static void DrawHeadphones(Graphics g, Color primary, Color accent)
    {
        using var bandPen = new Pen(primary, 3.0f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawArc(bandPen, 5, 5, 22, 22, 180, 180);

        using var cupBrush = new SolidBrush(accent);
        using var pathLeft = CreateRoundedRect(new RectangleF(3, 15, 7, 12), 3);
        using var pathRight = CreateRoundedRect(new RectangleF(22, 15, 7, 12), 3);
        g.FillPath(cupBrush, pathLeft);
        g.FillPath(cupBrush, pathRight);
    }

    private static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
    {
        float d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
