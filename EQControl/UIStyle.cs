using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace EQControl;

/// <summary>
/// Design system "Cyberpunk Industrial / Control Room" (skill `csharp-cyberpunk-gui`).
/// Fonte unica di colori, font, raggi e primitive di disegno: nessun colore o font
/// hardcoded fuori da questa classe.
/// </summary>
internal static class UIStyle
{
	// Superfici — Cyberpunk Industrial / Control Room.
	public static readonly Color Background = Color.FromArgb(8, 11, 18);          // #080B12 sfondo principale

	public static readonly Color BackgroundDeep = Color.FromArgb(4, 6, 11);      // #04060B fondo "schermo" EQ / gradienti

	public static readonly Color Surface = Color.FromArgb(17, 24, 39);            // #111827 card/tile/pannelli

	public static readonly Color SurfaceGlass = Color.FromArgb(21, 31, 47);       // #151F2F top del gradiente card

	public static readonly Color SurfaceAlt = Color.FromArgb(27, 38, 54);         // #1B2636 SurfaceElevated: dialog/pulsanti/ComboBox

	public static readonly Color SurfaceHover = Color.FromArgb(32, 52, 74);       // #20344A hover

	public static readonly Color Border = Color.FromArgb(48, 68, 91);             // #30445B separatori/contorni (decorativo; verifica 3:1 se essenziale)

	public static readonly Color GridLine = Color.FromArgb(24, 38, 56);           // griglia statica di sfondo (decorativa)

	// Testo
	public static readonly Color TextPrimary = Color.FromArgb(240, 246, 255);     // #F0F6FF

	public static readonly Color TextSecondary = Color.FromArgb(170, 187, 208);   // #AABBD0

	public static readonly Color TextMuted = Color.FromArgb(132, 150, 172);       // #8496AC (verifica >=4.5:1 testo)

	public static readonly Color OnAccentText = Color.FromArgb(8, 11, 18);        // #080B12 testo scuro su ciano primario

	// Colori di stato / accento
	public static readonly Color Accent = Color.FromArgb(0, 229, 255);            // #00E5FF Primary ciano azioni/selezioni/focus

	public static readonly Color AccentSoft = Color.FromArgb(0, 143, 163);        // #008FA3 pressed; verifica contrasto con `ContrastText`

	public static readonly Color PrimaryHover = Color.FromArgb(101, 240, 255);    // #65F0FF (alias `PrimaryHover`; non usato da `StyleButton` salvo esplicito)

	public static readonly Color Secondary = Color.FromArgb(255, 79, 216);        // #FF4FD8 accento magenta secondario (non usare per tutto)

	public static readonly Color Focus = Accent;                                  // focus tastiera visibile

	public static readonly Color Info = Color.FromArgb(114, 183, 255);            // #72B7FF

	public static readonly Color DisabledSurface = Color.FromArgb(32, 41, 56);    // #202938

	public static readonly Color DisabledText = Color.FromArgb(130, 144, 163);    // #8290A3

	// Danger: testo su superfici scure. DangerFill: sfondo errore. Verifica contrasto effettivo.
	public static readonly Color Danger = Color.FromArgb(255, 85, 119);           // #FF5577 Error

	public static readonly Color DangerFill = Color.FromArgb(197, 48, 74);        // sfondo danger; testo via `ContrastText`

	public static readonly Color Warning = Color.FromArgb(255, 209, 102);         // #FFD166

	public static readonly Color Success = Color.FromArgb(57, 229, 140);          // #39E58C

	// Caratteri
	public static readonly Font FontBase = new Font("Segoe UI", 9F);

	public static readonly Font FontBold = new Font("Segoe UI Semibold", 9F);

	public static readonly Font FontTitle = new Font("Segoe UI Semibold", 10.5F);

	public static readonly Font FontSmall = new Font("Segoe UI", 7.5F);

	public static readonly Font FontWarning = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);

	/// <summary>Font tecnico per readout dB, tag e status (monospace con fallback).</summary>
	public static readonly Font FontMono = CreateMonoFont(8.25F, FontStyle.Regular);

	public static readonly Font FontMonoSmall = CreateMonoFont(7.5F, FontStyle.Regular);

	public static readonly Font FontMonoBold = CreateMonoFont(8.25F, FontStyle.Bold);

	public static readonly Font FontMicro = CreateMonoFont(6.75F, FontStyle.Regular);

	/// <summary>Titoli brevi / brand mark (Segoe UI Semibold, nessun font esterno).</summary>
	public static readonly Font FontDisplay = new Font("Segoe UI Semibold", 15F, FontStyle.Bold);

	private static readonly ConditionalWeakTable<Control, object> Themed = new ConditionalWeakTable<Control, object>();

	private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

	private const int DWMWA_BORDER_COLOR = 34;

	private const int DWMWA_CAPTION_COLOR = 35;

	private static Font CreateMonoFont(float size, FontStyle style)
	{
		try
		{
			Font font = new Font("Consolas", size, style);
			if (string.Equals(font.Name, "Consolas", StringComparison.OrdinalIgnoreCase))
			{
				return font;
			}
			font.Dispose();
		}
		catch (ArgumentException)
		{
		}
		return new Font(FontFamily.GenericMonospace, size, style);
	}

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

	/// <summary>Colore derivato con alpha esplicito (token-derived: nessun colore letterale nei controlli).</summary>
	public static Color Alpha(Color color, int alpha)
	{
		return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), color);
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

	/// <summary>
	/// Card con angolo superiore destro tagliato (taglio geometrico cyberpunk).
	/// </summary>
	public static GraphicsPath NotchedPath(Rectangle r, int radius, int notch)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		int num = radius * 2;
		if (num <= 0 || r.Width < num + notch + 2 || r.Height < num + 2)
		{
			graphicsPath.AddRectangle(r);
			return graphicsPath;
		}
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddLine(r.Right, r.Y + radius, r.Right, r.Bottom - notch);
		graphicsPath.AddLine(r.Right, r.Bottom - notch, r.Right - notch, r.Bottom);
		graphicsPath.AddLine(r.Right - notch, r.Bottom, r.X + radius, r.Bottom);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static void RoundCorners(Control c, int radius)
	{
		if (c.Width <= 0 || c.Height <= 0)
		{
			return;
		}
		using GraphicsPath graphicsPath = RoundedPath(new Rectangle(0, 0, c.Width, c.Height), radius);
		Region old = c.Region;
		c.Region = new Region(graphicsPath);
		old?.Dispose();
	}

	/// <summary>
	/// Attiva il double buffering su controlli nativi (Form/GroupBox) senza
	/// cambiarne il tipo: riduce il flicker del paint personalizzato.
	/// </summary>
	public static void EnableDoubleBuffer(Control control)
	{
		if (control == null)
		{
			return;
		}
		try
		{
			PropertyInfo property = typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
			property?.SetValue(control, true, null);
		}
		catch (Exception)
		{
			// Reflection best-effort: se il runtime non lo consente si resta sul paint standard.
		}
	}

	/// <summary>
	/// Applica il tema cyberpunk all'intero albero di controlli.
	/// </summary>
	public static void ApplyTheme(Control root)
	{
		if (root == null)
		{
			return;
		}
		root.Font = FontBase;
		ApplyTo(root);
	}

	private static void ApplyTo(Control c)
	{
		if (Themed.TryGetValue(c, out _))
		{
			return;
		}
		Themed.Add(c, new object());

		switch (c)
		{
		case Form form:
			form.BackColor = Background;
			form.ForeColor = TextPrimary;
			EnableDoubleBuffer(form);
			form.Paint += delegate(object s, PaintEventArgs e)
			{
				DrawBackdrop(e.Graphics, form.ClientSize);
			};
			ApplyDarkChrome(form);
			break;
		case MenuStrip menu:
			StyleMenuStrip(menu);
			break;
		case GroupBox groupBox:
			StyleGroup(groupBox);
			break;
		case Button button:
			StyleButton(button);
			break;
		case CheckBox checkBox:
			checkBox.FlatStyle = FlatStyle.Flat;
			checkBox.FlatAppearance.BorderColor = Border;
			checkBox.FlatAppearance.CheckedBackColor = Accent;
			checkBox.FlatAppearance.MouseOverBackColor = SurfaceHover;
			checkBox.ForeColor = TextPrimary;
			checkBox.BackColor = Color.Transparent;
			break;
		case ComboBox comboBox:
			StyleComboBox(comboBox);
			break;
		case TextBox textBox:
			textBox.BorderStyle = BorderStyle.None;
			textBox.BackColor = SurfaceAlt;
			textBox.ForeColor = Accent;
			textBox.Font = FontMonoSmall;
			textBox.ReadOnly = true;
			break;
		case StatusStrip statusStrip:
			StyleStatusStrip(statusStrip);
			break;
		case PictureBox pictureBox:
			pictureBox.BackColor = Color.Transparent;
			break;
		case TabControl tabControl:
			StyleTabControl(tabControl);
			break;
		case TabPage tabPage:
			tabPage.BackColor = SurfaceAlt;
			break;
		case TableLayoutPanel:
			c.BackColor = Color.Transparent;
			break;
		case EQBar:
			// Fase 2, feature 4: banda trasparente per la curva sovrapposta.
			c.BackColor = Color.Transparent;
			break;
		case TrackBar trackBar:
			trackBar.BackColor = Surface;
			trackBar.ForeColor = TextSecondary;
			break;
		case HScrollBar hScrollBar:
			hScrollBar.BackColor = Surface;
			hScrollBar.ForeColor = TextSecondary;
			break;
		case VScrollBar vScrollBar:
			vScrollBar.BackColor = Surface;
			vScrollBar.ForeColor = TextSecondary;
			break;
		case UserControl:
			c.BackColor = BackgroundDeep;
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
	/// Sfondo dell'app: gradiente verticale, griglia tecnica statica e due
	/// bande di glow molto discrete (ciano in alto, magenta in basso).
	/// </summary>
	public static void DrawBackdrop(Graphics g, Size size)
	{
		if (size.Width <= 0 || size.Height <= 0)
		{
			return;
		}
		Rectangle bounds = new Rectangle(0, 0, size.Width, size.Height);
		using (LinearGradientBrush background = new LinearGradientBrush(bounds, BackgroundDeep, Background, 90f))
		{
			g.FillRectangle(background, bounds);
		}
		using (Pen grid = new Pen(GridLine))
		{
			for (int x = 0; x < size.Width; x += 32)
			{
				g.DrawLine(grid, x, 0, x, size.Height);
			}
			for (int y = 0; y < size.Height; y += 32)
			{
				g.DrawLine(grid, 0, y, size.Width, y);
			}
		}
		int band = Math.Min(140, size.Height);
		if (band > 0)
		{
			Rectangle top = new Rectangle(0, 0, size.Width, band);
			using (LinearGradientBrush glow = new LinearGradientBrush(top, Alpha(Accent, 24), Alpha(Accent, 0), 90f))
			{
				g.FillRectangle(glow, top);
			}
			Rectangle bottom = new Rectangle(0, size.Height - band, size.Width, band);
			using (LinearGradientBrush glow = new LinearGradientBrush(bottom, Alpha(Secondary, 0), Alpha(Secondary, 18), 90f))
			{
				g.FillRectangle(glow, bottom);
			}
		}
	}

	/// <summary>
	/// Trasforma un GroupBox in una card cyberpunk: gradiente, bordo con angolo
	/// tagliato, rail di accento e titolo con tick ciano.
	/// </summary>
	private static void StyleGroup(GroupBox gb)
	{
		string title = gb.Text;
		gb.Text = string.Empty;
		gb.FlatStyle = FlatStyle.Flat;
		gb.BackColor = Surface;
		gb.ForeColor = TextPrimary;
		EnableDoubleBuffer(gb);
		gb.Paint += delegate(object s, PaintEventArgs e)
		{
			DrawCard(e.Graphics, gb, title);
		};
	}

	private static void DrawCard(Graphics g, Control c, string title)
	{
		if (c.Width < 10 || c.Height < 18)
		{
			return;
		}
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.PixelOffsetMode = PixelOffsetMode.Half;
		Rectangle r = new Rectangle(1, 9, c.Width - 3, c.Height - 11);
		if (r.Width < 8 || r.Height < 8)
		{
			return;
		}
		using (GraphicsPath path = NotchedPath(r, 8, 14))
		{
			Rectangle gradientRect = new Rectangle(r.X, r.Y, r.Width, Math.Max(2, r.Height));
			using (LinearGradientBrush fill = new LinearGradientBrush(gradientRect, SurfaceGlass, Surface, 90f))
			{
				g.FillPath(fill, path);
			}
			using (Pen pen = new Pen(Border))
			{
				g.DrawPath(pen, path);
			}
			using (Pen notch = new Pen(Alpha(Accent, 170)))
			{
				g.DrawLine(notch, r.Right - 1, r.Bottom - 13, r.Right - 14, r.Bottom - 1);
			}
		}
		Rectangle rail = new Rectangle(r.X + 1, r.Y + 10, 2, Math.Max(2, r.Height - 20));
		using (LinearGradientBrush railBrush = new LinearGradientBrush(rail, Accent, Alpha(Accent, 0), 90f))
		{
			g.FillRectangle(railBrush, rail);
		}
		if (string.IsNullOrEmpty(title))
		{
			return;
		}
		string tag = title.ToUpperInvariant();
		SizeF size = g.MeasureString(tag, FontMonoBold);
		float x = 17f;
		using (SolidBrush patch = new SolidBrush(SurfaceGlass))
		{
			g.FillRectangle(patch, x - 7f, 5f, size.Width + 16f, 8f);
		}
		using (SolidBrush accent = new SolidBrush(Accent))
		{
			g.FillRectangle(accent, x - 5f, 7f, 3f, 12f);
		}
		using (SolidBrush text = new SolidBrush(TextPrimary))
		{
			g.DrawString(tag, FontMonoBold, text, x + 2f, 1f);
		}
	}

	private static void StyleComboBox(ComboBox cb)
	{
		cb.FlatStyle = FlatStyle.Flat;
		cb.BackColor = SurfaceAlt;
		cb.ForeColor = TextPrimary;
		cb.DrawMode = DrawMode.OwnerDrawFixed;
		cb.ItemHeight = Math.Max(cb.ItemHeight, 18);
		cb.DrawItem += delegate(object s, DrawItemEventArgs e)
		{
			ComboBox combo = (ComboBox)s;
			bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
			using (SolidBrush back = new SolidBrush(selected ? Accent : SurfaceAlt))
			{
				e.Graphics.FillRectangle(back, e.Bounds);
			}
			if (e.Index >= 0 && e.Index < combo.Items.Count)
			{
				using SolidBrush fore = new SolidBrush(selected ? OnAccentText : TextPrimary);
				e.Graphics.DrawString(combo.Items[e.Index]?.ToString(), FontBase, fore, e.Bounds.X + 5, e.Bounds.Y + 2);
			}
		};
	}

	private static void StyleStatusStrip(StatusStrip statusStrip)
	{
		statusStrip.BackColor = Surface;
		statusStrip.ForeColor = TextSecondary;
		statusStrip.SizingGrip = false;
		statusStrip.Padding = new Padding(6, 2, 6, 2);
		foreach (ToolStripItem item in statusStrip.Items)
		{
			if (item is ToolStripStatusLabel toolStripStatusLabel)
			{
				toolStripStatusLabel.ForeColor = TextSecondary;
			}
		}
		statusStrip.Paint += delegate(object s, PaintEventArgs e)
		{
			int width = statusStrip.Width;
			if (width <= 0)
			{
				return;
			}
			using (LinearGradientBrush line = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, width), 2), Accent, Secondary, 0f))
			{
				e.Graphics.FillRectangle(line, 0, 0, width, 2);
			}
		};
	}

	private static void StyleMenuStrip(MenuStrip menu)
	{
		menu.BackColor = Surface;
		menu.ForeColor = TextPrimary;
		menu.Font = FontBold;
		menu.GripStyle = ToolStripGripStyle.Hidden;
		menu.Padding = new Padding(8, 2, 0, 2);
		menu.ShowItemToolTips = true;
		menu.Renderer = new CyberMenuRenderer();
		foreach (ToolStripItem item in menu.Items)
		{
			StyleMenuItem(item);
		}
	}

	private static void StyleMenuItem(ToolStripItem item)
	{
		item.BackColor = Surface;
		item.ForeColor = TextPrimary;
		if (item is ToolStripMenuItem menuItem)
		{
			menuItem.DropDown.BackColor = SurfaceAlt;
			menuItem.DropDown.ForeColor = TextPrimary;
			menuItem.DropDown.Font = FontBase;
			menuItem.DropDown.Padding = new Padding(2);
			menuItem.DropDown.Renderer = new CyberMenuRenderer();
			foreach (ToolStripItem child in menuItem.DropDownItems)
			{
				StyleMenuItem(child);
			}
		}
	}

	private sealed class CyberMenuColorTable : ProfessionalColorTable
	{
		public override Color MenuStripGradientBegin => Surface;

		public override Color MenuStripGradientEnd => Surface;

		public override Color MenuItemSelected => SurfaceHover;

		public override Color MenuItemSelectedGradientBegin => SurfaceHover;

		public override Color MenuItemSelectedGradientEnd => SurfaceHover;

		public override Color MenuItemBorder => Accent;

		public override Color MenuItemPressedGradientBegin => SurfaceAlt;

		public override Color MenuItemPressedGradientEnd => SurfaceAlt;

		public override Color ToolStripDropDownBackground => SurfaceAlt;

		public override Color ImageMarginGradientBegin => SurfaceAlt;

		public override Color ImageMarginGradientMiddle => SurfaceAlt;

		public override Color ImageMarginGradientEnd => SurfaceAlt;

		public override Color MenuBorder => Border;

		public override Color ToolStripBorder => Border;

		public override Color SeparatorDark => Border;

		public override Color SeparatorLight => Border;

		public override Color ButtonSelectedHighlight => SurfaceHover;

		public override Color ButtonSelectedBorder => Border;
	}

	private sealed class CyberMenuRenderer : ToolStripProfessionalRenderer
	{
		public CyberMenuRenderer()
			: base(new CyberMenuColorTable())
		{
			RoundedEdges = false;
		}

		protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
		{
			e.TextColor = !e.Item.Enabled ? DisabledText : (e.Item.Selected ? Accent : TextPrimary);
			base.OnRenderItemText(e);
		}

		protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
		{
			if (e.ToolStrip is MenuStrip)
			{
				using Pen border = new Pen(Border);
				e.Graphics.DrawLine(border, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
				return;
			}
			base.OnRenderToolStripBorder(e);
		}
	}

	private static void StyleTabControl(TabControl tc)
	{
		tc.DrawMode = TabDrawMode.OwnerDrawFixed;
		tc.SizeMode = TabSizeMode.Fixed;
		tc.ItemSize = new Size(140, 28);
		tc.DrawItem += delegate(object s, DrawItemEventArgs e)
		{
			TabControl tabs = (TabControl)s;
			if (e.Index < 0 || e.Index >= tabs.TabPages.Count)
			{
				return;
			}
			Rectangle r = tabs.GetTabRect(e.Index);
			bool selected = tabs.SelectedIndex == e.Index;
			using (SolidBrush back = new SolidBrush(selected ? SurfaceAlt : Surface))
			{
				e.Graphics.FillRectangle(back, r);
			}
			using (SolidBrush fore = new SolidBrush(selected ? Accent : TextSecondary))
			{
				e.Graphics.DrawString(tabs.TabPages[e.Index].Text, FontBold, fore, r.X + 10, r.Y + 7);
			}
			if (selected)
			{
				using Pen underline = new Pen(Accent, 2f);
				e.Graphics.DrawLine(underline, r.Left + 8, r.Bottom - 2, r.Right - 8, r.Bottom - 2);
			}
		};
	}

	/// <summary>
	/// Pulsante piatto con angoli arrotondati, hover/pressed e sottolineatura
	/// di accento su hover/focus (disegnata sopra il rendering nativo).
	/// </summary>
	public static void StyleButton(Button b)
	{
		b.FlatStyle = FlatStyle.Flat;
		b.UseVisualStyleBackColor = false;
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
		b.Paint += DrawButtonAccent;
		b.MouseEnter += delegate
		{
			b.Invalidate();
		};
		b.MouseLeave += delegate
		{
			b.Invalidate();
		};
		b.GotFocus += delegate
		{
			b.Invalidate();
		};
		b.LostFocus += delegate
		{
			b.Invalidate();
		};
		b.EnabledChanged += delegate
		{
			b.Invalidate();
		};
	}

	private static void DrawButtonAccent(object sender, PaintEventArgs e)
	{
		if (!(sender is Button b) || !b.Enabled)
		{
			return;
		}
		bool hot = b.Focused || b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
		if (!hot)
		{
			return;
		}
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		int y = b.Height - 3;
		if (y < 2)
		{
			return;
		}
		using (Pen pen = new Pen(Alpha(Accent, 180), 2f))
		{
			g.DrawLine(pen, 7, y, Math.Max(8, b.Width - 8), y);
		}
		if (b.Focused)
		{
			using Pen focus = new Pen(Alpha(Accent, 130), 1f);
			g.DrawRectangle(focus, 1, 1, Math.Max(1, b.Width - 3), Math.Max(1, b.Height - 3));
		}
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
		b.Invalidate();
	}

	/// <summary>
	/// Abilita la title bar scura nativa (Win10 1809+/Win11) e, dove supportato,
	/// caption e bordo del colore del tema. Best-effort: su OS precedenti no-op.
	/// </summary>
	public static void ApplyDarkChrome(Form form)
	{
		if (form == null)
		{
			return;
		}
		if (form.IsHandleCreated)
		{
			ApplyChrome(form.Handle);
		}
		else
		{
			form.HandleCreated += delegate
			{
				ApplyChrome(form.Handle);
			};
		}
	}

	private static void ApplyChrome(IntPtr hwnd)
	{
		try
		{
			int enabled = 1;
			DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref enabled, sizeof(int));
			int caption = ColorTranslator.ToWin32(Background);
			DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
			int border = ColorTranslator.ToWin32(Border);
			DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref border, sizeof(int));
		}
		catch (Exception)
		{
			// OS senza DWM/attributi supportati: la chrome resta quella di sistema.
		}
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
