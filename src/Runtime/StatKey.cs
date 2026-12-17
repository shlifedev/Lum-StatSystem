#nullable enable
using System;

namespace Lumera.Stats;

/// <summary>
/// 등록한 레지스트리 안에서만 유효한 배열 인덱스다. 외부 저장에는 정의의 ID를 사용한다.
/// </summary>
public readonly struct StatKey : IEquatable<StatKey>
{
    internal StatRegistry Registry { get; }
    public int Index { get; }

    internal StatKey(StatRegistry registry, int index)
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
