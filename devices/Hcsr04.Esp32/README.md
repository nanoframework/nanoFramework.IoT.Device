# HC-SR04 for ESP32 with RMT - Ultrasonic Ranging Module

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Hcsr04.Esp32.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Hcsr04.Esp32/)

Device bindings for the HC-SR04 sonar distance sensor. Calculates the distance from an object by using the HC-SR04 distance sensor. Specific implementation with ESP32 using RMT. This implementation is more precise than the other generic Hcsr04.

Learn about this binding's technologies in the .NET nanoFramework [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html) and [ESP32 RMT samples](https://docs.nanoframework.net/samplesdetails/Hardware.Esp32.Rmt/README.html).

## Documentation

* [HC-SR04 data sheet](https://components101.com/sites/default/files/component_datasheet/HCSR04%20Datasheet.pdf)

## Hardware Required

* HC-SR04
* Male/Female Jumper Wires
* A suitable level shifter or two resistors for an Echo voltage divider

## Circuit

| HC-SR04 pin | Connection |
| --- | --- |
| VCC | 5 V supply |
| GND | ESP32 and power supply ground |
| Trig | GPIO4 in the example (output) |
| Echo | GPIO17 in the example (input), through level shifting |

The standard HC-SR04 produces a 5 V Echo signal. **Do not connect Echo directly to an ESP32 GPIO that is not 5 V tolerant.** Use a suitable level shifter or a voltage divider; a single series resistor does not provide level conversion. See the [generic binding's wiring guide](../Hcsr04/README.md#circuit) for a divider example. Check your board's input voltage limits and logic thresholds, and connect the sensor, board, and any external supply grounds together.

![HC-SR04 Echo connected through 1 kOhm to the ESP32 Echo GPIO, with 2 kOhm from that junction to common ground](../Hcsr04/echo-voltage-divider.svg)

This divider reduces a nominal 5 V Echo signal to approximately 3.3 V. Use GPIO17 for the Echo connection in this example.

## Usage

Pass the Trigger GPIO number first and the Echo GPIO number second. The example uses GPIO4 for Trigger and GPIO17 for Echo; choose pins supported by your ESP32 board.

```csharp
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

> Note: it is not possible to use the same pin for both Trigger and Echo.
