# DHT10/DHT11/DHT12/DHT21/DHT22 - Temperature and Humidity Sensors

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.Iot.Device.Dhtxx.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.Iot.Device.Dhtxx/)

This .NET nanoFramework binding supports DHT10, DHT11, DHT12, DHT21 (AM2301), and DHT22 (AM2302) temperature and humidity sensors. See the [GPIO](https://docs.nanoframework.net/content/getting-started-guides/gpio-explained.html) and [I2C](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) guides for information on configuring your board.

> **Compatibility:** The GPIO single-wire protocol is very sensitive to timing. This binding has not been successfully tested on any STM32 devices and has not been tested on other boards. For ESP32 single-wire sensors, use the dedicated [Dhtxx.Esp32 binding](../Dhtxx.Esp32/README.md), which uses RMT.

## Sensors

|  | DHT10 | DHT11 | DHT12 | DHT21 | DHT22 |
| :------: | :------: | :------: | :------: | :------: | :------: |
| Image | ![dht10](./imgs/dht10.jpg) | ![dht11](./imgs/dht11.jpg) | ![dht12](./imgs/dht12.jpg) | ![dht21](./imgs/dht21.jpg) | ![dht22](./imgs/dht22.jpg) |
| Temperature Range | -40 ~ 80 ℃ | 0 ~ 60 ℃ | -20 ~ 60 ℃ | -40 ~ 80 ℃ | -40 ~ 80 ℃ |
| Humidity Range | 0 ~ 99.9 % | 2 ~ 95 % | 20 ~ 95 % | 0 ~ 99.9 % | 0 ~ 99.9 % |
| Temperature Accuracy | ±0.5 ℃ | ±2 ℃ | ±0.5 ℃ | ±0.5 ℃ | ±0.5 ℃ |
| Humidity Accuracy | ±3 % | ±5 % | ±4 % | ±3 % | ±2 % |
| Protocol | I2C | Single-wire GPIO | I2C, single-wire GPIO | Single-wire GPIO | Single-wire GPIO |

* **DHT10** [datasheet (Chinese)](http://www.aosong.com/userfiles/files/media/DHT10%E8%A7%84%E6%A0%BC%E4%B9%A6.pdf)
* **DHT11** [datasheet](https://cdn.datasheetspdf.com/pdf-down/D/H/T/DHT11-Aosong.pdf)
* **DHT12** [datasheet](https://cdn.datasheetspdf.com/pdf-down/D/H/T/DHT12-Aosong.pdf)
* **DHT21** [datasheet](https://cdn.datasheetspdf.com/pdf-down/A/M/2/AM2301-Aosong.pdf)
* **DHT22** [datasheet](https://cdn-shop.adafruit.com/datasheets/DHT22.pdf)

## Wiring

Consult your board and sensor documentation for the pinout and supply voltage. Ensure the sensor's data and I2C signal levels are compatible with the board's GPIO voltage; do not connect 5 V signals to pins that are not 5 V tolerant.

### Single-wire GPIO

Connect the sensor's data pin to a GPIO pin, ground to the board's ground, and VCC to a suitable supply. Connect a pull-up resistor (typically 10 kΩ) between data and a GPIO-compatible supply voltage; some sensor modules already include one. Pin positions vary between sensors and modules.

### I2C

For DHT10 and DHT12, connect SDA and SCL to the board's I2C data and clock pins, ground to ground, and VCC to a suitable supply. Use appropriate I2C pull-up resistors if they are not already present on the module or board. Select the bus and pins supported by your board and firmware.

Illustrative I2C connections (these do not change the testing status above):

| Sensor connection | ESP32 DevKit (classic ESP32) | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| VCC | Sensor/module's specified supply | Sensor/module's specified supply | Sensor/module's specified supply |
| GND | Board and sensor-supply GND | Board and sensor-supply GND | Board and sensor-supply GND |
| SDA | GPIO21 | GP4 (pin 6) | PB9 |
| SCL | GPIO22 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Keep MCU-side pull-ups at 3.3 V; use a bidirectional level shifter if required. Only ESP32 needs the pin configuration shown below; Pico/STM32 use firmware-assigned pins and buses.

## Usage

Install the `nanoFramework.Iot.Device.Dhtxx` NuGet package in your nanoFramework application.

### Single-wire GPIO

This example uses a DHT11. Replace the GPIO number with a suitable pin on your board, and select the class matching your sensor. DHT12, DHT21, and DHT22 also support the single-wire GPIO protocol in this binding.

```csharp
using System.Diagnostics;
using System.Threading;
using Iot.Device.DHTxx;

int pin = 1; // Replace with your board's GPIO number.
using (Dht11 dht = new Dht11(pin))
{
    while (true)
    {
        var temperature = dht.Temperature;
        bool temperatureReadSuccessful = dht.IsLastReadSuccessful;
        var humidity = dht.Humidity;
        if (temperatureReadSuccessful && dht.IsLastReadSuccessful)
        {
            Debug.WriteLine($"Temperature: {temperature.DegreesCelsius} °C, humidity: {humidity.Percent} %");
        }
        else
        {
            Debug.WriteLine("Error reading DHT sensor");
        }

        Thread.Sleep(2000);
    }
}
```

### I2C

Both DHT10 and DHT12 support I2C. This example uses a DHT12. For a DHT10, use `Dht10` and `Dht10.DefaultI2cAddress` instead, and follow the DHT10 guidance below. Set the bus number for your board.

On ESP32, install the `nanoFramework.Hardware.Esp32` NuGet package and configure the I2C pins before creating the `I2cDevice`. For example, for I2C bus 1:

```csharp
using nanoFramework.Hardware.Esp32;

Configuration.SetPinFunction(Gpio.IO21, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(Gpio.IO22, DeviceFunction.I2C1_CLOCK);
```

On STM32, Raspberry Pi Pico and other non-ESP32 boards, the `nanoFramework.Hardware.Esp32` package and pin configuration are not needed. Omit the ESP32 namespace import and `Configuration.SetPinFunction` calls. Use the I2C SDA/SCL pins and bus number assigned by your board's firmware. See the [I2C guide](https://docs.nanoframework.net/content/getting-started-guides/i2c-explained.html) for details. This setup guidance does not change the binding's testing status stated above.

```csharp
using System.Device.I2c;
using System.Diagnostics;
using System.Threading;
using Iot.Device.DHTxx;

I2cConnectionSettings settings = new I2cConnectionSettings(1, Dht12.DefaultI2cAddress);
I2cDevice device = I2cDevice.Create(settings);
using (Dht12 dht = new Dht12(device))
{
    // Allow time for the first measurement.
    Thread.Sleep(2000);
    while (true)
    {
        var temperature = dht.Temperature;
        bool temperatureReadSuccessful = dht.IsLastReadSuccessful;
        var humidity = dht.Humidity;
        if (temperatureReadSuccessful && dht.IsLastReadSuccessful)
        {
            Debug.WriteLine($"Temperature: {temperature.DegreesCelsius} °C, humidity: {humidity.Percent} %");
        }
        else
        {
            Debug.WriteLine("Error reading DHT sensor");
        }

        Thread.Sleep(2000);
    }
}
```

For DHT10, each property read starts a separate measurement. When adapting the example, wait two seconds between the temperature and humidity reads as well as between loop iterations:

```csharp
var temperature = dht.Temperature;
bool temperatureReadSuccessful = dht.IsLastReadSuccessful;
Thread.Sleep(2000);
var humidity = dht.Humidity;
```

The two values come from separate measurements. For DHT10, `IsLastReadSuccessful` does not confirm that a measurement is complete: the binding sets it to `true` before reading and does not check the sensor's busy bit. Check values for plausibility before using them, but note that a plausible value alone does not guarantee a completed measurement.

## Reading and troubleshooting

* Wait approximately two seconds between readings; consult your sensor's datasheet for its measurement interval. Reading more often does not improve accuracy.
* Check `IsLastReadSuccessful` after each value is read, keeping the DHT10 limitation above in mind. A failed read should not be treated as a valid measurement. Also check that results are within a plausible range, such as 0–100% relative humidity.
* If readings fail or look incorrect, check the wiring, supply voltage, GPIO or I2C pins, pull-ups, and sensor class. Keep wires short and minimize electrical interference.
* The single-wire protocol requires precise timing. Try a Release build if GPIO readings are unreliable, but note the compatibility limitations above.
