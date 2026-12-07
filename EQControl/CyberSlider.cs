using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EQControl;

/// <summary>
/// Slider orizzontale owner-drawn (sostituisce HScrollBar per i volumi).
/// Mantiene l'API usata da <see cref="EQForm"/> (Value, Maximum, LargeChange,
/// ValueChanged, Scroll) ma disegna rail, fill e thumb con i token di
/// <see cref="UIStyle"/>.
/// </summary>
public sealed class CyberSlider : Control
{
    private int _minimum;

    private int _maximum = 80;

    private int _value = 80;

    private int _largeChange = 10;

    private int _smallChange = 1;

    private bool _dragging;

    private bool _hot;

    public CyberSlider()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        TabStop = true;
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.Slider;
    }

    public int Minimum
    {
        get
        {
            return _minimum;
        }
        set
        {
            _minimum = value;
            if (_maximum <= _minimum)
            {
                _maximum = _minimum + 1;
            }
            Value = _value;
            Invalidate();
        }
    }

    public int Maximum
    {
        get
        {
            return _maximum;
        }
        set
        {
            _maximum = value;
            if (_maximum <= _minimum)
            {
                _minimum = _maximum - 1;
            }
            Value = _value;
            Invalidate();
        }
    }

    public int Value
    {
        get
        {
            return _value;
        }
        set
        {
            int clamped = Math.Max(_minimum, Math.Min(_maximum, value));
            if (clamped == _value)
            {
                return;
            }
            _value = clamped;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public int LargeChange
    {
        get
        {
            return _largeChange;
        }
        set
        {
            _largeChange = Math.Max(1, value);
        }
    }

    public int SmallChange
    {
        get
        {
            return _smallChange;
        }
        set
        {
            _smallChange = Math.Max(1, value);
        }
    }

    public event EventHandler ValueChanged;

    /// <summary>Compatibilità con il vecchio handler HScrollBar (oggi vuoto).</summary>
    public event ScrollEventHandler Scroll;

    private Rectangle RailBounds
    {
        get
        {
            int height = 6;
            int inset = 9;
            return new Rectangle(inset, (Height - height) / 2, Math.Max(1, Width - inset * 2), height);
        }
    }

    private int ValueToX(int value)
    {
        Rectangle rail = RailBounds;
        double range = Math.Max(1, _maximum - _minimum);
        double t = (value - _minimum) / range;
        return rail.Left + (int)Math.Round(t * rail.Width);
    }

    protected override bool IsInputKey(Keys keyData)
    {
        Keys key = keyData & Keys.KeyCode;
        if (key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down || key == Keys.PageUp || key == Keys.PageDown || key == Keys.Home || key == Keys.End)
        {
            return true;
        }
        return base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        int step = e.Shift ? _largeChange : _smallChange;
        switch (e.KeyCode)
        {
            case Keys.Right:
            case Keys.Up:
                Value += step;
                break;
            case Keys.Left:
            case Keys.Down:
                Value -= step;
                break;
            case Keys.PageUp:
                Value += _largeChange;
                break;
            case Keys.PageDown:
                Value -= _largeChange;
                break;
            case Keys.Home:
                Value = _minimum;
                break;
            case Keys.End:
                Value = _maximum;
                break;
            default:
                base.OnKeyDown(e);
                return;
        }
        e.Handled = true;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            Focus();
            _dragging = true;
            Capture = true;
            SetFromX(e.X);
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging)
        {
            SetFromX(e.X);
        }
        else
        {
            bool hot = ClientRectangle.Contains(e.Location);
            if (hot != _hot)
            {
                _hot = hot;
                Invalidate();
            }
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _dragging = false;
            Capture = false;
            Invalidate();
            Scroll?.Invoke(this, new ScrollEventArgs(ScrollEventType.EndScroll, _value));
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hot = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hot = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        Value += (e.Delta > 0) ? _smallChange : -_smallChange;
        base.OnMouseWheel(e);
    }

    private void SetFromX(int x)
    {
        Rectangle rail = RailBounds;
        if (rail.Width <= 0)
        {
            return;
        }
        double t = (x - rail.Left) / (double)rail.Width;
        Value = _minimum + (int)Math.Round(t * (_maximum - _minimum));
        Scroll?.Invoke(this, new ScrollEventArgs(ScrollEventType.ThumbTrack, _value));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;

        Rectangle rail = RailBounds;
        using (GraphicsPath railPath = UIStyle.RoundedPath(rail, rail.Height / 2))
        {
            using (SolidBrush back = new SolidBrush(UIStyle.BackgroundDeep))
            {
                g.FillPath(back, railPath);
            }
            using Pen border = new Pen(UIStyle.Border);
            g.DrawPath(border, railPath);
        }

        int valueX = ValueToX(_value);
        Rectangle fill = Rectangle.FromLTRB(rail.Left + 1, rail.Top + 1, Math.Max(rail.Left + 1, valueX), rail.Bottom - 1);
        if (fill.Width > 0)
        {
            using GraphicsPath fillPath = UIStyle.RoundedPath(fill, Math.Min(3, fill.Height / 2));
            using LinearGradientBrush fillBrush = new LinearGradientBrush(new Rectangle(fill.X, fill.Y, Math.Max(2, fill.Width), fill.Height), UIStyle.AccentSoft, UIStyle.Accent, 0f);
            g.FillPath(fillBrush, fillPath);
        }

        int thumbWidth = 10;
        int thumbHeight = Math.Min(18, Math.Max(12, Height - 2));
        Rectangle thumb = new Rectangle(valueX - thumbWidth / 2, (Height - thumbHeight) / 2, thumbWidth, thumbHeight);
        using (GraphicsPath thumbPath = UIStyle.RoundedPath(thumb, 4))
        {
            using (SolidBrush body = new SolidBrush(UIStyle.SurfaceAlt))
            {
                g.FillPath(body, thumbPath);
            }
            Color edge = Focused ? UIStyle.Focus : (_hot || _dragging ? UIStyle.PrimaryHover : UIStyle.Accent);
            using Pen thumbPen = new Pen(edge, 1.4f);
            g.DrawPath(thumbPen, thumbPath);
        }
        using (Pen center = new Pen(UIStyle.Alpha(UIStyle.Accent, 190), 1f))
        {
            g.DrawLine(center, thumb.Left + thumb.Width / 2, thumb.Top + 5, thumb.Left + thumb.Width / 2, thumb.Bottom - 5);
        }
        if (Focused)
        {
            using Pen focus = new Pen(UIStyle.Alpha(UIStyle.Focus, 110), 1f);
            g.DrawRectangle(focus, 0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        }
    }
}
