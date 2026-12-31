# HC-SR04 - Ultrasonic Ranging Module

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Hcsr04.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Hcsr04/)

Device bindings for the HC-SR04 sonar distance sensor. Calculates the distance from an object by using the HC-SR04 distance sensor.

For ESP32, use the separate [Hcsr04.Esp32 binding](../Hcsr04.Esp32/README.md), which uses RMT for more precise pulse timing.

Learn how to read and control digital pins in the .NET nanoFramework [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

* [HC-SR04 data sheet](https://components101.com/sites/default/files/component_datasheet/HCSR04%20Datasheet.pdf)

## Usage

This example uses the generic `nanoFramework.Iot.Device.Hcsr04` binding. For the ESP32 RMT binding, use the `Iot.Device.Hcsr04.Esp32` namespace and see its [sample](../Hcsr04.Esp32/samples/Program.cs).

Pass the Trigger GPIO number first and the Echo GPIO number second. The example uses GPIO4 for Trigger and GPIO17 for Echo; choose pins supported by your board and firmware.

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

### Hardware Required

* HC-SR04
* Male/Female Jumper Wires
* A suitable level shifter or two resistors for the Echo voltage divider when using a GPIO that is not 5 V tolerant

### Circuit

| HC-SR04 pin | Connection |
| --- | --- |
| VCC | 5 V supply |
| GND | Board and power supply ground |
| Trig | GPIO4 in the example (output) |
| Echo | GPIO17 in the example (input), through level shifting if not 5 V tolerant |

The standard HC-SR04 uses a 5 V supply and produces a 5 V Echo signal. **Do not connect Echo directly to a GPIO that is not 5 V tolerant.** Use a suitable level shifter or a voltage divider, for example:

```text
HC-SR04 Echo ---- 1 kOhm ----+---- Board Echo GPIO
                           |
                        2 kOhm
                           |
                          GND
```

This divider reduces a nominal 5 V Echo signal to approximately 3.3 V. Check your board's input voltage limits and logic thresholds. A single series resistor is not a voltage divider and does not by itself provide the required level conversion. Keep the sensor, board, and any external supply grounds connected.
