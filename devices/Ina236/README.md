# INA236 - Bidirectional Current/Power Monitor

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Ina236.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Ina236/)

The INA236 is a current-shunt and power monitor with an I2C-compatible interface. It measures shunt voltage, bus voltage, current, and power, with programmable conversion times and averaging.

Learn how to wire and communicate with this device in the .NET nanoFramework [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html).

## Documentation

- [INA236 datasheet](https://www.ti.com/lit/ds/symlink/ina236.pdf)
- [Upstream .NET IoT binding](https://github.com/dotnet/iot/tree/main/src/devices/Ina236)

## Wiring

Example for an INA236 breakout:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Device connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Logic supply VS | 3.3 V | 3V3(OUT) | 3.3 V |
| GND (also measured-circuit ground) | GND | GND | GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 | 1 |

Connect IN+ and IN- across a correctly rated shunt in the measured circuit, in the polarity specified by the module. Connect the measured circuit's reference ground to the sensor and MCU GND, including when the load uses a separate supply; this provides the bus-voltage reference. Its bus voltage is not the logic supply and must not enter an MCU GPIO. Observe the shunt, current and common-mode limits; configure the address strap and use 3.3 V I2C pull-ups. On Pico and STM32, omit ESP32-specific imports and pin configuration; use the firmware's associated I2C pins and bus.

## Usage

The sample uses I2C bus 1 and the default address `0x40`. On ESP32, configure the I2C pins before creating the device.

```csharp
Configuration.SetPinFunction(Gpio.IO21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(Gpio.IO22, DeviceFunction.I2C1_CLOCK);

I2cConnectionSettings settings = new I2cConnectionSettings(1, Ina236.DefaultI2cAddress);
I2cDevice i2cDevice = new I2cDevice(settings);

using (Ina236 device = new Ina236(
    i2cDevice,
    ElectricResistance.FromMilliohms(8),
    ElectricCurrent.FromAmperes(10)))
{
    while (true)
    {
        Debug.WriteLine($"Bus: {device.ReadBusVoltage().Volts} V");
        Debug.WriteLine($"Shunt: {device.ReadShuntVoltage().Millivolts} mV");
        Debug.WriteLine($"Current: {device.ReadCurrent().Amperes} A");
        Debug.WriteLine($"Power: {device.ReadPower().Watts} W");
        Thread.Sleep(1000);
    }
}
```

Known breakout boards commonly use an 8 milliohm shunt and are designed for currents up to 10 A. Verify the shunt value and current rating for your board. At 10 A, an 8 milliohm shunt dissipates 0.8 W.

The INA236A supports addresses `0x40` through `0x43`; the INA236B supports `0x48` through `0x4B`. The address depends on the device variant and ADDR pin connection.
