using System;
using System.Drawing;
using System.Windows.Forms;

namespace EQControl;

/// <summary>
/// ComboBox con cornice e freccia ridisegnate: il controllo nativo disegna
/// bordo e pulsante con i colori di sistema (chiari) e rompe il tema scuro.
/// Il testo resta gestito dal controllo nativo (stesso BackColor/ForeColor),
/// mentre qui si sovrascrivono solo cornice e area della freccia.
/// </summary>
public sealed class CyberComboBox : ComboBox
{
	private const int WM_PAINT = 0x000F;

	public CyberComboBox()
	{
		FlatStyle = FlatStyle.Flat;
		BackColor = UIStyle.SurfaceAlt;
		ForeColor = UIStyle.TextPrimary;
		DrawMode = DrawMode.OwnerDrawFixed;
	}

	protected override void WndProc(ref Message m)
	{
		base.WndProc(ref m);
		if (m.Msg == WM_PAINT && !DroppedDown)
		{
			PaintChrome();
		}
	}

	private void PaintChrome()
	{
		if (Width < 12 || Height < 10)
		{
			return;
		}
		using (Graphics g = Graphics.FromHwnd(Handle))
		{
			Rectangle client = ClientRectangle;
			int arrowWidth = Math.Min(18, Math.Max(12, Height));
			Rectangle arrow = new Rectangle(client.Right - arrowWidth - 1, 1, arrowWidth, client.Height - 2);

			using (SolidBrush button = new SolidBrush(Enabled ? UIStyle.Surface : UIStyle.BackgroundDeep))
			{
				g.FillRectangle(button, arrow);
			}
			using (Pen separator = new Pen(UIStyle.Border))
			{
				g.DrawLine(separator, arrow.Left, arrow.Top + 1, arrow.Left, arrow.Bottom - 1);
			}

			int cx = arrow.Left + arrow.Width / 2;
			int cy = arrow.Top + arrow.Height / 2;
			using (SolidBrush chevron = new SolidBrush(Enabled ? UIStyle.Accent : UIStyle.DisabledText))
			{
				g.FillPolygon(chevron, new Point[]
				{
					new Point(cx - 4, cy - 2),
					new Point(cx + 4, cy - 2),
					new Point(cx, cy + 3)
				});
			}

			using Pen frame = new Pen(Focused ? UIStyle.Accent : UIStyle.Border);
			g.DrawRectangle(frame, 0, 0, client.Width - 1, client.Height - 1);
		}
	}
}
