<#
.SYNOPSIS
    Lettura READ-ONLY dei descriptor HID del dispositivo EQ (VID 0x0483 / PID 0x8462).

.DESCRIPTION
    Enumerazione via SetupAPI + hid.dll: stringhe produttore/prodotto/serial, attributi
    (VID/PID/versione), lunghezze report (Input/Output/Feature) da HidP_GetCaps.
    Apre il dispositivo con GENERIC_READ e share READ|WRITE (non esclusivo) e chiude
    sempre gli handle. Non invia alcun comando al dispositivo.

.PARAMETER Vid
    VID esadecimale (default 0483).

.PARAMETER Pid
    PID esadecimale (default 8462).

.EXAMPLE
    .\tools\usb-descriptor-reader.ps1
#>
#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$Vid = '0483',
    [string]$ProductId = '8462'
)

$ErrorActionPreference = 'Stop'
$vidNum = [Convert]::ToInt32(($Vid -replace '^0x', ''), 16)
$pidNum = [Convert]::ToInt32(($ProductId -replace '^0x', ''), 16)

if (-not ('HidaEQ.HidNative' -as [type])) {
    Add-Type -Language CSharp -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace HidaEQ
{
    public static class HidNative
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVICE_INTERFACE_DATA
        {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDD_ATTRIBUTES
        {
            public int Size;
            public ushort VendorID;
            public ushort ProductID;
            public ushort VersionNumber;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDP_CAPS
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportByteLength;
            public ushort OutputReportByteLength;
            public ushort FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes;
            public ushort NumberInputButtonCaps;
            public ushort NumberInputValueCaps;
            public ushort NumberInputDataIndices;
            public ushort NumberOutputButtonCaps;
            public ushort NumberOutputValueCaps;
            public ushort NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps;
            public ushort NumberFeatureValueCaps;
            public ushort NumberFeatureDataIndices;
        }

        [DllImport("hid.dll")] public static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll")] public static extern bool HidD_GetAttributes(IntPtr handle, ref HIDD_ATTRIBUTES attrs);
        [DllImport("hid.dll", CharSet = CharSet.Unicode)] public static extern bool HidD_GetManufacturerString(IntPtr handle, StringBuilder buffer, int bufferLength);
        [DllImport("hid.dll", CharSet = CharSet.Unicode)] public static extern bool HidD_GetProductString(IntPtr handle, StringBuilder buffer, int bufferLength);
        [DllImport("hid.dll", CharSet = CharSet.Unicode)] public static extern bool HidD_GetSerialNumberString(IntPtr handle, StringBuilder buffer, int bufferLength);
        [DllImport("hid.dll")] public static extern bool HidP_GetCaps(IntPtr preparsedData, ref HIDP_CAPS caps);
        [DllImport("hid.dll")] public static extern bool HidD_GetPreparsedData(IntPtr handle, out IntPtr preparsedData);
        [DllImport("hid.dll")] public static extern bool HidD_FreePreparsedData(IntPtr preparsedData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr hwndParent, int flags);
        [DllImport("setupapi.dll")]
        public static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid, int memberIndex, ref SP_DEVICE_INTERFACE_DATA interfaceData);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
        public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceInfoSet, ref SP_DEVICE_INTERFACE_DATA interfaceData, IntPtr detail, int detailSize, out int requiredSize, IntPtr deviceInfoData);
        [DllImport("setupapi.dll")]
        public static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateFile(string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr handle);

        public const int DIGCF_PRESENT = 0x02;
        public const int DIGCF_DEVICEINTERFACE = 0x10;
        public const uint GENERIC_READ = 0x80000000;
        public const uint FILE_SHARE_READ = 0x01;
        public const uint FILE_SHARE_WRITE = 0x02;
        public const uint OPEN_EXISTING = 3;
        public static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

        public static string GetManufacturer(IntPtr handle) { var sb = new StringBuilder(260); return HidD_GetManufacturerString(handle, sb, sb.Capacity * 2) ? sb.ToString() : "(non disponibile)"; }
        public static string GetProduct(IntPtr handle) { var sb = new StringBuilder(260); return HidD_GetProductString(handle, sb, sb.Capacity * 2) ? sb.ToString() : "(non disponibile)"; }
        public static string GetSerial(IntPtr handle) { var sb = new StringBuilder(260); return HidD_GetSerialNumberString(handle, sb, sb.Capacity * 2) ? sb.ToString() : "(non disponibile)"; }
    }
}
"@
}

try {
    $guid = [Guid]::Empty
    [HidaEQ.HidNative]::HidD_GetHidGuid([ref]$guid)

    $set = [HidaEQ.HidNative]::SetupDiGetClassDevs([ref]$guid, [IntPtr]::Zero, [IntPtr]::Zero,
        [HidaEQ.HidNative]::DIGCF_PRESENT -bor [HidaEQ.HidNative]::DIGCF_DEVICEINTERFACE)
    if ($set -eq [IntPtr]::Zero -or $set -eq [HidaEQ.HidNative]::INVALID_HANDLE_VALUE) {
        Write-Error "SetupDiGetClassDevs fallita."
        exit 1
    }

    $found = 0
    try {
        $index = 0
        while ($true) {
            $ifData = New-Object HidaEQ.HidNative+SP_DEVICE_INTERFACE_DATA
            $ifData.cbSize = [Runtime.InteropServices.Marshal]::SizeOf($ifData)
            if (-not [HidaEQ.HidNative]::SetupDiEnumDeviceInterfaces($set, [IntPtr]::Zero, [ref]$guid, $index, [ref]$ifData)) { break }
            $index++

            $required = 0
            [void][HidaEQ.HidNative]::SetupDiGetDeviceInterfaceDetail($set, [ref]$ifData, [IntPtr]::Zero, 0, [ref]$required, [IntPtr]::Zero)
            if ($required -le 0) { continue }

            $detail = [Runtime.InteropServices.Marshal]::AllocHGlobal($required)
            $handle = [HidaEQ.HidNative]::INVALID_HANDLE_VALUE
            try {
                if ([Environment]::Is64BitProcess) { [Runtime.InteropServices.Marshal]::WriteInt32($detail, 8) } else { [Runtime.InteropServices.Marshal]::WriteInt32($detail, 6) }
                if (-not [HidaEQ.HidNative]::SetupDiGetDeviceInterfaceDetail($set, [ref]$ifData, $detail, $required, [ref]$required, [IntPtr]::Zero)) { continue }
                $path = [Runtime.InteropServices.Marshal]::PtrToStringUni([IntPtr]::Add($detail, 4))
                if (-not $path) { continue }

                $handle = [HidaEQ.HidNative]::CreateFile($path,
                    [HidaEQ.HidNative]::GENERIC_READ,
                    [HidaEQ.HidNative]::FILE_SHARE_READ -bor [HidaEQ.HidNative]::FILE_SHARE_WRITE,
                    [IntPtr]::Zero, [HidaEQ.HidNative]::OPEN_EXISTING, 0, [IntPtr]::Zero)
                if ($handle -eq [HidaEQ.HidNative]::INVALID_HANDLE_VALUE) { continue }

                $attrs = New-Object HidaEQ.HidNative+HIDD_ATTRIBUTES
                $attrs.Size = [Runtime.InteropServices.Marshal]::SizeOf($attrs)
                if (-not [HidaEQ.HidNative]::HidD_GetAttributes($handle, [ref]$attrs)) { continue }
                if ($attrs.VendorID -ne $vidNum -or $attrs.ProductID -ne $pidNum) { continue }

                $found++
                Write-Host ""
                Write-Host "=== Dispositivo EQ trovato ===" -ForegroundColor Green
                Write-Host ("Path             : {0}" -f $path)
                Write-Host ("VID              : 0x{0:X4}" -f $attrs.VendorID)
                Write-Host ("PID              : 0x{0:X4}" -f $attrs.ProductID)
                Write-Host ("VersionNumber    : 0x{0:X4}" -f $attrs.VersionNumber)
                Write-Host ("Manufacturer     : {0}" -f [HidaEQ.HidNative]::GetManufacturer($handle))
                Write-Host ("Product          : {0}" -f [HidaEQ.HidNative]::GetProduct($handle))
                Write-Host ("SerialNumber     : {0}" -f [HidaEQ.HidNative]::GetSerial($handle))

                $preparsed = [IntPtr]::Zero
                if ([HidaEQ.HidNative]::HidD_GetPreparsedData($handle, [ref]$preparsed)) {
                    try {
                        $caps = New-Object HidaEQ.HidNative+HIDP_CAPS
                        if ([HidaEQ.HidNative]::HidP_GetCaps($preparsed, [ref]$caps)) {
                            Write-Host ("Usage/UsagePage  : 0x{0:X4} / 0x{1:X4}" -f $caps.Usage, $caps.UsagePage)
                            Write-Host ("InputReportLen   : {0}" -f $caps.InputReportByteLength)
                            Write-Host ("OutputReportLen  : {0}" -f $caps.OutputReportByteLength)
                            Write-Host ("FeatureReportLen : {0}" -f $caps.FeatureReportByteLength)
                        }
                    }
                    finally { [void][HidaEQ.HidNative]::HidD_FreePreparsedData($preparsed) }
                }
            }
            finally {
                if ($handle -ne [HidaEQ.HidNative]::INVALID_HANDLE_VALUE) { [void][HidaEQ.HidNative]::CloseHandle($handle) }
                [Runtime.InteropServices.Marshal]::FreeHGlobal($detail)
            }
        }
    }
    finally { [void][HidaEQ.HidNative]::SetupDiDestroyDeviceInfoList($set) }

    if ($found -eq 0) {
        Write-Host "Dispositivo VID_${Vid}&PID_${ProductId} non trovato (o non apribile)." -ForegroundColor Yellow
        exit 2
    }
    Write-Host ""
    Write-Host "Lettura completata (read-only). Aggiornare docs\usb\DEVICE.md con i valori reali." -ForegroundColor Cyan
    exit 0
}
catch {
    Write-Error "usb-descriptor-reader: $($_.Exception.Message)"
    exit 1
}
