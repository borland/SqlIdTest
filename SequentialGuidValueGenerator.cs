using System;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Threading;

namespace SqlIdTest
{
    public class SequentialGuidValueGenerator
    {
        /// <summary>
        /// Generates a sequential Guid, intended for persistence in an MS SQL `uniqueidentifier` column.
        /// </summary>
        /// <remarks>
        /// If you are generating more than one Guid in the same transaction, prefer the nonstatic `Next()` method,
        /// it will be slightly more efficient and give you better results.
        /// </remarks>
        public static Guid Single() => GenerateInternal(DateTime.UtcNow.Ticks);
        
        /// <summary>
        /// Generates a sequential Guid in string format, such that the strings will sort in ascending order over time.
        /// </summary>
        /// /// <remarks>
        /// If you are generating more than one Guid in the same transaction, prefer the nonstatic `Next()` method,
        /// it will be slightly more efficient and give you better results.
        /// </remarks>
        public static string SingleString() => GenerateStringInternal(DateTime.UtcNow.Ticks);

        long currentTicks = DateTime.UtcNow.Ticks;

        /// <summary>
        /// Generates a sequential Guid, intended for persistence in an MS SQL `uniqueidentifier` column.
        /// </summary>
        /// <remarks>
        /// This method maintains a counter in the SequentialGuidValueGenerator instance, so multiple calls to Next() are guaranteed to be
        /// sequential even in the case of clock skew and don't have to pay the cost of sampling the current DateTime for each one.
        /// </remarks>
        public Guid Next()
        {
            return GenerateInternal(Interlocked.Increment(ref currentTicks));
        }
        
        /// <summary>
        /// Generates a sequential Guid in string format, such that the strings will sort in ascending order over time.
        /// </summary>
        /// <remarks>
        /// This method maintains a counter in the SequentialGuidValueGenerator instance, so multiple calls to Next() are guaranteed to be
        /// sequential even in the case of clock skew and don't have to pay the cost of sampling the current DateTime for each one.
        /// </remarks>
        public string NextString()
        {
            return GenerateStringInternal(Interlocked.Increment(ref currentTicks));
        }
        
        static Guid GenerateInternal(long counter)
        {
            var guid = Guid.NewGuid();

            if (!BitConverter.IsLittleEndian) counter = BinaryPrimitives.ReverseEndianness(counter);
            
            var counterBytes = MemoryMarshal.AsBytes(new ReadOnlySpan<long>(in counter));

            // Guid uses a sequential layout where the first 8 bytes (_a, _b, _c)
            // are subject to byte-swapping on big-endian systems when reading from
            // or writing to a byte array (e.g., via MemoryMarshal or Guid constructors).
            // The remaining 8 bytes (_d through _k) are interpreted as-is,
            // regardless of endianness.
            //
            // Since we only modify the last 8 bytes of the Guid (bytes 8–15),
            // byte order does not affect the result.
            //
            // This allows us to safely use MemoryMarshal.AsBytes to directly access
            // and modify the Guid's underlying bytes without any extra conversions,
            // which also slightly improves performance on big-endian architectures.
            var guidBytes = MemoryMarshal.AsBytes(new Span<Guid>(ref guid));

            guidBytes[08] = counterBytes[1];
            guidBytes[09] = counterBytes[0];
            guidBytes[10] = counterBytes[7];
            guidBytes[11] = counterBytes[6];
            guidBytes[12] = counterBytes[5];
            guidBytes[13] = counterBytes[4];
            guidBytes[14] = counterBytes[3];
            guidBytes[15] = counterBytes[2];

            return guid;
        }
        
        static string GenerateStringInternal(long counter)
        {
            // start with an ordinary guid to generate randomness
            var guid = Guid.NewGuid();
            var guidBytes = MemoryMarshal.AsBytes(new Span<Guid>(ref guid));

            var counterBytes = MemoryMarshal.AsBytes(new ReadOnlySpan<long>(in counter));

            guidBytes[0] = counterBytes[7];
            guidBytes[1] = counterBytes[6];
            guidBytes[2] = counterBytes[5];
            guidBytes[3] = counterBytes[4];
            guidBytes[4] = counterBytes[3];
            guidBytes[5] = counterBytes[2];
            guidBytes[6] = counterBytes[1];
            guidBytes[7] = counterBytes[0];

            // Guid constructor takes care of endianness for us here
            return new Guid(guidBytes, bigEndian: true).ToString();
        }
    }
}