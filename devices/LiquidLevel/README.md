# Digital liquid level switch

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.LiquidLevel.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.LiquidLevel/)

Digital liquid level switches are devices that can detect the presence of liquid/water. GPIO can be used to communicate with the devices.

Learn how to read and control digital pins in the .NET nanoFramework [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

The implementation supports any single pin output digital liquid level switch.

- LLC200D3SH sensor [datasheet](https://cdn-shop.adafruit.com/product-files/3397/3397_datasheet_actual.pdf)

## LLC200D3SH Circuit

![ESP32 and a liquid-level sensor connected through a breadboard; supply and output protection must be adapted for the LLC200D3SH](./esp32-llc200d3sh-breadboard.png)

This illustration shows an ESP32 connected to a three-wire liquid-level sensor: supply, ground and a digital output indicating the presence of liquid. The [Fritzing source](./esp32-llc200d3sh-breadboard.fzz) is also available.

**For the LLC200D3SH, do not copy the illustrated direct connection.** Use the supply and output protection shown in the corrected wiring diagram below.

The LLC200D3SH requires at least 4.5 V and has a push-pull output that can rise to its supply voltage. Do not connect its output directly to an ESP32 GPIO.

For the GPIO23 example below, use a regulated 5 V sensor supply and a voltage divider:

![LLC200D3SH connected to an ESP32 with a voltage divider](./esp32-llc200d3sh-wiring.svg)

| Connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Sensor supply (red) | Regulated 5 V supply | Regulated 5 V supply | Regulated 5 V supply |
| Sensor ground (blue/black) | Supply and board GND | Supply and board GND | Supply and board GND |
| Sensor output, via 10 kΩ resistor | GPIO23 | GP14 (pin 19) | PA6 |
| 15 kΩ resistor to GND | From GPIO23 | From GP14 | From PA6 |

The divider reduces a 5 V output to approximately 3 V. Verify the actual GPIO voltage remains within the selected board's input limits across the supply's operating range, and check the sensor's datasheet for the wire colors of your version. Update the constructor pin for Pico/STM32.

## Usage

Define the LLC200D3SH sensor using the LiquidLevelSwitch class.

```csharp
using (LiquidLevelSwitch sensor = new LiquidLevelSwitch(23, PinValue.Low))
{
    while (true)
    {
        // read liquid level switch
        Debug.WriteLine($"Detected: {sensor.IsLiquidPresent()}");
        Debug.WriteLine();

        Thread.Sleep(1000);
    }
}
```

An example on how to use the specific LLC200D3SH device binding is available in the [samples](samples) folder.
