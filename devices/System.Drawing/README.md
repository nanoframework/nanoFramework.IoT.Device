# System.Drawing

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.System.Drawing.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.System.Drawing/)

This library provides `System.Drawing.Color` for .NET nanoFramework device bindings, including named colors, ARGB components and hexadecimal color parsing. It is useful for passing colors to LED and display bindings such as [RgbDiode](https://github.com/nanoframework/nanoFramework.IoT.Device/blob/main/devices/RgbDiode/README.md).

It is a color compatibility library, not the desktop `System.Drawing` graphics stack: it does not provide `Graphics`, `Bitmap` or drawing surfaces.

## Usage

Install `nanoFramework.System.Drawing` in your .NET nanoFramework application. Place the imports at the top of your source file and the remaining statements inside `Main` or another method.

```csharp
using System.Diagnostics;
using System.Drawing;

Color orange = Color.FromArgb(255, 128, 0);
Color translucentRed = Color.FromArgb(128, Color.Red);
Color fromHex = Color.ParseHex("#FF8000");

Debug.WriteLine($"Orange RGB: {orange.R}, {orange.G}, {orange.B}");
Debug.WriteLine($"Red alpha: {translucentRed.A}"); // 128
Debug.WriteLine($"Same orange: {orange == fromHex}"); // True
```

## Notes

- Component values are 0 to 255. The three-component `FromArgb` overload sets alpha to 255 (fully opaque).
- `ParseHex` accepts `#RGB`, `#ARGB`, `#RRGGBB` and `#AARRGGBB`; forms with alpha place it first.
- `ToArgb()` returns a packed 32-bit value in `0xAARRGGBB` order as a signed `int`.
- Alpha is stored in the color value; whether it is used for blending depends on the consuming binding. Creating a color alone does not drive LEDs or draw pixels.
