using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EQControl;

/// <summary>
/// Tema grafico moderno (scuro) applicato a tutta l'interfaccia.
/// </summary>
internal static class UIStyle
{
	// Superfici
	public static readonly Color Background = Color.FromArgb(22, 24, 31);

	public static readonly Color Surface = Color.FromArgb(32, 35, 46);

	public static readonly Color SurfaceAlt = Color.FromArgb(45, 49, 64);

	public static readonly Color SurfaceHover = Color.FromArgb(58, 63, 82);

	public static readonly Color Border = Color.FromArgb(62, 67, 88);

	// Testo
	public static readonly Color TextPrimary = Color.FromArgb(240, 242, 248);

	public static readonly Color TextSecondary = Color.FromArgb(155, 162, 184);

	public static readonly Color OnAccentText = Color.FromArgb(20, 22, 28);

	// Colori di stato / accento
	public static readonly Color Accent = Color.FromArgb(64, 156, 255);

	public static readonly Color AccentSoft = Color.FromArgb(38, 110, 190);

	// Danger: testo su superfici scure (contrasto 6,4:1). DangerFill: sfondo per stati di errore (testo bianco 5,0:1).
	public static readonly Color Danger = Color.FromArgb(255, 107, 116);

	public static readonly Color DangerFill = Color.FromArgb(208, 52, 63);

	public static readonly Color Warning = Color.FromArgb(255, 159, 28);

	public static readonly Color Success = Color.FromArgb(64, 178, 92);

	// Caratteri
	public static readonly Font FontBase = new Font("Segoe UI", 9F);

	public static readonly Font FontBold = new Font("Segoe UI Semibold", 9F);

	public static readonly Font FontTitle = new Font("Segoe UI Semibold", 10.5F);

	public static readonly Font FontSmall = new Font("Segoe UI", 7.5F);

	public static readonly Font FontWarning = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);

	/// <summary>
	/// Restituisce un colore di testo leggibile sullo sfondo indicato.
	/// </summary>
	public static Color ContrastText(Color back)
	{
		double light = RelativeLuminance(back);
		double whiteRatio = (1.05) / (light + 0.05);
		double darkRatio = (RelativeLuminance(OnAccentText) + 0.05) / (light + 0.05);
		if (darkRatio > whiteRatio)
		{
			return OnAccentText;
		}
		return TextPrimary;
	}

	private static double RelativeLuminance(Color c)
	{
		static double Channel(int value)
		{
			double v = value / 255.0;
			return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
		}

		return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
	}

	public static GraphicsPath RoundedPath(Rectangle r, int radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		int num = radius * 2;
		if (num <= 0 || r.Width < num || r.Height < num)
		{
			graphicsPath.AddRectangle(r);
			return graphicsPath;
		}
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static void RoundCorners(Control c, int radius)
	{
		if (c.Width > 0 && c.Height > 0)
		{
			using GraphicsPath graphicsPath = RoundedPath(new Rectangle(0, 0, c.Width, c.Height), radius);
			c.Region = new Region(graphicsPath);
		}
	}

	/// <summary>
	/// Applica il tema moderno all'intero albero di controlli.
	/// </summary>
	public static void ApplyTheme(Control root)
	{
		root.Font = FontBase;
		ApplyTo(root);
	}

	private static void ApplyTo(Control c)
	{
		switch (c)
		{
		case Form form:
			form.BackColor = Background;
			form.ForeColor = TextPrimary;
			break;
		case GroupBox groupBox:
			StyleGroup(groupBox);
			break;
		case Button button:
			StyleButton(button);
			break;
		case CheckBox checkBox:
			checkBox.FlatStyle = FlatStyle.Flat;
			checkBox.ForeColor = TextPrimary;
			checkBox.BackColor = Color.Transparent;
			break;
		case ComboBox comboBox:
			comboBox.FlatStyle = FlatStyle.Flat;
			comboBox.BackColor = SurfaceAlt;
			comboBox.ForeColor = TextPrimary;
			break;
		case TextBox textBox:
			textBox.BorderStyle = BorderStyle.None;
			textBox.BackColor = Surface;
			textBox.ForeColor = Accent;
			textBox.ReadOnly = true;
			break;
		case StatusStrip statusStrip:
			statusStrip.BackColor = Surface;
			statusStrip.ForeColor = TextSecondary;
			statusStrip.SizingGrip = false;
			foreach (ToolStripItem item in statusStrip.Items)
			{
				if (item is ToolStripStatusLabel toolStripStatusLabel)
				{
					toolStripStatusLabel.ForeColor = TextSecondary;
				}
			}
			break;
		case PictureBox pictureBox:
			pictureBox.BackColor = Color.Transparent;
			break;
		case TabPage tabPage:
			tabPage.BackColor = SurfaceAlt;
			break;
		case TableLayoutPanel:
			c.BackColor = Color.Transparent;
			break;
		case TrackBar trackBar:
			trackBar.BackColor = Surface;
			trackBar.ForeColor = TextSecondary;
			break;
		case UserControl:
			c.BackColor = Surface;
			break;
		case Panel:
			c.BackColor = Color.Transparent;
			break;
		case Label label:
			label.ForeColor = TextSecondary;
			label.BackColor = Color.Transparent;
			label.BorderStyle = BorderStyle.None;
			break;
		}
		foreach (Control control in c.Controls)
		{
			ApplyTo(control);
		}
	}

	/// <summary>
	/// Trasforma un GroupBox in una "card" moderna con titolo ridisegnato.
	/// </summary>
	private static void StyleGroup(GroupBox gb)
	{
		string title = gb.Text;
		gb.Text = string.Empty;
		gb.FlatStyle = FlatStyle.Flat;
		gb.BackColor = Surface;
		gb.ForeColor = Surface;
		gb.Paint += delegate(object s, PaintEventArgs e)
		{
			DrawCard(e.Graphics, gb, title);
		};
	}

	private static void DrawCard(Graphics g, Control c, string title)
	{
		if (c.Width < 4 || c.Height < 12)
		{
			return;
		}
		g.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle r = new Rectangle(1, 9, c.Width - 3, c.Height - 11);
		using (GraphicsPath graphicsPath = RoundedPath(r, 10))
		using (Pen pen = new Pen(Border))
		{
			g.DrawPath(pen, graphicsPath);
		}
		if (string.IsNullOrEmpty(title))
		{
			return;
		}
		// NB: FontBold è un font statico condiviso, NON va mai inserito in un blocco using
		// altrimenti verrebbe eliminato dopo la prima repaint.
		SizeF sizeF = g.MeasureString(title, FontBold);
		float num = 16f;
		using (SolidBrush brush = new SolidBrush(Surface))
		{
			g.FillRectangle(brush, num - 6f, 7.5f, sizeF.Width + 12f, 4f);
		}
		using (SolidBrush brush2 = new SolidBrush(TextPrimary))
		{
			g.DrawString(title, FontBold, brush2, num - 2f, 0f);
		}
	}

	/// <summary>
	/// Pulsante piatto moderno con angoli arrotondati ed effetto hover.
	/// </summary>
	public static void StyleButton(Button b)
	{
		b.FlatStyle = FlatStyle.Flat;
		b.FlatAppearance.BorderColor = Border;
		b.FlatAppearance.BorderSize = 1;
		b.FlatAppearance.MouseOverBackColor = SurfaceHover;
		b.FlatAppearance.MouseDownBackColor = AccentSoft;
		if (b.BackColor == SystemColors.Control || b.BackColor == Color.White)
		{
			b.BackColor = SurfaceAlt;
		}
		b.ForeColor = ContrastText(b.BackColor);
		b.BackColorChanged += delegate
		{
			b.ForeColor = ContrastText(b.BackColor);
		};
		RoundCorners(b, (b.Height > 40) ? 12 : 8);
		b.Resize += delegate
		{
			RoundCorners(b, (b.Height > 40) ? 12 : 8);
		};
	}

	/// <summary>
	/// Imposta lo stato visivo di un pulsante toggle (testo + colore).
	/// </summary>
	public static void SetState(Button b, string text, Color back)
	{
		b.Text = text;
		b.BackColor = back;
		b.ForeColor = ContrastText(back);
		b.FlatAppearance.BorderColor = (back == SurfaceAlt) ? Border : back;
	}
}
