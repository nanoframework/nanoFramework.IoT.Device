# DS1307 - Realtime Clock
The DS1307 serial real-time clock (RTC) is a lowpower, full binary-coded decimal (BCD) clock/calendar plus 56 bytes of NV SRAM. Address and data are transferred serially through an I2C, bidirectional bus.

## Sensor Image

![sensor](./sensor.jpg)

## Wiring

Example for a **5 V DS1307 module**, with a bidirectional I2C level shifter:

On ESP32, configure GPIO21 as `I2C1_DATA` and GPIO22 as `I2C1_CLOCK` with `nanoFramework.Hardware.Esp32.Configuration.SetPinFunction` before creating the I2C device on bus 1.

| Connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Module VCC and shifter HV | Regulated 5 V supply | Regulated 5 V supply | Regulated 5 V supply |
| Shifter LV | 3.3 V | 3V3(OUT) | 3.3 V |
| Common GND | Board, module, shifter and supply GND | Board, module, shifter and supply GND | Board, module, shifter and supply GND |
| SDA via shifter | GPIO21 | GP4 (pin 6) | PB9 |
| SCL via shifter | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 | 1 |

Use pull-ups to 3.3 V on the LV side and 5 V on the HV side. Do not connect a module's 5 V pull-ups directly to these GPIOs. The module must include the required crystal; use a backup battery compatible with its charging circuit (never charge a non-rechargeable cell). On Pico and STM32, omit ESP32-specific imports/configuration and use the firmware's I2C pins/bus.

## Usage

**Important**: make sure you properly setup the I2C pins especially for ESP32 before creating the `I2cDevice`, make sure you install the `nanoFramework.Hardware.ESP32 nuget`:

```csharp
//////////////////////////////////////////////////////////////////////
// when connecting to an ESP32 device, need to configure the I2C GPIOs
// used for the bus
Configuration.SetPinFunction(21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(22, DeviceFunction.I2C1_CLOCK);
```

For other devices like STM32, please make sure you're using the preset pins for the I2C bus you want to use.

```csharp
I2cConnectionSettings settings = new I2cConnectionSettings(1, Ds1307.DefaultI2cAddress);
I2cDevice device = I2cDevice.Create(settings);

using (Ds1307 rtc = new Ds1307(device))
{
    // set Ds1307 time
    rtc.DateTime = DateTime.Now;
    // read time
    DateTime dt = rtc.DateTime;
}
```
