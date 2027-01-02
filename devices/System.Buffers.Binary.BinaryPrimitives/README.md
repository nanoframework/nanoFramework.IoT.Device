# System.Buffers.Binary.BinaryPrimitives

[![NuGet](https://img.shields.io/nuget/v/nanoFramework.System.Buffers.Binary.BinaryPrimitives.svg?label=NuGet&style=flat&logo=nuget)](https://www.nuget.org/packages/nanoFramework.System.Buffers.Binary.BinaryPrimitives/)

`System.Buffers.Binary.BinaryPrimitives` reads and writes numeric values in byte buffers with an explicit byte order. Use it for sensor registers, binary protocol messages and stored data without relying on the MCU's native endianness.

It supports signed/unsigned 16-, 32- and 64-bit integers, as well as `float` and `double`, in big-endian and little-endian formats.

## Usage

Install `nanoFramework.System.Buffers.Binary.BinaryPrimitives` in your .NET nanoFramework application. Place the imports at the top of your source file and the remaining statements inside `Main` or another method.

```csharp
using System;
using System.Buffers.Binary;
using System.Diagnostics;

byte[] message = new byte[4];
SpanByte buffer = new SpanByte(message);

BinaryPrimitives.WriteUInt16BigEndian(buffer.Slice(0, 2), 0x1234);
BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(2, 2), 0x5678);

ushort first = BinaryPrimitives.ReadUInt16BigEndian(buffer.Slice(0, 2));
ushort second = BinaryPrimitives.ReadUInt16LittleEndian(buffer.Slice(2, 2));

Debug.WriteLine($"First: {first}, second: {second}"); // 4660, 22136
```

The resulting bytes are `0x12, 0x34, 0x78, 0x56`. A slice refers to the original buffer, so writes update `message` without creating another byte array.

## Notes

- The nanoFramework API uses `SpanByte`, not desktop `Span<byte>` or `ReadOnlySpan<byte>`.
- Choose byte order from the device datasheet or protocol specification: big-endian stores the most significant byte first; little-endian stores it last.
- Operations start at the beginning of the supplied span. Use `Slice` for a field at an offset and provide at least 2, 4 or 8 bytes for the corresponding type; a short buffer throws `ArgumentOutOfRangeException`.
