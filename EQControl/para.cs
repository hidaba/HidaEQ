using System.Collections.Generic;

namespace EQControl;

internal class para
{
	public readonly int Max_GEQCH = 4;

	public readonly int Max_BAND = 31;

	public byte cur_mode = 0;

	public short in_vol = 80;

	public byte bbe_flag = 0;

	public byte edit_mode = 0;

	public byte eq_passflag = 0;

	public short[] out_vol;

	public byte[] mute_flag;

	public byte[] delay;

	public short[] lowpass;

	public short[] highpass;

	public byte[] eq_cur_ch;

	public ushort[,] eq_gain;

	public List<byte> list = new List<byte>();

	public para()
	{
		out_vol = new short[Max_GEQCH];
		mute_flag = new byte[Max_GEQCH];
		delay = new byte[Max_GEQCH];
		lowpass = new short[Max_GEQCH];
		highpass = new short[Max_GEQCH];
		eq_cur_ch = new byte[Max_GEQCH];
		eq_gain = new ushort[Max_GEQCH, Max_BAND];
		for (int i = 0; i < Max_GEQCH; i++)
		{
			out_vol[i] = 80;
			mute_flag[i] = 0;
			delay[i] = 0;
			lowpass[i] = 300;
			highpass[i] = 20;
			for (int j = 0; j < 31; j++)
			{
				eq_gain[i, j] = 60;
			}
		}
		for (int i = 0; i < Max_GEQCH; i++)
		{
		}
	}

	public byte[] getPara()
	{
		list.Clear();
		list.Add((byte)in_vol);
		list.Add((byte)(in_vol >> 8));
		list.Add(bbe_flag);
		list.Add(edit_mode);
		list.Add(eq_passflag);
		for (int i = 0; i < Max_GEQCH; i++)
		{
			list.Add((byte)out_vol[i]);
			list.Add((byte)(out_vol[i] >> 8));
		}
		list.AddRange(mute_flag);
		list.AddRange(delay);
		for (int i = 0; i < Max_GEQCH; i++)
		{
			list.Add((byte)lowpass[i]);
			list.Add((byte)(lowpass[i] >> 8));
		}
		for (int i = 0; i < Max_GEQCH; i++)
		{
			list.Add((byte)highpass[i]);
			list.Add((byte)(highpass[i] >> 8));
		}
		list.AddRange(eq_cur_ch);
		for (int i = 0; i < Max_GEQCH; i++)
		{
			for (int j = 0; j < Max_BAND; j++)
			{
				list.Add((byte)eq_gain[i, j]);
			}
		}
		return list.ToArray();
	}

	public void parsePara(para p, byte[] b)
	{
		int num = 0;
		int num2 = 0;
		p.in_vol = b[num++];
		p.in_vol += (short)(b[num++] << 8);
		p.bbe_flag = b[num++];
		p.edit_mode = b[num++];
		p.eq_passflag = b[num++];
		for (num2 = 0; num2 < Max_GEQCH; num2++)
		{
			p.out_vol[num2] = b[num++];
			p.out_vol[num2] += (short)(b[num++] << 8);
		}
		for (num2 = 0; num2 < Max_GEQCH; num2++)
		{
			p.mute_flag[num2] = b[num++];
		}
		for (num2 = 0; num2 < Max_GEQCH; num2++)
		{
			p.delay[num2] = b[num++];
		}
		for (num2 = 0; num2 < Max_GEQCH; num2++)
		{
			p.lowpass[num2] = b[num++];
			p.lowpass[num2] += (short)(b[num++] << 8);
		}
		for (num2 = 0; num2 < Max_GEQCH; num2++)
		{
			p.highpass[num2] = b[num++];
			p.highpass[num2] += (short)(b[num++] << 8);
		}
		for (num2 = 0; num2 < Max_GEQCH; num2++)
		{
			p.eq_cur_ch[num2] = b[num++];
		}
		for (int i = 0; i < Max_GEQCH; i++)
		{
			for (int j = 0; j < Max_BAND; j++)
			{
				p.eq_gain[i, j] = b[num++];
			}
		}
	}
}
