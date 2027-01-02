# System.Numerics

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.System.Numerics.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.System.Numerics/)

This library provides `Vector2`, `Vector3`, `Vector4`, `Quaternion` and `Matrix3x2` for .NET nanoFramework. Use them for vector arithmetic, sensor orientation and two-dimensional transformations without depending on desktop .NET.

## Usage

Install `nanoFramework.System.Numerics` in your .NET nanoFramework application. Place the imports at the top of your source file and the remaining statements inside `Main` or another method.

```csharp
using System.Diagnostics;
using System.Numerics;

Vector3 measurement = new Vector3(3.0, 4.0, 0.0);
double magnitude = measurement.Length();
Vector3 direction = Vector3.Normalize(measurement);
double projection = Vector3.Dot(measurement, Vector3.UnitX);

Debug.WriteLine($"Magnitude: {magnitude}"); // 5
Debug.WriteLine($"Direction: {direction.X}, {direction.Y}, {direction.Z}");
Debug.WriteLine($"X-axis projection: {projection}"); // 3
```

The normalized direction is approximately `(0.6, 0.8, 0.0)`. For sensor data, keep the same physical units for all components.

## Compatibility notes

- Components use `double`, not the `float` components used by desktop `System.Numerics`.
- Do not normalize a zero-length vector; check `LengthSquared()` first when measurements can be zero.
- `Matrix4x4` and `Plane` are not included in the built library, even though their source files are present in this folder.
- This is a managed compatibility library, not a guarantee of desktop SIMD acceleration or complete desktop API coverage.
