using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EQControl;

public class GEQ : UserControl
{
	public delegate void GEQChanged(int index, int value);

	private IContainer components = null;

	private TableLayoutPanel tableLayoutPanel1;

	public event GEQChanged GEQChange;

	/// <summary>
	/// Scatta all'inizio di un'interazione utente con un fader (mouse, tastiera,
	/// rotella) prima che il valore cambi: consente di annullare subito una
	/// transizione in corso senza aspettare il debounce di <see cref="EQBar"/>.
	/// </summary>
	public event Action InteractionStarted;

	private readonly Timer freehandTimer = new Timer();

	private readonly int[] freehandCurrent = new int[31];

	private readonly int[] freehandCommitted = new int[31];

	private bool freehandActive;

	private int freehandLastIndex;

	private int freehandLastValue;

	// --- Fase 2: spostamento accoppiato (Smooth Drag) ---

	private bool smoothDragEnabled;

	private int smoothRadius = 3;

	private readonly int[] smoothStart = new int[31];

	// --- Fase 2: curva interpolata sovrapposta ---

	private bool curveDimmed;

	/// <summary>
	/// Scatta all'inizio di un gesto mouse su un fader (prima del valore):
	/// la UI può registrare subito lo snapshot storico pre-gesto.
	/// </summary>
	public event Action GestureStarted;

	/// <summary>
	/// Scatta alla fine di un gesto mouse (rilascio/perdita capture): la UI
	/// programma lo snapshot storico post-gesto (con piccolo debounce).
	/// </summary>
	public event Action GestureEnded;

	/// <summary>
	/// Il raggio dello spostamento accoppiato è stato regolato con la rotella
	/// durante un drag: la UI allinea il selettore numerico della toolbar.
	/// </summary>
	public event Action<int> SmoothRadiusChanged;

	/// <summary>Toggle "Smooth Drag" della toolbar (Fase 2, feature 3).</summary>
	public bool SmoothDragEnabled
	{
		get
		{
			return smoothDragEnabled;
		}
		set
		{
			smoothDragEnabled = value;
		}
	}

	/// <summary>
	/// Radio R in bande (0..10, default 3) dello spostamento accoppiato:
	/// le bande entro R posizioni ricevono una frazione del movimento.
	/// </summary>
	public int SmoothRadius
	{
		get
		{
			return smoothRadius;
		}
		set
		{
			smoothRadius = Math.Max(0, Math.Min(10, value));
		}
	}

	private void UpdateEQ_BAR(EQBar bar, int b)
	{
		if (bar.InvokeRequired)
		{
			Action<int> method = (int x) =>
			{
				bar.db_value = b;
			};
			bar.Invoke(method, b);
		}
		else
		{
			bar.db_value = b;
		}
	}

	public GEQ()
	{
		InitializeComponent();
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
		this.AccessibleName = "Equalizzatore grafico 31 bande";
		this.AccessibleDescription = "31 fader verticali, da 25 Hz a 16 kHz, guadagno da -12 a +12 dB.";
		UIStyle.EnableDoubleBuffer(this);
		UIStyle.EnableDoubleBuffer(tableLayoutPanel1);
		tableLayoutPanel1.BackColor = System.Drawing.Color.Transparent;
		for (int i = 0; i < 31; i++)
		{
			EQBar eQBar = new EQBar();
			eQBar.Index = i;
			eQBar.FRE_str = glob_para.fre_str[i];
			eQBar.EQ_sc.FreehandSurface = this;
			eQBar.EQ_sc.BandIndex = i;
			eQBar.EQChanged += EQBar_EQChanged;
			tableLayoutPanel1.Controls.Add(eQBar, i, 0);
			freehandCurrent[i] = eQBar.db_value;
			freehandCommitted[i] = eQBar.db_value;
		}
		freehandTimer.Interval = 30;
		freehandTimer.Tick += FreehandTimer_Tick;
	}

	public void Set_Bar_Value(int index, int value)
	{
		foreach (EQBar control in tableLayoutPanel1.Controls)
		{
			if (control.Index == index)
			{
				UpdateEQ_BAR(control, value);
			}
		}
	}

	/// <summary>
	/// Variante di <see cref="Set_Bar_Value"/> che non genera <see cref="GEQChange"/>:
	/// usata da sync, transizioni e disegno a mano libera (l'evento è gestito a monte).
	/// </summary>
	public void Set_Bar_ValueSilent(int index, int value)
	{
		EQBar bar = BarAt(index);
		if (bar != null)
		{
			if (bar.InvokeRequired)
			{
				bar.BeginInvoke(new Action<int, int>(Set_Bar_ValueSilent), index, value);
			}
			else
			{
				bar.SetValueSilent(value);
			}
		}
	}

	/// <summary>Attenua e blocca tutti i fader (bypass globale attivo).</summary>
	public void SetDimmed(bool dimmed)
	{
		if (InvokeRequired)
		{
			BeginInvoke(new Action<bool>(SetDimmed), dimmed);
			return;
		}
		curveDimmed = dimmed;
		foreach (EQBar control in tableLayoutPanel1.Controls)
		{
			control.SetDimmed(dimmed);
		}
		InvalidateCurve();
	}

	private EQBar BarAt(int index)
	{
		return tableLayoutPanel1.GetControlFromPosition(index, 0) as EQBar;
	}

	internal int BandAtScreenX(int screenX)
	{
		int nearest = 0;
		int nearestDistance = int.MaxValue;
		foreach (EQBar control in tableLayoutPanel1.Controls)
		{
			Rectangle bounds = control.RectangleToScreen(control.ClientRectangle);
			if (screenX >= bounds.Left && screenX <= bounds.Right)
			{
				return control.Index;
			}
			int distance = Math.Abs(screenX - (bounds.Left + bounds.Width / 2));
			if (distance < nearestDistance)
			{
				nearestDistance = distance;
				nearest = control.Index;
			}
		}
		return nearest;
	}

	internal void NotifyInteraction()
	{
		InteractionStarted?.Invoke();
	}

	/// <summary>Inizio gesto mouse su un fader: la UI ferma il commit differito e registrà lo stato pre-gesto.</summary>
	internal void NotifyGestureStart()
	{
		GestureStarted?.Invoke();
	}

	/// <summary>Fine gesto mouse: la UI programma lo snapshot storico post-gesto.</summary>
	internal void NotifyGestureEnd()
	{
		GestureEnded?.Invoke();
	}

	/// <summary>Invalida solo la curva interpolata (chiamata a ogni cambio valore fader).</summary>
	internal void InvalidateCurve()
	{
		Invalidate();
	}

	// --- Fase 2: spostamento accoppiato (Smooth Drag) ---

	internal void BeginSmoothDrag(BandSlider source)
	{
		for (int i = 0; i < 31; i++)
		{
			EQBar bar = BarAt(i);
			int value = (bar != null) ? bar.db_value : source.Value;
			smoothStart[i] = value;
			freehandCurrent[i] = value;
			freehandCommitted[i] = value;
		}
		freehandTimer.Start();
	}

	internal void ApplySmoothDrag(BandSlider source, int targetValue)
	{
		int center = source.BandIndex;
		if (center < 0 || center >= 31)
		{
			return;
		}
		int delta = EqCurveMath.ClampGain(targetValue) - smoothStart[center];
		for (int i = 0; i < 31; i++)
		{
			double weight = EqCurveMath.BellWeight(i - center, smoothRadius);
			int value = EqCurveMath.ClampGain((int)Math.Round(smoothStart[i] + delta * weight));
			SetFreehandValue(i, value);
		}
	}

	internal void EndSmoothDrag()
	{
		FlushFreehand();
		freehandTimer.Stop();
	}

	/// <summary>
	/// Regola il raggio R con la rotella del mouse durante un drag accoppiato
	/// (Fase 2, feature 3): +1/-1 banda per intaglio, limitato a 0..10.
	/// </summary>
	internal void AdjustSmoothRadius(int delta)
	{
		int step = (delta > 0) ? 1 : -1;
		int next = Math.Max(0, Math.Min(10, smoothRadius + step));
		if (next != smoothRadius)
		{
			smoothRadius = next;
			SmoothRadiusChanged?.Invoke(next);
		}
	}

	internal void BeginFreehand(BandSlider source)
	{
		freehandActive = true;
		freehandLastIndex = source.BandIndex;
		freehandLastValue = source.Value;
		for (int i = 0; i < 31; i++)
		{
			EQBar bar = BarAt(i);
			int value = (bar != null) ? bar.db_value : source.Value;
			freehandCurrent[i] = value;
			freehandCommitted[i] = value;
		}
		freehandTimer.Start();
	}

	internal void ApplyFreehand(BandSlider source, Point screenPoint)
	{
		if (!freehandActive)
		{
			BeginFreehand(source);
		}

		int target = BandAtScreenX(screenPoint.X);
		int value = EqCurveMath.ClampGain(source.ValueFromScreenY(screenPoint.Y));
		int fromIndex = freehandLastIndex;
		int fromValue = freehandLastValue;

		if (target == fromIndex)
		{
			SetFreehandValue(target, value);
		}
		else
		{
			int span = Math.Abs(target - fromIndex);
			int direction = (target > fromIndex) ? 1 : -1;
			for (int step = 1; step <= span; step++)
			{
				int index = fromIndex + direction * step;
				int interpolated = EqCurveMath.Interpolate(fromValue, value, step, span);
				SetFreehandValue(index, interpolated);
			}
		}

		freehandLastIndex = target;
		freehandLastValue = value;
	}

	internal void EndFreehand()
	{
		if (!freehandActive)
		{
			return;
		}
		FlushFreehand();
		freehandTimer.Stop();
		freehandActive = false;
	}

	private void SetFreehandValue(int index, int value)
	{
		value = EqCurveMath.ClampGain(value);
		EQBar bar = BarAt(index);
		if (bar != null)
		{
			bar.SetValueSilent(value);
		}
		freehandCurrent[index] = value;
	}

	private void FreehandTimer_Tick(object sender, EventArgs e)
	{
		FlushFreehand();
	}

	private void FlushFreehand()
	{
		for (int i = 0; i < 31; i++)
		{
			if (freehandCommitted[i] == freehandCurrent[i])
			{
				continue;
			}
			freehandCommitted[i] = freehandCurrent[i];
			GEQChange?.Invoke(i, freehandCurrent[i]);
		}
	}

	private void EQBar_EQChanged(int index, int value)
	{
		GEQChange(index, value);
	}

	// --- Fase 2, feature 4: curva interpolata sovrapposta (Catmull-Rom) ---

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.PixelOffsetMode = PixelOffsetMode.Half;
		using (SolidBrush background = new SolidBrush(UIStyle.BackgroundDeep))
		{
			g.FillRectangle(background, ClientRectangle);
		}
		DrawResponseCurve(g);
	}

	/// <summary>
	/// Disegna la risposta in frequenza continua: riempimento semitrasparente
	/// tra la curva e la linea 0 dB (ciano per il boost, blu per il cut) e la
	/// linea stessa, campionando una spline di Catmull-Rom sui 31 fader.
	/// Con il bypass attivo la curva diventa grigia e più trasparente.
	/// L'overlay è puramente grafico: non intercetta il mouse (i fader sono
	/// controlli figli e si pintono sopra).
	/// </summary>
	private void DrawResponseCurve(Graphics g)
	{
		const int bands = 31;
		double[] xs = new double[bands];
		double[] ys = new double[bands];
		double unityY = -1.0;
		for (int i = 0; i < bands; i++)
		{
			EQBar bar = BarAt(i);
			if (bar == null || bar.EQ_sc == null)
			{
				return;
			}
			BandSlider slider = bar.EQ_sc;
			int left = bar.Left + slider.Left;
			int top = bar.Top + slider.Top;
			int railTop = top + 8;
			int railHeight = Math.Max(1, slider.Height - 16);
			xs[i] = left + slider.Width / 2.0;
			ys[i] = railTop + railHeight - (slider.Value / 120.0) * railHeight;
			if (i == 0)
			{
				unityY = railTop + railHeight * 0.5;
			}
		}

		int width = ClientRectangle.Width;
		int height = ClientRectangle.Height;
		if (width < 8 || height < 8 || unityY < 0.0)
		{
			return;
		}

		int sampleCount = width / 4 + 2;
		PointF[] samples = new PointF[sampleCount];
		for (int s = 0; s < sampleCount; s++)
		{
			double x = Math.Min(width, s * 4.0);
			samples[s] = new PointF((float)x, (float)EqCurveMath.InterpolateCurve(xs, ys, x));
		}

		bool dim = curveDimmed;
		Color boost = dim ? UIStyle.DisabledText : UIStyle.Accent;
		Color cut = dim ? UIStyle.DisabledText : UIStyle.Info;
		int fillAlpha = dim ? 40 : 64;
		int lineAlpha = dim ? 90 : 200;
		RectangleF above = new RectangleF(0f, 0f, width, (float)Math.Max(0.0, unityY));
		RectangleF below = new RectangleF(0f, (float)unityY, width, Math.Max(1f, height - (float)unityY));

		// Riempimento: un unico poligono chiuso sulla linea 0 dB, ritagliato
		// sopra/sotto per usare colori diversi per boost e cut.
		using (GraphicsPath fillPath = new GraphicsPath())
		{
			PointF[] polygon = new PointF[samples.Length + 2];
			Array.Copy(samples, polygon, samples.Length);
			polygon[samples.Length] = new PointF(width, (float)unityY);
			polygon[samples.Length + 1] = new PointF(0f, (float)unityY);
			fillPath.AddPolygon(polygon);

			GraphicsState state = g.Save();
			if (above.Height > 0f)
			{
				g.SetClip(above);
				using (SolidBrush brush = new SolidBrush(UIStyle.Alpha(boost, fillAlpha)))
				{
					g.FillPath(brush, fillPath);
				}
			}
			if (below.Height > 0f)
			{
				g.SetClip(below);
				using (SolidBrush brush = new SolidBrush(UIStyle.Alpha(cut, fillAlpha)))
				{
					g.FillPath(brush, fillPath);
				}
			}
			g.Restore(state);
		}

		// Linea di riferimento 0 dB.
		using (Pen unity = new Pen(UIStyle.Alpha(UIStyle.TextSecondary, dim ? 70 : 130), 1f))
		{
			g.DrawLine(unity, 0f, (float)unityY, width, (float)unityY);
		}

		// Linea della curva: stesso path disegnato due volte con clip diverso,
		// così il tratto cambia colore tra boost e cut.
		using (GraphicsPath linePath = new GraphicsPath())
		{
			linePath.AddLines(samples);
			GraphicsState state = g.Save();
			if (above.Height > 0f)
			{
				g.SetClip(above);
				using (Pen pen = new Pen(UIStyle.Alpha(boost, lineAlpha), 1.6f))
				{
					g.DrawPath(pen, linePath);
				}
			}
			if (below.Height > 0f)
			{
				g.SetClip(below);
				using (Pen pen = new Pen(UIStyle.Alpha(cut, lineAlpha), 1.6f))
				{
					g.DrawPath(pen, linePath);
				}
			}
			g.Restore(state);
		}
	}

	private void tableLayoutPanel1_Paint(object sender, PaintEventArgs e)
	{
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			freehandTimer.Stop();
			freehandTimer.Tick -= FreehandTimer_Tick;
			freehandTimer.Dispose();
			if (components != null)
			{
				components.Dispose();
			}
		}
		base.Dispose(disposing);
	}

	private void InitializeComponent()
	{
		this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
		base.SuspendLayout();
		this.tableLayoutPanel1.ColumnCount = 31;
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40f));
		this.tableLayoutPanel1.Location = new System.Drawing.Point(0, 0);
		this.tableLayoutPanel1.Name = "tableLayoutPanel1";
		this.tableLayoutPanel1.RowCount = 1;
		this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100f));
		this.tableLayoutPanel1.Size = new System.Drawing.Size(1247, 250);
		this.tableLayoutPanel1.TabIndex = 0;
		base.AutoScaleDimensions = new System.Drawing.SizeF(96f, 96f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
		base.Controls.Add(this.tableLayoutPanel1);
		base.Name = "GEQ";
		base.Size = new System.Drawing.Size(1250, 250);
		base.ResumeLayout(false);
	}
}
