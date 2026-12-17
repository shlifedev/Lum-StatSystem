#nullable enable
using System;
using System.Collections.Generic;

namespace Lumera.Stats;

/// <summary>
/// 동결된 <c>StatRegistry</c>를 기준으로 인스턴스별 기본값과 수정자를 관리하며 위상정렬 순서로 지연 재계산한다.
/// 능력치별로 수정자를 모아 두며 실제 계산과 미리보기, 상세 내역에 같은 계산 순서를 사용한다.
/// </summary>
public sealed class StatCollection
{
    private readonly StatRegistry _registry;
    private readonly int[] _baseValues;
    private readonly List<StatModifier>?[] _modifiers;
    private readonly int[] _cachedFinal;
    private bool _isDirty = true;

    public StatRegistry Registry => _registry;

    /// <summary>
    /// 저장과 표시를 위해 능력치별로 적용 중인 수정자를 열거한다.
    /// </summary>
    public IEnumerable<StatModifier> Modifiers
    {
        get
        {
            foreach (List<StatModifier>? list in _modifiers)
            {
                if (list != null)
                {
                    foreach (StatModifier modifier in list)
                    {
                        yield return modifier;
                    }
                }
            }
        }
    }

    /// <summary>
    /// 동결한 정의의 기본값으로 시작한다. 첫 조회 전에 필요한 기본값만 바꿀 수 있다.
    /// </summary>
    public StatCollection(StatRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        if (!registry.IsFrozen)
        {
            throw new InvalidOperationException("StatCollection을 만들기 전에 StatRegistry.Freeze()를 호출해야 합니다.");
        }

        _registry = registry;
        int count = registry.Count;
        _baseValues = new int[count];
        _modifiers = new List<StatModifier>?[count];
        _cachedFinal = new int[count];
        for (int index = 0; index < count; index++)
        {
            _baseValues[index] = registry.GetDefAt(index).DefaultValue;
        }
    }

    /// <summary>
    /// 입력이 바뀐 경우에만 전체 능력치를 순서대로 재계산한 뒤 최종값을 반환한다.
    /// </summary>
    public int Get(StatKey stat)
    {
        int index = GetIndex(stat);
        EnsureCalculated();
        return _cachedFinal[index];
    }

    public int GetBase(StatKey stat) => _baseValues[GetIndex(stat)];

    /// <summary>
    /// 현재 기본값과 수정자를 복사한 뒤 출처 제거와 수정자 적용을 독립적으로 계산한다.
    /// 복사본의 변경은 원본에 반영되지 않는다.
    /// </summary>
    public StatCollection CreatePreview(ReadOnlySpan<StatModifier> modifiers, string? removeSource = null)
    {
        var preview = new StatCollection(_registry);
        _baseValues.CopyTo(preview._baseValues, 0);
        for (int index = 0; index < _modifiers.Length; index++)
        {
            if (_modifiers[index] is { Count: > 0 } list)
            {
                preview._modifiers[index] = new List<StatModifier>(list);
            }
        }

        preview.ApplyModifiers(modifiers, removeSource);
        preview.Recalculate();
        return preview;
    }

    /// <summary>
    /// 현재 최종값을 기준으로 선택한 능력치의 출처와 계산 단계를 다시 구성한다.
    /// </summary>
    public StatBreakdown GetBreakdown(StatKey stat)
    {
        int index = GetIndex(stat);
        EnsureCalculated();
        var breakdown = new StatBreakdown(_registry, _baseValues[index]);
        Calculate(index, _registry.GetDefAt(index), _registry.GetScalingsForTarget(index), _modifiers[index], breakdown);
        return breakdown;
    }

    /// <summary>
    /// 해당 출처와 연산의 수치를 읽는다. 값 0과 미등록을 구분한다.
    /// </summary>
    public int? GetModifier(string source, StatKey stat, EStatOperation op)
    {
        List<StatModifier>? list = _modifiers[GetIndex(stat)];
        if (list != null)
        {
            foreach (StatModifier modifier in list)
            {
                if (modifier.Source == source && modifier.Op == op)
                {
                    return modifier.Amount;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// 기본값을 바꾸면 다음 조회 시 연동된 값까지 갱신한다.
    /// </summary>
    public void SetBase(StatKey stat, int value)
    {
        int statIndex = GetIndex(stat);
        if (_baseValues[statIndex] == value)
        {
            return;
        }

        _baseValues[statIndex] = value;
        _isDirty = true;
    }

    /// <summary>
    /// 전체 입력을 검증한 뒤 출처를 먼저 제거하고 수정자를 순서대로 적용한다.
    /// 한 번이라도 수정자가 바뀌면 true를 반환한다.
    /// </summary>
    public bool ApplyModifiers(ReadOnlySpan<StatModifier> modifiers, string? removeSource = null)
    {
        if (removeSource != null)
        {
            ArgumentException.ThrowIfNullOrEmpty(removeSource);
        }

        foreach (StatModifier modifier in modifiers)
        {
            ArgumentException.ThrowIfNullOrEmpty(modifier.Source);
            _registry.ValidateKey(modifier.Stat);
            if (!StatModifier.IsValid(modifier.Op, modifier.Amount))
            {
                throw new ArgumentOutOfRangeException(nameof(modifiers));
            }
        }

        bool changed = removeSource != null && RemoveModifiers(removeSource);
        foreach (StatModifier modifier in modifiers)
        {
            changed |= SetModifier(modifier);
        }

        return changed;
    }

    private bool SetModifier(StatModifier modifier)
    {
        bool remove = StatModifier.IsNeutral(modifier.Op, modifier.Amount);
        List<StatModifier>? list = _modifiers[modifier.Stat.Index];
        if (list != null)
        {
            for (int index = 0; index < list.Count; index++)
            {
                StatModifier previous = list[index];
                if (previous.Source != modifier.Source || previous.Op != modifier.Op)
                {
                    continue;
                }

                if (previous.Amount == modifier.Amount)
                {
                    return false;
                }

                _isDirty = true;
                if (remove)
                {
                    list.RemoveAt(index);
                    return true;
                }

                if (modifier.Op != EStatOperation.Override)
                {
                    list[index] = modifier;
                    return true;
                }

                // 값이 바뀐 덮어쓰기는 같은 그룹의 마지막에 다시 넣는다.
                list.RemoveAt(index);
                break;
            }
        }

        if (remove)
        {
            return false;
        }

        if (list == null)
        {
            list = new List<StatModifier>();
            _modifiers[modifier.Stat.Index] = list;
        }

        // 같은 우선순위 안에서는 등록 순서를 유지한다.
        int position = list.Count;
        if (modifier.Op == EStatOperation.Override && _registry.OverrideOrder is { } compare)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Op == EStatOperation.Override && compare(modifier.Source, list[i].Source) < 0)
                {
                    position = i;
                    break;
                }
            }
        }

        list.Insert(position, modifier);
        _isDirty = true;
        return true;
    }

    private bool RemoveModifiers(string source)
    {
        bool changed = false;
        foreach (List<StatModifier>? list in _modifiers)
        {
            if (list == null)
            {
                continue;
            }

            for (int index = list.Count - 1; index >= 0; index--)
            {
                if (list[index].Source == source)
                {
                    list.RemoveAt(index);
                    changed = true;
                }
            }
        }

        _isDirty |= changed;
        return changed;
    }

    private void EnsureCalculated()
    {
        if (_isDirty)
        {
            Recalculate();
        }
    }

    private void Recalculate()
    {
        foreach (int index in _registry.EvalOrder)
        {
            StatDef def = _registry.GetDefAt(index);
            StatScalingRule[] rules = _registry.GetScalingsForTarget(index);
            List<StatModifier>? modifiers = _modifiers[index];
            _cachedFinal[index] = rules.Length == 0 && modifiers is not { Count: > 0 }
                ? Math.Clamp(_baseValues[index], def.MinValue, def.MaxValue ?? int.MaxValue)
                : Calculate(index, def, rules, modifiers, null);
        }

        _isDirty = false;
    }

    private int Calculate(int index, StatDef def, StatScalingRule[] rules, List<StatModifier>? modifiers, StatBreakdown? breakdown)
    {
        var calculation = new SStatCalculation();
        foreach (StatScalingRule rule in rules)
        {
            if (rule.GetAmount(_cachedFinal[rule.Source.Index]) is long amount)
            {
                calculation.Add(rule.Op, amount);
                breakdown?.Add(_registry.GetDefAt(rule.Source.Index).Id, true, rule.Op, amount);
            }
        }

        if (modifiers != null)
        {
            foreach (StatModifier modifier in modifiers)
            {
                calculation.Add(modifier.Op, modifier.Amount);
                breakdown?.Add(modifier.Source, false, modifier.Op, modifier.Amount);
            }
        }

        return calculation.Evaluate(_baseValues[index], def, breakdown);
    }

    private int GetIndex(StatKey stat)
    {
        _registry.ValidateKey(stat);
        return stat.Index;
    }
}
