# Plantower PMSA003I particulate-matter sensor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Pmsa003i.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Pmsa003i/)

The PMSA003I measures PM1.0, PM2.5, and PM10 mass concentration and particle counts in six size bins. This binding reads the sensor's 32-byte frame over I2C and validates the frame header, length, and checksum.

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

## Documentation

- [PMSA003 series data manual](https://cdn-shop.adafruit.com/product-files/4632/4505_PMSA003I_series_data_manual_English_V2.6.pdf)

## Wiring

| PMSA003I breakout | ESP32-C3 Super Mini | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC | Notes |
|---|---|---|---|---|
| VIN | Board supply | Board supply | Board supply | Follow the breakout board's supply specification |
| GND | GND | GND | GND | Common ground |
| SDA | GPIO6 | GP4 (pin 6) | PB9 | I2C1 data |
| SCL | GPIO7 | GP5 (pin 7) | PB8 | I2C1 clock |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) | Register control |

The fixed 7-bit I2C address is `0x12`. Configure the ESP32 I2C pin functions before creating `I2cDevice`.

## Usage

```csharp
Configuration.SetPinFunction(6, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(7, DeviceFunction.I2C1_CLOCK);

I2cConnectionSettings settings = new I2cConnectionSettings(1, Pmsa003i.DefaultI2cAddress);
I2cDevice i2cDevice = new I2cDevice(settings);
Pmsa003i sensor = new Pmsa003i(i2cDevice);

PmsReading reading = sensor.Read();
Debug.WriteLine($"PM2.5: {reading.Pm2Point5Atmospheric} ug/m3");
```

Malformed frames throw `InvalidOperationException`. Dispose the sensor to dispose its I2C device, or pass `shouldDispose: false` to retain ownership.