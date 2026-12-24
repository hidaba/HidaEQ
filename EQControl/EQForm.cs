using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using EQControl.Services;
using EQControl.AudioMeasurement;
using EQControl.Calibration;
using EQControl.HID;
using EQControl.Presets;
using EQControl.UI;

namespace EQControl;

public class EQForm : Form
{
	private enum CMD_Type
	{
		CMD_GetEditMode = 29,
		CMD_SetEditMode,
		CMD_GetVer,
		CMD_Upload,
		CMD_GetCurMode,
		CMD_GetBBE,
		CMD_GetMute,
		CMD_GetInVol,
		CMD_GetEQFlag,
		CMD_GetEQ,
		CMD_GetDelay,
		CMD_GetOutVol,
		CMD_GetLP,
		CMD_GetHP,
		CMD_SetBBE,
		CMD_SetMute,
		CMD_SetInVol,
		CMD_SetEQFlag,
		CMD_SetEQ,
		CMD_SetDelay,
		CMD_SetOutVol,
		CMD_SetLP,
		CMD_SetHP,
		CMD_Recall,
		CMD_Reload,
		CMD_Save,
		CMD_SendRecallComplate,
		CMD_SendBBE,
		CMD_SendMute,
		CMD_SendInVol,
		CMD_SendEQFlag,
		CMD_SendEQ,
		CMD_SendDelay,
		CMD_SendOutVol,
		CMD_SendLP,
		CMD_SendHP,
		CMD_
	}

	private ClassDataProcess CDProcess = new ClassDataProcess();

	private bool isConnect = false;



	private para cur_para = new para();

	private const int BandCount = 31;

	private const int ChannelCount = 4;

	private const int PresetTransitionMs = 250;

	private const int SlotTransitionMs = 140;

	private readonly EqTransition eqTransition = new EqTransition();

	private readonly ushort[,] slotA = CreateDefaultSlot();

	private readonly ushort[,] slotB = CreateDefaultSlot();

	private bool slotBActive;

	// --- Fase 2: curva base per Amount + cronologia Undo/Redo ---
	// Le matrici slotA/slotB contengono i valori *effettivi* (mostrati e
	// inviati al DSP); baseA/baseB la curva *base* prima dello scaling Amount.
	// Invariante: effettivo = ScaleAmount(base, Amount) per lo slot attivo.
	private readonly ushort[,] baseA = CreateDefaultSlot();

	private readonly ushort[,] baseB = CreateDefaultSlot();

	private int amountA = EqCurveMath.AmountDefaultPercent;

	private int amountB = EqCurveMath.AmountDefaultPercent;

	private readonly EqHistory history = new EqHistory(50);

	private bool suppressAmount;

	private bool suppressRadius;

	private bool smoothDragOn;

	private bool sendEqOnDownload = true;

	private bool send_para_enable = true;

	private List<sendpara> lsend = new List<sendpara>();

	private readonly byte factory_id = 33;

	// Volume confirmed range: raw 0-80 maps to -40..0 dB. Do not extend to 160.
	private const int VolumeMinRaw = 0;

	private const int VolumeMaxRaw = 80;


	private int max_ch = 2;

	private readonly byte GEQ_CH = 4;

	private string id_string = "Para Save";

	private Form form1;

	private byte state_flash = 0;

	private int cnt = 0;



	private byte read_state = 0;

	private byte read_index = 0;


	private IContainer components = null;

	private StatusStrip statusStrip1;

	private ToolStripStatusLabel toolStripStatusLabel1;

	private ToolStripStatusLabel tsslConnectStatus;

	private Timer timer1;

	private Timer tm_flush;

	private Timer timer_download;

	private Timer timer_upload;

	private GroupBox gp_linkinfo;

	private Label label4;

	private GroupBox groupBox1;

	private Label ll_inVol;

	private Label label1;

	private CyberSlider In_vol;

	private GroupBox groupBox2;

	private TabControl tabControl1;

	private TabPage tabPage1;

	private TabPage tabPage4;

	private Button mute_1;

	private Button mute_2;

	private Button mute_3;

	private Button mute_4;

	private Button btn_eqflag;

	private GroupBox groupBox3;

	private Label ll_outvol1;

	private Label label3;

	private CyberSlider outvol1;

	private Label ll_outvol4;

	private Label label10;

	private CyberSlider outvol4;

	private Label ll_outvol3;

	private Label label8;

	private CyberSlider outvol3;

	private Label ll_outvol2;

	private Label label6;

	private CyberSlider outvol2;

	private Button btn_bbe;

	private GroupBox groupBox8;

	private Button btn_mode_save;

	private CyberComboBox cb_para_mode_reload;

	private Label label18;

	private Label label2;

	private Button btn_mode_reload;

	private CyberComboBox cb_para_mode_save;

	private Button btn_sync_device;

	private ToolTip toolTip1;

	private Button btn_reload;

	private GEQ geq1;

	private GEQ geq2;

	private GEQ geq4;

	private GEQ geq3;

	private Panel panel1;

	private CyberCheckBox cb_together;

	private Button btn_Color;

	private PictureBox pictureBox1;

	private Button btn_load_from_pc;

	private Button btn_save_pc;

	private GroupBox groupBox4;

	private MenuStrip menu_main;

	private ToolStripMenuItem menu_help;

	private ToolStripMenuItem menu_about;

	private Panel panel_ab;

	private Label lbl_ab;

	private Button btn_slot_a;

	private Button btn_slot_b;

	private Button btn_slot_copy;

	private Panel panel_tools;

	private Button btn_undo;

	private Button btn_redo;

	private Button btn_flatten;

	private Label lbl_amount;

	private CyberSlider sld_amount;

	private Label lbl_amount_val;

	private Button btn_smooth;

	private Label lbl_radius;

	private ComboBox cb_radius;

	private Timer timer_history;

	// --- Preset nominali e calibrazione ambiente ---
	private readonly PresetRepository _presetRepo = new PresetRepository();

	private readonly CalibrationPersistence _calibrationStore = new CalibrationPersistence();

	private PresetManagerControl _presetBar;

	private NamedPreset _activePreset;

	private EqCurveApplyCoordinator _applyCoordinator;

	private readonly object _readbackLock = new object();

	private readonly System.Threading.Tasks.TaskCompletionSource<ushort[]>[] _pendingReadback =
		new System.Threading.Tasks.TaskCompletionSource<ushort[]>[ChannelCount];

	public EQForm()
	{
		InitializeComponent();
		geq1.GEQChange += Geq1_GEQChange;
		geq2.GEQChange += Geq2_GEQChange;
		geq3.GEQChange += Geq3_GEQChange;
		geq4.GEQChange += Geq4_GEQChange;
		geq1.InteractionStarted += CancelTransition;
		geq2.InteractionStarted += CancelTransition;
		geq3.InteractionStarted += CancelTransition;
		geq4.InteractionStarted += CancelTransition;
		geq1.InteractionStarted += Geq_InteractionStarted;
		geq2.InteractionStarted += Geq_InteractionStarted;
		geq3.InteractionStarted += Geq_InteractionStarted;
		geq4.InteractionStarted += Geq_InteractionStarted;
		geq1.GestureStarted += Geq_GestureStarted;
		geq2.GestureStarted += Geq_GestureStarted;
		geq3.GestureStarted += Geq_GestureStarted;
		geq4.GestureStarted += Geq_GestureStarted;
		geq1.GestureEnded += Geq_GestureEnded;
		geq2.GestureEnded += Geq_GestureEnded;
		geq3.GestureEnded += Geq_GestureEnded;
		geq4.GestureEnded += Geq_GestureEnded;
		geq1.SmoothRadiusChanged += Geq_SmoothRadiusChanged;
		geq2.SmoothRadiusChanged += Geq_SmoothRadiusChanged;
		geq3.SmoothRadiusChanged += Geq_SmoothRadiusChanged;
		geq4.SmoothRadiusChanged += Geq_SmoothRadiusChanged;
		form1 = this;
		InitializePresetAndCalibrationBar();
		UIStyle.ApplyTheme(this);
		AppIcon.Apply(this);
		menu_main.BringToFront();
		UpdateSlotButtons();
		UpdateAmountUI();
		ApplySmoothDragSetting();
		history.Reset(BuildHistoryState());
		UpdateUndoRedoButtons();
		UpdateBypassVisual(false);
		RefreshPresetBar();
		UpdatePresetBarSyncState(DeviceSyncState.Disconnected, "Disconnesso");
		label4.ForeColor = UIStyle.Danger;
		tsslConnectStatus.ForeColor = UIStyle.Danger;
		string text = Environment.CurrentDirectory + "\\logo.bmp";
		if (File.Exists(text))
		{
			pictureBox1.BackgroundImage = Image.FromFile(text);
		}
		if (pictureBox1.BackgroundImage == null)
		{
			pictureBox1.Paint += PictureBox1_Paint;
		}
	}

	private void menu_about_Click(object sender, EventArgs e)
	{
		using AboutForm about = new AboutForm();
		about.ShowDialog(this);
	}

	/// <summary>
	/// Brand mark disegnato (usato quando non esiste logo.bmp): niente asset
	/// esterni, solo token del design system.
	/// </summary>
	private void PictureBox1_Paint(object sender, PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		Rectangle r = pictureBox1.ClientRectangle;
		if (r.Width < 40 || r.Height < 24)
		{
			return;
		}
		g.SmoothingMode = SmoothingMode.AntiAlias;
		using (GraphicsPath path = UIStyle.RoundedPath(new Rectangle(0, 0, r.Width - 1, r.Height - 1), 8))
		{
			using (SolidBrush body = new SolidBrush(UIStyle.Surface))
			{
				g.FillPath(body, path);
			}
			using Pen border = new Pen(UIStyle.Border);
			g.DrawPath(border, path);
		}
		using (LinearGradientBrush accent = new LinearGradientBrush(new Rectangle(0, 0, r.Width, 2), UIStyle.Accent, UIStyle.Secondary, 0f))
		{
			g.FillRectangle(accent, 6, 1, Math.Max(1, r.Width - 12), 2);
		}
		using (SolidBrush brand = new SolidBrush(UIStyle.Accent))
		{
			g.DrawString("]-[iDaEQ", UIStyle.FontDisplay, brand, 10f, 7f);
		}
		using (SolidBrush muted = new SolidBrush(UIStyle.TextMuted))
		{
			g.DrawString("CONTROL // 31 BAND", UIStyle.FontMicro, muted, 11f, 36f);
		}
	}

	private void UpdateComboBox(ComboBox cb, byte b)
	{
		if (cb.InvokeRequired)
		{
			Action<byte> method = (byte x) =>
			{
				cb.SelectedIndex = b;
			};
			cb.Invoke(method, b);
		}
		else
		{
			cb.SelectedIndex = b;
		}
	}

	private void UpdateEQ_BAR(EQBar bar, int index, int b)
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

	private void UpdateButton(Button bar, string text, Color color)
	{
		// P1: marshaling UI se chiamato da threadpool HID; nessun protocollo/Set; BeginInvoke non bloccante.
		if (bar.InvokeRequired)
		{
			bar.BeginInvoke(new Action(() => UIStyle.SetState(bar, text, color)));
			return;
		}

		UIStyle.SetState(bar, text, color);
	}

	private void UpdateScrollBar(CyberSlider bar, int val)
	{
		if (bar.InvokeRequired)
		{
			Action<int> method = (int x) =>
			{
				bar.Value = val;
			};
			bar.Invoke(method, val);
		}
		else
		{
			bar.Value = val;
		}
	}

	private void UpdateCheckBox(CheckBox bar, bool val)
	{
		bar.Checked = val;
	}

	private void EQForm_Load(object sender, EventArgs e)
	{
		CDProcess.Initial();
		CDProcess.isConnectedFunc = ConnectedStatus;
		CDProcess.pushReceiveData = DataReceived;
	}

	private void SetEQPara(byte ch, int index)
	{
		if (ch >= GEQ_CH || index < 0 || index >= 31 || !IsValidGain(cur_para.eq_gain[ch, index]))
		{
			return;
		}
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 47;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = ch;
		sendpara2.send[b++] = (byte)index;
		sendpara2.send[b++] = (byte)cur_para.eq_gain[ch, index];
		sendpara2.send[b++] = (byte)(cur_para.eq_gain[ch, index] >> 8);
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		QueueFrame(sendpara2);
	}

	private void Geq1_GEQChange(int index, int value)
	{
		CancelTransition();
		cur_para.eq_gain[0, index] = (ushort)value;
		UpdateActiveSlotValue(0, index, value);
		SetEQPara(0, index);
		if (cur_para.edit_mode == 1)
		{
			geq2.Set_Bar_Value(index, value);
			geq3.Set_Bar_Value(index, value);
			geq4.Set_Bar_Value(index, value);
		}
	}

	private void Geq2_GEQChange(int index, int value)
	{
		CancelTransition();
		cur_para.eq_gain[1, index] = (ushort)value;
		UpdateActiveSlotValue(1, index, value);
		SetEQPara(1, index);
		if (cur_para.edit_mode == 1)
		{
			geq1.Set_Bar_Value(index, value);
			geq3.Set_Bar_Value(index, value);
			geq4.Set_Bar_Value(index, value);
		}
	}

	private void Geq3_GEQChange(int index, int value)
	{
		CancelTransition();
		cur_para.eq_gain[2, index] = (ushort)value;
		UpdateActiveSlotValue(2, index, value);
		SetEQPara(2, index);
		if (cur_para.edit_mode == 1)
		{
			geq1.Set_Bar_Value(index, value);
			geq2.Set_Bar_Value(index, value);
			geq4.Set_Bar_Value(index, value);
		}
	}

	private void Geq4_GEQChange(int index, int value)
	{
		CancelTransition();
		cur_para.eq_gain[3, index] = (ushort)value;
		UpdateActiveSlotValue(3, index, value);
		SetEQPara(3, index);
		if (cur_para.edit_mode == 1)
		{
			geq1.Set_Bar_Value(index, value);
			geq2.Set_Bar_Value(index, value);
			geq3.Set_Bar_Value(index, value);
		}
	}

	private static bool IsValidVolume(int raw)
	{
		return raw >= VolumeMinRaw && raw <= VolumeMaxRaw;
	}

	private static bool IsValidGain(int raw)
	{
		return raw >= 0 && raw <= 120;
	}

	private static ushort[,] CreateDefaultSlot()
	{
		ushort[,] slot = new ushort[ChannelCount, BandCount];
		for (int channel = 0; channel < ChannelCount; channel++)
		{
			for (int band = 0; band < BandCount; band++)
			{
				slot[channel, band] = 60;
			}
		}
		return slot;
	}

	private static void CopySlot(ushort[,] source, ushort[,] destination)
	{
		for (int channel = 0; channel < ChannelCount; channel++)
		{
			for (int band = 0; band < BandCount; band++)
			{
				destination[channel, band] = source[channel, band];
			}
		}
	}

	private ushort[,] ActiveSlot
	{
		get
		{
			return slotBActive ? slotB : slotA;
		}
	}

	/// <summary>Curva base (pre-Amount) dello slot attivo.</summary>
	private ushort[,] ActiveBase
	{
		get
		{
			return slotBActive ? baseB : baseA;
		}
	}

	/// <summary>Percentuale Amount dello slot attivo (-100..200).</summary>
	private int ActiveAmount
	{
		get
		{
			return slotBActive ? amountB : amountA;
		}
		set
		{
			if (slotBActive)
			{
				amountB = value;
			}
			else
			{
				amountA = value;
			}
		}
	}

	private GEQ GeqForChannel(int channel)
	{
		return channel switch
		{
			0 => geq1,
			1 => geq2,
			2 => geq3,
			3 => geq4,
			_ => null,
		};
	}

	private void UpdateActiveSlotValue(int channel, int band, int value)
	{
		if (channel < 0 || channel >= 4 || band < 0 || band >= 31)
		{
			return;
		}
		int clamped = Math.Max(0, Math.Min(120, value));
		ActiveSlot[channel, band] = (ushort)clamped;
		// Fase 2: l'utente modifica il valore effettivo; la curva base si
		// ricava con la trasformazione inversa dello scaling Amount.
		// A 0% l'effettivo è sempre piatto: la base resta invariata.
		if (ActiveAmount != 0)
		{
			ActiveBase[channel, band] = (ushort)EqCurveMath.InverseScale(clamped, ActiveAmount);
		}
	}

	private void CopyCurrentGainsToActiveSlot()
	{
		for (int channel = 0; channel < 4; channel++)
		{
			for (int band = 0; band < 31; band++)
			{
				ActiveSlot[channel, band] = cur_para.eq_gain[channel, band];
			}
		}
		SyncBaseFromCurrent();
	}

	/// <summary>
	/// Riallinea la curva base dello slot attivo ai valori effettivi correnti
	/// (usato da sync device, interruzione transizioni e copie slot).
	/// A Amount 0% l'effettivo è piatto per definizione: la base non viene
	/// sovrascritta (altrimenti si perderebbe la curva nascosta).
	/// </summary>
	private void SyncBaseFromCurrent()
	{
		if (ActiveAmount == 0)
		{
			return;
		}
		for (int channel = 0; channel < 4; channel++)
		{
			for (int band = 0; band < 31; band++)
			{
				ActiveBase[channel, band] = (ushort)EqCurveMath.InverseScale(cur_para.eq_gain[channel, band], ActiveAmount);
			}
		}
	}

	private void SyncActiveSlotFromCurrent()
	{
		CopyCurrentGainsToActiveSlot();
	}

	private void CancelTransition()
	{
		bool wasRunning = eqTransition.IsRunning;
		eqTransition.Cancel();
		if (wasRunning)
		{
			// Transizione interrotta: lo slot e la base tornano ai valori
			// realmente applicati (cur_para), così lo storico resta coerente.
			SyncActiveSlotFromCurrent();
		}
	}

	private void BeginGainTransition(ushort[,] from, ushort[,] to, int durationMilliseconds)
	{
		eqTransition.Cancel();
		eqTransition.Start(from, to, durationMilliseconds, ApplyTransitionStep);
	}

	private void ApplyTransitionStep(ushort[,] values, bool done)
	{
		for (int channel = 0; channel < ChannelCount; channel++)
		{
			GEQ geq = GeqForChannel(channel);
			for (int band = 0; band < BandCount; band++)
			{
				int value = Math.Max(0, Math.Min(120, (int)values[channel, band]));
				if (cur_para.eq_gain[channel, band] != (ushort)value)
				{
					cur_para.eq_gain[channel, band] = (ushort)value;
					geq?.Set_Bar_ValueSilent(band, value);
					SetEQPara((byte)channel, band);
				}
				ActiveSlot[channel, band] = (ushort)value;
			}
		}
		if (done)
		{
			SyncActiveSlotFromCurrent();
		}
	}

	private void UpdateSlotButtons()
	{
		UIStyle.SetState(btn_slot_a, "A", slotBActive ? UIStyle.SurfaceAlt : UIStyle.Accent);
		UIStyle.SetState(btn_slot_b, "B", slotBActive ? UIStyle.Accent : UIStyle.SurfaceAlt);
		UIStyle.SetState(btn_slot_copy, slotBActive ? "Copia B→A" : "Copia A→B", UIStyle.SurfaceAlt);
	}

	private void UpdateBypassVisual(bool bypassed)
	{
		if (InvokeRequired)
		{
			BeginInvoke(new Action<bool>(UpdateBypassVisual), bypassed);
			return;
		}
		// Il device espone un bypass EQ globale (cmd 46/eq_passflag): equivale a una
		// curva flat verso il DSP senza riscrivere le 124 bande e senza perdere la
		// curva memorizzata. I fader restano visibili ma attenuati e non interattivi.
		UpdateButton(btn_eqflag, "BYPASS", bypassed ? UIStyle.Warning : UIStyle.SurfaceAlt);
		btn_eqflag.AccessibleDescription = bypassed
			? "Bypass attivo: equalizzazione esclusa, i fader mantengono la curva"
			: "Bypass disattivato: equalizzazione applicata";
		geq1.SetDimmed(bypassed);
		geq2.SetDimmed(bypassed);
		geq3.SetDimmed(bypassed);
		geq4.SetDimmed(bypassed);
	}

	private void SwitchSlot(bool useB)
	{
		if (slotBActive == useB)
		{
			UpdateSlotButtons();
			return;
		}
		CopyCurrentGainsToActiveSlot();
		CancelTransition();
		slotBActive = useB;
		ushort[,] start = (ushort[,])cur_para.eq_gain.Clone();
		BeginGainTransition(start, ActiveSlot, SlotTransitionMs);
		UpdateSlotButtons();
		UpdateAmountUI();
		CommitHistory();
	}

	private void CopyActiveSlotToOther()
	{
		CancelTransition();
		CopyCurrentGainsToActiveSlot();
		CopySlot(ActiveSlot, slotBActive ? slotA : slotB);
		CopySlot(ActiveBase, slotBActive ? baseA : baseB);
		UpdateSlotButtons();
		CommitHistory();
	}

	private static bool IsValidFlag(int raw)
	{
		return raw == 0 || raw == 1;
	}

	// --- Fase 2, feature 1: cronologia Undo/Redo a snapshot ---

	/// <summary>
	/// Cattura lo stato completo (entrambi gli slot, basi, Amount, slot attivo).
	/// Se una transizione è in corso registra il suo obiettivo, non i valori
	/// intermedi dell'animazione.
	/// </summary>
	private EqHistoryState BuildHistoryState()
	{
		ushort[,] active = (ushort[,])ActiveSlot.Clone();
		if (eqTransition.IsRunning)
		{
			ushort[,] target = eqTransition.Target;
			if (target != null)
			{
				active = target;
			}
		}
		return new EqHistoryState
		{
			SlotBActive = slotBActive,
			AmountA = amountA,
			AmountB = amountB,
			BaseA = (ushort[,])baseA.Clone(),
			BaseB = (ushort[,])baseB.Clone(),
			SlotA = slotBActive ? (ushort[,])slotA.Clone() : active,
			SlotB = slotBActive ? active : (ushort[,])slotB.Clone(),
		};
	}

	private void CommitHistory()
	{
		history.Commit(BuildHistoryState());
		UpdateUndoRedoButtons();
	}

	/// <summary>
	/// Registra lo snapshot differito a fine gesto: aspetta ~300 ms perché il
	/// debounce dei fader (100 ms) e gli specchi "Tutti i canali" (altri 100 ms)
	/// abbiano tempo di applicarsi prima del confronto.
	/// </summary>
	private void ScheduleCommit()
	{
		timer_history.Stop();
		timer_history.Start();
	}

	private void Geq_InteractionStarted()
	{
		// Rotella / tastiera: nessun gesto mouse, quindi il commit è solo differito.
		ScheduleCommit();
	}

	private void Geq_GestureStarted()
	{
		// Fine dell'attività precedente + stato pre-gesto: un nuovo punto undo.
		timer_history.Stop();
		CommitHistory();
	}

	private void Geq_GestureEnded()
	{
		ScheduleCommit();
	}

	private void timer_history_Tick(object sender, EventArgs e)
	{
		timer_history.Stop();
		CommitHistory();
	}

	private void UpdateUndoRedoButtons()
	{
		btn_undo.Enabled = history.CanUndo;
		btn_redo.Enabled = history.CanRedo;
	}

	private void PerformUndo()
	{
		EqHistoryState target = history.Undo(BuildHistoryState());
		if (target == null)
		{
			UpdateUndoRedoButtons();
			return;
		}
		ApplyHistoryState(target);
	}

	private void PerformRedo()
	{
		EqHistoryState target = history.Redo(BuildHistoryState());
		if (target == null)
		{
			UpdateUndoRedoButtons();
			return;
		}
		ApplyHistoryState(target);
	}

	/// <summary>
	/// Applica uno snapshot della cronologia: ripristina basi, slot effettivi,
	/// Amount e slot attivo, poi anima i fader verso i valori effettivi con la
	/// stessa transizione usata per lo slot A/B.
	/// </summary>
	private void ApplyHistoryState(EqHistoryState state)
	{
		if (state == null)
		{
			return;
		}
		CancelTransition();
		CopySlot(state.BaseA, baseA);
		CopySlot(state.BaseB, baseB);
		CopySlot(state.SlotA, slotA);
		CopySlot(state.SlotB, slotB);
		amountA = state.AmountA;
		amountB = state.AmountB;
		slotBActive = state.SlotBActive;
		UpdateSlotButtons();
		UpdateAmountUI();
		ushort[,] start = (ushort[,])cur_para.eq_gain.Clone();
		BeginGainTransition(start, ActiveSlot, SlotTransitionMs);
		UpdateUndoRedoButtons();
	}

	// --- Fase 2, feature 2: slider Amount ---

	private static int ClampAmount(int value)
	{
		return Math.Max(EqCurveMath.AmountMinPercent, Math.Min(EqCurveMath.AmountMaxPercent, value));
	}

	/// <summary>
	/// Ricalcola i valori effettivi dello slot attivo dalla curva base e
	/// dall'Amount corrente, aggiornando fader, cur_para, slot e DSP.
	/// </summary>
	private void RecomputeEffectiveGains()
	{
		int amount = ActiveAmount;
		for (int channel = 0; channel < ChannelCount; channel++)
		{
			GEQ geq = GeqForChannel(channel);
			for (int band = 0; band < BandCount; band++)
			{
				int effective = EqCurveMath.ScaleAmount(ActiveBase[channel, band], amount);
				if (cur_para.eq_gain[channel, band] != (ushort)effective)
				{
					cur_para.eq_gain[channel, band] = (ushort)effective;
					ActiveSlot[channel, band] = (ushort)effective;
					geq?.Set_Bar_ValueSilent(band, effective);
					SetEQPara((byte)channel, band);
				}
			}
		}
	}

	private void UpdateAmountUI()
	{
		suppressAmount = true;
		try
		{
			sld_amount.Value = ActiveAmount;
		}
		finally
		{
			suppressAmount = false;
		}
		lbl_amount_val.Text = ActiveAmount + "%";
	}

	private void sld_amount_ValueChanged(object sender, EventArgs e)
	{
		if (suppressAmount)
		{
			return;
		}
		// Prima di cambiare Amount si allinea la base ai valori effettivi
		// della transizione in corso (se presente), poi si ricalcola.
		CancelTransition();
		ActiveAmount = ClampAmount(sld_amount.Value);
		UpdateAmountUI();
		RecomputeEffectiveGains();
		ScheduleCommit();
	}

	private void sld_amount_MouseDoubleClick(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			// Doppio clic: riporta Amount al 100% (nessuno scaling).
			sld_amount.Value = EqCurveMath.AmountDefaultPercent;
		}
	}

	// --- Fase 2, feature 1: Undo / Redo / Flatten da toolbar e scorciatoie ---

	protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
	{
		if (keyData == (Keys.Control | Keys.Z))
		{
			PerformUndo();
			return true;
		}
		if (keyData == (Keys.Control | Keys.Y) || keyData == (Keys.Control | Keys.Shift | Keys.Z))
		{
			PerformRedo();
			return true;
		}
		return base.ProcessCmdKey(ref msg, keyData);
	}

	private void btn_undo_Click(object sender, EventArgs e)
	{
		PerformUndo();
	}

	private void btn_redo_Click(object sender, EventArgs e)
	{
		PerformRedo();
	}

	/// <summary>
	/// Flatten (Fase 2, feature 1): riporta tutte le bande dello slot attivo a
	/// 0 dB con la Smooth Transition; la curva base viene azzerata anch'essa.
	/// </summary>
	private void btn_flatten_Click(object sender, EventArgs e)
	{
		for (int channel = 0; channel < ChannelCount; channel++)
		{
			for (int band = 0; band < BandCount; band++)
			{
				ActiveBase[channel, band] = EqCurveMath.UnityRaw;
				ActiveSlot[channel, band] = EqCurveMath.UnityRaw;
			}
		}
		ushort[,] start = (ushort[,])cur_para.eq_gain.Clone();
		BeginGainTransition(start, ActiveSlot, PresetTransitionMs);
		CommitHistory();
	}

	// --- Fase 2, feature 3: toggle Smooth Drag e raggio R ---

	private void ApplySmoothDragSetting()
	{
		geq1.SmoothDragEnabled = smoothDragOn;
		geq2.SmoothDragEnabled = smoothDragOn;
		geq3.SmoothDragEnabled = smoothDragOn;
		geq4.SmoothDragEnabled = smoothDragOn;
		UpdateButton(btn_smooth, smoothDragOn ? "MORBIDO ON" : "MORBIDO", smoothDragOn ? UIStyle.Accent : UIStyle.SurfaceAlt);
	}

	private void btn_smooth_Click(object sender, EventArgs e)
	{
		smoothDragOn = !smoothDragOn;
		ApplySmoothDragSetting();
	}

	private void cb_radius_SelectedIndexChanged(object sender, EventArgs e)
	{
		if (suppressRadius || cb_radius.SelectedItem == null)
		{
			return;
		}
		suppressRadius = true;
		try
		{
			int radius = ParseRadius(cb_radius.SelectedItem.ToString());
			geq1.SmoothRadius = radius;
			geq2.SmoothRadius = radius;
			geq3.SmoothRadius = radius;
			geq4.SmoothRadius = radius;
		}
		finally
		{
			suppressRadius = false;
		}
	}

	private void Geq_SmoothRadiusChanged(int radius)
	{
		if (suppressRadius)
		{
			return;
		}
		suppressRadius = true;
		try
		{
			string text = radius.ToString();
			if (cb_radius.SelectedItem == null || cb_radius.SelectedItem.ToString() != text)
			{
				cb_radius.SelectedItem = text;
			}
			geq1.SmoothRadius = radius;
			geq2.SmoothRadius = radius;
			geq3.SmoothRadius = radius;
			geq4.SmoothRadius = radius;
		}
		finally
		{
			suppressRadius = false;
		}
	}

	private static int ParseRadius(string text)
	{
		return int.TryParse(text, out int value) ? Math.Max(0, Math.Min(10, value)) : 3;
	}

	private bool IsValidPreset(para p)
	{
		if (!IsValidVolume(p.in_vol) || !IsValidFlag(p.bbe_flag) || !IsValidFlag(p.edit_mode) || !IsValidFlag(p.eq_passflag))
		{
			return false;
		}
		for (int ch = 0; ch < GEQ_CH; ch++)
		{
			if (!IsValidVolume(p.out_vol[ch]) || !IsValidFlag(p.mute_flag[ch]))
			{
				return false;
			}
			for (int band = 0; band < 31; band++)
			{
				if (!IsValidGain(p.eq_gain[ch, band]))
				{
					return false;
				}
			}
		}
		return true;
	}

	private void CopyNonEqParameters(para source, para destination)
	{
		destination.in_vol = source.in_vol;
		destination.bbe_flag = source.bbe_flag;
		destination.edit_mode = source.edit_mode;
		destination.eq_passflag = source.eq_passflag;
		for (int channel = 0; channel < source.Max_GEQCH; channel++)
		{
			destination.out_vol[channel] = source.out_vol[channel];
			destination.mute_flag[channel] = source.mute_flag[channel];
			destination.delay[channel] = source.delay[channel];
			destination.lowpass[channel] = source.lowpass[channel];
			destination.highpass[channel] = source.highpass[channel];
			destination.eq_cur_ch[channel] = source.eq_cur_ch[channel];
		}
	}

	/// <summary>
	/// Validates a device response before the parser touches any payload byte.
	/// Malformed frames are discarded, never partially decoded.
	/// </summary>
	private bool IsValidResponseFrame(byte[] data)
	{
		if (data == null || data.Length < 6)
		{
			return false;
		}
		if (data[0] != 165 || data[1] != 90 || data[2] != factory_id)
		{
			return false;
		}
		int len = data[4];
		if (len < 0 || 6 + len > data.Length || data[5 + len] != 22)
		{
			return false;
		}
		byte cmd = data[3];
		int minLen = cmd switch
		{
			29 or 33 or 34 or 37 => 2,
			35 or 39 => 5,
			36 => 3,
			38 => 33,
			40 or 41 or 42 => 9,
			32 or 55 => 0,
			_ => -1
		};
		if (minLen < 0 || len < minLen)
		{
			return false;
		}
		switch (cmd)
		{
		case 29:
		case 34:
		case 37:
			if (!IsValidFlag(data[6]))
			{
				return false;
			}
			break;
		case 35:
			for (int i = 0; i < GEQ_CH; i++)
			{
				if (!IsValidFlag(data[6 + i]))
				{
					return false;
				}
			}
			break;
		case 36:
			if (!IsValidVolume(BitConverter.ToInt16(data, 6)))
			{
				return false;
			}
			break;
		case 38:
			int ch = data[6];
			if (ch >= GEQ_CH)
			{
				return false;
			}
			for (int i = 0; i < 31; i++)
			{
				if (!IsValidGain(data[7 + i]))
				{
					return false;
				}
			}
			break;
		case 40:
			for (int i = 0; i < GEQ_CH; i++)
			{
				if (!IsValidVolume(BitConverter.ToInt16(data, 6 + i * 2)))
				{
					return false;
				}
			}
			break;
		}
		return true;
	}

	private void Data_deal(byte[] rec_data)
	{
		int num = 0;
		int num2 = 0;
		if (rec_data[0] != 165 || rec_data[1] != 90 || rec_data[2] != factory_id)
		{
			return;
		}
		switch (rec_data[3])
		{
		case 32:
			send_para_enable = false;
			num = 6;
			send_para_enable = true;
			break;
		case 55:
			start_get_para();
			break;
		case 33:
			num2 = 5;
			cur_para.cur_mode = rec_data[num2++];
			max_ch = rec_data[num2];
			UpdateComboBox(cb_para_mode_reload, cur_para.cur_mode);
			break;
		case 34:
			num2 = 6;
			cur_para.bbe_flag = rec_data[num2];
			if (cur_para.bbe_flag == 0)
			{
				UpdateButton(btn_bbe, "BBE OFF", UIStyle.SurfaceAlt);
			}
			else
			{
				UpdateButton(btn_bbe, "BBE ON", UIStyle.Accent);
			}
			break;
		case 35:
			num2 = 6;
			for (num = 0; num < GEQ_CH; num++)
			{
				cur_para.mute_flag[num] = rec_data[num2++];
				if (num == 0)
				{
					if (cur_para.mute_flag[num] == 0)
					{
						UpdateButton(mute_1, "ATTIVO", UIStyle.SurfaceAlt);
					}
					else
					{
						UpdateButton(mute_1, "MUTO", UIStyle.DangerFill);
					}
				}
				if (num == 1)
				{
					if (cur_para.mute_flag[num] == 0)
					{
						UpdateButton(mute_2, "ATTIVO", UIStyle.SurfaceAlt);
					}
					else
					{
						UpdateButton(mute_2, "MUTO", UIStyle.DangerFill);
					}
				}
				if (num == 2)
				{
					if (cur_para.mute_flag[num] == 0)
					{
						UpdateButton(mute_3, "ATTIVO", UIStyle.SurfaceAlt);
					}
					else
					{
						UpdateButton(mute_3, "MUTO", UIStyle.DangerFill);
					}
				}
				if (num == 3)
				{
					if (cur_para.mute_flag[num] == 0)
					{
						UpdateButton(mute_4, "ATTIVO", UIStyle.SurfaceAlt);
					}
					else
					{
						UpdateButton(mute_4, "MUTO", UIStyle.DangerFill);
					}
				}
			}
			break;
		case 36:
			num2 = 6;
			cur_para.in_vol = rec_data[num2++];
			UpdateScrollBar(In_vol, cur_para.in_vol);
			break;
		case 37:
			num2 = 6;
			cur_para.eq_passflag = rec_data[num2++];
			UpdateBypassVisual(cur_para.eq_passflag == 1);
			break;
		case 38:
		{
			num2 = 6;
			int num3 = rec_data[num2++];
			for (num = 0; num < 31; num++)
			{
				cur_para.eq_gain[num3, num] = rec_data[num2++];
				if (num3 == 0)
				{
					geq1.Set_Bar_ValueSilent(num, cur_para.eq_gain[num3, num]);
				}
				if (num3 == 1)
				{
					geq2.Set_Bar_ValueSilent(num, cur_para.eq_gain[num3, num]);
				}
				if (num3 == 2)
				{
					geq3.Set_Bar_ValueSilent(num, cur_para.eq_gain[num3, num]);
				}
				if (num3 == 3)
				{
					geq4.Set_Bar_ValueSilent(num, cur_para.eq_gain[num3, num]);
				}
			}
			CompleteReadback(num3);
			break;
		}
		case 39:
			num2 = 6;
			for (num = 0; num < GEQ_CH; num++)
			{
				cur_para.delay[num] = rec_data[num2++];
			}
			break;
		case 40:
			num2 = 6;
			for (num = 0; num < GEQ_CH; num++)
			{
				cur_para.out_vol[num] = rec_data[num2++];
				cur_para.out_vol[num] += (short)(rec_data[num2++] << 8);
				if (num == 0)
				{
					UpdateScrollBar(outvol1, cur_para.out_vol[num]);
				}
				if (num == 1)
				{
					UpdateScrollBar(outvol2, cur_para.out_vol[num]);
				}
				if (num == 2)
				{
					UpdateScrollBar(outvol3, cur_para.out_vol[num]);
				}
				if (num == 3)
				{
					UpdateScrollBar(outvol4, cur_para.out_vol[num]);
				}
			}
			break;
		case 41:
			num2 = 6;
			for (num = 0; num < GEQ_CH; num++)
			{
				cur_para.lowpass[num] = rec_data[num2++];
				cur_para.lowpass[num] += (short)(rec_data[num2++] << 8);
			}
			break;
		case 42:
			num2 = 6;
			for (num = 0; num < GEQ_CH; num++)
			{
				cur_para.highpass[num] = rec_data[num2++];
				cur_para.highpass[num] += (short)(rec_data[num2++] << 8);
			}
			break;
		case 29:
			num2 = 6;
			cur_para.edit_mode = rec_data[num2++];
			if (cur_para.edit_mode == 1)
			{
				UpdateCheckBox(cb_together, val: true);
			}
			else
			{
				UpdateCheckBox(cb_together, val: false);
			}
			break;
		}
	}

	public void DataReceived(byte[] data)
	{
		if (!IsValidResponseFrame(data))
		{
			return;
		}
		Data_deal(data);
	}

	private void UIConnect(bool bState)
	{
		isConnect = bState;
	}

	private void ConnectedStatus(bool isConnected)
	{
		Invoke((MethodInvoker)(() =>
		{
			UIConnect(isConnected);
			if (isConnected)
			{
				start_get_para();
				tsslConnectStatus.Text = "Collegato";
				tsslConnectStatus.ForeColor = UIStyle.Success;
				UpdatePresetBarSyncState(DeviceSyncState.Synchronizing, "Sincronizzazione…");
			}
			else
			{
				tsslConnectStatus.Text = "Non collegato";
				tsslConnectStatus.ForeColor = UIStyle.Danger;
				UpdatePresetBarSyncState(DeviceSyncState.Disconnected, "Disconnesso");
			}
		}));
	}

	public void Start_Flash_Unlink()
	{
		tm_flush.Enabled = true;
		gp_linkinfo.Visible = true;
		state_flash = 0;
	}

	private static bool IsGetCommand(byte cmd)
	{
		return cmd == 29 || cmd == 31 || (cmd >= 33 && cmd <= 42) || cmd == 55;
	}

	private const int MaxPendingFrames = 512; // P9 bound (no auto clear; reject-not-clamp)

	private bool _userConfirmedSaveReload; // P9 cmd53/54 token: esplicita conferma utente runtime

	private static bool IsValidOutgoingFrame(sendpara p)
	{
		if (p == null || p.send == null || p.send.Length != 64)
		{
			return false;
		}
		byte[] frame = p.send;
		if (frame[0] != 165 || frame[1] != 90 || frame[2] != 33)
		{
			return false;
		}
		byte cmd = frame[3];
		if (cmd < 29 || cmd > 55)
		{
			return false;
		}
		int len = frame[4];
		if (len < 0 || 6 + len > frame.Length || frame[5 + len] != 22)
		{
			return false;
		}
		return true;
	}

	private void QueueFrame(sendpara p)
	{
		if (!IsValidOutgoingFrame(p))
		{
			return;
		}

		byte cmd = p.send[3];

		// P9 `cmd53/54 token`: `Reload`(53)/`Save`(54) ONLY con conferma utente esplicita a runtime;
		// mai automatici, mai `cmd53/54` bypass, mai retry, mai `lsend.Clear`; `cmd52`(Recall) non e' `Save`.
		if ((cmd == 53 || cmd == 54) && !_userConfirmedSaveReload)
		{
			return;
		}

		// P9 `no-clear` + `coalescing`: solo Set idempotenti, stessa chiave (cmd,ch,band), ultima richiesta; NON clamp; no reorder; no Save/Recall/Reload/Get.
		int coalesceIndex = FindCoalesceIndex(p);
		if (coalesceIndex >= 0)
		{
			lsend[coalesceIndex] = p;
			return;
		}

		// P9 `bound`: rifiuta nuovi frame se pieno; **non** scartare pending; reject-not-clamp; no `lsend.Clear`.
		if (lsend.Count >= MaxPendingFrames)
		{
			return;
		}

		lsend.Add(p);
	}

	private int FindCoalesceIndex(sendpara p)
	{
		byte cmd = p.send[3];
		if (!IsSetParameterCommand(cmd))
		{
			return -1;
		}

		for (int i = 0; i < lsend.Count; i++)
		{
			sendpara q = lsend[i];
			if (q == null || q.send == null || q.send.Length != 64)
			{
				continue;
			}

			if (q.send[3] != cmd)
			{
				continue;
			}

			// `SetEQ`(47): stessa (ch,banda). Gli altri Set `PendingSet` coalescing solo stesso `cmd`+payload key... conservativo: solo cmd47 + singleton Sets idempotenti.
			if (cmd == 47)
			{
				if (q.send[5] == p.send[5] && q.send[6] == p.send[6])
				{
					return i;
				}
			}
			else if (cmd == 44 || cmd == 45 || cmd == 46 || cmd == 48 || cmd == 49 || cmd == 50 || cmd == 51)
			{
				// `SetMute`44, `SetInVol`45, `SetEQFlag`46, `SetDelay`48, `SetOutVol`49, `SetLP`50, `SetHP`51
				if (cmd == 45 || cmd == 46)
				{
					// singleton `SetInVol`, `SetEQFlag`
					return i;
				}

				// stesso canale
				if (q.send[5] == p.send[5])
				{
					return i;
				}
			}
			else if (cmd == 30 || cmd == 43)
			{
				// `SetEditMode`30, `SetBBE`43 singleton
				return i;
			}
		}

		return -1;
	}

	private static bool IsSetParameterCommand(byte cmd)
	{
		// `Set*` idempotenti; esclusi Get/Preset/Recall/`Save`/`Reload`
		return cmd == 30 || (cmd >= 43 && cmd <= 51);
	}

	private void PC_to_DeviceByHID(byte[] b)
	{
		if (isConnect)
		{
			CDProcess.SendBytesNoLength(b);
		}
		else
		{
			Start_Flash_Unlink();
		}
	}

	private void Device_Online()
	{
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 31;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		if (isConnect)
		{
			QueueFrame(sendpara2);
		}
	}

	private void timer1_Tick(object sender, EventArgs e)
	{
		int index = -1;
		for (int i = 0; i < lsend.Count; i++)
		{
			if (send_para_enable || IsGetCommand(lsend[i].send[3]))
			{
				index = i;
				break;
			}
		}
		if (index >= 0)
		{
			sendpara sendpara2 = lsend[index];
			PC_to_DeviceByHID(sendpara2.send);
			lsend.RemoveAt(index);
		}
		else if (cnt++ > 10)
		{
			cnt = 0;
			Device_Online();
		}
	}

	private void tm_flush_Tick(object sender, EventArgs e)
	{
		switch (state_flash)
		{
		case 0:
			tm_flush.Enabled = true;
			gp_linkinfo.Visible = false;
			tm_flush.Interval = 300;
			state_flash = 1;
			break;
		case 1:
			gp_linkinfo.Visible = true;
			state_flash = 2;
			tm_flush.Interval = 500;
			break;
		case 2:
			tm_flush.Enabled = false;
			gp_linkinfo.Visible = false;
			state_flash = 0;
			break;
		}
	}

	private void Start_writePara(bool includeEq = true)
	{
		sendEqOnDownload = includeEq;
		timer_download.Enabled = true;
	}

	private void timer_download_Tick(object sender, EventArgs e)
	{
		timer_download.Enabled = false;
		bool includeEq = sendEqOnDownload;
		sendEqOnDownload = true;
		SetInvol();
		SetBBEFlag();
		Send_Edit();
		SetEQFlag();
		for (byte b = 0; b < 4; b++)
		{
			SetOutvol(b);
		}
		for (byte b = 0; b < 4; b++)
		{
			SetMute(b);
		}
		for (byte b = 0; b < 4; b++)
		{
			SetDelay(b);
		}
		for (byte b = 0; b < 4; b++)
		{
			SetLowPass(b);
		}
		for (byte b = 0; b < 4; b++)
		{
			SetHighPass(b);
		}
		if (includeEq)
		{
			for (byte b = 0; b < 4; b++)
			{
				for (int i = 0; i < 31; i++)
				{
					SetEQPara(b, i);
				}
			}
		}
	}

	private void SetInvol()
	{
		if (!IsValidVolume(cur_para.in_vol))
		{
			return;
		}
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 45;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = (byte)cur_para.in_vol;
		sendpara2.send[b++] = (byte)(cur_para.in_vol >> 8);
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		QueueFrame(sendpara2);
	}

	private void SetOutvol(byte ch)
	{
		if (ch >= GEQ_CH || !IsValidVolume(cur_para.out_vol[ch]))
		{
			return;
		}
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 49;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = ch;
		sendpara2.send[b++] = (byte)cur_para.out_vol[ch];
		sendpara2.send[b++] = (byte)(cur_para.out_vol[ch] >> 8);
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		QueueFrame(sendpara2);
	}

	private void SetEQFlag()
	{
		if (!IsValidFlag(cur_para.eq_passflag))
		{
			return;
		}
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 46;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = cur_para.eq_passflag;
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		QueueFrame(sendpara2);
	}

	private void SetBBEFlag()
	{
		if (!IsValidFlag(cur_para.bbe_flag))
		{
			return;
		}
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 43;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = cur_para.bbe_flag;
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		QueueFrame(sendpara2);
	}

	private void SetMute(byte ch)
	{
		if (ch >= GEQ_CH || !IsValidFlag(cur_para.mute_flag[ch]))
		{
			return;
		}
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 44;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = ch;
		sendpara2.send[b++] = cur_para.mute_flag[ch];
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		QueueFrame(sendpara2);
	}

	private void SetDelay(byte ch)
	{
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 48;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = ch;
		sendpara2.send[b++] = cur_para.delay[ch];
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		QueueFrame(sendpara2);
	}

	private void SetLowPass(byte ch)
	{
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 50;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = ch;
		sendpara2.send[b++] = (byte)cur_para.lowpass[ch];
		sendpara2.send[b++] = (byte)(cur_para.lowpass[ch] >> 8);
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		QueueFrame(sendpara2);
	}

	private void SetHighPass(byte ch)
	{
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 51;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = ch;
		sendpara2.send[b++] = (byte)cur_para.highpass[ch];
		sendpara2.send[b++] = (byte)(cur_para.highpass[ch] >> 8);
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		QueueFrame(sendpara2);
	}

	private void ToggleMute(byte ch)
	{
		Button button = null;
		switch (ch)
		{
		case 0:
			button = mute_1;
			break;
		case 1:
			button = mute_2;
			break;
		case 2:
			button = mute_3;
			break;
		case 3:
			button = mute_4;
			break;
		}
		if (cur_para.mute_flag[ch] == 1)
		{
			cur_para.mute_flag[ch] = 0;
			UpdateButton(button, "ATTIVO", UIStyle.SurfaceAlt);
		}
		else
		{
			cur_para.mute_flag[ch] = 1;
			UpdateButton(button, "MUTO", UIStyle.DangerFill);
		}
		SetMute(ch);
	}

	private void mute_set(byte ch)
	{
		if (cur_para.edit_mode == 1)
		{
			ch = 5;
		}
		switch (ch)
		{
		case 0:
			ToggleMute(0);
			return;
		case 1:
			ToggleMute(1);
			return;
		case 2:
			ToggleMute(2);
			return;
		case 3:
			ToggleMute(3);
			return;
		}
		ToggleMute(0);
		ToggleMute(1);
		ToggleMute(2);
		ToggleMute(3);
	}

	private void mute_1_Click(object sender, EventArgs e)
	{
		mute_set(0);
	}

	private void mute_2_Click(object sender, EventArgs e)
	{
		mute_set(1);
	}

	private void mute_3_Click(object sender, EventArgs e)
	{
		mute_set(2);
	}

	private void mute_4_Click(object sender, EventArgs e)
	{
		mute_set(3);
	}

	private void btn_eqflag_Click(object sender, EventArgs e)
	{
		if (cur_para.eq_passflag == 0)
		{
			cur_para.eq_passflag = 1;
		}
		else
		{
			cur_para.eq_passflag = 0;
		}
		UpdateBypassVisual(cur_para.eq_passflag == 1);
		SetEQFlag();
	}

	private void btn_slot_a_Click(object sender, EventArgs e)
	{
		SwitchSlot(useB: false);
	}

	private void btn_slot_b_Click(object sender, EventArgs e)
	{
		SwitchSlot(useB: true);
	}

	private void btn_slot_copy_Click(object sender, EventArgs e)
	{
		CopyActiveSlotToOther();
	}

	private void outvol1_ValueChanged(object sender, EventArgs e)
	{
		if (!IsValidVolume(outvol1.Value))
		{
			return;
		}
		cur_para.out_vol[0] = (short)outvol1.Value;
		ll_outvol1.Text = (double)cur_para.out_vol[0] * 0.5 - 40.0 + "dB";
		SetOutvol(0);
		if (cur_para.edit_mode == 1)
		{
			outvol2.Value = outvol1.Value;
			outvol3.Value = outvol1.Value;
			outvol4.Value = outvol1.Value;
		}
	}

	private void outvol2_ValueChanged(object sender, EventArgs e)
	{
		if (!IsValidVolume(outvol2.Value))
		{
			return;
		}
		cur_para.out_vol[1] = (short)outvol2.Value;
		ll_outvol2.Text = (double)cur_para.out_vol[1] * 0.5 - 40.0 + "dB";
		SetOutvol(1);
		if (cur_para.edit_mode == 1)
		{
			outvol1.Value = outvol2.Value;
			outvol3.Value = outvol2.Value;
			outvol4.Value = outvol2.Value;
		}
	}

	private void outvol3_ValueChanged(object sender, EventArgs e)
	{
		if (!IsValidVolume(outvol3.Value))
		{
			return;
		}
		cur_para.out_vol[2] = (short)outvol3.Value;
		ll_outvol3.Text = (double)cur_para.out_vol[2] * 0.5 - 40.0 + "dB";
		SetOutvol(2);
		if (cur_para.edit_mode == 1)
		{
			outvol1.Value = outvol3.Value;
			outvol2.Value = outvol3.Value;
			outvol4.Value = outvol3.Value;
		}
	}

	private void outvol4_ValueChanged(object sender, EventArgs e)
	{
		if (!IsValidVolume(outvol4.Value))
		{
			return;
		}
		cur_para.out_vol[3] = (short)outvol4.Value;
		ll_outvol4.Text = (double)cur_para.out_vol[3] * 0.5 - 40.0 + "dB";
		SetOutvol(3);
		if (cur_para.edit_mode == 1)
		{
			outvol1.Value = outvol4.Value;
			outvol2.Value = outvol4.Value;
			outvol3.Value = outvol4.Value;
		}
	}

	private void btn_bbe_Click(object sender, EventArgs e)
	{
		if (cur_para.bbe_flag == 1)
		{
			cur_para.bbe_flag = 0;
			UpdateButton(btn_bbe, "BBE OFF", UIStyle.SurfaceAlt);
		}
		else
		{
			cur_para.bbe_flag = 1;
			UpdateButton(btn_bbe, "BBE ON", UIStyle.Accent);
		}
		SetBBEFlag();
	}

	private void Send_Edit()
	{
		if (!IsValidFlag(cur_para.edit_mode))
		{
			return;
		}
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 30;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = cur_para.edit_mode;
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		QueueFrame(sendpara2);
	}

	private void cb_together_CheckedChanged(object sender, EventArgs e)
	{
		if (cb_together.Checked)
		{
			cur_para.edit_mode = 1;
		}
		else
		{
			cur_para.edit_mode = 0;
		}
		Send_Edit();
	}

	private void Send_Save(byte mode)
	{
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 54;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = mode;
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		bool prev = _userConfirmedSaveReload;
		_userConfirmedSaveReload = true;
		try { QueueFrame(sendpara2); } finally { _userConfirmedSaveReload = prev; }
	}

	private void Send_Recall(byte mode)
	{
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 52;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = mode;
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		QueueFrame(sendpara2);
	}

	private void Send_Reload()
	{
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 53;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		bool prev = _userConfirmedSaveReload;
		_userConfirmedSaveReload = true;
		try { QueueFrame(sendpara2); } finally { _userConfirmedSaveReload = prev; }
	}

	private void btn_mode_save_Click(object sender, EventArgs e)
	{
		if (MessageBoxForm.Show("Salvare i parametri nella memoria [" + cb_para_mode_save.SelectedItem.ToString() + "]?", "SÌ", "NO") == DialogResult.OK)
		{
			Send_Save((byte)cb_para_mode_save.SelectedIndex);
		}
	}

	private void btn_mode_reload_Click(object sender, EventArgs e)
	{
		if (MessageBoxForm.Show("Richiamare i parametri dalla memoria [" + cb_para_mode_reload.SelectedItem.ToString() + "]?", "SÌ", "NO") == DialogResult.OK)
		{
			Send_Recall((byte)cb_para_mode_reload.SelectedIndex);
		}
	}

	private void btn_reload_Click(object sender, EventArgs e)
	{
		if (MessageBoxForm.Show("Ripristinare i parametri predefiniti?", "SÌ", "NO") == DialogResult.OK)
		{
			Send_Reload();
		}
	}

	private void In_vol_ValueChanged(object sender, EventArgs e)
	{
		if (!IsValidVolume(In_vol.Value))
		{
			return;
		}
		cur_para.in_vol = (short)In_vol.Value;
		ll_inVol.Text = (double)cur_para.in_vol * 0.5 - 40.0 + "dB";
		SetInvol();
	}

	private void getPara(byte cmd, byte mode)
	{
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = cmd;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = mode;
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		if (isConnect)
		{
			QueueFrame(sendpara2);
		}
	}

	private void getEQPara(byte ch, byte index)
	{
		byte b = 0;
		sendpara sendpara2 = new sendpara();
		sendpara2.send[b++] = 165;
		sendpara2.send[b++] = 90;
		sendpara2.send[b++] = factory_id;
		sendpara2.send[b++] = 38;
		sendpara2.send[b++] = 0;
		sendpara2.send[b++] = ch;
		sendpara2.send[b++] = index;
		sendpara2.send[b++] = 22;
		sendpara2.send[4] = (byte)(b - 6);
		sendpara2.len = b;
		if (isConnect)
		{
			QueueFrame(sendpara2);
		}
	}

	private void btn_sync_device_Click(object sender, EventArgs e)
	{
		start_get_para();
	}

	private void outvol1_Scroll(object sender, ScrollEventArgs e)
	{
	}

	private void btn_Color_Click(object sender, EventArgs e)
	{
		// Custom colors are not allowed: the theme is owned by UIStyle tokens only.
		BackColor = UIStyle.Background;
	}

	public static string ByteToString(byte[] bytes)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (byte b in bytes)
		{
			stringBuilder.AppendFormat("{0:X2}", b);
		}
		return stringBuilder.ToString();
	}

	public static string ByteToDecString(byte[] bytes)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (byte b in bytes)
		{
			stringBuilder.AppendFormat("{0:D2},", b);
		}
		return stringBuilder.ToString();
	}

	public static byte[] StringToByte(string str)
	{
		byte[] array = new byte[str.Length / 2];
		for (int i = 0; i < str.Length / 2; i++)
		{
			int num = Convert.ToInt32(str.Substring(i * 2, 2), 16);
			array[i] = (byte)num;
		}
		return array;
	}

	/// <summary>
	/// P11: variante robusta di <see cref="StringToByte(string)"/> per input NON fidati (preset corrotti).
	/// Non lancia: ritorna false su null, lunghezza dispari, caratteri non esadecimali, byte fuori range, overflow.
	/// **Additiva**: non modifica il comportamento di <see cref="StringToByte(string)"/> né il parsing preset esistente;
	/// non invia nulla all'hardware; non altera protocollo/range (la validazione range resta <c>IsValidPreset</c>/<c>IsValidGain</c>/<c>IsValidVolume</c>).
	/// </summary>
	public static bool TryStringToByte(string str, out byte[] bytes)
	{
		bytes = Array.Empty<byte>();
		if (str is null)
		{
			return false;
		}

		int len = str.Length;
		if (len == 0 || (len & 1) != 0)
		{
			return false;
		}

		var result = new byte[len / 2];
		for (int i = 0; i < result.Length; i++)
		{
			int hi = HexNibble(str[i * 2]);
			int lo = HexNibble(str[i * 2 + 1]);
			if (hi < 0 || lo < 0)
			{
				return false;
			}

			result[i] = (byte)((hi << 4) | lo);
		}

		bytes = result;
		return true;
	}

	private static int HexNibble(char c)
	{
		if (c >= '0' && c <= '9')
		{
			return c - '0';
		}
		if (c >= 'a' && c <= 'f')
		{
			return c - 'a' + 10;
		}
		if (c >= 'A' && c <= 'F')
		{
			return c - 'A' + 10;
		}
		return -1;
	}

	private void btn_save_pc_Click(object sender, EventArgs e)
	{
		SaveFileDialog saveFileDialog = new SaveFileDialog();
		saveFileDialog.RestoreDirectory = true;
		saveFileDialog.Filter = "File di testo (*.txt)|*.txt|Tutti i file (*.*)|*.*";
		saveFileDialog.AddExtension = true;
		saveFileDialog.RestoreDirectory = true;
		saveFileDialog.Title = "Salva i parametri su PC";
		string text = Environment.CurrentDirectory + "\\audio_data";
		if (!Directory.Exists(text))
		{
			Directory.CreateDirectory(text);
		}
		saveFileDialog.InitialDirectory = text;
		if (saveFileDialog.ShowDialog() != DialogResult.OK)
		{
			return;
		}
		FileStream fileStream = new FileStream(saveFileDialog.FileName, FileMode.Create);
		StreamWriter streamWriter = new StreamWriter(fileStream);
		try
		{
			byte[] bytes = cur_para.getPara();
			streamWriter.WriteLine(id_string);
			streamWriter.WriteLine(ByteToString(bytes));
			streamWriter.WriteLine(ByteToDecString(bytes));
			streamWriter.WriteLine(DateTime.Now);
			streamWriter.Flush();
		}
		catch (Exception ex)
		{
			MessageBox.Show(ex.Message.ToString(), "Errore di salvataggio", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
		finally
		{
			streamWriter.Close();
			fileStream.Close();
		}
	}

	private void btn_load_from_pc_Click(object sender, EventArgs e)
	{
		OpenFileDialog openFileDialog = new OpenFileDialog();
		openFileDialog.Filter = "File di testo (*.txt)|*.txt|Tutti i file (*.*)|*.*";
		openFileDialog.RestoreDirectory = true;
		openFileDialog.Title = "Carica i parametri dal PC";
		if (openFileDialog.ShowDialog() != DialogResult.OK)
		{
			return;
		}
		FileStream fileStream = new FileStream(openFileDialog.FileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
		StreamReader streamReader = new StreamReader(fileStream);
		try
		{
			byte[] array = new byte[200];
			string text = streamReader.ReadLine();
			if (text != id_string)
			{
				MessageBox.Show("File dei parametri non valido!", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
			string str = streamReader.ReadLine();
			array = StringToByte(str);
			if (array.Length != 165)
			{
				MessageBox.Show("File dei parametri non valido!", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
			para loaded = new para();
			loaded.parsePara(loaded, array);
			if (!IsValidPreset(loaded))
			{
				MessageBox.Show("Parametri fuori intervallo: file non applicato.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
			ushort[,] startGains = (ushort[,])cur_para.eq_gain.Clone();
			ushort[,] targetGains = (ushort[,])loaded.eq_gain.Clone();
			CopyNonEqParameters(loaded, cur_para);
			send_para_enable = false;
			try
			{
				if (cur_para.bbe_flag == 0)
				{
					UpdateButton(btn_bbe, "BBE OFF", UIStyle.SurfaceAlt);
				}
				else
				{
					UpdateButton(btn_bbe, "BBE ON", UIStyle.Accent);
				}
				if (cur_para.mute_flag[0] == 0)
				{
					UpdateButton(mute_1, "ATTIVO", UIStyle.SurfaceAlt);
				}
				else
				{
					UpdateButton(mute_1, "MUTO", UIStyle.DangerFill);
				}
				if (cur_para.mute_flag[1] == 0)
				{
					UpdateButton(mute_2, "ATTIVO", UIStyle.SurfaceAlt);
				}
				else
				{
					UpdateButton(mute_2, "MUTO", UIStyle.DangerFill);
				}
				if (cur_para.mute_flag[2] == 0)
				{
					UpdateButton(mute_3, "ATTIVO", UIStyle.SurfaceAlt);
				}
				else
				{
					UpdateButton(mute_3, "MUTO", UIStyle.DangerFill);
				}
				if (cur_para.mute_flag[3] == 0)
				{
					UpdateButton(mute_4, "ATTIVO", UIStyle.SurfaceAlt);
				}
				else
				{
					UpdateButton(mute_4, "MUTO", UIStyle.DangerFill);
				}
				UpdateScrollBar(In_vol, cur_para.in_vol);
				UpdateBypassVisual(cur_para.eq_passflag == 1);
				UpdateScrollBar(outvol1, cur_para.out_vol[0]);
				UpdateScrollBar(outvol2, cur_para.out_vol[1]);
				UpdateScrollBar(outvol3, cur_para.out_vol[2]);
				UpdateScrollBar(outvol4, cur_para.out_vol[3]);
				if (cur_para.edit_mode == 1)
				{
					UpdateCheckBox(cb_together, val: true);
				}
				else
				{
					UpdateCheckBox(cb_together, val: false);
				}
			}
			finally
			{
				send_para_enable = true;
			}
			// Fase 2, feature 2: il file contiene la curva effettiva salvata;
			// diventa la base dello slot attivo (trasformata inversa rispetto
			// all'Amount corrente) e l'obiettivo della transizione è la curva
			// riscalata: con Amount 0% si applica una curva piatta.
			int amount = ActiveAmount;
			ushort[,] effectiveTarget = new ushort[ChannelCount, BandCount];
			for (int channel = 0; channel < ChannelCount; channel++)
			{
				for (int band = 0; band < BandCount; band++)
				{
					ActiveBase[channel, band] = (ushort)EqCurveMath.InverseScale(targetGains[channel, band], amount);
					effectiveTarget[channel, band] = (ushort)EqCurveMath.ScaleAmount(ActiveBase[channel, band], amount);
				}
			}
			Start_writePara(includeEq: false);
			BeginGainTransition(startGains, effectiveTarget, PresetTransitionMs);
			CommitHistory();
		}
		catch (Exception ex)
		{
			MessageBox.Show(ex.Message.ToString(), "Errore di caricamento", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
		finally
		{
			streamReader.Close();
			fileStream.Close();
		}
	}

	private void start_get_para()
	{
		form1.Invoke((MethodInvoker)(() =>
		{
			CancelTransition();
			timer_upload.Start();
		}));
		read_state = 0;
		read_index = 0;
		send_para_enable = false;
	}

	private void timer_upload_para_loop()
	{
		switch (read_state)
		{
		case 0:
			getPara(33, 32);
			read_state++;
			read_index = 0;
			break;
		case 1:
			getPara(34, 32);
			read_state++;
			break;
		case 2:
			getEQPara(32, read_index++);
			if (read_index >= 4)
			{
				read_index = 0;
				read_state++;
			}
			break;
		case 3:
			getPara(35, 32);
			read_state++;
			break;
		case 4:
			getPara(36, 32);
			read_state++;
			break;
		case 5:
			getPara(37, 32);
			read_state++;
			break;
		case 6:
			getPara(39, 32);
			read_state++;
			break;
		case 7:
			getPara(40, 32);
			read_state++;
			break;
		case 8:
			getPara(42, 32);
			read_state++;
			break;
		case 9:
			getPara(41, 32);
			read_state++;
			break;
		case 10:
			getPara(29, 32);
			read_state++;
			timer_upload.Interval = 2000;
			break;
		default:
			timer_upload.Enabled = false;
			timer_upload.Interval = 50;
			send_para_enable = true;
			SyncActiveSlotFromCurrent();
			// La sincronizza riallinea la cronologia allo stato del device:
			// nuovo punto di partenza, le pile undo/redo vengono azzerate.
			history.Reset(BuildHistoryState());
			UpdateUndoRedoButtons();
			UpdatePresetBarSyncState(isConnect ? DeviceSyncState.Ready : DeviceSyncState.Disconnected,
				isConnect ? "Pronto" : "Disconnesso");
			break;
		}
	}

	private void timer_upload_Tick(object sender, EventArgs e)
	{
		timer_upload_para_loop();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			eqTransition.Dispose();

			// P6: chiudere trasporto HID (StopAutoConnect -> Dispose) su dispose
			if (CDProcess != null)
			{
				CDProcess.Close();
			}

			if (components != null)
			{
				components.Dispose();
			}
		}

		base.Dispose(disposing);
	}

	// --- Preset nominali e calibrazione ambiente ---

	private void InitializePresetAndCalibrationBar()
	{
		const int barHeight = 32;
		const int shiftY = 38;

		// Sposta verso il basso la sezione EQ e le barre inferiori per far spazio alla strip PRESET
		groupBox2.Location = new Point(groupBox2.Location.X, groupBox2.Location.Y + shiftY);
		panel1.Location = new Point(panel1.Location.X, panel1.Location.Y + shiftY);
		panel_ab.Location = new Point(panel_ab.Location.X, panel_ab.Location.Y + shiftY);
		panel_tools.Location = new Point(panel_tools.Location.X, panel_tools.Location.Y + shiftY);
		statusStrip1.Location = new Point(statusStrip1.Location.X, statusStrip1.Location.Y + shiftY);
		ClientSize = new Size(ClientSize.Width, ClientSize.Height + shiftY);

		_presetBar = new PresetManagerControl
		{
			Location = new Point(5, 175),
			Size = new Size(1255, barHeight),
			Name = "presetBar"
		};
		_presetBar.ApplyRequested += preset =>
		{
			// Default sicuro: applica solo ai canali visibili (CH1/CH3) o a tutti se "Tutti i canali" è attivo
			bool[] mask = GetDefaultApplyChannelMask();
			ApplyPresetCurves(preset.GainsDb, mask, preset.Name, preset);
		};
		_presetBar.ManageRequested += OpenPresetManagerDialog;
		_presetBar.CalibrationRequested += OpenRoomCalibrationWizard;
		Controls.Add(_presetBar);

		_applyCoordinator = new EqCurveApplyCoordinator(new EqFormHidTransport(this));
		_applyCoordinator.StateChanged += UpdatePresetBarSyncState;
	}

	private bool[] GetDefaultApplyChannelMask()
	{
		if (cur_para.edit_mode == 1)
		{
			return new[] { true, true, true, true };
		}
		// Canali esplicitamente esposti nella vista principale (CH1 SX + CH3 DX)
		return new[] { true, false, true, false };
	}

	private void RefreshPresetBar(string keepId = null)
	{
		if (_presetBar == null) return;
		var all = _presetRepo.ListAll();
		_presetBar.SetPresets(all, keepId ?? _activePreset?.Id);
		UpdateActivePresetDirtyFlag();
	}

	private void UpdateActivePresetDirtyFlag()
	{
		if (_presetBar == null || _activePreset == null)
		{
			_presetBar?.SetModified(false);
			return;
		}
		double[][] currentDb = EqBandTable.RawToDbMatrix(cur_para.eq_gain);
		bool dirty = !_activePreset.CurveEquals(currentDb, 0.15);
		_presetBar.SetModified(dirty, _activePreset.Name);
	}

	private void UpdatePresetBarSyncState(DeviceSyncState state, string message)
	{
		if (_presetBar == null) return;
		Color color = state switch
		{
			DeviceSyncState.Ready or DeviceSyncState.Verified => UIStyle.Success,
			DeviceSyncState.Synchronizing or DeviceSyncState.Sending or DeviceSyncState.VerificationPending => UIStyle.Warning,
			DeviceSyncState.Disconnected or DeviceSyncState.Failed => UIStyle.Danger,
			_ => UIStyle.TextMuted
		};
		string label = $"Stato: {EqCurveApplyCoordinator.FormatStateItalian(state)}";
		_presetBar.SetSyncStateText(label, color);
	}

	private void ApplyPresetCurves(double[][] targetDb, bool[] channelMask, string presetName, NamedPreset sourcePreset = null)
	{
		if (targetDb == null || channelMask == null) return;

		CancelTransition();
		ushort[,] startGains = (ushort[,])cur_para.eq_gain.Clone();
		ushort[,] targetRaw = (ushort[,])cur_para.eq_gain.Clone();

		for (int ch = 0; ch < ChannelCount; ch++)
		{
			if (ch >= channelMask.Length || !channelMask[ch]) continue;
			for (int band = 0; band < BandCount; band++)
			{
				double val = (ch < targetDb.Length && targetDb[ch] != null && band < targetDb[ch].Length)
					? targetDb[ch][band]
					: 0.0;
				ushort raw = (ushort)EqBandTable.DbToRawClamped(val);
				targetRaw[ch, band] = raw;
				ActiveBase[ch, band] = raw;
				ActiveSlot[ch, band] = raw;
			}
		}

		// Azzera Amount al 100% per evitare doppio scaling sulla curva preset appena applicata
		ActiveAmount = EqCurveMath.AmountDefaultPercent;
		UpdateAmountUI();

		_activePreset = sourcePreset?.Clone();
		BeginGainTransition(startGains, targetRaw, PresetTransitionMs);
		CommitHistory();
		_presetBar?.SetModified(false, presetName);
		UpdatePresetBarSyncState(
			isConnect ? DeviceSyncState.VerificationPending : DeviceSyncState.Disconnected,
			isConnect ? $"Inviato '{presetName}' (verifica readback in attesa)" : "Disconnesso");
	}

	private void OpenPresetManagerDialog()
	{
		double[][] currentDb = EqBandTable.RawToDbMatrix(cur_para.eq_gain);
		bool[] defaultMask = GetDefaultApplyChannelMask();

		using var dlg = new PresetManagerDialog(
			_presetRepo,
			_calibrationStore,
			currentDb,
			defaultMask,
			(gainsDb, mask, name) => ApplyPresetCurves(gainsDb, mask, name));

		dlg.ShowDialog(this);
		if (dlg.HasLibraryChanged)
		{
			RefreshPresetBar();
		}
	}

	private void OpenRoomCalibrationWizard()
	{
		double[][] snapshotDb = EqBandTable.RawToDbMatrix(cur_para.eq_gain);
		using var audioDevice = new WasapiMeasurementDevice();
		using var wizard = new RoomCalibrationWizard(
			audioDevice,
			_applyCoordinator,
			_calibrationStore,
			_presetRepo,
			snapshotDb,
			isConnect && send_para_enable,
			cur_para.edit_mode == 1);

		wizard.ShowDialog(this);
		if (wizard.HasSavedNewProfile)
		{
			RefreshPresetBar();
		}
	}

	private void CompleteReadback(int channel)
	{
		if (channel < 0 || channel >= ChannelCount) return;
		System.Threading.Tasks.TaskCompletionSource<ushort[]> tcs;
		lock (_readbackLock)
		{
			tcs = _pendingReadback[channel];
			_pendingReadback[channel] = null;
		}
		if (tcs != null)
		{
			var copy = new ushort[BandCount];
			for (int b = 0; b < BandCount; b++) copy[b] = cur_para.eq_gain[channel, b];
			tcs.TrySetResult(copy);
		}
	}

	private sealed class EqFormHidTransport : IEqHardwareTransport
	{
		private readonly EQForm _form;

		public EqFormHidTransport(EQForm form)
		{
			_form = form;
		}

		public bool IsConnected => _form.isConnect;

		public bool IsReadyForWrites => _form.isConnect && _form.send_para_enable;

		public System.Threading.Tasks.Task SendEqBandAsync(int channel, int band, ushort rawValue, System.Threading.CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (channel < 0 || channel >= ChannelCount || band < 0 || band >= BandCount || !IsValidGain(rawValue))
			{
				throw new ArgumentOutOfRangeException(nameof(rawValue));
			}

			Action send = () =>
			{
				_form.cur_para.eq_gain[channel, band] = rawValue;
				_form.ActiveSlot[channel, band] = rawValue;
				_form.GeqForChannel(channel)?.Set_Bar_ValueSilent(band, rawValue);
				_form.SetEQPara((byte)channel, band);
			};

			if (_form.InvokeRequired) _form.BeginInvoke(send);
			else send();

			return System.Threading.Tasks.Task.CompletedTask;
		}

		public async System.Threading.Tasks.Task<ushort[]> ReadbackChannelEqAsync(int channel, System.Threading.CancellationToken cancellationToken)
		{
			if (channel < 0 || channel >= ChannelCount || !_form.isConnect)
			{
				return null;
			}

			var tcs = new System.Threading.Tasks.TaskCompletionSource<ushort[]>(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
			lock (_form._readbackLock)
			{
				_form._pendingReadback[channel] = tcs;
			}

			Action request = () => _form.getEQPara(32, (byte)channel);
			if (_form.InvokeRequired) _form.BeginInvoke(request);
			else request();

			using (cancellationToken.Register(() => tcs.TrySetCanceled()))
			{
				var completed = await System.Threading.Tasks.Task.WhenAny(tcs.Task, System.Threading.Tasks.Task.Delay(1500, cancellationToken)).ConfigureAwait(false);
				if (completed == tcs.Task)
				{
					return await tcs.Task.ConfigureAwait(false);
				}
			}

			lock (_form._readbackLock)
			{
				if (_form._pendingReadback[channel] == tcs) _form._pendingReadback[channel] = null;
			}
			return null;
		}
	}

	private void InitializeComponent()
	{
            this.components = new System.ComponentModel.Container();
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.tsslConnectStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabel1 = new System.Windows.Forms.ToolStripStatusLabel();
            this.menu_main = new System.Windows.Forms.MenuStrip();
            this.menu_help = new System.Windows.Forms.ToolStripMenuItem();
            this.menu_about = new System.Windows.Forms.ToolStripMenuItem();
            this.timer1 = new System.Windows.Forms.Timer(this.components);
            this.tm_flush = new System.Windows.Forms.Timer(this.components);
            this.timer_download = new System.Windows.Forms.Timer(this.components);
            this.timer_upload = new System.Windows.Forms.Timer(this.components);
            this.gp_linkinfo = new System.Windows.Forms.GroupBox();
            this.label4 = new System.Windows.Forms.Label();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.btn_bbe = new System.Windows.Forms.Button();
            this.btn_sync_device = new System.Windows.Forms.Button();
            this.ll_inVol = new System.Windows.Forms.Label();
            this.btn_Color = new System.Windows.Forms.Button();
            this.btn_eqflag = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.In_vol = new EQControl.CyberSlider();
            this.btn_load_from_pc = new System.Windows.Forms.Button();
            this.btn_save_pc = new System.Windows.Forms.Button();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.tabControl1 = new System.Windows.Forms.TabControl();
            this.tabPage1 = new System.Windows.Forms.TabPage();
            this.geq2 = new EQControl.GEQ();
            this.tabPage4 = new System.Windows.Forms.TabPage();
            this.geq4 = new EQControl.GEQ();
            this.geq1 = new EQControl.GEQ();
            this.geq3 = new EQControl.GEQ();
            this.panel1 = new System.Windows.Forms.Panel();
            this.cb_together = new EQControl.CyberCheckBox();
            this.mute_1 = new System.Windows.Forms.Button();
            this.mute_2 = new System.Windows.Forms.Button();
            this.mute_3 = new System.Windows.Forms.Button();
            this.mute_4 = new System.Windows.Forms.Button();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.ll_outvol4 = new System.Windows.Forms.Label();
            this.label10 = new System.Windows.Forms.Label();
            this.outvol4 = new EQControl.CyberSlider();
            this.ll_outvol3 = new System.Windows.Forms.Label();
            this.label8 = new System.Windows.Forms.Label();
            this.outvol3 = new EQControl.CyberSlider();
            this.ll_outvol2 = new System.Windows.Forms.Label();
            this.label6 = new System.Windows.Forms.Label();
            this.outvol2 = new EQControl.CyberSlider();
            this.ll_outvol1 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.outvol1 = new EQControl.CyberSlider();
            this.groupBox8 = new System.Windows.Forms.GroupBox();
            this.btn_reload = new System.Windows.Forms.Button();
            this.btn_mode_save = new System.Windows.Forms.Button();
            this.cb_para_mode_reload = new EQControl.CyberComboBox();
            this.label18 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.btn_mode_reload = new System.Windows.Forms.Button();
            this.cb_para_mode_save = new EQControl.CyberComboBox();
            this.toolTip1 = new System.Windows.Forms.ToolTip(this.components);
            this.pictureBox1 = new System.Windows.Forms.PictureBox();
            this.groupBox4 = new System.Windows.Forms.GroupBox();
            this.panel_ab = new System.Windows.Forms.Panel();
            this.lbl_ab = new System.Windows.Forms.Label();
            this.btn_slot_a = new System.Windows.Forms.Button();
            this.btn_slot_b = new System.Windows.Forms.Button();
            this.btn_slot_copy = new System.Windows.Forms.Button();
            this.panel_tools = new System.Windows.Forms.Panel();
            this.btn_undo = new System.Windows.Forms.Button();
            this.btn_redo = new System.Windows.Forms.Button();
            this.btn_flatten = new System.Windows.Forms.Button();
            this.lbl_amount = new System.Windows.Forms.Label();
            this.sld_amount = new EQControl.CyberSlider();
            this.lbl_amount_val = new System.Windows.Forms.Label();
            this.btn_smooth = new System.Windows.Forms.Button();
            this.lbl_radius = new System.Windows.Forms.Label();
            this.cb_radius = new System.Windows.Forms.ComboBox();
            this.timer_history = new System.Windows.Forms.Timer(this.components);
            this.statusStrip1.SuspendLayout();
            this.menu_main.SuspendLayout();
            this.gp_linkinfo.SuspendLayout();
            this.groupBox1.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.tabControl1.SuspendLayout();
            this.tabPage1.SuspendLayout();
            this.tabPage4.SuspendLayout();
            this.panel1.SuspendLayout();
            this.groupBox3.SuspendLayout();
            this.groupBox8.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).BeginInit();
            this.groupBox4.SuspendLayout();
            this.panel_ab.SuspendLayout();
            this.panel_tools.SuspendLayout();
            this.SuspendLayout();
            // 
            // statusStrip1
            // 
            this.statusStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsslConnectStatus,
            this.toolStripStatusLabel1});
            this.statusStrip1.Location = new System.Drawing.Point(0, 674);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.RightToLeft = System.Windows.Forms.RightToLeft.Yes;
            this.statusStrip1.Size = new System.Drawing.Size(1267, 22);
            this.statusStrip1.TabIndex = 40;
            this.statusStrip1.Text = "statusStrip1";
            // 
            // tsslConnectStatus
            // 
            this.tsslConnectStatus.ForeColor = System.Drawing.Color.Red;
            this.tsslConnectStatus.Name = "tsslConnectStatus";
            this.tsslConnectStatus.Size = new System.Drawing.Size(82, 17);
            this.tsslConnectStatus.Text = "Non collegato";
            // 
            // toolStripStatusLabel1
            // 
            this.toolStripStatusLabel1.Name = "toolStripStatusLabel1";
            this.toolStripStatusLabel1.Size = new System.Drawing.Size(103, 17);
            this.toolStripStatusLabel1.Text = "Stato connessione";
            // 
            // menu_main
            // 
            this.menu_main.AutoSize = false;
            this.menu_main.BackColor = UIStyle.Surface;
            this.menu_main.Dock = System.Windows.Forms.DockStyle.Top;
            this.menu_main.Font = UIStyle.FontBold;
            this.menu_main.ForeColor = UIStyle.TextPrimary;
            this.menu_main.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.menu_help});
            this.menu_main.Location = new System.Drawing.Point(0, 0);
            this.menu_main.Name = "menu_main";
            this.menu_main.Size = new System.Drawing.Size(1267, 26);
            this.menu_main.TabIndex = 47;
            this.menu_main.Text = "menu_main";
            // 
            // menu_help
            // 
            this.menu_help.Name = "menu_help";
            this.menu_help.Size = new System.Drawing.Size(51, 22);
            this.menu_help.Text = "&Aiuto";
            // 
            // menu_about
            // 
            this.menu_about.Name = "menu_about";
            this.menu_about.ShortcutKeys = System.Windows.Forms.Keys.F1;
            this.menu_about.Size = new System.Drawing.Size(214, 24);
            this.menu_about.Text = "&Informazioni su ]-[iDaEQ";
            this.menu_about.Click += new System.EventHandler(this.menu_about_Click);
            this.menu_help.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.menu_about});
            // 
            // timer1
            // 
            this.timer1.Enabled = true;
            this.timer1.Interval = 20;
            this.timer1.Tick += new System.EventHandler(this.timer1_Tick);
            // 
            // tm_flush
            // 
            this.tm_flush.Interval = 500;
            this.tm_flush.Tick += new System.EventHandler(this.tm_flush_Tick);
            // 
            // timer_download
            // 
            this.timer_download.Interval = 150;
            this.timer_download.Tick += new System.EventHandler(this.timer_download_Tick);
            // 
            // timer_upload
            // 
            this.timer_upload.Interval = 50;
            this.timer_upload.Tick += new System.EventHandler(this.timer_upload_Tick);
            // 
            // gp_linkinfo
            // 
            this.gp_linkinfo.BackColor = System.Drawing.Color.Transparent;
            this.gp_linkinfo.Controls.Add(this.label4);
            this.gp_linkinfo.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.gp_linkinfo.Location = new System.Drawing.Point(1090, 119);
            this.gp_linkinfo.Name = "gp_linkinfo";
            this.gp_linkinfo.Size = new System.Drawing.Size(170, 43);
            this.gp_linkinfo.TabIndex = 41;
            this.gp_linkinfo.TabStop = false;
            this.gp_linkinfo.Visible = false;
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Font = UIStyle.FontWarning;
            this.label4.ForeColor = UIStyle.Danger;
            this.label4.Location = new System.Drawing.Point(6, 14);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(171, 21);
            this.label4.TabIndex = 0;
            this.label4.Text = "Dispositivo scollegato";
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.btn_bbe);
            this.groupBox1.Controls.Add(this.btn_sync_device);
            this.groupBox1.Controls.Add(this.ll_inVol);
            this.groupBox1.Controls.Add(this.btn_Color);
            this.groupBox1.Controls.Add(this.btn_eqflag);
            this.groupBox1.Controls.Add(this.label1);
            this.groupBox1.Controls.Add(this.In_vol);
            this.groupBox1.Location = new System.Drawing.Point(0, 29);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(353, 142);
            this.groupBox1.TabIndex = 42;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "INGRESSO";
            // 
            // btn_bbe
            // 
            this.btn_bbe.BackColor = UIStyle.SurfaceAlt;
            this.btn_bbe.Font = UIStyle.FontWarning;
            this.btn_bbe.Location = new System.Drawing.Point(158, 55);
            this.btn_bbe.Name = "btn_bbe";
            this.btn_bbe.Size = new System.Drawing.Size(75, 75);
            this.btn_bbe.TabIndex = 45;
            this.btn_bbe.Text = "BBE OFF";
            this.btn_bbe.UseVisualStyleBackColor = false;
            this.btn_bbe.Click += new System.EventHandler(this.btn_bbe_Click);
            // 
            // btn_sync_device
            // 
            this.btn_sync_device.Location = new System.Drawing.Point(238, 94);
            this.btn_sync_device.Name = "btn_sync_device";
            this.btn_sync_device.Size = new System.Drawing.Size(109, 23);
            this.btn_sync_device.TabIndex = 38;
            this.btn_sync_device.Text = "Sincronizza";
            this.toolTip1.SetToolTip(this.btn_sync_device, "Sincronizza i parametri con il dispositivo");
            this.btn_sync_device.UseVisualStyleBackColor = true;
            this.btn_sync_device.Visible = false;
            this.btn_sync_device.Click += new System.EventHandler(this.btn_sync_device_Click);
            // 
            // ll_inVol
            // 
            this.ll_inVol.AutoSize = true;
            this.ll_inVol.Location = new System.Drawing.Point(251, 24);
            this.ll_inVol.Name = "ll_inVol";
            this.ll_inVol.Size = new System.Drawing.Size(26, 13);
            this.ll_inVol.TabIndex = 4;
            this.ll_inVol.Text = "0dB";
            // 
            // btn_Color
            // 
            this.btn_Color.Location = new System.Drawing.Point(238, 65);
            this.btn_Color.Name = "btn_Color";
            this.btn_Color.Size = new System.Drawing.Size(108, 23);
            this.btn_Color.TabIndex = 46;
            this.btn_Color.Text = "Colore";
            this.btn_Color.UseVisualStyleBackColor = true;
            this.btn_Color.Visible = false;
            this.btn_Color.Click += new System.EventHandler(this.btn_Color_Click);
            // 
            // btn_eqflag
            // 
            this.btn_eqflag.BackColor = UIStyle.SurfaceAlt;
            this.btn_eqflag.Font = UIStyle.FontWarning;
            this.btn_eqflag.Location = new System.Drawing.Point(61, 56);
            this.btn_eqflag.Name = "btn_eqflag";
            this.btn_eqflag.Size = new System.Drawing.Size(75, 75);
            this.btn_eqflag.TabIndex = 44;
            this.btn_eqflag.Text = "BYPASS";
            this.btn_eqflag.UseVisualStyleBackColor = false;
            this.btn_eqflag.Click += new System.EventHandler(this.btn_eqflag_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(12, 25);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(84, 13);
            this.label1.TabIndex = 3;
            this.label1.Text = "Volume ingresso";
            // 
            // In_vol
            // 
            this.In_vol.ImeMode = System.Windows.Forms.ImeMode.NoControl;
            this.In_vol.LargeChange = 1;
            this.In_vol.Location = new System.Drawing.Point(107, 22);
            this.In_vol.Maximum = 80;
            this.In_vol.Name = "In_vol";
            this.In_vol.Size = new System.Drawing.Size(141, 20);
            this.In_vol.TabIndex = 2;
            this.In_vol.Value = 80;
            this.In_vol.ValueChanged += new System.EventHandler(this.In_vol_ValueChanged);
            // 
            // btn_load_from_pc
            // 
            this.btn_load_from_pc.Location = new System.Drawing.Point(8, 85);
            this.btn_load_from_pc.Name = "btn_load_from_pc";
            this.btn_load_from_pc.Size = new System.Drawing.Size(96, 23);
            this.btn_load_from_pc.TabIndex = 48;
            this.btn_load_from_pc.Text = "Carica dati";
            this.btn_load_from_pc.UseVisualStyleBackColor = true;
            this.btn_load_from_pc.Click += new System.EventHandler(this.btn_load_from_pc_Click);
            // 
            // btn_save_pc
            // 
            this.btn_save_pc.Location = new System.Drawing.Point(8, 40);
            this.btn_save_pc.Name = "btn_save_pc";
            this.btn_save_pc.Size = new System.Drawing.Size(96, 23);
            this.btn_save_pc.TabIndex = 47;
            this.btn_save_pc.Text = "Salva dati";
            this.btn_save_pc.UseVisualStyleBackColor = true;
            this.btn_save_pc.Click += new System.EventHandler(this.btn_save_pc_Click);
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.tabControl1);
            this.groupBox2.Controls.Add(this.geq1);
            this.groupBox2.Controls.Add(this.geq3);
            this.groupBox2.Location = new System.Drawing.Point(5, 174);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(1255, 453);
            this.groupBox2.TabIndex = 43;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "Equalizzatore grafico";
            // 
            // tabControl1
            // 
            this.tabControl1.Controls.Add(this.tabPage1);
            this.tabControl1.Controls.Add(this.tabPage4);
            this.tabControl1.Location = new System.Drawing.Point(505, 336);
            this.tabControl1.Name = "tabControl1";
            this.tabControl1.SelectedIndex = 0;
            this.tabControl1.Size = new System.Drawing.Size(1263, 547);
            this.tabControl1.TabIndex = 0;
            this.tabControl1.Visible = false;
            // 
            // tabPage1
            // 
            this.tabPage1.BackColor = UIStyle.SurfaceAlt;
            this.tabPage1.Controls.Add(this.geq2);
            this.tabPage1.Location = new System.Drawing.Point(4, 22);
            this.tabPage1.Name = "tabPage1";
            this.tabPage1.Padding = new System.Windows.Forms.Padding(3);
            this.tabPage1.Size = new System.Drawing.Size(1255, 521);
            this.tabPage1.TabIndex = 0;
            this.tabPage1.Text = "Canale 1+2";
            // 
            // geq2
            // 
            this.geq2.Location = new System.Drawing.Point(5, 262);
            this.geq2.Name = "geq2";
            this.geq2.Size = new System.Drawing.Size(1250, 250);
            this.geq2.TabIndex = 1;
            // 
            // tabPage4
            // 
            this.tabPage4.BackColor = UIStyle.SurfaceAlt;
            this.tabPage4.Controls.Add(this.geq4);
            this.tabPage4.Location = new System.Drawing.Point(4, 22);
            this.tabPage4.Name = "tabPage4";
            this.tabPage4.Size = new System.Drawing.Size(1255, 521);
            this.tabPage4.TabIndex = 3;
            this.tabPage4.Text = "Canale 3+4";
            // 
            // geq4
            // 
            this.geq4.Location = new System.Drawing.Point(5, 270);
            this.geq4.Name = "geq4";
            this.geq4.Size = new System.Drawing.Size(1250, 250);
            this.geq4.TabIndex = 2;
            // 
            // geq1
            // 
            this.geq1.Location = new System.Drawing.Point(0, 16);
            this.geq1.Name = "geq1";
            this.geq1.Size = new System.Drawing.Size(1245, 214);
            this.geq1.TabIndex = 0;
            // 
            // geq3
            // 
            this.geq3.Location = new System.Drawing.Point(6, 232);
            this.geq3.Name = "geq3";
            this.geq3.Size = new System.Drawing.Size(1244, 214);
            this.geq3.TabIndex = 1;
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.cb_together);
            this.panel1.Location = new System.Drawing.Point(12, 633);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(281, 35);
            this.panel1.TabIndex = 2;
            // 
            // cb_together
            // 
            this.cb_together.AutoSize = true;
            this.cb_together.Font = UIStyle.FontTitle;
            this.cb_together.Location = new System.Drawing.Point(9, 8);
            this.cb_together.Name = "cb_together";
            this.cb_together.Size = new System.Drawing.Size(106, 23);
            this.cb_together.TabIndex = 0;
            this.cb_together.Text = "Tutti i canali";
            this.cb_together.AccessibleName = "Applica le modifiche a tutti i canali";
            this.cb_together.UseVisualStyleBackColor = false;
            this.cb_together.CheckedChanged += new System.EventHandler(this.cb_together_CheckedChanged);
            // 
            // mute_1
            // 
            this.mute_1.BackColor = System.Drawing.Color.White;
            this.mute_1.Font = UIStyle.FontBold;
            this.mute_1.Location = new System.Drawing.Point(286, 12);
            this.mute_1.Name = "mute_1";
            this.mute_1.Size = new System.Drawing.Size(75, 25);
            this.mute_1.TabIndex = 1;
            this.mute_1.Text = "ATTIVO";
            this.mute_1.UseVisualStyleBackColor = false;
            this.mute_1.Click += new System.EventHandler(this.mute_1_Click);
            // 
            // mute_2
            // 
            this.mute_2.BackColor = System.Drawing.Color.White;
            this.mute_2.Font = UIStyle.FontBold;
            this.mute_2.Location = new System.Drawing.Point(286, 43);
            this.mute_2.Name = "mute_2";
            this.mute_2.Size = new System.Drawing.Size(75, 25);
            this.mute_2.TabIndex = 2;
            this.mute_2.Text = "ATTIVO";
            this.mute_2.UseVisualStyleBackColor = false;
            this.mute_2.Visible = false;
            this.mute_2.Click += new System.EventHandler(this.mute_2_Click);
            // 
            // mute_3
            // 
            this.mute_3.BackColor = System.Drawing.Color.White;
            this.mute_3.Font = UIStyle.FontBold;
            this.mute_3.Location = new System.Drawing.Point(286, 74);
            this.mute_3.Name = "mute_3";
            this.mute_3.Size = new System.Drawing.Size(75, 25);
            this.mute_3.TabIndex = 2;
            this.mute_3.Text = "ATTIVO";
            this.mute_3.UseVisualStyleBackColor = false;
            this.mute_3.Click += new System.EventHandler(this.mute_3_Click);
            // 
            // mute_4
            // 
            this.mute_4.BackColor = System.Drawing.Color.White;
            this.mute_4.Font = UIStyle.FontBold;
            this.mute_4.Location = new System.Drawing.Point(286, 105);
            this.mute_4.Name = "mute_4";
            this.mute_4.Size = new System.Drawing.Size(75, 25);
            this.mute_4.TabIndex = 2;
            this.mute_4.Text = "ATTIVO";
            this.mute_4.UseVisualStyleBackColor = false;
            this.mute_4.Visible = false;
            this.mute_4.Click += new System.EventHandler(this.mute_4_Click);
            // 
            // groupBox3
            // 
            this.groupBox3.Controls.Add(this.ll_outvol4);
            this.groupBox3.Controls.Add(this.label10);
            this.groupBox3.Controls.Add(this.outvol4);
            this.groupBox3.Controls.Add(this.ll_outvol3);
            this.groupBox3.Controls.Add(this.label8);
            this.groupBox3.Controls.Add(this.outvol3);
            this.groupBox3.Controls.Add(this.ll_outvol2);
            this.groupBox3.Controls.Add(this.label6);
            this.groupBox3.Controls.Add(this.outvol2);
            this.groupBox3.Controls.Add(this.mute_4);
            this.groupBox3.Controls.Add(this.mute_2);
            this.groupBox3.Controls.Add(this.mute_3);
            this.groupBox3.Controls.Add(this.ll_outvol1);
            this.groupBox3.Controls.Add(this.mute_1);
            this.groupBox3.Controls.Add(this.label3);
            this.groupBox3.Controls.Add(this.outvol1);
            this.groupBox3.Location = new System.Drawing.Point(359, 33);
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.Size = new System.Drawing.Size(372, 138);
            this.groupBox3.TabIndex = 43;
            this.groupBox3.TabStop = false;
            this.groupBox3.Text = "USCITE";
            // 
            // ll_outvol4
            // 
            this.ll_outvol4.AutoSize = true;
            this.ll_outvol4.Location = new System.Drawing.Point(239, 113);
            this.ll_outvol4.Name = "ll_outvol4";
            this.ll_outvol4.Size = new System.Drawing.Size(26, 13);
            this.ll_outvol4.TabIndex = 13;
            this.ll_outvol4.Text = "0dB";
            this.ll_outvol4.Visible = false;
            // 
            // label10
            // 
            this.label10.AutoSize = true;
            this.label10.Location = new System.Drawing.Point(13, 113);
            this.label10.Name = "label10";
            this.label10.Size = new System.Drawing.Size(31, 13);
            this.label10.TabIndex = 12;
            this.label10.Text = "CH4:";
            this.label10.Visible = false;
            // 
            // outvol4
            // 
            this.outvol4.ImeMode = System.Windows.Forms.ImeMode.NoControl;
            this.outvol4.LargeChange = 1;
            this.outvol4.Location = new System.Drawing.Point(57, 110);
            this.outvol4.Maximum = 80;
            this.outvol4.Name = "outvol4";
            this.outvol4.Size = new System.Drawing.Size(161, 20);
            this.outvol4.TabIndex = 11;
            this.outvol4.Value = 80;
            this.outvol4.Visible = false;
            this.outvol4.ValueChanged += new System.EventHandler(this.outvol4_ValueChanged);
            // 
            // ll_outvol3
            // 
            this.ll_outvol3.AutoSize = true;
            this.ll_outvol3.Location = new System.Drawing.Point(239, 82);
            this.ll_outvol3.Name = "ll_outvol3";
            this.ll_outvol3.Size = new System.Drawing.Size(26, 13);
            this.ll_outvol3.TabIndex = 10;
            this.ll_outvol3.Text = "0dB";
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Location = new System.Drawing.Point(13, 82);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(31, 13);
            this.label8.TabIndex = 9;
            this.label8.Text = "CH2:";
            // 
            // outvol3
            // 
            this.outvol3.ImeMode = System.Windows.Forms.ImeMode.NoControl;
            this.outvol3.LargeChange = 1;
            this.outvol3.Location = new System.Drawing.Point(57, 79);
            this.outvol3.Maximum = 80;
            this.outvol3.Name = "outvol3";
            this.outvol3.Size = new System.Drawing.Size(161, 20);
            this.outvol3.TabIndex = 8;
            this.outvol3.Value = 80;
            this.outvol3.ValueChanged += new System.EventHandler(this.outvol3_ValueChanged);
            // 
            // ll_outvol2
            // 
            this.ll_outvol2.AutoSize = true;
            this.ll_outvol2.Location = new System.Drawing.Point(239, 51);
            this.ll_outvol2.Name = "ll_outvol2";
            this.ll_outvol2.Size = new System.Drawing.Size(26, 13);
            this.ll_outvol2.TabIndex = 7;
            this.ll_outvol2.Text = "0dB";
            this.ll_outvol2.Visible = false;
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(13, 51);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(31, 13);
            this.label6.TabIndex = 6;
            this.label6.Text = "CH2:";
            this.label6.Visible = false;
            // 
            // outvol2
            // 
            this.outvol2.ImeMode = System.Windows.Forms.ImeMode.NoControl;
            this.outvol2.LargeChange = 1;
            this.outvol2.Location = new System.Drawing.Point(57, 48);
            this.outvol2.Maximum = 80;
            this.outvol2.Name = "outvol2";
            this.outvol2.Size = new System.Drawing.Size(161, 20);
            this.outvol2.TabIndex = 5;
            this.outvol2.Value = 80;
            this.outvol2.Visible = false;
            this.outvol2.ValueChanged += new System.EventHandler(this.outvol2_ValueChanged);
            // 
            // ll_outvol1
            // 
            this.ll_outvol1.AutoSize = true;
            this.ll_outvol1.Location = new System.Drawing.Point(239, 20);
            this.ll_outvol1.Name = "ll_outvol1";
            this.ll_outvol1.Size = new System.Drawing.Size(26, 13);
            this.ll_outvol1.TabIndex = 4;
            this.ll_outvol1.Text = "0dB";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(13, 20);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(31, 13);
            this.label3.TabIndex = 3;
            this.label3.Text = "CH1:";
            // 
            // outvol1
            // 
            this.outvol1.ImeMode = System.Windows.Forms.ImeMode.NoControl;
            this.outvol1.LargeChange = 1;
            this.outvol1.Location = new System.Drawing.Point(57, 17);
            this.outvol1.Maximum = 80;
            this.outvol1.Name = "outvol1";
            this.outvol1.Size = new System.Drawing.Size(161, 20);
            this.outvol1.TabIndex = 2;
            this.outvol1.Value = 80;
            this.outvol1.Scroll += new System.Windows.Forms.ScrollEventHandler(this.outvol1_Scroll);
            this.outvol1.ValueChanged += new System.EventHandler(this.outvol1_ValueChanged);
            // 
            // groupBox8
            // 
            this.groupBox8.Controls.Add(this.btn_reload);
            this.groupBox8.Controls.Add(this.btn_mode_save);
            this.groupBox8.Controls.Add(this.cb_para_mode_reload);
            this.groupBox8.Controls.Add(this.label18);
            this.groupBox8.Controls.Add(this.label2);
            this.groupBox8.Controls.Add(this.btn_mode_reload);
            this.groupBox8.Controls.Add(this.cb_para_mode_save);
            this.groupBox8.Location = new System.Drawing.Point(737, 38);
            this.groupBox8.Name = "groupBox8";
            this.groupBox8.Size = new System.Drawing.Size(222, 133);
            this.groupBox8.TabIndex = 34;
            this.groupBox8.TabStop = false;
            this.groupBox8.Text = "Memorie";
            // 
            // btn_reload
            // 
            this.btn_reload.Location = new System.Drawing.Point(6, 92);
            this.btn_reload.Name = "btn_reload";
            this.btn_reload.Size = new System.Drawing.Size(109, 23);
            this.btn_reload.TabIndex = 39;
            this.btn_reload.Text = "Ripristina default";
            this.toolTip1.SetToolTip(this.btn_reload, "Ripristina i parametri predefiniti del dispositivo");
            this.btn_reload.UseVisualStyleBackColor = true;
            this.btn_reload.Click += new System.EventHandler(this.btn_reload_Click);
            // 
            // btn_mode_save
            // 
            this.btn_mode_save.Location = new System.Drawing.Point(148, 12);
            this.btn_mode_save.Name = "btn_mode_save";
            this.btn_mode_save.Size = new System.Drawing.Size(68, 23);
            this.btn_mode_save.TabIndex = 37;
            this.btn_mode_save.Text = "Salva";
            this.btn_mode_save.UseVisualStyleBackColor = true;
            this.btn_mode_save.Click += new System.EventHandler(this.btn_mode_save_Click);
            // 
            // cb_para_mode_reload
            // 
            this.cb_para_mode_reload.FormattingEnabled = true;
            this.cb_para_mode_reload.Items.AddRange(new object[] {
            "1",
            "2",
            "3",
            "4",
            "5",
            "6",
            "7",
            "8",
            "9",
            "10",
            "11",
            "12",
            "13",
            "14",
            "15",
            "16"});
            this.cb_para_mode_reload.Location = new System.Drawing.Point(86, 48);
            this.cb_para_mode_reload.Name = "cb_para_mode_reload";
            this.cb_para_mode_reload.Size = new System.Drawing.Size(58, 21);
            this.cb_para_mode_reload.TabIndex = 36;
            this.cb_para_mode_reload.Text = "1";
            // 
            // label18
            // 
            this.label18.AutoSize = true;
            this.label18.Location = new System.Drawing.Point(6, 51);
            this.label18.Name = "label18";
            this.label18.Size = new System.Drawing.Size(51, 13);
            this.label18.TabIndex = 35;
            this.label18.Text = "Richiamo";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(6, 17);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(63, 13);
            this.label2.TabIndex = 34;
            this.label2.Text = "Salvataggio";
            // 
            // btn_mode_reload
            // 
            this.btn_mode_reload.Location = new System.Drawing.Point(148, 47);
            this.btn_mode_reload.Name = "btn_mode_reload";
            this.btn_mode_reload.Size = new System.Drawing.Size(68, 23);
            this.btn_mode_reload.TabIndex = 33;
            this.btn_mode_reload.Text = "Richiama";
            this.btn_mode_reload.UseVisualStyleBackColor = true;
            this.btn_mode_reload.Click += new System.EventHandler(this.btn_mode_reload_Click);
            // 
            // cb_para_mode_save
            // 
            this.cb_para_mode_save.FormattingEnabled = true;
            this.cb_para_mode_save.Items.AddRange(new object[] {
            "1",
            "2",
            "3",
            "4",
            "5",
            "6",
            "7",
            "8",
            "9",
            "10",
            "11",
            "12",
            "13",
            "14",
            "15",
            "16"});
            this.cb_para_mode_save.Location = new System.Drawing.Point(86, 13);
            this.cb_para_mode_save.Name = "cb_para_mode_save";
            this.cb_para_mode_save.Size = new System.Drawing.Size(58, 21);
            this.cb_para_mode_save.TabIndex = 32;
            this.cb_para_mode_save.Text = "1";
            // 
            // pictureBox1
            // 
            this.pictureBox1.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.pictureBox1.Location = new System.Drawing.Point(1085, 53);
            this.pictureBox1.Name = "pictureBox1";
            this.pictureBox1.Size = new System.Drawing.Size(175, 59);
            this.pictureBox1.TabIndex = 44;
            this.pictureBox1.TabStop = false;
            // 
            // groupBox4
            // 
            this.groupBox4.Controls.Add(this.btn_load_from_pc);
            this.groupBox4.Controls.Add(this.btn_save_pc);
            this.groupBox4.Location = new System.Drawing.Point(965, 38);
            this.groupBox4.Name = "groupBox4";
            this.groupBox4.Size = new System.Drawing.Size(114, 133);
            this.groupBox4.TabIndex = 45;
            this.groupBox4.TabStop = false;
            this.groupBox4.Text = "Dati su PC";
            // 
            // panel_ab
            // 
            this.panel_ab.Controls.Add(this.lbl_ab);
            this.panel_ab.Controls.Add(this.btn_slot_a);
            this.panel_ab.Controls.Add(this.btn_slot_b);
            this.panel_ab.Controls.Add(this.btn_slot_copy);
            this.panel_ab.Location = new System.Drawing.Point(300, 633);
            this.panel_ab.Name = "panel_ab";
            this.panel_ab.Size = new System.Drawing.Size(360, 35);
            this.panel_ab.TabIndex = 46;
            // 
            // lbl_ab
            // 
            this.lbl_ab.AutoSize = true;
            this.lbl_ab.Font = UIStyle.FontSmall;
            this.lbl_ab.ForeColor = UIStyle.TextSecondary;
            this.lbl_ab.Location = new System.Drawing.Point(0, 9);
            this.lbl_ab.Name = "lbl_ab";
            this.lbl_ab.Size = new System.Drawing.Size(58, 13);
            this.lbl_ab.TabIndex = 0;
            this.lbl_ab.Text = "Confronto";
            // 
            // btn_slot_a
            // 
            this.btn_slot_a.AccessibleDescription = "Richiama la curva memorizzata nello slot A";
            this.btn_slot_a.AccessibleName = "Slot A";
            this.btn_slot_a.Font = UIStyle.FontBold;
            this.btn_slot_a.Location = new System.Drawing.Point(66, 5);
            this.btn_slot_a.Name = "btn_slot_a";
            this.btn_slot_a.Size = new System.Drawing.Size(38, 25);
            this.btn_slot_a.TabIndex = 1;
            this.btn_slot_a.Text = "A";
            this.btn_slot_a.UseVisualStyleBackColor = false;
            this.btn_slot_a.Click += new System.EventHandler(this.btn_slot_a_Click);
            // 
            // btn_slot_b
            // 
            this.btn_slot_b.AccessibleDescription = "Richiama la curva memorizzata nello slot B";
            this.btn_slot_b.AccessibleName = "Slot B";
            this.btn_slot_b.Font = UIStyle.FontBold;
            this.btn_slot_b.Location = new System.Drawing.Point(108, 5);
            this.btn_slot_b.Name = "btn_slot_b";
            this.btn_slot_b.Size = new System.Drawing.Size(38, 25);
            this.btn_slot_b.TabIndex = 2;
            this.btn_slot_b.Text = "B";
            this.btn_slot_b.UseVisualStyleBackColor = false;
            this.btn_slot_b.Click += new System.EventHandler(this.btn_slot_b_Click);
            // 
            // btn_slot_copy
            // 
            this.btn_slot_copy.AccessibleDescription = "Copia la curva attiva nell'altro slot";
            this.btn_slot_copy.AccessibleName = "Copia curva";
            this.btn_slot_copy.Location = new System.Drawing.Point(154, 5);
            this.btn_slot_copy.Name = "btn_slot_copy";
            this.btn_slot_copy.Size = new System.Drawing.Size(150, 25);
            this.btn_slot_copy.TabIndex = 3;
            this.btn_slot_copy.Text = "Copia A→B";
            this.btn_slot_copy.UseVisualStyleBackColor = false;
            this.btn_slot_copy.Click += new System.EventHandler(this.btn_slot_copy_Click);
            // 
            // panel_tools
            // 
            this.panel_tools.Controls.Add(this.btn_undo);
            this.panel_tools.Controls.Add(this.btn_redo);
            this.panel_tools.Controls.Add(this.btn_flatten);
            this.panel_tools.Controls.Add(this.lbl_amount);
            this.panel_tools.Controls.Add(this.sld_amount);
            this.panel_tools.Controls.Add(this.lbl_amount_val);
            this.panel_tools.Controls.Add(this.btn_smooth);
            this.panel_tools.Controls.Add(this.lbl_radius);
            this.panel_tools.Controls.Add(this.cb_radius);
            this.panel_tools.Location = new System.Drawing.Point(662, 633);
            this.panel_tools.Name = "panel_tools";
            this.panel_tools.Size = new System.Drawing.Size(599, 35);
            this.panel_tools.TabIndex = 47;
            // 
            // btn_undo
            // 
            this.btn_undo.AccessibleDescription = "Annulla l'ultima modifica della curva (Ctrl+Z)";
            this.btn_undo.AccessibleName = "Annulla";
            this.btn_undo.Location = new System.Drawing.Point(0, 5);
            this.btn_undo.Name = "btn_undo";
            this.btn_undo.Size = new System.Drawing.Size(74, 25);
            this.btn_undo.TabIndex = 0;
            this.btn_undo.Text = "Annulla";
            this.btn_undo.UseVisualStyleBackColor = true;
            this.btn_undo.Click += new System.EventHandler(this.btn_undo_Click);
            this.toolTip1.SetToolTip(this.btn_undo, "Annulla l'ultima modifica (Ctrl+Z)");
            // 
            // btn_redo
            // 
            this.btn_redo.AccessibleDescription = "Ripristina l'ultima modifica annullata (Ctrl+Y o Ctrl+Shift+Z)";
            this.btn_redo.AccessibleName = "Ripeti";
            this.btn_redo.Location = new System.Drawing.Point(80, 5);
            this.btn_redo.Name = "btn_redo";
            this.btn_redo.Size = new System.Drawing.Size(74, 25);
            this.btn_redo.TabIndex = 1;
            this.btn_redo.Text = "Ripeti";
            this.btn_redo.UseVisualStyleBackColor = true;
            this.btn_redo.Click += new System.EventHandler(this.btn_redo_Click);
            this.toolTip1.SetToolTip(this.btn_redo, "Ripristina l'ultima modifica annullata (Ctrl+Y / Ctrl+Shift+Z)");
            // 
            // btn_flatten
            // 
            this.btn_flatten.AccessibleDescription = "Riporta tutte le 31 bande a 0 dB con transizione morbida (Flatten)";
            this.btn_flatten.AccessibleName = "Azzera bande";
            this.btn_flatten.Location = new System.Drawing.Point(160, 5);
            this.btn_flatten.Name = "btn_flatten";
            this.btn_flatten.Size = new System.Drawing.Size(86, 25);
            this.btn_flatten.TabIndex = 2;
            this.btn_flatten.Text = "Azzera";
            this.btn_flatten.UseVisualStyleBackColor = true;
            this.btn_flatten.Click += new System.EventHandler(this.btn_flatten_Click);
            this.toolTip1.SetToolTip(this.btn_flatten, "Azzera tutte le bande a 0 dB (Flatten, con Smooth Transition)");
            // 
            // lbl_amount
            // 
            this.lbl_amount.AutoSize = true;
            this.lbl_amount.Font = UIStyle.FontSmall;
            this.lbl_amount.ForeColor = UIStyle.TextSecondary;
            this.lbl_amount.Location = new System.Drawing.Point(252, 10);
            this.lbl_amount.Name = "lbl_amount";
            this.lbl_amount.TabIndex = 3;
            this.lbl_amount.Text = "Amount";
            // 
            // sld_amount
            // 
            this.sld_amount.AccessibleDescription = "Scaling globale della curva: 100% invariata, 0% piatta, -100% invertita. Doppio clic per tornare al 100%.";
            this.sld_amount.AccessibleName = "Amount";
            this.sld_amount.LargeChange = 10;
            this.sld_amount.Location = new System.Drawing.Point(304, 6);
            this.sld_amount.Maximum = 200;
            this.sld_amount.Minimum = -100;
            this.sld_amount.Name = "sld_amount";
            this.sld_amount.Size = new System.Drawing.Size(96, 23);
            this.sld_amount.SmallChange = 1;
            this.sld_amount.TabIndex = 4;
            this.sld_amount.Value = 100;
            this.sld_amount.ValueChanged += new System.EventHandler(this.sld_amount_ValueChanged);
            this.sld_amount.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.sld_amount_MouseDoubleClick);
            this.toolTip1.SetToolTip(this.sld_amount, "Amount: scala tutta la curva (-100% .. +200%). Doppio clic = 100%");
            // 
            // lbl_amount_val
            // 
            this.lbl_amount_val.AutoSize = true;
            this.lbl_amount_val.Font = UIStyle.FontMonoSmall;
            this.lbl_amount_val.ForeColor = UIStyle.Accent;
            this.lbl_amount_val.Location = new System.Drawing.Point(406, 10);
            this.lbl_amount_val.Name = "lbl_amount_val";
            this.lbl_amount_val.TabIndex = 5;
            this.lbl_amount_val.Text = "100%";
            // 
            // btn_smooth
            // 
            this.btn_smooth.AccessibleDescription = "Attiva lo spostamento accoppiato: trascinando una banda, le adiacenti la seguono con profilo a campana. Alternativa: tieni premuto Shift durante il trascinamento.";
            this.btn_smooth.AccessibleName = "Scorrimento morbido";
            this.btn_smooth.Location = new System.Drawing.Point(450, 5);
            this.btn_smooth.Name = "btn_smooth";
            this.btn_smooth.Size = new System.Drawing.Size(84, 25);
            this.btn_smooth.TabIndex = 6;
            this.btn_smooth.Text = "MORBIDO";
            this.btn_smooth.UseVisualStyleBackColor = true;
            this.btn_smooth.Click += new System.EventHandler(this.btn_smooth_Click);
            this.toolTip1.SetToolTip(this.btn_smooth, "Smooth Drag: spostamento accoppiato delle bande (o tieni premuto Shift). Rotella durante il drag per il raggio.");
            // 
            // lbl_radius
            // 
            this.lbl_radius.AutoSize = true;
            this.lbl_radius.Font = UIStyle.FontSmall;
            this.lbl_radius.ForeColor = UIStyle.TextSecondary;
            this.lbl_radius.Location = new System.Drawing.Point(540, 10);
            this.lbl_radius.Name = "lbl_radius";
            this.lbl_radius.TabIndex = 7;
            this.lbl_radius.Text = "R";
            // 
            // cb_radius
            // 
            this.cb_radius.AccessibleDescription = "Raggio dello spostamento accoppiato in bande, da 0 a 10 (predefinito 3)";
            this.cb_radius.AccessibleName = "Raggio accoppiamento";
            this.cb_radius.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cb_radius.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.cb_radius.Font = UIStyle.FontSmall;
            this.cb_radius.Items.AddRange(new object[] {
            "0",
            "1",
            "2",
            "3",
            "4",
            "5",
            "6",
            "7",
            "8",
            "9",
            "10"});
            this.cb_radius.Location = new System.Drawing.Point(556, 5);
            this.cb_radius.Name = "cb_radius";
            this.cb_radius.Size = new System.Drawing.Size(40, 24);
            this.cb_radius.TabIndex = 8;
            this.cb_radius.SelectedIndex = 3;
            this.cb_radius.SelectedIndexChanged += new System.EventHandler(this.cb_radius_SelectedIndexChanged);
            this.toolTip1.SetToolTip(this.cb_radius, "Raggio R del Smooth Drag (bande per lato)");
            // 
            // timer_history
            // 
            this.timer_history.Interval = 300;
            this.timer_history.Tick += new System.EventHandler(this.timer_history_Tick);
            // 
            // EQForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.WhiteSmoke;
            this.ClientSize = new System.Drawing.Size(1267, 696);
            this.Controls.Add(this.groupBox4);
            this.Controls.Add(this.pictureBox1);
            this.Controls.Add(this.panel_ab);
            this.Controls.Add(this.panel_tools);
            this.Controls.Add(this.groupBox8);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.groupBox3);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.statusStrip1);
            this.Controls.Add(this.gp_linkinfo);
            this.Controls.Add(this.menu_main);
            this.MainMenuStrip = this.menu_main;
            this.Name = "EQForm";
            this.Text = "]-[iDaEQ — Equalizzatore Audio HID";
            this.Load += new System.EventHandler(this.EQForm_Load);
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.menu_main.ResumeLayout(false);
            this.menu_main.PerformLayout();
            this.gp_linkinfo.ResumeLayout(false);
            this.gp_linkinfo.PerformLayout();
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.groupBox2.ResumeLayout(false);
            this.tabControl1.ResumeLayout(false);
            this.tabPage1.ResumeLayout(false);
            this.tabPage4.ResumeLayout(false);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.groupBox3.ResumeLayout(false);
            this.groupBox3.PerformLayout();
            this.groupBox8.ResumeLayout(false);
            this.groupBox8.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).EndInit();
            this.groupBox4.ResumeLayout(false);
            this.panel_ab.ResumeLayout(false);
            this.panel_tools.ResumeLayout(false);
            this.panel_ab.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

	}
}
