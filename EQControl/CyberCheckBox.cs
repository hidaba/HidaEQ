using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EQControl;

/// <summary>
/// CheckBox owner-drawn in stile Cyberpunk Industrial: box quadrato con angoli
/// arrotondati, riempimento ciano quando selezionato, focus visibile.
/// Mantiene il comportamento nativo (click, Space, CheckedChanged, AutoSize).
/// </summary>
public sealed class CyberCheckBox : CheckBox
{
	private bool _hot;

	public CyberCheckBox()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
		FlatStyle = FlatStyle.Flat;
		BackColor = Color.Transparent;
		ForeColor = UIStyle.TextPrimary;
		AccessibleRole = AccessibleRole.CheckButton;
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

	protected override void OnGotFocus(EventArgs e)
	{
		Invalidate();
		base.OnGotFocus(e);
	}

	protected override void OnLostFocus(EventArgs e)
	{
		Invalidate();
		base.OnLostFocus(e);
	}

	protected override void OnCheckedChanged(EventArgs e)
	{
		Invalidate();
		base.OnCheckedChanged(e);
	}

	/// <summary>
	/// Il layout nativo riserva al glifo circa 13 px; il nostro box + gap ne
	/// occupano di piu', quindi AutoSize va allargato per non troncare il testo.
	/// </summary>
	public override Size GetPreferredSize(Size proposedSize)
	{
		Size size = base.GetPreferredSize(proposedSize);
		size.Width += 10;
		return size;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		// Con UserPaint+AllPaintingInWmPaint WM_ERASEBKGND non viene gestito:
		// senza questo repaint del backdrop il controllo lascia dietro di se'
		// i pixel del frame precedente (testo duplicato/illeggibile).
		OnPaintBackground(e);
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.PixelOffsetMode = PixelOffsetMode.Half;

		int box = 15;
		Rectangle boxRect = new Rectangle(1, (Height - box) / 2, box, box);
		using (GraphicsPath path = UIStyle.RoundedPath(boxRect, 4))
		{
			using (SolidBrush back = new SolidBrush(Checked ? UIStyle.Accent : UIStyle.BackgroundDeep))
			{
				g.FillPath(back, path);
			}
			Color edge = Focused ? UIStyle.Focus : (_hot ? UIStyle.PrimaryHover : UIStyle.Border);
			using Pen pen = new Pen(edge, 1.4f);
			g.DrawPath(pen, path);
		}

		if (Checked)
		{
			using Pen check = new Pen(UIStyle.OnAccentText, 2f);
			check.StartCap = LineCap.Round;
			check.EndCap = LineCap.Round;
			g.DrawLines(check, new Point[]
			{
				new Point(boxRect.Left + 3, boxRect.Top + 8),
				new Point(boxRect.Left + 6, boxRect.Top + 11),
				new Point(boxRect.Left + 12, boxRect.Top + 4)
			});
		}

		Rectangle textRect = new Rectangle(box + 4, 0, Math.Max(1, Width - box - 4), Height);
		TextRenderer.DrawText(g, Text, Font, textRect, Enabled ? UIStyle.TextPrimary : UIStyle.DisabledText, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
		if (Focused)
		{
			using Pen focus = new Pen(UIStyle.Alpha(UIStyle.Focus, 120), 1f);
			g.DrawRectangle(focus, 0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
		}
	}
}
