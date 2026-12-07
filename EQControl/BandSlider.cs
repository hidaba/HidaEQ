using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EQControl;

/// <summary>
/// Fader verticale per una banda dell'equalizzatore (0..120 raw, 60 = 0 dB).
/// Owner-drawn in stile Cyberpunk Industrial: rail scuro, fill ciano (boost) o
/// blu (cut), thumb con detent di unity e focus visibile. Sostituisce il
/// TrackBar nativo senza cambiare il modello dati di <see cref="EQBar"/>.
/// </summary>
public sealed class BandSlider : Control
{
    private int _minimum;

    private int _maximum = 120;

    private int _value = 60;

    private int _unity = 60;

    private int _largeChange = 10;

    private bool _dragging;

    private bool _hot;

    private bool _dimmed;

    private bool _freehandMode;

    private bool _smoothMode;

    private Point _clickDownLocation;

    private int _lastClickTick = int.MinValue;

    private Point _lastClickLocation;

    /// <summary>Superficie che coordina il disegno a mano libera tra bande adiacenti.</summary>
    public GEQ FreehandSurface { get; set; }

    /// <summary>Indice della banda nel pannello EQ a cui appartiene questo fader.</summary>
    public int BandIndex { get; set; }

    public bool Dimmed
    {
        get
        {
            return _dimmed;
        }
        set
        {
            if (_dimmed != value)
            {
                _dimmed = value;
                Invalidate();
            }
        }
    }

    public BandSlider()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        TabStop = true;
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.Slider;
        AccessibleDescription = "Fader di guadagno della banda, da -12 a +12 dB. 0 dB al centro.";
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
            FreehandSurface?.InvalidateCurve();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Valore che rappresenta 0 dB (detent centrale).</summary>
    public int UnityValue
    {
        get
        {
            return _unity;
        }
        set
        {
            _unity = Math.Max(_minimum, Math.Min(_maximum, value));
            Invalidate();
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

    public event EventHandler ValueChanged;

    private Rectangle RailBounds
    {
        get
        {
            int railWidth = 7;
            int top = 8;
            int height = Math.Max(1, Height - 16);
            return new Rectangle((Width - railWidth) / 2, top, railWidth, height);
        }
    }

    private int ValueToY(int value)
    {
        Rectangle rail = RailBounds;
        double range = Math.Max(1, _maximum - _minimum);
        double t = (value - _minimum) / range;
        return rail.Bottom - (int)Math.Round(t * rail.Height);
    }

    protected override bool IsInputKey(Keys keyData)
    {
        Keys key = keyData & Keys.KeyCode;
        if (key == Keys.Up || key == Keys.Down || key == Keys.Left || key == Keys.Right || key == Keys.PageUp || key == Keys.PageDown || key == Keys.Home || key == Keys.End)
        {
            return true;
        }
        return base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        int step = e.Shift ? _largeChange : 1;
        switch (e.KeyCode)
        {
            case Keys.Up:
            case Keys.Right:
                NotifyInteraction();
                Value += step;
                break;
            case Keys.Down:
            case Keys.Left:
                NotifyInteraction();
                Value -= step;
                break;
            case Keys.PageUp:
                NotifyInteraction();
                Value += _largeChange;
                break;
            case Keys.PageDown:
                NotifyInteraction();
                Value -= _largeChange;
                break;
            case Keys.Home:
                NotifyInteraction();
                Value = _minimum;
                break;
            case Keys.End:
                NotifyInteraction();
                Value = _maximum;
                break;
            case Keys.D0:
            case Keys.NumPad0:
                NotifyInteraction();
                Value = _unity;
                break;
            default:
                base.OnKeyDown(e);
                return;
        }
        e.Handled = true;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && !_dimmed)
        {
            // Rilevamento doppio clic locale: WM_LBUTTONDBLCLK non viene sempre
            // generato (input sintetico nei test), quindi il secondo click
            // ravvicinato nel tempo e nello spazio viene intercettato qui.
            bool localDoubleClick = IsLocalDoubleClick(e);
            _clickDownLocation = e.Location;
            NotifyInteraction();
            FreehandSurface?.NotifyGestureStart();
            Focus();
            _dragging = true;
            _freehandMode = false;
            _smoothMode = false;
            Capture = true;
            if (localDoubleClick)
            {
                // Doppio clic: riporta istantaneamente la banda a 0 dB.
                Value = _unity;
            }
            else if (SmoothDragRequested())
            {
                // Spostamento accoppiato (Shift o toggle "Smooth Drag"): la banda
                // trascinata guida le adiacenti con una campana di pesi.
                _smoothMode = true;
                FreehandSurface?.BeginSmoothDrag(this);
                FreehandSurface?.ApplySmoothDrag(this, ValueFromY(e.Y));
            }
            else
            {
                SetFromY(e.Y);
            }
        }
        base.OnMouseDown(e);
    }

    /// <summary>
    /// True se questo MouseDown completa un doppio clic (stessa posizione e
    /// entro <see cref="SystemInformation.DoubleClickTime"/> dal precedente).
    /// Ogni rilevamento consuma il click precedente così un terzo click riparte.
    /// </summary>
    private bool IsLocalDoubleClick(MouseEventArgs e)
    {
        int now = Environment.TickCount;
        bool paired = _lastClickTick != int.MinValue
            && unchecked(now - _lastClickTick) <= SystemInformation.DoubleClickTime
            && Math.Abs(e.X - _lastClickLocation.X) <= SystemInformation.DoubleClickSize.Width
            && Math.Abs(e.Y - _lastClickLocation.Y) <= SystemInformation.DoubleClickSize.Height;
        _lastClickTick = paired ? int.MinValue : now;
        _lastClickLocation = e.Location;
        return paired;
    }

    private bool SmoothDragRequested()
    {
        if (FreehandSurface == null)
        {
            return false;
        }
        if (FreehandSurface.SmoothDragEnabled)
        {
            return true;
        }
        return (Control.ModifierKeys & Keys.Shift) == Keys.Shift;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging)
        {
            if (_smoothMode)
            {
                FreehandSurface?.ApplySmoothDrag(this, ValueFromY(e.Y));
            }
            else if (FreehandSurface != null)
            {
                Point screen = PointToScreen(e.Location);
                int band = FreehandSurface.BandAtScreenX(screen.X);
                if (_freehandMode || band != BandIndex)
                {
                    if (!_freehandMode)
                    {
                        _freehandMode = true;
                        FreehandSurface.BeginFreehand(this);
                    }
                    FreehandSurface.ApplyFreehand(this, screen);
                    return;
                }
                SetFromY(e.Y);
            }
            else
            {
                SetFromY(e.Y);
            }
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
            // Un trascinamento non deve mai essere accoppiato al click successivo:
            // se il puntatore si è spostato, il prossimo click riparte da zero.
            if (Math.Abs(e.X - _clickDownLocation.X) > SystemInformation.DoubleClickSize.Width
                || Math.Abs(e.Y - _clickDownLocation.Y) > SystemInformation.DoubleClickSize.Height)
            {
                _lastClickTick = int.MinValue;
            }
            _dragging = false;
            Capture = false;
            EndGesture();
            Invalidate();
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if (!Capture && _dragging)
        {
            _dragging = false;
            EndGesture();
        }
        base.OnMouseCaptureChanged(e);
    }

    private void EndGesture()
    {
        if (_freehandMode)
        {
            _freehandMode = false;
            FreehandSurface?.EndFreehand();
        }
        if (_smoothMode)
        {
            _smoothMode = false;
            FreehandSurface?.EndSmoothDrag();
        }
        FreehandSurface?.NotifyGestureEnd();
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
        if (_dragging && _smoothMode)
        {
            // Durante uno spostamento accoppiato la rotella regola il raggio R
            // (feature 3): non deve spostare il valore della banda.
            FreehandSurface?.AdjustSmoothRadius(e.Delta);
            return;
        }
        NotifyInteraction();
        Value += (e.Delta > 0) ? 1 : -1;
        base.OnMouseWheel(e);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && !_dimmed)
        {
            // Doppio clic: riporta istantaneamente la banda a 0 dB.
            NotifyInteraction();
            Value = _unity;
        }
        base.OnMouseDoubleClick(e);
    }

    private void NotifyInteraction()
    {
        FreehandSurface?.NotifyInteraction();
    }

    /// <summary>
    /// Converte la coordinata Y locale del controllo nel valore raw della corsa,
    /// con lo snapping a unity usato dal drag.
    /// </summary>
    private int ValueFromY(int y)
    {
        Rectangle rail = RailBounds;
        if (rail.Height <= 0)
        {
            return _value;
        }
        double t = (rail.Bottom - y) / (double)rail.Height;
        int value = _minimum + (int)Math.Round(t * (_maximum - _minimum));
        if (Math.Abs(value - _unity) <= 2)
        {
            value = _unity;
        }
        return Math.Max(_minimum, Math.Min(_maximum, value));
    }

    private void SetFromY(int y)
    {
        Value = ValueFromY(y);
    }

    /// <summary>
    /// Converte una coordinata Y assoluta (screen) nel valore raw della corsa,
    /// con lo stesso snapping a unity usato dal drag locale.
    /// </summary>
    public int ValueFromScreenY(int screenY)
    {
        Rectangle rail = RailBounds;
        if (rail.Height <= 0)
        {
            return _value;
        }
        Point topLeft = PointToScreen(new Point(rail.Left, rail.Top));
        double t = (topLeft.Y + rail.Height - screenY) / (double)rail.Height;
        int value = _minimum + (int)Math.Round(t * (_maximum - _minimum));
        if (Math.Abs(value - _unity) <= 2)
        {
            value = _unity;
        }
        return Math.Max(_minimum, Math.Min(_maximum, value));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;

        Rectangle rail = RailBounds;
        using (GraphicsPath railPath = UIStyle.RoundedPath(rail, rail.Width / 2))
        {
            using (SolidBrush back = new SolidBrush(UIStyle.BackgroundDeep))
            {
                g.FillPath(back, railPath);
            }
            using Pen border = new Pen(UIStyle.Border);
            g.DrawPath(border, railPath);
        }

        int unityY = ValueToY(_unity);
        using (Pen unity = new Pen(UIStyle.Alpha(UIStyle.TextSecondary, 120), 1f))
        {
            g.DrawLine(unity, rail.Left - 5, unityY, rail.Right + 11, unityY);
        }
        using (Pen tick = new Pen(UIStyle.Alpha(UIStyle.TextMuted, 95), 1f))
        {
            for (int i = 0; i <= 6; i++)
            {
                int y = rail.Bottom - (int)Math.Round(i / 6.0 * rail.Height);
                int length = (i == 3) ? 9 : 4;
                g.DrawLine(tick, rail.Right + 3, y, rail.Right + 3 + length, y);
            }
        }

        int valueY = ValueToY(_value);
        Rectangle fill = Rectangle.FromLTRB(rail.Left + 1, Math.Min(valueY, unityY), rail.Right - 1, Math.Max(valueY, unityY));
        if (fill.Height > 0)
        {
            Color top = (_value >= _unity) ? UIStyle.Accent : UIStyle.Info;
            Color bottom = (_value >= _unity) ? UIStyle.AccentSoft : UIStyle.Alpha(UIStyle.Info, 110);
            using GraphicsPath fillPath = UIStyle.RoundedPath(fill, Math.Min(3, fill.Width / 2));
            using LinearGradientBrush fillBrush = new LinearGradientBrush(new Rectangle(fill.X, fill.Y, fill.Width, Math.Max(2, fill.Height)), top, bottom, 90f);
            g.FillPath(fillBrush, fillPath);
        }

        int thumbWidth = Math.Min(30, Math.Max(16, Width - 6));
        int thumbHeight = 10;
        Rectangle thumb = new Rectangle((Width - thumbWidth) / 2, valueY - thumbHeight / 2, thumbWidth, thumbHeight);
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
            g.DrawLine(center, thumb.Left + 6, thumb.Top + thumb.Height / 2, thumb.Right - 6, thumb.Top + thumb.Height / 2);
        }
        if (Focused)
        {
            using Pen focus = new Pen(UIStyle.Alpha(UIStyle.Focus, 110), 1f);
            g.DrawRectangle(focus, 0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        }
        if (_dimmed)
        {
            using SolidBrush veil = new SolidBrush(UIStyle.Alpha(UIStyle.Background, 160));
            g.FillRectangle(veil, ClientRectangle);
        }
    }
}
