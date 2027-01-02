# LidarLiteV3 - LIDAR Time of Flight Sensor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.LidarLiteV3.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.LidarLiteV3/)

This device belongs to a class of sensors known as time-of-flight, which measures distances by
calculating the time delay between signal transmission and reception of the signal as it bounces
off the subject. Unlike the popular sonar-based HC-SR04, this device uses a low-power laser. The
advantage is longer distances (up to 40m) but more prone to errors when the subject is reflective.

Learn about this binding's technologies in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) and [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

[Official Manual and Technical Spec](http://static.garmin.com/pumac/LIDAR_Lite_v3_Operation_Manual_and_Technical_Specifications.pdf)

## MCU Wiring

Example I2C wiring:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| LIDAR-Lite v3 connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| 5 V (red) | Separate regulated 5 V supply | Separate regulated 5 V supply | Separate regulated 5 V supply |
| GND (black) | Supply and board GND | Supply and board GND | Supply and board GND |
| SDA (blue) | GPIO21 | GP4 (pin 6) | PB9 |
| SCL (green) | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Size the supply for measurement-current peaks and fit the manufacturer's recommended supply capacitor. Use MCU-safe I2C pull-ups, with a level shifter if required by an adapter. Leave the optional power-enable/mode-control wires as documented for I2C operation; do not drive them at an unknown voltage. Pico/STM32 need no ESP32 hardware package/import or pin-function calls; use the firmware-assigned I2C pins/bus.

The device communicates over I2C and while there's a PWN mode supported by the device, it is not
implemented.

I2C Wiring on the MCU:

| LidarLiteV3 Wire      | MCU GPIO Pin (Physical Numbering) |
|-----------------------|--------------------------------------------|
| 5V (red)              | 5V                                 |
| Ground (black)        | Ground                             |
| Power enable (orange) | Optional, an available IO pin    |
| Mode control (yellow) | Not used                                   |
| I2C SCL (green)       | SCL                                 |
| I2C SDA (blue)        | SDA                                 |

## Usage

**Important**: make sure you properly setup the I2C pins especially for ESP32 before creating the `I2cDevice`, make sure you install the `nanoFramework.Hardware.ESP32 nuget`:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the I2C GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```

For other devices like STM32, please make sure you're using the preset pins for the I2C bus you want to use.

Simple usage:

```csharp
using (var llv3 = new LidarLiteV3(CreateI2cDevice()))
{
    // Take 10 measurements, each one second apart.
    for (int i = 0; i < 10; i++)
    {
        Length currentDistance = llv3.MeasureDistance();
        Debug.WriteLine($"Current Distance: {currentDistance.Centimeters} cm");
        Thread.Sleep(1000);
    }
}

I2cDevice CreateI2cDevice()
{
    var settings = new I2cConnectionSettings(1, LidarLiteV3.DefaultI2cAddress);
    return I2cDevice.Create(settings);
}

```

### Power Modes

Power can be controlled to the device via a GPIO pin. Use the optional constructor parameters to
specify the GPIO controller and a power enable pin number (numbering scheme depends on GpioController).

```csharp
int powerEnablePin = 13;
using (var llv3 = new LidarLiteV3(CreateI2cDevice(), new GpioController(), powerEnablePin))
{
    // Power off the device.
    llv3.PowerOff();
    // Device is completely turned off.
    Debug.WriteLine("Device is off.");
    Thread.Sleep(5000);
    // Power on the device, device is ready in ~22ms.
    Debug.WriteLine("Device is on.");
    llv3.PowerOn();
    // Sleep 50ms.
    Thread.Sleep(50);
    // Get a reading.
    Length currentDistance = llv3.MeasureDistance();
    Debug.WriteLine($"Current Distance: {currentDistance.Centimeters} cm");
}
```

It's also possible to disable the receiver circuit (saving 40 mA) or put the device to sleep
(saving 20 mA).  However, it's recommended to use the power enable pin instead
since the initialization time is only 2 ms shorter.

```csharp
using (var llv3 = new LidarLiteV3(CreateI2cDevice()))
{
   llv3.PowerMode = PowerMode.Sleep;
}
```

### Repetition Mode

Instead of getting measurements on-demand, the device can be configure to repeat n number of
times, or infinitely.

This is configured via `SetMeasurementRepetitionMode` passing in a mode (`Off`, `Repeat`, or
`RepeatInfinitely`), a loop count (if mode is `Repeat`), and a delay between measurements (default to
10 hz). A delay of `20` is about `100 hz`.

With a repetition mode set, use `Distance` to retrieve the current readings in `Length`.
Use `DifferenceBetweenLastTwoDistances` to get a velocity reading.  Negative values
indicate that the object is moving toward the device, positive indicates it's moving away.  The value
is dependent on the delay, and the default 10 hz is about 0.1 m/s.

```csharp
using (var llv3 = new LidarLiteV3(CreateI2cDevice()))
{
    llv3.SetMeasurementRepetitionMode(MeasurementRepetitionMode.RepeatIndefinitely);

    while(true)
    {
        Thread.Sleep(5);
        Length currentDistance = llv3.Distance;
        Length currentVelocity = llv3.DifferenceBetweenLastTwoDistances;
    }
}
```

### Change the I2C Address

By default, the device has an address of `0x62`.  It's possible to change this address to
resolve a conflict with another device or to run multiple devices.

Available addresses are 7-bit values with a 0 in the LSB order.

```csharp
using (var llv3 = new LidarLiteV3(CreateI2cDevice()))
{
    // Set device from default `0x62` to `0x68`
   llv3.SetI2cAddressAndDispose(0x68);
}

// Connect to the device again with the new address.
var settings = new I2cConnectionSettings(1, 0x68);
var i2cDevice = I2cDevice.Create(settings);

using (var llv3 = new LidarLiteV3(i2cDevice))
{
   // ...
}

```

### Optimization

The default settings should work well, but several tweaks can be made to adjust the device.
See the manual for more details.

#### Change Acquistion Count

To isolate the signal from the noise, the device performs a series of acquisitions and sums up the
result until a peak is found.  The number of acquistions can be configured via
`MaximumAcquisitionCount` (default: 128).

Less acquisitions result in faster measurements, but limits the max range and produces more
erroneous readings. The number roughly correlates to an acquistion rate of n/count and n^(1/4).  

```csharp
using (var llv3 = new LidarLiteV3(CreateI2cDevice()))
{
    llv3.MaximumAcquisitionCount = 100
}
```

#### Quick Termination Mode

Faster acquisition readings, but with slightly more chance of erroneous readings.

```csharp
using (var llv3 = new LidarLiteV3(CreateI2cDevice()))
{
    llv3.AcquistionMode |= AcquistionMode.EnableQuickTermination;
}
```

#### Detection Sensitivity

The threshold when a peak is found can be configured via `AlgorithmByPassThreshold`.  By default,
this is 0 which uses an internal algorithm to determine the threshold.

Recommended non-default values are 32 for higher sensitivity but higher erronenous readings
and 96 for reduced sensitivity with fewer erroneous readings.

```csharp
using (var llv3 = new LidarLiteV3(CreateI2cDevice()))
{
    llv3.AlgorithmBypassThreshold = 32
}
```
