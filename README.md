# HidaEQ - Digital Audio Equalizer Controller

## Overview
HidaEQ is a professional digital audio equalizer controller for Windows, designed to work with USB HID devices (VID 0x0483, PID 0x8462). It provides a 31-band graphic equalizer with advanced features including:

- **Undo/Redo** functionality with history stack (up to 50 states)
- **Flatten** and **Amount** controls for precise EQ adjustments
- **Smooth drag** functionality with weight-based band weighting
- **Catmull-Rom curve** overlay for visual feedback
- **Freehand drawing** of EQ curves
- **Global bypass** with A/B comparison slots
- **Smooth transitions** with ease-in-out interpolation

## Features
- 31-band graphic equalizer (4 channels)
- Catmull-Rom curve visualization
- Smooth drag with adjustable radius
- Freehand drawing of EQ curves
- Global bypass and A/B comparison slots
- Smooth transitions with easing functions
- Modern UI with dark theme and customizable tokens

## Technical Details
- .NET Framework 4.7.2 desktop application
- GDI+ custom drawing and rendering
- Custom UIStyle system with design tokens
- USB HID communication with proprietary protocol
- 31-band ISO 3159-3 frequency layout
- 4-channel independent processing

## Documentation
- [DESIGN_SYSTEM.md](docs/DESIGN_SYSTEM.md) - Design system and UI guidelines
- [UI_GUIDELINES.md](docs/UI_GUIDELINES.md) - UI/UX guidelines and accessibility
- [DSP_REFERENCE.md](docs/DSP_REFERENCE.md) - DSP reference and frequency layout
- [DEVELOPMENT.md](docs/DEVELOPMENT.md) - Development guidelines and build process

## Build & Test
- Build: `dotnet build EQControl.csproj -c Debug`
- Test: `dotnet test HidaEQ.sln --filter "Category!=Hardware"`
- Release: `scripts\dev\publish.ps1`

## Hardware Requirements
- USB HID device (VID 0x0483, PID 0x8462) - STMicroelectronics AT32 Custm HID
- Windows 10/11 (x64) with .NET Framework 4.7.2+
- PowerShell 5.1+ (for scripts)

## Legal & Licensing
HidaEQ is released under the Apache License 2.0. See [LICENSE](LICENSE) for details.

## Support & Development
Development is active with regular updates and bug fixes. For support or feature requests, please open an issue in the GitHub repository.