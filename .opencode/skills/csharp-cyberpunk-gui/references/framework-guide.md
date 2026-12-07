# Framework guide — WinForms net472 GDI+

**HidaEQ**: `Microsoft.NET.Sdk`, `UseWindowsForms`, **`net472`**, **`Prefer32Bit`**, `LangVersion 14`, `AllowUnsafeBlocks`, assembly `]-[iDaEQ`, no framework change. `.NET Framework 4.7.2+` runtime; `Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);`. 

## `microsoft-learn`

Usa `microsoft-learn` per docs Microsoft ufficiali (`microsoft_docs_search`,`microsoft_code_sample_search`,`microsoft_docs_fetch`); `microsoft-learn` ≠ `Context7`. **OpenCode skills** docs `https://opencode.ai/docs/skills`. 

## Designer

Mantieni VS Designer; `.Designer.cs` non trasformare; no I/O/servizi/hardware in costruttori design-time; no rename controlli/handler senza necessità. 

## `UIStyle`

`ApplyTheme`, `StyleButton`,`SetState`,`ContrastText`,`RoundedPath`,`RoundCorners`; **non disporre font statici**; `Pen/Brush/GraphicsPath/Bitmap` in `using`. `UIStyle` esistente; nessun `ITheme`/`CyberpunkTheme` concorrente senza autorizzazione; roadmap `ITheme` in `docs/DESIGN_SYSTEM`. 

## DPI

`AutoScaleMode`, `app.manifest PerMonitorV2`, `AutoScaleMode.Dpi`, `DeviceDpi`,`LogicalToDeviceUnits`,`ScaleBitmapLogicalToDevice`, eventi `DpiChanged*`, Windows 10 Creators + `supportedOS`, `EnableVisualStyles`. **`Application.SetHighDpiMode` NON esiste su net472.** 

## Async/threading UI

no UI blocking; no cross-thread; `Invoke`/`BeginInvoke`; pattern async compatibile net472; `async void` solo event handler; no deadlock; `BackgroundWorker`/`Task`. **`microsoft-learn`** per API .NET. 

## GDI+ performance

double buffering, `SmoothingMode`, `TextRenderingHint`, no full repaint per evento, invalidazione minima, no new GDI per paint, no timer permanenti; disposal. 

## Limiti noti HidaEQ

WinForms non customizza tutto (scrollbar/ComboBox popup), `HScrollBar` non temizzabile nativo, absolute layout existing, `EQForm` god-form, `HidP_GetCaps` etc **non UI**; documentare. **`microsoft-learn`.** 

## Build/test

`scripts\dev\build.ps1`,`test.ps1`,`check.ps1`,`format-check.ps1`; `tools\ui-audit.ps1`,`ui-screenshot.ps1`; baseline docs. 
