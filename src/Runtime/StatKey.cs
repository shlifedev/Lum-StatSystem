#nullable enable
using System;

namespace Lumera.Stats;

/// <summary>
/// An index valid only in its original registry. Persist the stat ID in save data.
/// </summary>
public readonly struct StatKey : IEquatable<StatKey>
{
    internal object Registry { get; }
    public int Index { get; }

    internal StatKey(object registry, int index)
    {
        Registry = registry;
        Index = index;
    }

    public bool Equals(StatKey other) => Registry == other.Registry && Index == other.Index;
    public override bool Equals(object? obj) => obj is StatKey key && Equals(key);
    public override int GetHashCode() => HashCode.Combine(Registry, Index);
    public static bool operator ==(StatKey left, StatKey right) => left.Equals(right);
    public static bool operator !=(StatKey left, StatKey right) => !left.Equals(right);
}
