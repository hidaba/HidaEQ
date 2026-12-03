using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace EQControl;

public class EQBar : UserControl
{
	public delegate void Changed(int index, int value);

	private int _index;

	private int old_value;

	private IContainer components = null;

	private TextBox tb_db;

	public Label lb_fre;

	public TrackBar EQ_sc;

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
		}
	}

	public event Changed EQChanged;

	public EQBar()
	{
		InitializeComponent();
		old_value = EQ_sc.Value;
	}

	private void EQ_sc_Scroll(object sender, EventArgs e)
	{
	}

	private void EQ_sc_ValueChanged(object sender, EventArgs e)
	{
	}

	private void timer1_Tick(object sender, EventArgs e)
	{
		if (old_value != EQ_sc.Value)
		{
			old_value = EQ_sc.Value;
			tb_db.Text = $"{(double)EQ_sc.Value * 0.2 - 12.0:F1}dB";
			if (EQChanged != null)
			{
				EQChanged(_index, EQ_sc.Value);
			}
		}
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
		this.EQ_sc = new System.Windows.Forms.TrackBar();
		this.timer1 = new System.Windows.Forms.Timer(this.components);
		((System.ComponentModel.ISupportInitialize)this.EQ_sc).BeginInit();
		base.SuspendLayout();
		this.lb_fre.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.lb_fre.Font = new System.Drawing.Font("Segoe UI", 7f, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, 0);
		this.lb_fre.ForeColor = UIStyle.TextSecondary;
		this.lb_fre.Location = new System.Drawing.Point(2, 182);
		this.lb_fre.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
		this.lb_fre.Name = "lb_fre";
		this.lb_fre.Size = new System.Drawing.Size(40, 15);
		this.lb_fre.TabIndex = 5;
		this.lb_fre.Text = "25Hz";
		this.lb_fre.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
		this.tb_db.BorderStyle = System.Windows.Forms.BorderStyle.None;
		this.tb_db.BackColor = UIStyle.Surface;
		this.tb_db.Font = new System.Drawing.Font("Segoe UI Semibold", 7.5f, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, 0);
		this.tb_db.ForeColor = UIStyle.Accent;
		this.tb_db.Location = new System.Drawing.Point(0, 2);
		this.tb_db.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.tb_db.Name = "tb_db";
		this.tb_db.ReadOnly = true;
		this.tb_db.Size = new System.Drawing.Size(40, 19);
		this.tb_db.TabIndex = 4;
		this.tb_db.Text = "0dB";
		this.tb_db.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
		this.EQ_sc.BackColor = UIStyle.Surface;
		this.EQ_sc.ForeColor = UIStyle.TextSecondary;
		this.EQ_sc.LargeChange = 1;
		this.EQ_sc.Location = new System.Drawing.Point(0, 23);
		this.EQ_sc.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		this.EQ_sc.Maximum = 120;
		this.EQ_sc.Name = "EQ_sc";
		this.EQ_sc.Orientation = System.Windows.Forms.Orientation.Vertical;
		this.EQ_sc.Size = new System.Drawing.Size(45, 157);
		this.EQ_sc.TabIndex = 3;
		this.EQ_sc.TickFrequency = 5;
		this.EQ_sc.TickStyle = System.Windows.Forms.TickStyle.None;
		this.EQ_sc.Value = 60;
		this.EQ_sc.Scroll += new System.EventHandler(this.EQ_sc_Scroll);
		this.EQ_sc.ValueChanged += new System.EventHandler(this.EQ_sc_ValueChanged);
		this.timer1.Enabled = true;
		this.timer1.Tick += new System.EventHandler(this.timer1_Tick);
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 12f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		base.Controls.Add(this.lb_fre);
		base.Controls.Add(this.tb_db);
		base.Controls.Add(this.EQ_sc);
		base.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
		base.Name = "EQBar";
		base.Size = new System.Drawing.Size(40, 207);
		((System.ComponentModel.ISupportInitialize)this.EQ_sc).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
