using System.Drawing.Drawing2D;

namespace SwipeHop;

/// <summary>The look shared by the rows in the settings window: a card with an icon, a title and a note, like those in Windows' Settings.</summary>
static class Row
{
    const float TitleHeight = 21, TextLeft = 52;

    /// <param name="right">Room to keep free on the right, at 100% scaling.</param>
    public static void Draw(Graphics g, Control row, string icon, Color iconColor, string title, string note, Color noteColor, float right = 0, bool hover = false, bool focus = false)
    {
        float scale = row.DeviceDpi / 96f, width = row.Width / scale, height = row.Height / scale;
        g.Clear(row.Parent!.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(scale, scale);
        using (var card = Theme.Rounded(new(0.5f, 0.5f, width - 1.5f, height - 1.5f), 6))
        {
            Theme.Fill(g, card, hover ? ControlPaint.Light(Theme.Card, 0.15f) : Theme.Card);
            if (focus)
            {
                using var ring = new Pen(Theme.Text, 2);
                g.DrawPath(ring, card);
            }
        }

        using var icons = new Font("Segoe MDL2 Assets", 19, GraphicsUnit.Pixel);
        using var strong = new Font("Segoe UI Semibold", 14, GraphicsUnit.Pixel);
        using var words = new Font("Segoe UI", 12.5f, GraphicsUnit.Pixel);
        using var iconBrush = new SolidBrush(iconColor);
        using var titleBrush = new SolidBrush(Theme.Text);
        using var noteBrush = new SolidBrush(noteColor);
        using var middle = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        float textWidth = width - TextLeft - right - 14;
        float noteHeight = g.MeasureString(note, words, (int)textWidth).Height;
        float top = (height - TitleHeight - noteHeight) / 2;
        g.DrawString(icon, icons, iconBrush, new RectangleF(10, 0, 36, height), middle);
        g.DrawString(title, strong, titleBrush, TextLeft, top);
        g.DrawString(note, words, noteBrush, new RectangleF(TextLeft, top + TitleHeight, textWidth, noteHeight + 2));
    }
}

/// <summary>Shows a result, such as whether a touchpad was found.</summary>
sealed class InfoRow : Control
{
    string _icon = "", _title = "", _note = "";
    Color _color;

    public InfoRow()
    {
        DoubleBuffered = true;
        AccessibleRole = AccessibleRole.StaticText;
    }

    public void Set(bool good, string title, string note)
    {
        if (_title == title && _note == note) return;
        (_icon, _color, _title, _note) = (good ? "\uE930" : "\uEA39", good ? Theme.Good : Theme.Bad, title, note);
        AccessibleName = $"{title}. {note}";
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e) => Row.Draw(e.Graphics, this, _icon, _color, _title, _note, Theme.Muted);
}

/// <summary>Turns starting with Windows on or off.</summary>
sealed class SwitchRow : CheckBox
{
    bool _hover;

    public SwitchRow()
    {
        Text = "Start with Windows";
        AutoSize = false;
        FlatStyle = FlatStyle.Flat; // Dark mode skips OnPaint for the standard style.
    }

    string Note => Checked ? "Your swipes will be ready each time you sign in." : "After a restart, no swipes will work until you open SwipeHop.";

    protected override void OnCheckedChanged(EventArgs e)
    {
        AccessibleDescription = Note;
        Invalidate();
        base.OnCheckedChanged(e);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Row.Draw(g, this, "\uE7E8", Theme.Text, Text, Note, Checked ? Theme.Muted : Theme.Warning, right: 52, _hover, Focused && ShowFocusCues);
        float scale = DeviceDpi / 96f;
        var track = new RectangleF(Width / scale - 56, Height / scale / 2 - 10, 40, 20);
        using var shape = Theme.Rounded(track, 10);
        if (Checked) Theme.Fill(g, shape, Theme.Accent);
        else
        {
            using var outline = new Pen(Theme.Muted, 1.2f);
            g.DrawPath(outline, shape);
        }
        using var knob = new SolidBrush(Checked ? Color.White : Theme.Muted);
        g.FillEllipse(knob, Checked ? track.Right - 16 : track.X + 4, track.Y + 4, 12, 12);
    }
}

/// <summary>Opens another page.</summary>
sealed class LinkRow : Button
{
    readonly string _note;
    bool _hover;

    public LinkRow(string title, string note)
    {
        Text = title;
        AccessibleDescription = _note = note;
        FlatStyle = FlatStyle.Flat;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Row.Draw(g, this, "\uE768", Theme.Text, Text, _note, Theme.Muted, right: 30, _hover, Focused && ShowFocusCues);
        float scale = DeviceDpi / 96f;
        using var icons = new Font("Segoe MDL2 Assets", 12, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(Theme.Muted);
        using var middle = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("\uE76C", icons, brush, new RectangleF(Width / scale - 40, 0, 28, Height / scale), middle);
    }
}
