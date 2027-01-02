# System.Diagnostics.Stopwatch and DelayHelper

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.System.Diagnostics.Stopwatch.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.System.Diagnostics.Stopwatch/)

This library provides `System.Diagnostics.Stopwatch` for measuring elapsed time and `System.Device.DelayHelper` for short managed-code waits in .NET nanoFramework.

## Usage

Install `nanoFramework.System.Diagnostics.Stopwatch` in your .NET nanoFramework application. Place the imports at the top of your source file and the remaining statements inside `Main` or another method.

```csharp
using System.Device;
using System.Diagnostics;
using System.Threading;

Stopwatch stopwatch = Stopwatch.StartNew();
Thread.Sleep(100); // Replace with the operation to measure.
stopwatch.Stop();

Debug.WriteLine($"Elapsed: {stopwatch.ElapsedMilliseconds} ms");

stopwatch.Restart();
DelayHelper.DelayMilliseconds(2, allowThreadYield: true);
stopwatch.Stop();
Debug.WriteLine($"Short wait: {stopwatch.ElapsedMilliseconds} ms");
```

## Timing limitations

- This implementation uses `Environment.TickCount64`, a millisecond time source. `IsHighResolution` is `false`; `ElapsedTicks` and `GetTimestamp()` express that same resolution in `TimeSpan` ticks, not finer measurements.
- Unlike desktop `Stopwatch`, `Start()` starts a new interval rather than accumulating earlier stopped intervals. Use `Restart()` for an explicit new measurement and `Reset()` to clear it.
- `DelayHelper` accepts milliseconds, microseconds or a `TimeSpan`, but uses busy-wait loops with the same millisecond clock. Microsecond arguments do not guarantee microsecond accuracy; scheduling and managed execution can extend a wait.
- Prefer `Thread.Sleep` for ordinary waits. Do not use these helpers for strict pulse timing or assume `allowThreadYield` guarantees scheduling behavior; use hardware peripherals or native support for timing-critical protocols and verify timing on the target board.
