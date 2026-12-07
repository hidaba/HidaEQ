using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace EQControl.HID;

public class Hid
{
	public delegate void DelegateDataReceived(object sender, report e);

	public delegate void DelegateStatusConnected(object sender, EventArgs e);

	public enum HID_RETURN
	{
		SUCCESS,
		NO_DEVICE_CONECTED,
		DEVICE_NOT_FIND,
		DEVICE_OPENED,
		WRITE_FAILD,
		READ_FAILD
	}

	private IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

	private const int MAX_USB_DEVICES = 64;

	// HidP_GetCaps returns HIDP_STATUS_SUCCESS (0x00110000) on success, not 0. See Windows HID docs.
	private const uint HIDP_STATUS_SUCCESS = 0x00110000;

	private bool deviceOpened = false;

	private FileStream hidDevice = null;

	private int outputReportLength;

	private int inputReportLength;

	public DelegateDataReceived DataReceived;

	public DelegateStatusConnected DeviceRemoved;

	public int OutputReportLength => outputReportLength;

	public int InputReportLength => inputReportLength;

	public HID_RETURN OpenDevice(ushort vID, ushort pID, string serial)
	{
		if (!deviceOpened)
		{
			List<string> deviceList = new List<string>();
			GetHidDeviceList(ref deviceList);
			if (deviceList.Count == 0)
			{
				return HID_RETURN.NO_DEVICE_CONECTED;
			}
			string wantedSerial = serial ?? string.Empty;
			for (int i = 0; i < deviceList.Count; i++)
			{
				IntPtr handle = CreateFile(deviceList[i], 3221225472u, 0u, 0u, 3u, 1073741824u, 0u);
				if (handle == INVALID_HANDLE_VALUE)
				{
					continue;
				}
				IntPtr serialBuffer = IntPtr.Zero;
				bool handleOwnedByStream = false;
				try
				{
					serialBuffer = Marshal.AllocHGlobal(512);
					for (int j = 0; j < 512; j++)
					{
						Marshal.WriteByte(serialBuffer, j, 0);
					}
					if (!HidD_GetAttributes(handle, out var attributes))
					{
						continue;
					}
					HidD_GetSerialNumberString(handle, serialBuffer, 512);
					string deviceSerial = Marshal.PtrToStringAuto(serialBuffer) ?? string.Empty;
					if (attributes.VendorID != vID || attributes.ProductID != pID || !deviceSerial.Contains(wantedSerial))
					{
						continue;
					}
					if (!HidD_GetPreparsedData(handle, out var preparsedData))
					{
						continue;
					}
					try
					{
						if (HidP_GetCaps(preparsedData, out var capabilities) != HIDP_STATUS_SUCCESS)
						{
							continue;
						}
						outputReportLength = capabilities.OutputReportByteLength;
						inputReportLength = capabilities.InputReportByteLength;
					}
					finally
					{
						HidD_FreePreparsedData(preparsedData);
					}
					hidDevice = new FileStream(new SafeFileHandle(handle, ownsHandle: true), FileAccess.ReadWrite, inputReportLength, isAsync: true);
					handleOwnedByStream = true;
					deviceOpened = true;
					BeginAsyncRead();
					return HID_RETURN.SUCCESS;
				}
				finally
				{
					if (serialBuffer != IntPtr.Zero)
					{
						Marshal.FreeHGlobal(serialBuffer);
					}
					if (!handleOwnedByStream)
					{
						CloseHandle(handle);
					}
				}
			}
			return HID_RETURN.DEVICE_NOT_FIND;
		}
		return HID_RETURN.DEVICE_OPENED;
	}

	public void CloseDevice()
	{
		if (deviceOpened)
		{
			deviceOpened = false;
			hidDevice.Close();
			hidDevice = null;
		}
	}

	private void BeginAsyncRead()
	{
		byte[] array = new byte[InputReportLength];
		hidDevice.BeginRead(array, 0, InputReportLength, ReadCompleted, array);
	}

	private void ReadCompleted(IAsyncResult iResult)
	{
		byte[] array = (byte[])iResult.AsyncState;
		try
		{
			hidDevice.EndRead(iResult);
			byte[] array2 = new byte[array.Length - 1];
			for (int i = 1; i < array.Length; i++)
			{
				array2[i - 1] = array[i];
			}
			report e = new report(array[0], array2);
			OnDataReceived(e);
			if (deviceOpened)
			{
				BeginAsyncRead();
			}
		}
		catch
		{
			EventArgs e2 = new EventArgs();
			OnDeviceRemoved(e2);
			CloseDevice();
		}
	}

	protected virtual void OnDataReceived(report e)
	{
		if (DataReceived != null)
		{
			DataReceived(this, e);
		}
	}

	protected virtual void OnDeviceRemoved(EventArgs e)
	{
		if (DeviceRemoved != null)
		{
			DeviceRemoved(this, e);
		}
	}

	public HID_RETURN Write(report r)
	{
		if (deviceOpened)
		{
			try
			{
				byte[] array = new byte[outputReportLength];
				array[0] = r.reportID;
				int num = 0;
				num = ((r.reportBuff.Length >= outputReportLength - 1) ? (outputReportLength - 1) : r.reportBuff.Length);
				for (int i = 0; i < num; i++)
				{
					array[i + 1] = r.reportBuff[i];
				}
				hidDevice.Write(array, 0, OutputReportLength);
				return HID_RETURN.SUCCESS;
			}
			catch
			{
				EventArgs e = new EventArgs();
				OnDeviceRemoved(e);
				CloseDevice();
				return HID_RETURN.NO_DEVICE_CONECTED;
			}
		}
		return HID_RETURN.WRITE_FAILD;
	}

	public static void GetHidDeviceList(ref List<string> deviceList)
	{
		Guid HidGuid = Guid.Empty;
		uint num = 0u;
		deviceList.Clear();
		HidD_GetHidGuid(ref HidGuid);
		IntPtr intPtr = SetupDiGetClassDevs(ref HidGuid, 0u, IntPtr.Zero, (DIGCF)18);
		if (intPtr != IntPtr.Zero)
		{
			SP_DEVICE_INTERFACE_DATA deviceInterfaceData = default;
			deviceInterfaceData.cbSize = Marshal.SizeOf(deviceInterfaceData);
			for (num = 0u; num < 64; num++)
			{
				if (SetupDiEnumDeviceInterfaces(intPtr, IntPtr.Zero, ref HidGuid, num, ref deviceInterfaceData))
				{
					int requiredSize = 0;
					SetupDiGetDeviceInterfaceDetail(intPtr, ref deviceInterfaceData, IntPtr.Zero, requiredSize, ref requiredSize, null);
					IntPtr intPtr2 = Marshal.AllocHGlobal(requiredSize);
					Marshal.StructureToPtr(new SP_DEVICE_INTERFACE_DETAIL_DATA
					{
						cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DETAIL_DATA))
					}, intPtr2, fDeleteOld: false);
					if (SetupDiGetDeviceInterfaceDetail(intPtr, ref deviceInterfaceData, intPtr2, requiredSize, ref requiredSize, null))
					{
						// P3: no 32-bit pointer truncation; use IntPtr arithmetic (correct on x86 and x64).
						deviceList.Add(Marshal.PtrToStringAuto(IntPtr.Add(intPtr2, 4)));
					}
					Marshal.FreeHGlobal(intPtr2);
				}
			}
		}
		SetupDiDestroyDeviceInfoList(intPtr);
	}

	[DllImport("hid.dll")]
	private static extern void HidD_GetHidGuid(ref Guid HidGuid);

	[DllImport("setupapi.dll", SetLastError = true)]
	private static extern IntPtr SetupDiGetClassDevs(ref Guid ClassGuid, uint Enumerator, IntPtr HwndParent, DIGCF Flags);

	[DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
	private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

	[DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
	private static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid, uint memberIndex, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData);

	[DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
	private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceInfoSet, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData, IntPtr deviceInterfaceDetailData, int deviceInterfaceDetailDataSize, ref int requiredSize, SP_DEVINFO_DATA deviceInfoData);

	[DllImport("hid.dll")]
	private static extern bool HidD_GetAttributes(IntPtr hidDeviceObject, out HIDD_ATTRIBUTES attributes);

	[DllImport("hid.dll")]
	private static extern bool HidD_GetSerialNumberString(IntPtr hidDeviceObject, IntPtr buffer, int bufferLength);

	[DllImport("hid.dll")]
	private static extern bool HidD_GetPreparsedData(IntPtr hidDeviceObject, out IntPtr PreparsedData);

	[DllImport("hid.dll")]
	private static extern bool HidD_FreePreparsedData(IntPtr PreparsedData);

	[DllImport("hid.dll")]
	private static extern uint HidP_GetCaps(IntPtr PreparsedData, out HIDP_CAPS Capabilities);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr CreateFile(string fileName, uint desiredAccess, uint shareMode, uint securityAttributes, uint creationDisposition, uint flagsAndAttributes, uint templateFile);

	[DllImport("kernel32.dll")]
	private static extern int CloseHandle(IntPtr hObject);

	[DllImport("Kernel32.dll", SetLastError = true)]
	private static extern bool ReadFile(IntPtr file, byte[] buffer, uint numberOfBytesToRead, out uint numberOfBytesRead, IntPtr lpOverlapped);

	[DllImport("Kernel32.dll", SetLastError = true)]
	private static extern bool WriteFile(IntPtr file, byte[] buffer, uint numberOfBytesToWrite, out uint numberOfBytesWritten, IntPtr lpOverlapped);

	[DllImport("User32.dll", SetLastError = true)]
	private static extern IntPtr RegisterDeviceNotification(IntPtr recipient, IntPtr notificationFilter, int flags);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool UnregisterDeviceNotification(IntPtr handle);
}
