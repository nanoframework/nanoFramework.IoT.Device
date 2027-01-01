# ENS160 air quality sensor

The ENS160 estimates indoor air quality, TVOC and equivalent CO2 over I2C. eCO2 is derived from gas sensor readings: it is **not** a direct CO2 measurement and must not be used as a safety monitor. See the [ENS160 datasheet](https://www.sciosense.com/wp-content/uploads/2023/12/ENS160-Datasheet.pdf).

## Wiring

Example for a breakout with MCU-safe 3.3 V I2C logic:

| Module connection | ESP32-S3 DevKitC-1 | Raspberry Pi Pico (RP2040) | STM32 NUCLEO-F091RC |
|---|---|---|---|
| Supply | Module's specified supply | Module's specified supply | Module's specified supply |
| GND | Board and module-supply GND | Board and module-supply GND | Board and module-supply GND |
| SDA | GPIO8 | GP4 (pin 6) | PB9 |
| SCL | GPIO9 | GP5 (pin 7) | PB8 |
| nanoFramework I2C bus | 1 | 1 (I2C0) | 1 (I2C1) |

On Pico/STM32, omit ESP32-specific imports and pin-function calls; use the selected column's bus and pins.

The sample configures I2C bus 1 with SDA on GPIO8 and SCL on GPIO9. Adjust these pins for your board, checking any boot-strap or other pin restrictions. Connect the module's GND to GND and supply it according to its board specifications. Verify the module's supply voltage and I2C logic voltages are compatible with the microcontroller; do not assume every breakout includes a regulator or level shifting. The ENS160 address is `0x52` with its address pin low or `0x53` with it high; check the board wiring. The AHT21 uses `0x38` on the same bus.

ENS160 requires CS high from power-on for I2C; its datasheet specifies connecting CS to VDDIO. Some breakout boards provide this connection onboard. Verify the breakout's circuit and provide the required high level from power-on. If CS has gone low, fully power-cycle the sensor after correcting the wiring.

## Usage

The [sample](./samples/Program.cs) reads an AHT21 and supplies temperature and humidity to the ENS160 for gas measurement compensation. The AHT21 can be replaced by any other sensor that measures both temperature and relative humidity; pass its readings to `SetEnvironmentalData`. The sample references the [AHTxx binding](../Ahtxx/README.md); restore that solution as well when building from source. It uses `Ens160.DefaultI2cAddress` (`0x52`); change this to `Ens160.SecondaryI2cAddress` (`0x53`) if the address pin is high. Initialization fails if the part ID is incorrect or an I2C transfer fails.

The binding starts the ENS160 in standard mode. `TryReadMeasurement` returns false until new data is available, and exposes the sensor's validity state along with an `AirQualityIndex` (UBA scale) and UnitsNet `VolumeConcentration` values for TVOC and eCO2. Use `TotalVolatileOrganicCompounds.PartsPerBillion` and `EquivalentCarbonDioxide.PartsPerMillion` for the sensor's native units. Compensation settings are used in subsequent measurements. The AHT21 sample interval is two seconds to limit self-heating.

## Startup and measurement validity

Check the measurement's `Validity` before interpreting its gas readings:

- `InitialStartUp`: a new sensor is in its initial startup period, typically the first hour of operation. Readings are provisional.
- `WarmUp`: after power-on, allow approximately three minutes for warm-up.
- `Normal`: the sensor reports normal operation. This does not guarantee that readings are accurate.
- `Invalid`: output is invalid, and the AQI may contain an undefined numeric value.

The datasheet recommends an initial 24 hours of continuous operation to save the startup status; if power is interrupted earlier, the sensor resumes initial startup after power is restored. Sensor characteristics change most during the first 48 hours, so allow additional time for readings to stabilize. See the datasheet for details.
