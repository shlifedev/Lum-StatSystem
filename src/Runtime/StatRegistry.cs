#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Lumera.Stats;

/// <summary>
/// 능력치 정의(<c>StatDef</c>)와 능력치 간 연동 규칙(<c>StatScalingRule</c>)을 등록하고 동결한다.
/// <c>Freeze</c> 전에는 등록만 가능하며, 동결 시 계산·표시 순서를 고정한 뒤 <c>StatCollection</c> 생성을 허용한다.
/// </summary>
public sealed class StatRegistry
{
    // 등록 순서의 인덱스가 StatKey.Index가 된다.
    private readonly List<StatDef> _defs = new();
    // 문자열 ID로 등록된 StatKey를 찾는다.
    private readonly Dictionary<string, StatKey> _keyById = new(StringComparer.Ordinal);
    // "원본 능력치 Per당 대상 능력치 Amount 적용" 연동 규칙의 원본 목록이다.
    private readonly List<StatScalingRule> _scalings = new();

    // Freeze 시 선행 능력치가 먼저 계산되도록 줄 세운 평가 순서(인덱스 배열)다.
    private int[] _evalOrder = [];
    // Freeze 시 대상 능력치 인덱스별로 자신에게 영향을 주는 연동 규칙만 묶어둔 배열이다.
    private StatScalingRule[][] _scalingsByTarget = [];
    // Freeze 시 화면 표시용 Order → Id 순으로 정렬한 키 배열이다.
    private IReadOnlyList<StatKey> _orderedKeys = [];

    /// <summary>
    /// 등록이 끝나고 불변 상태로 잠겼는지 나타낸다. 동결 전에는 <c>StatCollection</c>를 만들 수 없다.
    /// </summary>
    public bool IsFrozen { get; private set; }

    /// <summary>
    /// 등록된 전체 능력치 수다. 인스턴스별 능력치 배열 길이의 기준이 된다.
    /// </summary>
    public int Count => _defs.Count;

    // 같은 스탯에 덮어쓰기가 겹치면 출처 순서가 높은 값이 이긴다. 동률은 나중에 적용한 값이 이긴다.
    internal Comparison<string>? OverrideOrder { get; }

    /// <summary>
    /// 여러 출처가 덮어쓸 때 사용할 비교 함수를 받는다. 생략하면 적용 순서만 따른다.
    /// </summary>
    public StatRegistry(Comparison<string>? overrideOrder = null)
    {
        OverrideOrder = overrideOrder;
        Scalings = _scalings.AsReadOnly();
    }

    /// <summary>
    /// 화면 표시용으로 <c>Order</c> → <c>Id</c> 순으로 정렬된 전체 능력치 키 목록이다. <c>Freeze</c> 후 채워진다.
    /// </summary>
    public IReadOnlyList<StatKey> OrderedKeys => _orderedKeys;

    /// <summary>
    /// 등록된 모든 능력치 연동 규칙의 원본 목록이다.
    /// </summary>
    public IReadOnlyList<StatScalingRule> Scalings { get; }

    /// <summary>
    /// 동결 시 확정한 계산 순서대로 능력치 인덱스를 읽는다.
    /// </summary>
    public ReadOnlySpan<int> EvalOrder => _evalOrder;

    /// <summary>
    /// 새 능력치 정의를 등록하고 배열 인덱스 기반 키(<c>StatKey</c>)를 반환한다. 동결 전만 허용한다.
    /// </summary>
    public StatKey Register(StatDef def)
    {
        ThrowIfFrozen();
        ArgumentNullException.ThrowIfNull(def);

        if (string.IsNullOrWhiteSpace(def.Id))
        {
            throw new InvalidDataException("Stat ID가 비어 있습니다.");
        }

        if (string.IsNullOrWhiteSpace(def.Name))
        {
            throw new InvalidDataException($"Stat '{def.Id}'에는 표시 이름이 필요합니다.");
        }

        ArgumentNullException.ThrowIfNull(def.Category);
        if (def.MaxValue.HasValue && def.MaxValue.Value < def.MinValue)
        {
            throw new InvalidDataException($"Stat '{def.Id}'의 MaxValue({def.MaxValue.Value})는 MinValue({def.MinValue})보다 작을 수 없습니다.");
        }

        if (_keyById.ContainsKey(def.Id))
        {
            throw new InvalidDataException($"Stat ID '{def.Id}'가 중복 등록되었습니다.");
        }

        var key = new StatKey(this, _defs.Count);
        _defs.Add(def);
        _keyById.Add(def.Id, key);
        return key;
    }

    /// <summary>
    /// <c>source</c> 최종값 <c>per</c>당 <c>target</c>에 <c>amount</c>를 적용하는 연동 규칙을 등록한다.
    /// 단위는 양수이며 자기 참조는 허용하지 않는다. 덮어쓰기와 상하한은 0도 유효하다.
    /// </summary>
    public void AddScaling(StatKey source, StatKey target, int per, int amount, EStatOperation op)
    {
        ThrowIfFrozen();
        ValidateKey(source);
        ValidateKey(target);

        if (per <= 0)
        {
            throw new InvalidDataException($"능력치 연동 '{_defs[source.Index].Id}' → '{_defs[target.Index].Id}'의 Per는 0보다 커야 합니다.");
        }

        if (source == target)
        {
            throw new InvalidDataException($"능력치 '{_defs[source.Index].Id}'는 자기 자신에게 연동될 수 없습니다.");
        }

        if (!StatModifier.IsValid(op, amount))
        {
            throw new InvalidDataException($"능력치 연동의 연산 또는 수치가 올바르지 않습니다. {op} {amount}");
        }

        if (StatModifier.IsNeutral(op, amount))
        {
            return;
        }

        _scalings.Add(new StatScalingRule { Source = source, Target = target, Per = per, Amount = amount, Op = op });
    }

    /// <summary>
    /// 연동 의존 그래프를 위상정렬해 평가·표시 순서를 고정한다.
    /// 순환 참조가 있으면 <c>InvalidDataException</c>을 던지며, 호출 후 변경 시도는 예외로 막히고 재호출은 무시된다.
    /// </summary>
    public void Freeze()
    {
        if (IsFrozen)
        {
            return;
        }

        BuildEvaluationOrder();
        BuildTargetBuckets();
        BuildDisplayOrder();
        IsFrozen = true;
    }

    /// <summary>
    /// 문자열 ID에 해당하는 <c>StatKey</c> 조회를 시도한다.
    /// </summary>
    public bool TryGetKey(string id, out StatKey key)
    {
        if (string.IsNullOrEmpty(id))
        {
            key = default;
            return false;
        }

        return _keyById.TryGetValue(id, out key);
    }

    /// <summary>
    /// 문자열 ID에 해당하는 <c>StatKey</c>를 반환한다. 미등록 ID면 예외를 던진다.
    /// </summary>
    public StatKey GetKey(string id)
    {
        if (TryGetKey(id, out StatKey key))
        {
            return key;
        }

        throw new InvalidDataException($"등록되지 않은 능력치 ID '{id}'입니다.");
    }

    /// <summary>
    /// 키에 해당하는 능력치 정의(<c>StatDef</c>)를 반환한다.
    /// </summary>
    public StatDef GetDef(StatKey key)
    {
        ValidateKey(key);
        return _defs[key.Index];
    }

    internal StatDef GetDefAt(int index) => _defs[index];

    internal StatScalingRule[] GetScalingsForTarget(int targetIndex) => _scalingsByTarget[targetIndex];

    /// <summary>
    /// 등록 또는 계산 순서를 순회할 때 해당 인덱스의 키를 반환한다.
    /// </summary>
    public StatKey GetKeyAt(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
        return new StatKey(this, index);
    }

    public void ValidateKey(StatKey key)
    {
        if (key.Registry != this)
        {
            throw new ArgumentException("이 레지스트리에 등록된 능력치 키가 아닙니다.", nameof(key));
        }
    }

    private void ThrowIfFrozen()
    {
        if (IsFrozen)
        {
            throw new InvalidOperationException("동결된 StatRegistry에는 능력치나 연동 규칙을 추가할 수 없습니다.");
        }
    }

    // 같은 스탯 쌍의 여러 연동도 각각 진입 차수에 더하고 같은 횟수로 차감한다.
    private void BuildEvaluationOrder()
    {
        int[] incoming = new int[Count];
        List<int>?[] targets = new List<int>?[Count];
        foreach (StatScalingRule rule in _scalings)
        {
            int target = rule.Target.Index;
            (targets[rule.Source.Index] ??= new List<int>()).Add(target);
            incoming[target]++;
        }

        int[] order = new int[Count];
        int written = 0;
        for (int index = 0; index < Count; index++)
        {
            if (incoming[index] == 0)
            {
                order[written++] = index;
            }
        }

        for (int read = 0; read < written; read++)
        {
            if (targets[order[read]] is not { } next)
            {
                continue;
            }

            foreach (int target in next)
            {
                if (--incoming[target] == 0)
                {
                    order[written++] = target;
                }
            }
        }

        if (written != Count)
        {
            throw new InvalidDataException($"능력치 연동 규칙에 순환 참조가 있습니다: {GetCyclePath(incoming)}");
        }

        _evalOrder = order;
    }

    private string GetCyclePath(int[] incoming)
    {
        int[] previous = new int[Count];
        foreach (StatScalingRule rule in _scalings)
        {
            if (incoming[rule.Source.Index] > 0)
            {
                previous[rule.Target.Index] = rule.Source.Index;
            }
        }

        // 미처리 정점에서 선행 정점을 정점 수만큼 따라가면 순환 안에 들어간다.
        int start = Array.FindIndex(incoming, static degree => degree > 0);
        for (int step = 0; step < Count; step++)
        {
            start = previous[start];
        }

        List<string> ids = [_defs[start].Id];
        for (int index = previous[start]; index != start; index = previous[index])
        {
            ids.Add(_defs[index].Id);
        }

        ids.Add(_defs[start].Id);
        ids.Reverse();
        return string.Join(" → ", ids);
    }

    // 대상 능력치 인덱스별로 자신에게 적용되는 연동 규칙만 묶어 재계산 시 바로 조회하게 만든다.
    private void BuildTargetBuckets()
    {
        int count = _defs.Count;
        List<StatScalingRule>[] scalingLists = new List<StatScalingRule>[count];

        for (int index = 0; index < _scalings.Count; index++)
        {
            StatScalingRule rule = _scalings[index];
            int target = rule.Target.Index;
            scalingLists[target] ??= new List<StatScalingRule>();
            scalingLists[target].Add(rule);
        }

        _scalingsByTarget = new StatScalingRule[count][];
        for (int index = 0; index < count; index++)
        {
            _scalingsByTarget[index] = scalingLists[index]?.ToArray() ?? Array.Empty<StatScalingRule>();
        }
    }

    // 화면 표시를 위해 Order 오름차순, 동률이면 Id 사전순으로 키를 정렬한다.
    private void BuildDisplayOrder()
    {
        _orderedKeys = Enumerable.Range(0, _defs.Count)
            .Select(index => new StatKey(this, index))
            .OrderBy(key => _defs[key.Index].Order)
            .ThenBy(key => _defs[key.Index].Id, StringComparer.Ordinal)
            .ToList().AsReadOnly();
    }
}
