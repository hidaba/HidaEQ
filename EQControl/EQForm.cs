using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using EQControl.HID;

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

	private HScrollBar In_vol;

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

	private HScrollBar outvol1;

	private Label ll_outvol4;

	private Label label10;

	private HScrollBar outvol4;

	private Label ll_outvol3;

	private Label label8;

	private HScrollBar outvol3;

	private Label ll_outvol2;

	private Label label6;

	private HScrollBar outvol2;

	private Button btn_bbe;

	private GroupBox groupBox8;

	private Button btn_mode_save;

	private ComboBox cb_para_mode_reload;

	private Label label18;

	private Label label2;

	private Button btn_mode_reload;

	private ComboBox cb_para_mode_save;

	private Button btn_sync_device;

	private ToolTip toolTip1;

	private Button btn_reload;

	private GEQ geq1;

	private GEQ geq2;

	private GEQ geq4;

	private GEQ geq3;

	private Panel panel1;

	private CheckBox cb_together;

	private Button btn_Color;

	private PictureBox pictureBox1;

	private Button btn_load_from_pc;

	private Button btn_save_pc;

	private GroupBox groupBox4;

	public EQForm()
	{
		InitializeComponent();
		geq1.GEQChange += Geq1_GEQChange;
		geq2.GEQChange += Geq2_GEQChange;
		geq3.GEQChange += Geq3_GEQChange;
		geq4.GEQChange += Geq4_GEQChange;
		form1 = this;
		UIStyle.ApplyTheme(this);
		label4.ForeColor = UIStyle.Danger;
		tsslConnectStatus.ForeColor = UIStyle.Danger;
		string text = Environment.CurrentDirectory + "\\logo.bmp";
		if (File.Exists(text))
		{
			pictureBox1.BackgroundImage = Image.FromFile(text);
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

	private void UpdateScrollBar(HScrollBar bar, int val)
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
		cur_para.eq_gain[0, index] = (ushort)value;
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
		cur_para.eq_gain[1, index] = (ushort)value;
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
		cur_para.eq_gain[2, index] = (ushort)value;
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
		cur_para.eq_gain[3, index] = (ushort)value;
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

	private static bool IsValidFlag(int raw)
	{
		return raw == 0 || raw == 1;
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
			if (cur_para.eq_passflag == 1)
			{
				UpdateButton(btn_eqflag, "BYPASS", UIStyle.Warning);
			}
			else
			{
				UpdateButton(btn_eqflag, "BYPASS", UIStyle.SurfaceAlt);
			}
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
					geq1.Set_Bar_Value(num, cur_para.eq_gain[num3, num]);
				}
				if (num3 == 1)
				{
					geq2.Set_Bar_Value(num, cur_para.eq_gain[num3, num]);
				}
				if (num3 == 2)
				{
					geq3.Set_Bar_Value(num, cur_para.eq_gain[num3, num]);
				}
				if (num3 == 3)
				{
					geq4.Set_Bar_Value(num, cur_para.eq_gain[num3, num]);
				}
			}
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
			}
			else
			{
				tsslConnectStatus.Text = "Non collegato";
				tsslConnectStatus.ForeColor = UIStyle.Danger;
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

	private void Start_writePara()
	{
		timer_download.Enabled = true;
	}

	private void timer_download_Tick(object sender, EventArgs e)
	{
		timer_download.Enabled = false;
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
		for (byte b = 0; b < 4; b++)
		{
			for (int i = 0; i < 31; i++)
			{
				SetEQPara(b, i);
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
			UpdateButton(btn_eqflag, "BYPASS", UIStyle.Warning);
		}
		else
		{
			cur_para.eq_passflag = 0;
			UpdateButton(btn_eqflag, "BYPASS", UIStyle.SurfaceAlt);
		}
		SetEQFlag();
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
		if (c >= '0' && c <= '9') return c - '0';
		if (c >= 'a' && c <= 'f') return c - 'a' + 10;
		if (c >= 'A' && c <= 'F') return c - 'A' + 10;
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
			cur_para.parsePara(cur_para, array);
			send_para_enable = false;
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
			if (cur_para.eq_passflag == 1)
			{
				UpdateButton(btn_eqflag, "BYPASS", UIStyle.Warning);
			}
			else
			{
				UpdateButton(btn_eqflag, "BYPASS", UIStyle.SurfaceAlt);
			}
			for (int i = 0; i < 4; i++)
			{
				for (int j = 0; j < 31; j++)
				{
					if (i == 0)
					{
						geq1.Set_Bar_Value(j, cur_para.eq_gain[i, j]);
					}
					if (i == 1)
					{
						geq2.Set_Bar_Value(j, cur_para.eq_gain[i, j]);
					}
					if (i == 2)
					{
						geq3.Set_Bar_Value(j, cur_para.eq_gain[i, j]);
					}
					if (i == 3)
					{
						geq4.Set_Bar_Value(j, cur_para.eq_gain[i, j]);
					}
				}
			}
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
			send_para_enable = true;
			Start_writePara();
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

	private void InitializeComponent()
	{
            this.components = new System.ComponentModel.Container();
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.tsslConnectStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabel1 = new System.Windows.Forms.ToolStripStatusLabel();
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
            this.In_vol = new System.Windows.Forms.HScrollBar();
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
            this.cb_together = new System.Windows.Forms.CheckBox();
            this.mute_1 = new System.Windows.Forms.Button();
            this.mute_2 = new System.Windows.Forms.Button();
            this.mute_3 = new System.Windows.Forms.Button();
            this.mute_4 = new System.Windows.Forms.Button();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.ll_outvol4 = new System.Windows.Forms.Label();
            this.label10 = new System.Windows.Forms.Label();
            this.outvol4 = new System.Windows.Forms.HScrollBar();
            this.ll_outvol3 = new System.Windows.Forms.Label();
            this.label8 = new System.Windows.Forms.Label();
            this.outvol3 = new System.Windows.Forms.HScrollBar();
            this.ll_outvol2 = new System.Windows.Forms.Label();
            this.label6 = new System.Windows.Forms.Label();
            this.outvol2 = new System.Windows.Forms.HScrollBar();
            this.ll_outvol1 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.outvol1 = new System.Windows.Forms.HScrollBar();
            this.groupBox8 = new System.Windows.Forms.GroupBox();
            this.btn_reload = new System.Windows.Forms.Button();
            this.btn_mode_save = new System.Windows.Forms.Button();
            this.cb_para_mode_reload = new System.Windows.Forms.ComboBox();
            this.label18 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.btn_mode_reload = new System.Windows.Forms.Button();
            this.cb_para_mode_save = new System.Windows.Forms.ComboBox();
            this.toolTip1 = new System.Windows.Forms.ToolTip(this.components);
            this.pictureBox1 = new System.Windows.Forms.PictureBox();
            this.groupBox4 = new System.Windows.Forms.GroupBox();
            this.statusStrip1.SuspendLayout();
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
            this.SuspendLayout();
            // 
            // statusStrip1
            // 
            this.statusStrip1.ImageScalingSize = new System.Drawing.Size(20, 20);
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsslConnectStatus,
            this.toolStripStatusLabel1});
            this.statusStrip1.Location = new System.Drawing.Point(0, 648);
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
            this.gp_linkinfo.Location = new System.Drawing.Point(1090, 93);
            this.gp_linkinfo.Name = "gp_linkinfo";
            this.gp_linkinfo.Size = new System.Drawing.Size(170, 43);
            this.gp_linkinfo.TabIndex = 41;
            this.gp_linkinfo.TabStop = false;
            this.gp_linkinfo.Visible = false;
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Font = new System.Drawing.Font("Segoe UI Semibold", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label4.ForeColor = System.Drawing.Color.Red;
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
            this.groupBox1.Location = new System.Drawing.Point(0, 3);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(353, 142);
            this.groupBox1.TabIndex = 42;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "INGRESSO";
            // 
            // btn_bbe
            // 
            this.btn_bbe.BackColor = UIStyle.SurfaceAlt;
            this.btn_bbe.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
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
            this.btn_eqflag.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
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
            this.groupBox2.Location = new System.Drawing.Point(5, 148);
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
            this.geq1.Location = new System.Drawing.Point(0, 14);
            this.geq1.Name = "geq1";
            this.geq1.Size = new System.Drawing.Size(1245, 214);
            this.geq1.TabIndex = 0;
            // 
            // geq3
            // 
            this.geq3.Location = new System.Drawing.Point(6, 230);
            this.geq3.Name = "geq3";
            this.geq3.Size = new System.Drawing.Size(1244, 214);
            this.geq3.TabIndex = 1;
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.cb_together);
            this.panel1.Location = new System.Drawing.Point(12, 607);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(281, 35);
            this.panel1.TabIndex = 2;
            // 
            // cb_together
            // 
            this.cb_together.AutoSize = true;
            this.cb_together.Font = new System.Drawing.Font("Segoe UI Semibold", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cb_together.Location = new System.Drawing.Point(9, 8);
            this.cb_together.Name = "cb_together";
            this.cb_together.Size = new System.Drawing.Size(106, 23);
            this.cb_together.TabIndex = 0;
            this.cb_together.Text = "Tutti i canali";
            this.cb_together.UseVisualStyleBackColor = true;
            this.cb_together.CheckedChanged += new System.EventHandler(this.cb_together_CheckedChanged);
            // 
            // mute_1
            // 
            this.mute_1.BackColor = System.Drawing.Color.White;
            this.mute_1.Font = new System.Drawing.Font("Segoe UI Semibold", 9.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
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
            this.mute_2.Font = new System.Drawing.Font("Segoe UI Semibold", 9.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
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
            this.mute_3.Font = new System.Drawing.Font("Segoe UI Semibold", 9.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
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
            this.mute_4.Font = new System.Drawing.Font("Segoe UI Semibold", 9.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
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
            this.groupBox3.Location = new System.Drawing.Point(359, 7);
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
            this.groupBox8.Location = new System.Drawing.Point(737, 12);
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
            this.btn_mode_save.Location = new System.Drawing.Point(161, 12);
            this.btn_mode_save.Name = "btn_mode_save";
            this.btn_mode_save.Size = new System.Drawing.Size(56, 23);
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
            this.cb_para_mode_reload.Size = new System.Drawing.Size(69, 21);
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
            this.btn_mode_reload.Location = new System.Drawing.Point(161, 47);
            this.btn_mode_reload.Name = "btn_mode_reload";
            this.btn_mode_reload.Size = new System.Drawing.Size(56, 23);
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
            this.cb_para_mode_save.Size = new System.Drawing.Size(69, 21);
            this.cb_para_mode_save.TabIndex = 32;
            this.cb_para_mode_save.Text = "1";
            // 
            // pictureBox1
            // 
            this.pictureBox1.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.pictureBox1.Location = new System.Drawing.Point(1085, 27);
            this.pictureBox1.Name = "pictureBox1";
            this.pictureBox1.Size = new System.Drawing.Size(175, 59);
            this.pictureBox1.TabIndex = 44;
            this.pictureBox1.TabStop = false;
            // 
            // groupBox4
            // 
            this.groupBox4.Controls.Add(this.btn_load_from_pc);
            this.groupBox4.Controls.Add(this.btn_save_pc);
            this.groupBox4.Location = new System.Drawing.Point(965, 12);
            this.groupBox4.Name = "groupBox4";
            this.groupBox4.Size = new System.Drawing.Size(114, 133);
            this.groupBox4.TabIndex = 45;
            this.groupBox4.TabStop = false;
            this.groupBox4.Text = "Dati su PC";
            // 
            // EQForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.WhiteSmoke;
            this.ClientSize = new System.Drawing.Size(1267, 670);
            this.Controls.Add(this.groupBox4);
            this.Controls.Add(this.pictureBox1);
            this.Controls.Add(this.groupBox8);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.groupBox3);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.statusStrip1);
            this.Controls.Add(this.gp_linkinfo);
            this.Name = "EQForm";
            this.Text = "]-[iDaEQ — Equalizzatore Audio HID";
            this.Load += new System.EventHandler(this.EQForm_Load);
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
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
            this.ResumeLayout(false);
            this.PerformLayout();

	}
}
