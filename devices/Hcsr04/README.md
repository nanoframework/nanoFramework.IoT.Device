# HC-SR04 - Ultrasonic Ranging Module

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Hcsr04.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Hcsr04/)

Device bindings for the HC-SR04 sonar distance sensor. Calculates the distance from an object by using the HC-SR04 distance sensor.

For ESP32, use the separate [Hcsr04.Esp32 binding](../Hcsr04.Esp32/README.md), which uses RMT for more precise pulse timing.

Learn how to read and control digital pins in the .NET nanoFramework [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

* [HC-SR04 data sheet](https://components101.com/sites/default/files/component_datasheet/HCSR04%20Datasheet.pdf)

## Hardware Required

* HC-SR04
* Male/Female Jumper Wires
* A suitable level shifter or two resistors for the Echo voltage divider when using a GPIO that is not 5 V tolerant

## Circuit

| HC-SR04 pin | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VCC | Regulated 5 V supply | Regulated 5 V supply | Regulated 5 V supply |
| GND | Board and supply GND | Board and supply GND | Board and supply GND |
| Trig | GPIO4 (output) | GP14 (pin 19, output) | PA6 (output) |
| Echo | GPIO17, via level shifting | GP15 (pin 20), via level shifting | PA7, via level shifting |

The standard HC-SR04 uses a 5 V supply and produces a 5 V Echo signal. **Do not connect Echo directly to a GPIO that is not 5 V tolerant.** Use a suitable level shifter or a voltage divider, for example:

![HC-SR04 Echo connected through 1 kOhm to the board Echo GPIO, with 2 kOhm from that junction to common ground](./echo-voltage-divider.svg)

This divider reduces a nominal 5 V Echo signal to approximately 3.3 V. Check your board's input voltage limits and logic thresholds. A single series resistor is not a voltage divider and does not by itself provide the required level conversion. Keep the sensor, board, and any external supply grounds connected.

## Usage

This example uses the generic `nanoFramework.Iot.Device.Hcsr04` binding. For the ESP32 RMT binding, use the `Iot.Device.Hcsr04.Esp32` namespace and see its [sample](../Hcsr04.Esp32/samples/Program.cs).

Pass the Trigger GPIO number first and the Echo GPIO number second. The code uses the ESP32 column; update the pins for Pico/STM32.

```csharp
using System.Diagnostics;
using System.Threading;
using Iot.Device.Hcsr04;
using UnitsNet;

using (var sonar = new Hcsr04(4, 17))
{
    if (sonar.TryGetDistance(out Length distance))
    {
        Debug.WriteLine($"Distance: {distance.Centimeters} cm");
    }
    else
    {
        Debug.WriteLine("Error reading sensor");
    }

    Thread.Sleep(1000);
}
```

> Note: it is possible to use the same pin for both Trigger and Echo but it's not recommended.
