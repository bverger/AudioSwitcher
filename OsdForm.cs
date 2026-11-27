using System.Drawing.Drawing2D;

namespace AudioSwitcher;

public sealed class OsdForm : Form
{
    private readonly System.Windows.Forms.Timer _hideTimer;
    private readonly System.Windows.Forms.Timer _fadeTimer;
    private string _deviceName = string.Empty;
    private bool _isHeadphones;
    private bool _isVolumeMode;
    private int _volumePercent;
    private bool _isMuted;

    public OsdForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(28, 28, 32);
        Size = new Size(320, 62);

        _fadeTimer = new System.Windows.Forms.Timer { Interval = 25 };
        _fadeTimer.Tick += (_, _) =>
        {
            if (Opacity > 0.08)
            {
                Opacity -= 0.08;
            }
            else
            {
                _fadeTimer.Stop();
                Hide();
                Opacity = 0.96;
            }
        };

        _hideTimer = new System.Windows.Forms.Timer { Interval = 1600 };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            _fadeTimer.Start();
        };
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int WS_EX_NOACTIVATE = 0x08000000;
            const int WS_EX_TOOLWINDOW = 0x00000080;
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    public void ShowDevice(AudioDeviceInfo device)
    {
        _isVolumeMode = false;
        _deviceName = device.Name;
        _isHeadphones = device.IsHeadphones;

        using (var g = CreateGraphics())
        using (var titleFont = new Font("Segoe UI Semibold", 10f))
        {
            var textSize = g.MeasureString(_deviceName, titleFont);
            int targetWidth = Math.Clamp((int)textSize.Width + 80, 240, 420);
            Size = new Size(targetWidth, 62);
        }

        ShowPopup(1600);
    }

    public void ShowVolume(AudioDeviceInfo? device, int volumePercent, bool isMuted)
    {
        _isVolumeMode = true;
        _deviceName = device?.Name ?? Strings.Volume;
        _isHeadphones = device?.IsHeadphones ?? false;
        _volumePercent = Math.Clamp(volumePercent, 0, 100);
        _isMuted = isMuted;

        Size = new Size(280, 66);
        ShowPopup(1200);
    }

    private void ShowPopup(int durationMs)
    {
        UpdateRoundedRegion();

        var workArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
        Location = new Point(workArea.Right - Width - 16, workArea.Bottom - Height - 16);

        _fadeTimer.Stop();
        _hideTimer.Stop();
        _hideTimer.Interval = durationMs;
        Opacity = 0.96;

        if (!Visible)
        {
            Show();
        }

        Invalidate();
        _hideTimer.Start();
    }

    private void UpdateRoundedRegion()
    {
        using var path = CreateRoundedRect(new RectangleF(0, 0, Width, Height), 14);
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using var borderPen = new Pen(Color.FromArgb(65, 255, 255, 255), 1.5f);
        g.DrawRectangle(borderPen, 1, 1, Width - 3, Height - 3);

        Color accent = _isMuted && _isVolumeMode
            ? Color.FromArgb(248, 113, 113)
            : _isHeadphones
                ? Color.FromArgb(56, 189, 248)
                : Color.FromArgb(52, 211, 153);

        using var badgeBrush = new SolidBrush(Color.FromArgb(40, accent));
        g.FillEllipse(badgeBrush, 14, (Height - 36) / 2, 36, 36);

        using var iconFont = new Font("Segoe MDL2 Assets", 14f);
        string glyph = _isVolumeMode && _isMuted
            ? "\uE74F" // Mute glyph
            : _isHeadphones
                ? "\uE7F6" // Headphone glyph
                : "\uE767"; // Speaker glyph

        using var iconBrush = new SolidBrush(accent);
        var glyphSize = g.MeasureString(glyph, iconFont);
        g.DrawString(glyph, iconFont, iconBrush, 14 + (36 - glyphSize.Width) / 2f + 1, (Height - 36) / 2f + (36 - glyphSize.Height) / 2f + 1);

        var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        if (_isVolumeMode)
        {
            // Device name on top
            using var subFont = new Font("Segoe UI", 8.5f);
            using var subBrush = new SolidBrush(Color.FromArgb(175, 175, 185));
            g.DrawString(_deviceName, subFont, subBrush, new RectangleF(60, 11, Width - 115, 18), sf);

            // Percentage on top-right
            using var pctFont = new Font("Segoe UI Semibold", 9.5f);
            using var pctBrush = new SolidBrush(Color.White);
            string pctText = _isMuted ? Strings.Muted : $"{_volumePercent}%";
            var pctSize = g.MeasureString(pctText, pctFont);
            g.DrawString(pctText, pctFont, pctBrush, Width - pctSize.Width - 14, 10);

            // Progress bar track
            float barX = 60;
            float barY = 38;
            float barW = Width - 76;
            float barH = 8;

            using var trackPath = CreateRoundedRect(new RectangleF(barX, barY, barW, barH), 4);
            using var trackBrush = new SolidBrush(Color.FromArgb(55, 255, 255, 255));
            g.FillPath(trackBrush, trackPath);

            float fillW = _isMuted ? 0 : barW * (_volumePercent / 100f);
            if (fillW >= 4)
            {
                using var fillPath = CreateRoundedRect(new RectangleF(barX, barY, fillW, barH), 4);
                using var fillBrush = new SolidBrush(accent);
                g.FillPath(fillBrush, fillPath);
            }
        }
        else
        {
            using var subFont = new Font("Segoe UI", 8.5f);
            using var subBrush = new SolidBrush(Color.FromArgb(165, 165, 175));
            g.DrawString(Strings.AudioOutput, subFont, subBrush, 60, 11);

            using var titleFont = new Font("Segoe UI Semibold", 10f);
            using var titleBrush = new SolidBrush(Color.White);
            var textRect = new RectangleF(60, 29, Width - 74, 24);
            g.DrawString(_deviceName, titleFont, titleBrush, textRect, sf);
        }
    }

    private static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hideTimer.Dispose();
            _fadeTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
