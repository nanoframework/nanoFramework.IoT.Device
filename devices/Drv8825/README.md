# 4-Wire stepper motor & Drv8825 driver board

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Drv8825.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Drv8825/)

A stepper motor is an electromechanical device which converts electrical pulses into discrete mechanical movements.
The shaft or spindle of a stepper motor rotates in discrete step increments when electrical command pulses
are applied to it in the proper sequence. The motors rotation has several direct relationships to these applied
input pulses. The sequence of the applied pulses is directly related to the direction of motor shafts rotation.
The speed of the motor shafts rotation is directly related to the frequency of the input pulses and the length
of rotation is directly related to the number of input pulses applied. One of the most significant advantages of
a stepper motor is its ability to be accurately controlled in an open loop system. Open loop control means
no feedback information about position is needed. This type of control eliminates the need for
expensive sensing and feedback devices such as optical encoders. Your position is known simply by 
keeping track of the input step pulses.

Learn how to read and control digital pins in the .NET nanoFramework [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

You can find the [DRV8825 chip](https://www.ti.com/lit/ds/symlink/drv8825.pdf) or
[DRV8825 module](https://www.tme.eu/Document/1dd18faf1196df48619105e397146fdf/POLOLU-2133.pdf) datasheet here.

## Connections

VMOT - connect to a suitable 8.2-45 V motor supply, within the carrier's rating.

GND - connect to GND.

1A, 1B, 2A, 2B - connect to the 4 coils of motor.

DIR - connect to microcontroller output pin to control direction of stepping. Internal pulldown.

STEP - connect to microcontroller output pin to be able to perform the steps. Internal pulldown.

RST � connect to microcontroller output pin or to 3.3-5V, active-low, reinitializes the indexer logic
and disables H-bridge outputs. Internal pulldown.

SLP - can be joined with RST, connect it to microcontroller output pin or to 3.3-5V.
Logic high to enable driver, logic low to enter low-power sleep mode. Internal pulldown.

FAULT � can be connected to microcontroller input pin with pullup.
Logic low when driver in fault condition(overtemp, overcurrent). Not necessary connection.

M0, M1, M2 � can be connected to microcontroller output pins to use microsteps,
it takes smoother movement of motor, but it not necessary connections.

![circuit](./Drv8825_circuit_bb.jpeg)

### Advices

If you have DRV8825 module (not only chip), it is pin-compatible A4988 carrier.
It means for example that you can connect logic power supply to FAULT pin.
It will work for DRV8825 module (not just the chip!), but it is useless. If possible, try to avoid it.

If you have long wires (more that few centimeters), it is recommended using a minimum
47uF electrolytic capacitor as close as possible to the VMOT and GND.

Use a heat sink. The chip can get very hot before the temperature limiter kicks in.

## Wiring

Example full-step wiring:

| Driver connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| STEP | GPIO26 | GP10 (pin 14) | PA0 |
| DIR | GPIO25 | GP11 (pin 15) | PA1 |
| SLEEP | GPIO27 | GP12 (pin 16) | PA4 |
| RESET | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | Board and motor-supply GND | Board and motor-supply GND | Board and motor-supply GND |
| VMOT | Separate rated motor supply | Separate rated motor supply | Separate rated motor supply |

Connect motor winding pairs to A1/A2 and B1/B2, hold ENABLE low, and M0-M2 low for full steps. Set the current limit and fit the carrier's recommended bulk capacitor near VMOT/GND. A DRV8825 carrier does not use the A4988 VDD pin arrangement; follow its own pinout. Never hot-plug the motor. Update constructor pins for your board.

## Usage

```csharp
const byte stepPin = 26;
const byte dirPin = 25;
const byte sleepPin = 27;
const ushort fullStepsPerRotation = 200;
const int fullRotationDegree = 360;
const int sleepDelayInMilliseconds = 100;
const int delayPerRotationsInMilliseconds = 5000;

using (var motor = new Drv8825(stepPin, dirPin, sleepPin, fullStepsPerRotation))
{
    var direction = true;
    motor.WakeUp();
    for(var i = 1; i <= 10; i++)
    {
        var rotationDegree = (direction ? 1 : -1) * (fullRotationDegree * i);
        motor.Rotate(UnitsNet.Angle.FromDegrees(rotationDegree));
        direction = !direction;
        Thread.Sleep(delayPerRotationsInMilliseconds);
    }
    motor.Sleep(sleepDelayInMilliseconds);
}
```

So, you can rotate the motor not only with angle, but with steps too:

```csharp
var steps = 100;
motor.Rotate(steps, Direction.Clockwise);
```

Also you can use microsteps. To do this you need to connect M0, M1 and M2 pins to microcontroller
and pass it to constructor:

```csharp
const byte stepPin = 26;
const byte dirPin = 25;
const byte sleepPin = 27;
const byte m0Pin = 10;
const byte m1Pin = 11;
const byte m2Pin = 12;
const ushort fullStepsPerRotation = 200;
using (var motor = new Drv8825(stepPin, dirPin, sleepPin, fullStepsPerRotation, m0Pin: m0Pin, m1Pin: m1Pin, m2Pin: m2Pin))
{
    var direction = true;
    var steps = 3200;
    motor.WakeUp();
    motor.Rotate(steps, Direction.Clockwise, StepSize.ThirtyTwoStep);
    motor.Sleep(sleepDelayInMilliseconds);
}
```