# SGP41 VOC and NOx sensor

The [Sensirion SGP41](https://sensirion.com/products/catalog/SGP41) is an I2C gas sensor at fixed address `0x59`. This binding reads the **raw VOC and NOx signals in ticks**. They are not ppb, an AQI, eCO2, or Sensirion's VOC/NOx indices; deriving indices requires Sensirion's separate gas-index algorithm.

See [GasIndexAlgorithm.md](GasIndexAlgorithm.md) for a step-by-step explanation of the reference algorithm.

The gas-index implementation is based on Sensirion's algorithm; see [LICENSE.Sensirion.txt](LICENSE.Sensirion.txt) for its BSD-3-Clause notice.

Use `GasIndexAlgorithm` to derive separate VOC and NOx indices from the raw readings:

```csharp
GasIndexAlgorithm voc = new GasIndexAlgorithm(GasIndexAlgorithmType.Voc);
GasIndexAlgorithm nox = new GasIndexAlgorithm(GasIndexAlgorithmType.Nox);

sensor.MeasureRaw(out ushort vocRaw, out ushort noxRaw);
int vocIndex = voc.Process(vocRaw);
int noxIndex = nox.Process(noxRaw);
```

## Wiring

Example for a regulated 3.3 V-compatible SGP41 breakout, not a bare chip:

| Breakout connection | ESP32-S3 DevKitC-1 | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Supply | Rated 3.3 V supply | Rated 3.3 V supply | Rated 3.3 V supply |
| GND | Board and supply GND | Board and supply GND | Board and supply GND |
| SDA | GPIO8 | GP4 (pin 6) | PB9 |
| SCL | GPIO9 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

Connect the breakout's GND to ESP32 GND, its regulated 3.3 V supply to ESP32 3V3, SDA to GPIO 8, and SCL to GPIO 9. The sample uses the same pins as the shared ESP32 configuration; change them in `samples\Program.cs` if your board uses different pins. Confirm that GPIO 8/9 are available on your ESP32 variant and that the module's supply and I2C voltage are 3.3 V compatible. Breakouts normally have I2C pull-ups: verify this for your module. Do not connect a bare SGP41 directly to 3.3 V; consult the datasheet for its supply requirements.

**Important**: On ESP32, install the `nanoFramework.Hardware.Esp32` NuGet package and configure the I2C pins before creating the `I2cDevice`. For the wiring above, configure I2C bus 1 as follows:

```csharp
using nanoFramework.Hardware.Esp32;

Configuration.SetPinFunction(8, DeviceFunction.I2C1_DATA);
Configuration.SetPinFunction(9, DeviceFunction.I2C1_CLOCK);
```

Choose pins supported by your board. On Pico/STM32, omit the ESP32 hardware package/import and pin-function calls; use the firmware-assigned pins and bus from the table.

Open `Sgp41.sln`, select the sample as startup project, deploy it to an ESP32 running nanoFramework, and watch the debug output. The sample conditions the sensor for approximately ten seconds and then reads once per second. Conditioning ends by starting measurement mode so the heater is not left in conditioning mode. After power-up or `TurnHeaterOff`, condition again before measuring. Do not extend conditioning beyond ten seconds.

Conditioning always uses the sensor's default 50% RH and 25 C inputs. `Condition()` also uses those defaults for its final measurement, as does `MeasureRaw()` without arguments. For better measurement accuracy, pass UnitsNet humidity and temperature values from a separate sensor, for example the AHT21:

```csharp
aht.GetMeasurements(out Temperature temperature, out RelativeHumidity humidity);
sensor.MeasureRaw(humidity, temperature, out ushort voc, out ushort nox);
```

The `Condition(humidity, temperature)` overload applies the supplied values to the measurement immediately following conditioning, not to the conditioning commands. Valid inputs are 0–100% RH and -45–130 C. Update measurement compensation as the environment changes. The device does not measure temperature or humidity itself. Initial readings require stabilization and vary with the environment; consult the datasheet for operating conditions and interpretation.

The binding owns and disposes its `I2cDevice`. `TurnHeaterOff()` explicitly stops measurements and reduces heater power; disposing only releases the I2C device.

## Sensor identification and self-test

Read the 48-bit serial number while the sensor is idle, such as before conditioning:

```csharp
ulong serialNumber = sensor.GetSerialNumber();
sensor.RunSelfTest(out bool vocPassed, out bool noxPassed);
```

If the sensor is measuring, call `TurnHeaterOff()` before reading the serial number and condition it again before the next measurement. The self-test can run in idle or measurement mode, but is not recommended during conditioning. It reports each pixel separately; an I2C or CRC error throws an exception. See the [SGP41 datasheet](https://sensirion.com/media/documents/5FE8673C/61E96F50/Sensirion_Gas_Sensors_Datasheet_SGP41.pdf), sections 3.4, 3.5 and 4.7. And [Gas Index Algorithm](https://github.com/Sensirion/gas-index-algorithm).
