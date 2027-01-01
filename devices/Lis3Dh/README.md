# LIS3DH - ultra-low-power high-performance 3-axis accelerometer

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Lis3Dh.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Lis3Dh/)

The LIS3DH is an ultra-low-power, high-performance three-axis linear accelerometer from STMicroelectronics. It supports selectable plus or minus 2 g, 4 g, 8 g, and 16 g full-scale ranges. The sensor supports I2C and SPI; this binding currently supports I2C.

Learn about this binding's technologies in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) and [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

- [LIS3DH datasheet](https://www.st.com/resource/en/datasheet/lis3dh.pdf)

## Wiring

Example for a 3.3 V-compatible LIS3DH breakout:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Supply | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Hold CS high for I2C and use pull-ups to MCU-safe 3.3 V. Pico/STM32 need no ESP32 hardware package/import or pin-function calls; use the firmware's assigned I2C pins and bus. The ESP32 configuration below applies only to the ESP32 column.

Connect VIN and GND according to the breakout board requirements, then connect SDA and SCL to the selected I2C bus. Tie SDO/SA0 low to use `DefaultI2cAddress` (`0x18`) or high to use `SecondaryI2cAddress` (`0x19`).

On ESP32, configure the I2C pins before creating the device:

```csharp
Configuration.SetPinFunction(Gpio.IO21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(Gpio.IO22, DeviceFunction.I2C1_CLOCK);
```

For STM32 and other targets, use the hardware I2C pins configured by the firmware.

## Usage

```csharp
using Iot.Device.Lis3DhAccelerometer;
using System.Device.I2c;
using System.Diagnostics;
using System.Numerics;
using System.Threading;

I2cConnectionSettings settings = new(1, Lis3Dh.DefaultI2cAddress);
using I2cDevice i2cDevice = I2cDevice.Create(settings);
using Lis3Dh accelerometer = Lis3Dh.Create(
    i2cDevice,
    DataRate.DataRate10Hz,
    OperatingMode.HighResolutionMode,
    AccelerationScale.Scale04G);

while (true)
{
    Vector3 acceleration = accelerometer.Acceleration;
    Debug.WriteLine($"X: {acceleration.X:F4} g, Y: {acceleration.Y:F4} g, Z: {acceleration.Z:F4} g");
    Thread.Sleep(100);
}
```

`Acceleration` returns a `Vector3` whose components are measured in gravitational force (g).