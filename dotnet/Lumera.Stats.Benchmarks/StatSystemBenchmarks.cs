#nullable enable
using System;
using BenchmarkDotNet.Attributes;
using Lumera.Stats;

namespace Lumera.Stats.Benchmarks;

/// <summary>
/// Compares Lumera StatSystem against a handwritten RPG stat block across common game workloads.
/// </summary>
[MemoryDiagnoser]
public class StatSystemBenchmarks
{
    private const int UNIT_COUNT = 1000;

    private StatRegistry _registry = null!;
    private StatKey _str;
    private StatKey _vit;
    private StatKey _atk;
    private StatKey _hp;
    private StatKey _crit;

    private StatCollection _lumeraHero = null!;
    private ConventionalStats _manualHero = null!;

    private StatCollection[] _lumeraUnits = null!;
    private ConventionalStats[] _manualUnits = null!;

    private StatModifier[] _lumeraSword = null!;
    private StatModifier[] _lumeraAxe = null!;
    private ManualModifier[] _manualSword = null!;
    private ManualModifier[] _manualAxe = null!;

    private bool _toggle;

    [GlobalSetup]
    public void Setup()
    {
        _registry = new StatRegistry();
        _str = _registry.Register(new StatDef { Id = "str", Name = "Strength", DefaultValue = 10 });
        _atk = _registry.Register(new StatDef { Id = "atk", Name = "Attack", DefaultValue = 5 });
        _vit = _registry.Register(new StatDef { Id = "vit", Name = "Vitality", DefaultValue = 10 });
        _hp = _registry.Register(new StatDef { Id = "hp", Name = "Max HP", DefaultValue = 50, MinValue = 1 });
        _crit = _registry.Register(new StatDef { Id = "crit", Name = "Crit %", DefaultValue = 5, MaxValue = 100 });

        _registry.AddScaling(_str, _atk, per: 1, amount: 2, EStatOperation.Flat);
        _registry.AddScaling(_str, _hp, per: 5, amount: 5, EStatOperation.Percent);
        _registry.AddScaling(_vit, _hp, per: 1, amount: 10, EStatOperation.Flat);
        _registry.AddScaling(_atk, _crit, per: 10, amount: 1, EStatOperation.Flat);
        _registry.Freeze();

        _lumeraSword =
        [
            new StatModifier { Source = "weapon", Stat = _atk, Amount = 15 },
        ];
        _lumeraAxe =
        [
            new StatModifier { Source = "weapon", Stat = _atk, Amount = 19 },
            new StatModifier { Source = "weapon", Stat = _str, Amount = 2 },
        ];

        _manualSword =
        [
            new ManualModifier { Source = "weapon", Stat = EManualStat.Atk, Amount = 15 },
        ];
        _manualAxe =
        [
            new ManualModifier { Source = "weapon", Stat = EManualStat.Atk, Amount = 19 },
            new ManualModifier { Source = "weapon", Stat = EManualStat.Str, Amount = 2 },
        ];

        StatModifier[] lumeraBuffs =
        [
            new StatModifier { Source = "ring", Stat = _atk, Op = EStatOperation.Percent, Amount = 25 },
            new StatModifier { Source = "war-cry", Stat = _atk, Op = EStatOperation.Percent, Amount = 25 },
            new StatModifier { Source = "berserk", Stat = _atk, Op = EStatOperation.Multiply, Amount = 20 },
        ];
        ManualModifier[] manualBuffs =
        [
            new ManualModifier { Source = "ring", Stat = EManualStat.Atk, Op = EStatOperation.Percent, Amount = 25 },
            new ManualModifier { Source = "war-cry", Stat = EManualStat.Atk, Op = EStatOperation.Percent, Amount = 25 },
            new ManualModifier { Source = "berserk", Stat = EManualStat.Atk, Op = EStatOperation.Multiply, Amount = 20 },
        ];

        _lumeraHero = new StatCollection(_registry);
        _lumeraHero.ApplyModifiers(_lumeraSword);
        _lumeraHero.ApplyModifiers(lumeraBuffs);
        _ = _lumeraHero.Get(_crit);

        _manualHero = new ConventionalStats();
        _manualHero.ApplyModifiers(_manualSword);
        _manualHero.ApplyModifiers(manualBuffs);
        _ = _manualHero.Get(EManualStat.Crit);

        _lumeraUnits = new StatCollection[UNIT_COUNT];
        _manualUnits = new ConventionalStats[UNIT_COUNT];
        for (int i = 0; i < UNIT_COUNT; i++)
        {
            var lumeraUnit = new StatCollection(_registry);
            lumeraUnit.SetBase(_str, 8 + (i % 10));
            lumeraUnit.ApplyModifiers(_lumeraSword);
            lumeraUnit.ApplyModifiers(lumeraBuffs);
            _ = lumeraUnit.Get(_crit);
            _lumeraUnits[i] = lumeraUnit;

            var manualUnit = new ConventionalStats();
            manualUnit.SetBase(EManualStat.Str, 8 + (i % 10));
            manualUnit.ApplyModifiers(_manualSword);
            manualUnit.ApplyModifiers(manualBuffs);
            _ = manualUnit.Get(EManualStat.Crit);
            _manualUnits[i] = manualUnit;
        }
    }

    public void VerifyParity()
    {
        Setup();
        AssertEqual("Initial", _manualHero, _lumeraHero);

        _manualHero.SetBase(EManualStat.Str, 14);
        _lumeraHero.SetBase(_str, 14);
        AssertEqual("After SetBase(str, 14)", _manualHero, _lumeraHero);

        _manualHero.ApplyModifiers(_manualAxe, removeSource: "weapon");
        _lumeraHero.ApplyModifiers(_lumeraAxe, removeSource: "weapon");
        AssertEqual("After weapon swap", _manualHero, _lumeraHero);
    }

    private void AssertEqual(string label, ConventionalStats manual, StatCollection lumera)
    {
        if (manual.Get(EManualStat.Str) != lumera.Get(_str) ||
            manual.Get(EManualStat.Vit) != lumera.Get(_vit) ||
            manual.Get(EManualStat.Atk) != lumera.Get(_atk) ||
            manual.Get(EManualStat.Hp) != lumera.Get(_hp) ||
            manual.Get(EManualStat.Crit) != lumera.Get(_crit))
        {
            throw new InvalidOperationException($"Parity check failed at {label}.");
        }
    }

    // 1. Read 3 cached combat stats across 1,000 units (3,000 reads per frame).
    [Benchmark(Description = "Read cached ×1,000 units (Manual)")]
    public int ReadCached1000_Manual()
    {
        int sum = 0;
        for (int i = 0; i < UNIT_COUNT; i++)
        {
            ConventionalStats unit = _manualUnits[i];
            sum += unit.Get(EManualStat.Atk) + unit.Get(EManualStat.Hp) + unit.Get(EManualStat.Crit);
        }

        return sum;
    }

    [Benchmark(Description = "Read cached ×1,000 units (Lumera)")]
    public int ReadCached1000_Lumera()
    {
        int sum = 0;
        for (int i = 0; i < UNIT_COUNT; i++)
        {
            StatCollection unit = _lumeraUnits[i];
            sum += unit.Get(_atk) + unit.Get(_hp) + unit.Get(_crit);
        }

        return sum;
    }

    // 2. Change base stat and recalculate all derived stats.
    [Benchmark(Description = "SetBase + recalc (Manual)")]
    public int SetBaseAndRecalc_Manual()
    {
        _toggle = !_toggle;
        _manualHero.SetBase(EManualStat.Str, _toggle ? 14 : 10);
        return _manualHero.Get(EManualStat.Atk) + _manualHero.Get(EManualStat.Hp) + _manualHero.Get(EManualStat.Crit);
    }

    [Benchmark(Description = "SetBase + recalc (Lumera)")]
    public int SetBaseAndRecalc_Lumera()
    {
        _toggle = !_toggle;
        _lumeraHero.SetBase(_str, _toggle ? 14 : 10);
        return _lumeraHero.Get(_atk) + _lumeraHero.Get(_hp) + _lumeraHero.Get(_crit);
    }

    // 3. Swap an equipped weapon by source and read updated combat stats.
    [Benchmark(Description = "Swap weapon + recalc (Manual)")]
    public int SwapWeaponAndRecalc_Manual()
    {
        _toggle = !_toggle;
        _manualHero.ApplyModifiers(_toggle ? _manualAxe : _manualSword, removeSource: "weapon");
        return _manualHero.Get(EManualStat.Atk) + _manualHero.Get(EManualStat.Hp) + _manualHero.Get(EManualStat.Crit);
    }

    [Benchmark(Description = "Swap weapon + recalc (Lumera)")]
    public int SwapWeaponAndRecalc_Lumera()
    {
        _toggle = !_toggle;
        _lumeraHero.ApplyModifiers(_toggle ? _lumeraAxe : _lumeraSword, removeSource: "weapon");
        return _lumeraHero.Get(_atk) + _lumeraHero.Get(_hp) + _lumeraHero.Get(_crit);
    }

    // 4. Realistic frame tick: 1,000 units read 3 combat stats each, with 5% updating buffs.
    [Benchmark(Description = "1,000-unit frame tick (Manual)")]
    public int FrameTick1000_Manual()
    {
        _toggle = !_toggle;
        ManualModifier[] weapon = _toggle ? _manualAxe : _manualSword;
        int sum = 0;
        for (int i = 0; i < UNIT_COUNT; i++)
        {
            ConventionalStats unit = _manualUnits[i];
            if (i % 20 == 0)
            {
                unit.ApplyModifiers(weapon, removeSource: "weapon");
            }

            sum += unit.Get(EManualStat.Atk) + unit.Get(EManualStat.Hp) + unit.Get(EManualStat.Crit);
        }

        return sum;
    }

    [Benchmark(Description = "1,000-unit frame tick (Lumera)")]
    public int FrameTick1000_Lumera()
    {
        _toggle = !_toggle;
        StatModifier[] weapon = _toggle ? _lumeraAxe : _lumeraSword;
        int sum = 0;
        for (int i = 0; i < UNIT_COUNT; i++)
        {
            StatCollection unit = _lumeraUnits[i];
            if (i % 20 == 0)
            {
                unit.ApplyModifiers(weapon, removeSource: "weapon");
            }

            sum += unit.Get(_atk) + unit.Get(_hp) + unit.Get(_crit);
        }

        return sum;
    }
}
