# 28BYJ-48 Stepper Motor 5V 4-Phase 5-Wire & ULN2003 Driver Board

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Uln2003.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Uln2003/)

A stepper motor is an electromechanical device which converts electrical pulses into discrete mechanical movements. The shaft or spindle of a stepper motor rotates in discrete step increments when electrical command pulses are applied to it in the proper sequence. The motors rotation has several direct relationships to these applied input pulses. The sequence of the applied pulses is directly related to the direction of motor shafts rotation. The speed of the motor shafts rotation is directly related to the frequency of the input pulses and the length of rotation is directly related to the number of input pulses applied.One of the most significant advantages of a stepper motor is its ability to be accurately controlled in an open loop system. Open loop control means no feedback information about position is needed. This type of control eliminates the need for expensive sensing and feedback devices such as optical encoders. Your position is known simply by keeping track of the input step pulses.

Learn how to read and control digital pins in the .NET nanoFramework [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

The 28BYJ-48 is a small stepper motor suitable for a large range of applications. More information [here](https://components101.com/motors/28byj-48-stepper-motor)

**[Stepper Motor 28BYJ-48]**: <http://www.geeetech.com/Documents/Stepper%20motor%20datasheet.pdf>

**[ULN2003]**: <http://www.geeetech.com/Documents/ULN2003%20datasheet.pdf>

## Board

![ESP32 connected to a ULN2003 driver board and 28BYJ-48 stepper motor; the pictured 9 V supply is unsuitable for the 5 V motor](./Uln2003.png)

The illustration shows an ESP32 controlling a 28BYJ-48 stepper motor through a ULN2003 driver board. Four GPIO connections control the motor coils through the driver, while a separate supply powers the motor. The ESP32, driver board and motor supply share a common ground.

**Do not use the 9 V battery shown in this illustration with the 5 V motor.** Use a regulated 5 V supply rated for the motor current instead. Follow the corrected wiring diagram and GPIO assignments below, which match the code example:

![ULN2003 driver connected to an ESP32 and 5 V motor supply](./esp32-uln2003-wiring.svg)

| Driver board | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| IN1 (blue coil) | GPIO4 | GP10 (pin 14) | PA0 |
| IN2 (pink coil) | GPIO18 | GP11 (pin 15) | PA1 |
| IN3 (yellow coil) | GPIO27 | GP12 (pin 16) | PA4 |
| IN4 (orange coil) | GPIO22 | GP13 (pin 17) | PA5 |
| Motor supply + | Regulated 5 V supply | Regulated 5 V supply | Regulated 5 V supply |
| Motor supply - | Supply and board GND | Supply and board GND | Supply and board GND |

Connect the motor to the driver board's motor connector. Use a supply rated for the motor current; do not power the 5 V motor from 9 V or from a GPIO pin. Verify the input-to-coil order for your driver board. Update the four constructor pins for Pico/STM32.

The example avoids GPIO16 and GPIO17, which can be reserved for PSRAM on ESP32 module variants. Check your board's pinout and choose available output-capable pins; see [Espressif's GPIO restrictions](https://docs.espressif.com/projects/esp-idf/en/stable/esp32/api-reference/peripherals/gpio.html).

## Usage

```csharp
// Pinout for MCU please adapt depending on your MCU
// Choose available output-capable GPIO pins on your board.
const int bluePin = 4;
const int pinkPin = 18;
const int yellowPin = 27;
const int orangePin = 22;

using (Uln2003 motor = new Uln2003(bluePin, pinkPin, yellowPin, orangePin))
{
  while (true)
  {
    // Set the motor speed to 15 revolutions per minute.
    motor.RPM = 15;
    // Set the motor mode.  
    motor.Mode = StepperMode.HalfStep;
    // The motor rotate 2048 steps clockwise (180 degrees for HalfStep mode).
    motor.Step(2048);

    motor.Mode = StepperMode.FullStepDualPhase;
    motor.RPM = 8;
    // The motor rotate 2048 steps counterclockwise (360 degrees for FullStepDualPhase mode).
    motor.Step(-2048);

    motor.Mode = StepperMode.HalfStep;
    motor.RPM = 1;
    motor.Step(4096);
  }
}
```
