# DS1302 - Realtime Clock

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Ds1302.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Ds1302/)

The DS1302 serial real-time clock (RTC) is a lowpower, full binary-coded decimal (BCD) clock/calendar.

Learn how to read and control digital pins in the .NET nanoFramework [GPIO guide](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html).

[Documentation](https://www.hobbytronics.co.uk/datasheets/DS1302.pdf)

## Sensor Image

![sensor](sensor.png)

## Wiring

Example for a DS1302 RTC module operated at 3.3 V:

| Module connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VCC | 3.3 V | 3V3(OUT) | 3.3 V |
| GND | GND | GND | GND |
| CLK | GPIO23 | GP10 (pin 14) | PA0 |
| DAT/I/O | GPIO22 | GP11 (pin 15) | PA1 |
| CE/RST | GPIO21 | GP12 (pin 16) | PA4 |

The DS1302 uses a GPIO-driven three-wire protocol, not I2C or a standard SPI bus. DAT is bidirectional. Match the constructor order (clock, data, enable) to this table. The module must provide the required crystal; check its backup-battery/charging circuit before fitting a cell.

## Usage

Connect sensor to the microcontroller.

![connection](Ds1302.png)

```csharp
static void GetTimeFromDs1302()
{
    GpioController controller = new GpioController(PinNumberingScheme.Logical);
    using Ds1302 rtc = new(13, 12, 14, controller);

    if (rtc.IsHalted())
    {
        Console.WriteLine("RTC is halted!");
    }
    else
    {
        rtc.Halt();
        Console.WriteLine("RTC was halted now!");
    }

    var currentTime = new DateTime(2022, 8, 5, 18, 31, 0);
    Console.WriteLine(currentTime.ToString());
    rtc.DateTime = currentTime;

    while (true)
    {
        // read time
        DateTime dt = rtc.DateTime;
        Console.WriteLine(dt.ToString("yyyy/MM/dd HH:mm:ss"));
        Thread.Sleep(5000);
    }
}
```
