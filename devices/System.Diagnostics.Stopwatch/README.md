# System.Diagnostics.Stopwatch and DelayHelper

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.System.Diagnostics.Stopwatch.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.System.Diagnostics.Stopwatch/)

`Stopwatch` implementation for .NET nanoFramework.

Includes as well DelayHelper for precise Milliseconds and Microseconds delays. 

> Note: this may not be precise enough in managed code. Depending on the platform, you may have to adjust the delays and also look at `Thread.SpinWait` function.
