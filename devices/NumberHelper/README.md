# Iot.Device.NumberHelper

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Common.NumberHelper.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Common.NumberHelper/)

`Iot.Device.Common.NumberHelper` converts integers to and from packed binary-coded decimal (BCD). This is useful for device registers such as the time and date fields in [RTC bindings](https://github.com/nanoframework/nanoFramework.IoT.Device/blob/main/devices/Rtc/README.md).

Each byte stores two decimal digits: for example, decimal `45` is encoded as `0x45`, not the ordinary binary representation `0x2D`. No hardware connection is needed to use the helper itself.

## Usage

Install `nanoFramework.Iot.Device.Common.NumberHelper` in your .NET nanoFramework application. Place the imports at the top of your source file and the remaining statements inside `Main` or another method.

```csharp
using Iot.Device.Common;
using System.Diagnostics;

byte encoded = NumberHelper.Dec2Bcd(45);
int decoded = NumberHelper.Bcd2Dec(encoded);
Debug.WriteLine($"Decoded value: {decoded}"); // 45

byte[] digits = new byte[] { 0x12, 0x34 };
int combined = NumberHelper.Bcd2Dec(digits);
Debug.WriteLine($"Combined value: {combined}"); // 1234
```

## Notes

- `Dec2Bcd` accepts integers from 0 to 99 and throws `ArgumentException` outside that range.
- `Bcd2Dec(byte[])` reads the most significant digit pair first. Keep the resulting value within the range of `int`.
- Decoding does not validate BCD digits. Mask register status/control bits before decoding and ensure each digit is between 0 and 9.
