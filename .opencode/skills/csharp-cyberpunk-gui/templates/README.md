# Templates (minimo, no hardcoded)

Fonte unica `UIStyle`. 

```csharp
// form
public sealed class CyberFormExample : Form
{
    public CyberFormExample()
    {
        InitializeComponent();
        // NO hardware/service I/O here; design-time safe
        UIStyle.ApplyTheme(this);          // existing service, do not duplicate
        // Prefer TableLayoutPanel/Dock/Anchor over absolute; set AutoScaleMode = Dpi in Designer
    }
}
```

```csharp
// button via shared style (no Color literals!)
var ok = new Button { Text = "Conferma", AutoSize = true, MinimumSize = new Size(LogicalToDeviceUnits(96), LogicalToDeviceUnits(32)) };
UIStyle.StyleButton(ok);                    // uses UIStyle tokens + ContrastText
ok.AccessibleName = "Conferma";
```

```csharp
// GDI+ disposal; static UIStyle.FontBase NOT in using
using var pen = new Pen(UIStyle.Border, 1f);
using var path = UIStyle.RoundedPath(rect, radius: 6);
g.DrawPath(pen, path);
// DO NOT dispose UIStyle.Font* (shared static)
```

```csharp
// async UI safe (net472): no UI block; no cross-thread; Invoke when needed
async Task RefreshAsync(CancellationToken ct) { /* ... */ }
// async void only for event handlers
```

**Distruttive:** use `MessageBoxForm.Show(...)`, `Danger`, explicit human confirm; never auto `Save`/`Reload`. 
**No color/font literals.** **No framework change.** **No new NuGet** without authorization + license + `net472`. 
