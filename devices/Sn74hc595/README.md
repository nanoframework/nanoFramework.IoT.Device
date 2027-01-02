# SN74HC595 -- 8-bit shift register

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Sn74hc595.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Sn74hc595/)
Learn how to read and control digital pins in the .NET nanoFramework [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

[SN74HC595](https://www.ti.com/lit/ds/symlink/sn74hc595.pdf) is a 8-bit shift register. Per the datasheet, the SN74HC595 is a "8-Bit Shift Register With 3-State Output Register". The [`Sn74hc595` binding](Sn74hc595.cs) is based on and is compatible with the more general [`ShiftRegister`](../ShiftRegister/README.md) binding. The `Sn74hc595` binding adds the ability clear the storage register with a single pin. Either binding can be used to control the SN74HC595.

![shift-register](https://user-images.githubusercontent.com/2608468/84733283-ac3bca00-af52-11ea-8520-67c91a45c0f0.png)

The [binding](Sn74hc595.cs) abstracts the interaction with the data register, the register clock and other shift register capabilities. The binding enables interaction via GPIO or SPI.

## Documentation

* [Datasheet](https://www.ti.com/lit/ds/symlink/sn74hc595.pdf)
* [Adafruit](https://www.adafruit.com/product/450)
* [Tutorial](https://www.youtube.com/watch?v=6fVbJbNPrEU)

## Wiring

Example for GPIO control of a SN74HC595 at 3.3 V:

| Chip connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| SER (pin 14) | GPIO23 | GP10 (pin 14) | PA0 |
| SRCLK (pin 11) | GPIO22 | GP11 (pin 15) | PA1 |
| RCLK (pin 12) | GPIO21 | GP12 (pin 16) | PA4 |
| VCC (pin 16) | 3.3 V | 3V3(OUT) | 3.3 V |
| GND (pin 8), active-low OE (pin 13) | GND | GND | GND |
| Active-low SRCLR (pin 10) | 3.3 V | 3V3(OUT) | 3.3 V |

Fit a decoupling capacitor between VCC/GND and a series resistor for each LED. Stay within per-output and total-chip current limits; use external drivers for larger loads. At 5 V, an HC chip may not recognize 3.3 V inputs, so use appropriate level translation or a suitable HCT variant instead. Create a pin mapping matching the table; `Minimal`/`Complete` defaults are not universal board wiring. For SPI, use the [generic shift-register guidance](../ShiftRegister/README.md#using-spi) and firmware-supported bus pins.

## Usage

The following example code demonstrates how to use the SN74HC595 with its most basic functions.

```csharp
Sn74hc595 sr = new(Sn74hc595PinMapping.Minimal);

// Light up three of first four LEDs
sr.ShiftBit(1);
sr.ShiftBit(1);
sr.ShiftBit(0);
sr.ShiftBit(1);
sr.Latch();

// Display for 1s
Thread.Sleep(1000);

// Write to all 8 registers with a byte value
// ShiftByte latches data by default
sr.ShiftByte(0b_1000_1101);
```

The following diagram demonstrates the required wiring for the `Minimal` pin mapping. In particular, `OE` must be wired to ground, and `SRCLR` must be wired high.

![SN74HC595 Minimal pin mapping](./sn74hc595-minimal-led-bar-graph_bb.png)

The following example demonstrates using additional features and requires different wiring.

```csharp
Sn74hc595 sr = new(Sn74hc595PinMapping.Complete);

// Write to all 8 registers with a byte value
// ShiftByte latches data by default
sr.ShiftByte(0b_1000_1101);

// Display for 1s
Thread.Sleep(1000);

// disable output temporarily
sr.OutputEnable = false;

// Display for 1s
Thread.Sleep(1000);

// re-enable output
sr.OutputEnable = true;

// clear storage before writing new values
sr.ClearStorage();

// Light up three of first four LEDs
sr.ShiftBit(1);
sr.ShiftBit(1);
sr.ShiftBit(0);
sr.ShiftBit(1);
sr.Latch();
```

The following diagram demonstrates the required wiring for the `Complete` pin mapping.

![SN74HC595 Minimal pin mapping](./sn74hc595-led-bar-graph_bb.png)

If you want to use SPI, see the [`ShiftRegister`](../ShiftRegister/README.md) binding, which includes more information on SPI.
