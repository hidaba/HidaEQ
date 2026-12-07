using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace EQControl;

/// <summary>
/// Finestra "Informazioni": identità dell'app, versione, device e protocollo.
/// Usa esclusivamente i token di <see cref="UIStyle"/> e il tema scuro comune.
/// </summary>
public sealed class AboutForm : Form
{
	private readonly PictureBox iconBox;

	private readonly Label lblTitle;

	private readonly Label lblSubtitle;

	private readonly Label lblTag;

	private readonly Label lblDetails;

	private readonly Label lblFooter;

	private readonly Button btnClose;

	private Bitmap iconBitmap;

	public AboutForm()
	{
		SuspendLayout();
		AutoScaleDimensions = new SizeF(96F, 96F);
		AutoScaleMode = AutoScaleMode.Dpi;
		ClientSize = new Size(500, 360);
		FormBorderStyle = FormBorderStyle.FixedSingle;
		MaximizeBox = false;
		MinimizeBox = false;
		ShowInTaskbar = false;
		StartPosition = FormStartPosition.CenterParent;
		Text = "Informazioni su ]-[iDaEQ";

		iconBox = new PictureBox
		{
			AccessibleName = "Icona ]-[iDaEQ",
			BackColor = Color.Transparent,
			Location = new Point(28, 28),
			Size = new Size(80, 80),
			SizeMode = PictureBoxSizeMode.Zoom,
			TabStop = false,
		};

		lblTitle = new Label
		{
			AccessibleName = "Nome applicazione",
			AutoSize = true,
			Font = UIStyle.FontDisplay,
			Location = new Point(124, 24),
			Text = "]-[iDaEQ",
		};

		lblSubtitle = new Label
		{
			AccessibleName = "Descrizione applicazione",
			AutoSize = true,
			Font = UIStyle.FontTitle,
			Location = new Point(126, 60),
			Text = "Equalizzatore grafico 31 bande · 4 canali",
		};

		lblTag = new Label
		{
			AccessibleName = "Stile interfaccia",
			AutoSize = true,
			Font = UIStyle.FontMonoSmall,
			Location = new Point(126, 86),
			Text = "CYBERPUNK INDUSTRIAL / CONTROL ROOM",
		};

		lblDetails = new Label
		{
			AccessibleName = "Informazioni su versione, device e protocollo",
			Font = UIStyle.FontBase,
			Location = new Point(28, 140),
			Size = new Size(444, 150),
			Text = BuildDetails(),
			UseMnemonic = false,
		};

		lblFooter = new Label
		{
			AccessibleName = "Copyright",
			AutoSize = true,
			Font = UIStyle.FontSmall,
			Location = new Point(28, 318),
			Text = "© 2020 ]-[iDaEQ · WinForms · GDI+ · net472",
		};

		btnClose = new Button
		{
			AccessibleDescription = "Chiude la finestra Informazioni",
			AccessibleName = "Chiudi",
			DialogResult = DialogResult.OK,
			Font = UIStyle.FontBold,
			Location = new Point(388, 308),
			Size = new Size(88, 32),
			TabIndex = 0,
			Text = "Chiudi",
			UseVisualStyleBackColor = false,
		};

		Controls.Add(iconBox);
		Controls.Add(lblTitle);
		Controls.Add(lblSubtitle);
		Controls.Add(lblTag);
		Controls.Add(lblDetails);
		Controls.Add(lblFooter);
		Controls.Add(btnClose);

		AcceptButton = btnClose;
		CancelButton = btnClose;

		Icon appIcon = AppIcon.Get();
		if (appIcon != null)
		{
			iconBitmap = appIcon.ToBitmap();
			iconBox.Image = iconBitmap;
		}

		UIStyle.ApplyTheme(this);
		AppIcon.Apply(this);
		lblTitle.ForeColor = UIStyle.Accent;
		lblSubtitle.ForeColor = UIStyle.TextPrimary;
		lblTag.ForeColor = UIStyle.Secondary;
		lblDetails.ForeColor = UIStyle.TextSecondary;
		lblFooter.ForeColor = UIStyle.TextMuted;
		UIStyle.SetState(btnClose, "Chiudi", UIStyle.Accent);
		ResumeLayout(false);
		PerformLayout();
	}

	private static string BuildDetails()
	{
		Version version = Assembly.GetExecutingAssembly().GetName().Version;
		string versionText = (version != null) ? version.ToString() : "1.0.0.0";
		return "Versione " + versionText + "\r\n"
			+ "Device: VID 0x0483 / PID 0x8462 · report HID 64 byte\r\n"
			+ "Protocollo: A5 5A 21 · comandi 29-55\r\n"
			+ "DSP: 31 bande × 4 canali · guadagno −12…+12 dB\r\n"
			+ "\r\n"
			+ "Bypass EQ globale, slot A/B e transizioni fluide dei preset.";
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		using GraphicsPath frame = UIStyle.NotchedPath(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), 12, 22);
		using (Pen border = new Pen(UIStyle.Border))
		{
			g.DrawPath(border, frame);
		}
		int lineY = 124;
		using (Pen accent = new Pen(UIStyle.Accent, 2f))
		{
			g.DrawLine(accent, 28, lineY, 168, lineY);
		}
		using (Pen secondary = new Pen(UIStyle.Secondary, 2f))
		{
			g.DrawLine(secondary, 176, lineY, 232, lineY);
		}
		using (Pen separator = new Pen(UIStyle.Alpha(UIStyle.Border, 190), 1f))
		{
			g.DrawLine(separator, 240, lineY, Width - 28, lineY);
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			iconBox.Image = null;
			if (iconBitmap != null)
			{
				iconBitmap.Dispose();
				iconBitmap = null;
			}
		}
		base.Dispose(disposing);
	}
}
