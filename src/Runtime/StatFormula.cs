#nullable enable
using System;
using System.Collections.Generic;

namespace Lumera.Stats;

/// <summary>
/// An ordered set of final input values contributes one flat amount to a target.
/// The evaluator must be deterministic and depend only on the supplied values.
/// </summary>
public sealed class StatFormula<TValue> where TValue : struct
{
    internal StatFormula(StatKey target, ReadOnlySpan<StatKey> inputs, string name, Func<ReadOnlySpan<TValue>, TValue> evaluate)
    {
        Target = target;
        Inputs = Array.AsReadOnly(inputs.ToArray());
        Name = name;
        Evaluate = evaluate;
    }

    public StatKey Target { get; }
    public IReadOnlyList<StatKey> Inputs { get; }
    public string Name { get; }
    public Func<ReadOnlySpan<TValue>, TValue> Evaluate { get; }
}
