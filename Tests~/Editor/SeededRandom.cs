using System;

namespace HtmlUi.Tests;

/// <summary>Deterministic seeded randomness for fuzz tests (xorshift32). Never for security use.</summary>
internal sealed class SeededRandom
{
    private uint _state;

    /// <summary>Creates a generator from a fixed seed; the same seed always yields the same sequence.</summary>
    public SeededRandom(int seed)
    {
        uint s = unchecked((uint)seed);
        _state = s == 0 ? 0x9E3779B9u : s;
    }

    private uint NextUInt()
    {
        uint x = _state;
        x ^= x << 13;
        x ^= x >> 17;
        x ^= x << 5;
        _state = x;
        return x;
    }

    /// <summary>Non-negative random integer less than <paramref name="maxValue"/>.</summary>
    public int Next(int maxValue)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxValue);
        return maxValue == 0 ? 0 : (int)(NextUInt() % (uint)maxValue);
    }

    /// <summary>Random integer in [<paramref name="minValue"/>, <paramref name="maxValue"/>).</summary>
    public int Next(int minValue, int maxValue)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minValue, maxValue);
        long range = (long)maxValue - minValue;
        return range == 0 ? minValue : minValue + (int)(NextUInt() % (uint)range);
    }

    /// <summary>Random double in [0, 1).</summary>
    public double NextDouble() => NextUInt() * (1.0 / 4294967296.0);

    /// <summary>Fills <paramref name="buffer"/> with random bytes.</summary>
    public void NextBytes(byte[] buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        for (int i = 0; i < buffer.Length; i++) buffer[i] = (byte)(NextUInt() >> 24);
    }
}
