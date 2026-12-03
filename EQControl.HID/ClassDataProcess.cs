namespace EQControl.HID;

public class ClassDataProcess
{
	private struct connectStatusStruct
	{
		public bool preStatus;

		public bool curStatus;
	}

	public delegate void isConnectedDelegate(bool isConnected);

	public delegate void PushReceiveDataDele(byte[] datas);

	private HIDInterface hid = new HIDInterface();

	private connectStatusStruct connectStatus = default;

	public isConnectedDelegate isConnectedFunc;

	public PushReceiveDataDele pushReceiveData;

	public void Initial()
	{
		hid.StatusConnected = StatusConnected;
		hid.DataReceived = DataReceived;
		HIDInterface.HidDevice hidDevice = new HIDInterface.HidDevice
		{
			vID = 1155,
			pID = 33890,
			serial = ""
		};
		hid.AutoConnect(hidDevice);
	}

	public void Close()
	{
		hid.StopAutoConnect();
	}

	public bool SendBytes(byte[] data)
	{
		return hid.Send(data);
	}

	public bool SendBytesNoLength(byte[] data)
	{
		return hid.SendNolength(data);
	}

	public void DataReceived(object sender, byte[] e)
	{
		if (pushReceiveData != null)
		{
			pushReceiveData(e);
		}
	}

	public void StatusConnected(object sender, bool isConnect)
	{
		connectStatus.curStatus = isConnect;
		if (connectStatus.curStatus != connectStatus.preStatus)
		{
			connectStatus.preStatus = connectStatus.curStatus;
			if (connectStatus.curStatus)
			{
				isConnectedFunc(isConnected: true);
			}
			else
			{
				isConnectedFunc(isConnected: false);
			}
		}
	}
}
