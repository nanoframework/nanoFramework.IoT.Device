# Servo Motor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.ServoMotor.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.ServoMotor/)

This is a generic binding to control many servo motors using a hardware or software `PwmChannel`.  Servo motors are usually based on a signal frequency of 50Hz.  They also require a minimum/maximum pulse width to determine the position.  The pulse width is generally between 1 and 2 milliseconds, where 1ms is approximately 0 degrees, 1.5ms is the rest position, and 2ms is 180 degrees.  This information can be found in each servo motor's datasheet.  

Learn how to control pulse frequency and duty cycle in the .NET nanoFramework [PWM guide](https://docs.nanoframework.net/content/getting-started-guides/pwm-explained.html).

One thing to be aware of is the wiring as the servo motor connector is usually a 3-pin connector.  The pinout is shown below where colors can vary.

| Pin Number | Signal         | Color                     |
|------------|----------------|---------------------------|
| 1          | Ground         | Black or Brown            |
| 2          | Power Supply   | Brown or Red              |
| 3          | Control Signal | Orange or White or Yellow |

## Documentation

- [Wikipedia Servo Motor](https://en.wikipedia.org/wiki/Servomotor)
- [Hobby Servo Tutorial](https://learn.sparkfun.com/tutorials/hobby-servo-tutorial/all)
- [How Servo Motors Work & How To Control Servos Using Arduino](https://howtomechatronics.com/how-it-works/how-servo-motors-work-how-to-control-servos-using-arduino/)
- [Arduino Servo Library](https://www.arduino.cc/en/Reference/Servo)

There are many servo motor sizes available that offer both standard and continuous rotation.  Below are a few links where to purchase servo motors.

- [Adafruit Servo Motor Accessories](https://www.adafruit.com/?q=servo)  
- [Sparkfun Servo Motor Accessories](https://www.sparkfun.com/categories/245)  

## Board

![image](./ServoMotor.png)

## Wiring

Example for a hobby servo accepting a 3.3 V PWM signal:

| Servo connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32F429I-DISCOVERY |
|---|---|---|---|
| Signal | GPIO21 (PWM1 in the ESP32 example) | GP16 (pin 21, PWM slice 0 A) | PB6 (TIM4 CH1) |
| Supply | Separate supply rated for the servo | Separate supply rated for the servo | Separate supply rated for the servo |
| Ground | Servo supply GND and board GND | Servo supply GND and board GND | Servo supply GND and board GND |

Use the servo's specified supply voltage and size it for stall current; do not power the servo from GPIOs or assume the board's 3.3 V output is sufficient. If the servo needs higher-voltage control logic, use an appropriate signal driver. Select the PWM pin/timer/channel supported by your firmware and typically 50 Hz, unless the servo specifies otherwise. Pico/STM32 do not need ESP32-specific imports/configuration.

## Usage

The `ServoMotor` binding offers an easy way to begin controlling a servo motor.  The quickest approach is to provide the `ServoMotor` object a `PwmChannel` using the default values for other optional arguments.

Position writes do not wait for the servo to move. These examples wait two seconds after each write before changing position or stopping the signal; adjust the delay for your servo's speed and load.

```csharp
using System.Threading;

// Example of hardware PWM using chip 0 and channel 0 on a dev board.
ServoMotor servoMotor = new ServoMotor(PwmChannel.Create(0, 0, 50));
servoMotor.Start();  // Enable control signal.

// Move position.  Pulse width argument is in microseconds.
servoMotor.WritePulseWidth(1000); // 1ms; Approximately 0 degrees.
Thread.Sleep(2000);
servoMotor.WritePulseWidth(1500); // 1.5ms; Approximately 90 degrees.
Thread.Sleep(2000);
servoMotor.WritePulseWidth(2000); // 2ms; Approximately 180 degrees.
Thread.Sleep(2000);

servoMotor.Stop(); // Disable control signal.
```

The position of servo motor can also be adjusted by the angle.  The `ServoMotor` constructor's optional arguments must be set according to device's specs.  NOTE: These are usually an approximation, so you may need to manually tweak to determine exact values.

For example, the [Hitec HS-300BB](https://servodatabase.com/servo/hitec/hs-300bb) servo has the following specifications:

- MaximumAngle = 180
- MinimumPulseWidthMicroseconds = 900
- MaximumPulseWidthMicroseconds = 2100
- Frequency 50Hz; Period 20000uS

On ESP32, use `nanoFramework.Hardware.Esp32` for the pin configuration below. On STM32, Raspberry Pi Pico and other non-ESP32 boards, this package and pin configuration are not needed: omit the ESP32 namespace import and `Configuration.SetPinFunction` call. Use the PWM pin and associated PWM timer/channel supported by your board's firmware instead of assuming GPIO21 and PWM1 apply.

```csharp
using System.Threading;

// When using an ESP32, you have to setup the pin function then create the PWM channel
Configuration.SetPinFunction(21, DeviceFunction.PWM1);

using PwmChannel pwmChannel = PwmChannel.CreateFromPin(21, 50);
ServoMotor servoMotor = new ServoMotor(
    pwmChannel,
    180,
    900,
    2100);

servoMotor.Start();  // Enable control signal.

// Move position.
servoMotor.WriteAngle(0); // ~0.9ms; Approximately 0 degrees.
Thread.Sleep(2000);
servoMotor.WriteAngle(90); // ~1.5ms; Approximately 90 degrees.
Thread.Sleep(2000);
servoMotor.WriteAngle(180); // ~2.1ms; Approximately 180 degrees.
Thread.Sleep(2000);

servoMotor.Stop(); // Disable control signal.
```

## Calibration

Calibration or finding minimum and maximum pulse width and angle range `WritePulseWidth` method should be used.
To make it easier to write applications which allow calibration method `Calibrate` can be used to change calibration parameters.
