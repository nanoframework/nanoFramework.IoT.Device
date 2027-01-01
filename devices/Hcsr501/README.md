# HC-SR501 - PIR Motion Sensor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Hcsr501.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Hcsr501/)

HC-SR501 is used to detect motion based on the infrared heat in the surrounding area.

Learn how to read and control digital pins in the .NET nanoFramework [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

## Documentation

- In [Chinese](http://wenku.baidu.com/view/26ef5a9c49649b6648d747b2.html)
- In [English](https://cdn.datasheetspdf.com/pdf-down/H/C/-/HC-SR501-1-ETC.pdf)

![sensor](./sensor.jpg)

## Wiring

Example for an HC-SR501 module with its usual 3.3 V digital output:

| Connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VCC | Regulated 5 V supply | Regulated 5 V supply | Regulated 5 V supply |
| GND | Supply and board GND | Supply and board GND | Supply and board GND |
| OUT | GPIO17 | GP14 (pin 19) | PA6 |
| Optional LED anode, through 220-ohm resistor | GPIO27 | GP15 (pin 20) | PA7 |
| LED cathode | GND | GND | GND |

Check the module pin order and output voltage, especially for clones; translate outputs above the GPIO limit. Allow the PIR to stabilize after power-up. The sample below uses the ESP32 column; update both GPIOs for Pico/STM32. The retained circuit image may use different GPIO numbers.

## Usage

```sharp
using(Hcsr501 sensor = new Hcsr501(hcsr501Pin, PinNumberingScheme.Logical))
{
    // detect motion
    bool isDetected = sensor.IsMotionDetected;
}
```

From the [HC-SR501 sample](https://github.com/dotnet/iot/tree/main/src/devices/Hcsr501/samples), we can do comething more complete:

```sharp
GpioController ledController = new GpioController();
ledController.OpenPin(27, PinMode.Output);

using (Iot.Device.Hcsr501.Hcsr501 sensor =
    new Iot.Device.Hcsr501.Hcsr501(17))
{
    while (true)
    {
        // adjusting the detection distance and time by rotating the potentiometer on the sensor
        if (sensor.IsMotionDetected)
        {
            // turn the led on when the sensor detected infrared heat
            ledController.Write(27, PinValue.High);
            Debug.WriteLine("Detected! Turn the LED on.");
        }
        else
        {
            // turn the led off when the sensor undetected infrared heat
            ledController.Write(27, PinValue.Low);
            Debug.WriteLine("Undetected! Turn the LED off.");
        }

        Thread.Sleep(1000);
    }
}
```

### Hardware Required

- PIR Motion Sensor - HC-SR501
- LED
- 220 Ω resistor
- Male/Female Jumper Wires

### Circuit

![circuit](./circuit_bb.png)

### HC-SR501

![settings](./Hcsr501Setting.png)

- VCC - 5V
- GND - GND
- OUT - GPIO 17 in the example above

### LED

- VCC & 220 Ω resistor - GPIO 27
- GND - GND

### Result

![result ](./RunningResult.gif)
