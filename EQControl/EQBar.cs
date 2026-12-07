using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace EQControl;

/// <summary>
/// Una banda dell'equalizzatore grafico: readout dB, fader verticale owner-drawn
/// e label di frequenza. Il timer interno mantiene il debounce (100 ms) usato
/// per limitare i Set inviati al dispositivo.
/// </summary>
public class EQBar : UserControl
{
	public delegate void Changed(int index, int value);

	private int _index;

	private int old_value;

	private bool _dimmed;

	private IContainer components = null;

	private TextBox tb_db;

	public Label lb_fre;

	/// <summary>Fader della banda (nome storico mantenuto per compatibilità).</summary>
	public BandSlider EQ_sc;

	private Timer timer1;

	public string FRE_str
	{
		get
		{
			return lb_fre.Text;
		}
		set
		{
			lb_fre.Text = value;
			EQ_sc.AccessibleName = "Guadagno banda " + value;
		}
	}

	public int db_value
	{
		get
		{
			return EQ_sc.Value;
		}
		set
		{
			EQ_sc.Value = value;
		}
	}

	public int Index
	{
		get
		{
			return _index;
		}
		set
		{
			_index = value;
			if (EQ_sc != null)
			{
				EQ_sc.BandIndex = value;
			}
		}
	}

	public event Changed EQChanged;

	public EQBar()
	{
		InitializeComponent();
		// Fase 2, feature 4: la banda diventa trasparente così la curva
		// interpolata disegnata da GEQ risulta continua dietro tutti i fader.
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
		BackColor = Color.Transparent;
		old_value = EQ_sc.Value;
		EQ_sc.AccessibleName = "Guadagno banda " + FRE_str;
	}

	private void timer1_Tick(object sender, EventArgs e)
	{
		if (old_value != EQ_sc.Value)
		{
			old_value = EQ_sc.Value;
			UpdateReadout();
			if (EQChanged != null)
			{
				EQChanged(_index, EQ_sc.Value);
			}
		}
	}

	private void UpdateReadout()
	{
		tb_db.Text = $"{(double)EQ_sc.Value * 0.2 - 12.0:F1}dB";
		tb_db.ForeColor = _dimmed ? UIStyle.DisabledText : ((EQ_sc.Value >= EQ_sc.UnityValue) ? UIStyle.Accent : UIStyle.Info);
	}

	/// <summary>
	/// Imposta il valore senza far scattare <see cref="EQChanged"/>: usato da sync,
	/// transizioni e disegno a mano libera quando l'evento viene gestito a monte.
	/// </summary>
	public void SetValueSilent(int value)
	{
		EQ_sc.Value = value;
		old_value = EQ_sc.Value;
		UpdateReadout();
	}

	/// <summary>Attenua il fader e blocca l'interazione (bypass globale attivo).</summary>
	public void SetDimmed(bool dimmed)
	{
		_dimmed = dimmed;
		Enabled = !dimmed;
		EQ_sc.Dimmed = dimmed;
		lb_fre.ForeColor = dimmed ? UIStyle.DisabledText : UIStyle.TextSecondary;
		UpdateReadout();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && components != null)
		{
			components.Dispose();
		}
		base.Dispose(disposing);
	}

	private void InitializeComponent()
	{
		this.components = new System.ComponentModel.Container();
		this.lb_fre = new System.Windows.Forms.Label();
		this.tb_db = new System.Windows.Forms.TextBox();
		this.EQ_sc = new EQControl.BandSlider();
		this.timer1 = new System.Windows.Forms.Timer(this.components);
		base.SuspendLayout();
		this.lb_fre.AccessibleName = "Frequenza banda";
		this.lb_fre.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.lb_fre.Font = UIStyle.FontSmall;
		this.lb_fre.ForeColor = UIStyle.TextSecondary;
		this.lb_fre.Location = new System.Drawing.Point(0, 189);
		this.lb_fre.Margin = new System.Windows.Forms.Padding(0);
		this.lb_fre.Name = "lb_fre";
		this.lb_fre.Size = new System.Drawing.Size(40, 14);
		this.lb_fre.TabIndex = 5;
		this.lb_fre.Text = "25Hz";
		this.lb_fre.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
		this.tb_db.AccessibleName = "Valore guadagno";
		this.tb_db.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.tb_db.BackColor = UIStyle.SurfaceAlt;
		this.tb_db.Font = UIStyle.FontMonoSmall;
		this.tb_db.ForeColor = UIStyle.Accent;
		this.tb_db.Location = new System.Drawing.Point(1, 1);
		this.tb_db.Margin = new System.Windows.Forms.Padding(0);
		this.tb_db.Name = "tb_db";
		this.tb_db.ReadOnly = true;
		this.tb_db.Size = new System.Drawing.Size(38, 16);
		this.tb_db.TabIndex = 4;
		this.tb_db.Text = "0.0dB";
		this.tb_db.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
		this.EQ_sc.AccessibleName = "Banda EQ";
		this.EQ_sc.BackColor = System.Drawing.Color.Transparent;
		this.EQ_sc.LargeChange = 10;
		this.EQ_sc.Location = new System.Drawing.Point(0, 21);
		this.EQ_sc.Margin = new System.Windows.Forms.Padding(0);
		this.EQ_sc.Maximum = 120;
		this.EQ_sc.Minimum = 0;
		this.EQ_sc.Name = "EQ_sc";
		this.EQ_sc.Size = new System.Drawing.Size(40, 166);
		this.EQ_sc.TabIndex = 3;
		this.EQ_sc.UnityValue = 60;
		this.EQ_sc.Value = 60;
		this.timer1.Enabled = true;
		this.timer1.Interval = 100;
		this.timer1.Tick += new System.EventHandler(this.timer1_Tick);
		base.AutoScaleDimensions = new System.Drawing.SizeF(96f, 96f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
		base.BackColor = UIStyle.BackgroundDeep;
		base.Controls.Add(this.lb_fre);
		base.Controls.Add(this.tb_db);
		base.Controls.Add(this.EQ_sc);
		base.Margin = new System.Windows.Forms.Padding(2);
		base.Name = "EQBar";
		base.Size = new System.Drawing.Size(40, 207);
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
