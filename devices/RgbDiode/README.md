# RGB diode - PWM

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.RgbDiode.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.RgbDiode/)

Library designed for controlling RGB diodes using PWM.

Learn how to control pulse frequency and duty cycle in the .NET nanoFramework [PWM guide](https://docs.nanoframework.net/content/getting-started-guides/pwm-explained.html).

## Functions

The binding supports the following sensor functions:

* Control of RGB diodes
* PWM-based color intensity management

## Classes

* RgbDiode: Main class for RGB LED control

## Wiring

Example for a small **common-cathode RGB LED**:

| LED connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Red anode, through its own resistor | GPIO25 | GP16 (pin 21, PWM slice 0 A) | PA8 (D7, TIM1 CH1) |
| Green anode, through its own resistor | GPIO27 | GP18 (pin 24, PWM slice 1 A) | PA9 (D8, TIM1 CH2) |
| Blue anode, through its own resistor | GPIO26 | GP20 (pin 26, PWM slice 2 A) | PA10 (D2, TIM1 CH3) |
| Common cathode | GND | GND | GND |

Size each series resistor for the LED forward voltage and a current safely below the GPIO limit. Use transistor drivers for higher-current LEDs. Common-anode LEDs require different polarity and control handling; do not copy this wiring unchanged. Update the pin arguments/PWM channels for the selected board. Pico/STM32 do not need ESP32-specific imports/configuration; use the firmware's PWM mapping.

## Usage

```csharp
using Iot.Device.RgbDiode;
using System.Drawing;

const byte redGpioPin = 25;
const byte greenGpioPin = 27;
const byte blueGpioPin = 26;

// Uncomment for ESP32
// nanoFramework.Hardware.Esp32.Configuration.SetPinFunction(redGpioPin, nanoFramework.Hardware.Esp32.DeviceFunction.PWM1);
// nanoFramework.Hardware.Esp32.Configuration.SetPinFunction(greenGpioPin, nanoFramework.Hardware.Esp32.DeviceFunction.PWM2);
// nanoFramework.Hardware.Esp32.Configuration.SetPinFunction(blueGpioPin, nanoFramework.Hardware.Esp32.DeviceFunction.PWM3);

var pwm = new RgbDiode(redGpioPin, greenGpioPin, blueGpioPin);
pwm.SetColor(255, 0, 0); // Should display red
pwm.SetColor(0, 255, 0); // Should display green
pwm.SetColor(0, 0, 255); // Should display blue

pwm.SetColor(Color.LawnGreen);
pwm.SetColor(Color.OrangeRed);
pwm.SetColor(Color.Teal);

pwm.Transition(Color.FromArgb(0, 255, 0)); // Will fade blue to green
pwm.Transition(Color.FromArgb(255, 0, 0)); // Will fade green to red
```

**Important**: make sure you properly setup the PWM pins especially for ESP32 before creating the `RgbDiode`.