using System.Runtime.InteropServices;

namespace EQControl.HID;

[StructLayout(LayoutKind.Sequential, Pack = 2)]
internal struct SP_DEVICE_INTERFACE_DETAIL_DATA
{
	internal int cbSize;

	internal short devicePath;
}
