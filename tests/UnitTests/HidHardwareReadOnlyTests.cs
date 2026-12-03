using System.Collections.Generic;
using EQControl.HID;
using Xunit;

namespace HidaEQ.UnitTests;

/// <summary>
/// **Category=Hardware**, **SOLA LETTURA** (read-only). NON invia frame, NON apre il device, NON chiama
/// `OpenDevice`, NON `cmd53/54`, NON `Save/Reload`, NON `Set*`, NON protocollo, NON hardware write.
/// Verifica che, con il device `VID 0x0483 / PID 0x8462` connesso, `Hid.GetHidDeviceList`
/// (`setupapi` read-only) elenca un'interfaccia HID corrispondente. **Escluso di default**; eseguire esplicito.
/// </summary>
[Trait("Category", "Hardware")]
public class HidHardwareReadOnlyTests
{
    [Fact]
    public void GetHidDeviceList_Finds_HidaEQ_VID_PID_ReadOnly()
    {
        var devices = new List<string>();
        Hid.GetHidDeviceList(ref devices);

        // nessun comando inviato; solo enumerazione
        bool found = false;
        foreach (string d in devices)
        {
            if (d != null &&
                d.IndexOf("VID_0483", System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                d.IndexOf("PID_8462", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                found = true;
                break;
            }
        }

        Assert.True(found, "Nessuna interfaccia HID VID_0483&PID_8462 trovata (read-only). Richiede device connesso.");
    }
}
