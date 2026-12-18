#nullable enable
using System;
using static Lumera.Stats.EStatOperation;

namespace Lumera.Stats.Playground.Samples;

/// <summary>
/// Models player HP, MP and stamina from attributes and resource multipliers.
/// Excludes Lonely Soul and NPC rarity. Stamina uses unmodified endurance and skills.
/// </summary>
internal sealed class Game03Elin : GrowthSource
{
    public Game03Elin() : base("03 · Elin 최대 자원")
    {
    }

    protected override void Register(StatRegistry<int> registry)
    {
        const string ATTRIBUTES = "주 능력";
        StatKey level = Stat(registry, ATTRIBUTES, "level", "레벨", 24, 1);
        StatKey endurance = Stat(registry, ATTRIBUTES, "endurance", "기본 내구", 20, 0, 1000000);
        StatKey bonus = Stat(registry, ATTRIBUTES, "endBonus", "장비 내구", 4, -1000000, 1000000);
        StatKey strength = Stat(registry, ATTRIBUTES, "strength", "근력", 18, 0, 1000000);
        StatKey will = Stat(registry, ATTRIBUTES, "will", "의지", 16, 0, 1000000);
        StatKey magic = Stat(registry, ATTRIBUTES, "magic", "마력", 22, 0, 1000000);
        StatKey learning = Stat(registry, ATTRIBUTES, "learning", "학습", 14, 0, 1000000);
        StatKey skills = Stat(registry, ATTRIBUTES, "skills", "기본 스킬 합계", 42);

        const string GROWTH = "자원 성장";
        StatKey effectiveLevel = Stat(registry, GROWTH, "effectiveLevel", "자원 적용 레벨", 0, 1, 25);
        registry.AddScaling(level, effectiveLevel, 1, 1, Flat);
        StatKey totalEnd = Stat(registry, GROWTH, "totalEnd", "최종 내구");
        registry.AddScaling(endurance, totalEnd, 1, 1, Flat);
        registry.AddScaling(bonus, totalEnd, 1, 1, Flat);
        StatKey hpBase = Stat(registry, GROWTH, "hpBase", "기초 HP");
        StatKey mpBase = Stat(registry, GROWTH, "mpBase", "기초 MP");
        StatKey spBase = Stat(registry, GROWTH, "spBase", "기초 기력");
        registry.AddFormula(hpBase, (totalEnd, strength, will, effectiveLevel), ResourceBase, name: "HP 성장");
        registry.AddFormula(mpBase, (magic, will, learning, effectiveLevel), ResourceBase, name: "MP 성장");
        registry.AddFormula(spBase, (endurance, skills), StaminaBase, name: "점감");

        const string RATES = "자원 배율";
        StatKey life = Stat(registry, RATES, "life", "생명력 %", 110);
        StatKey mana = Stat(registry, RATES, "mana", "마나 %", 100);
        StatKey antiMagic = Stat(registry, RATES, "antiMagic", "반마법 강도", 0);
        StatKey vigor = Stat(registry, RATES, "vigor", "활력 %", 100);
        StatKey manaRate = Stat(registry, RATES, "manaRate", "유효 마나 %");
        registry.AddScaling(mana, manaRate, 1, 1, Flat);
        registry.AddScaling(antiMagic, manaRate, 1, -1, Flat);

        const string TOTALS = "최대 자원";
        StatKey hp = Stat(registry, TOTALS, "hp", "최대 HP", 0, 1, 1000000000);
        StatKey mp = Stat(registry, TOTALS, "mp", "최대 MP", 0, 1, 100000000);
        StatKey sp = Stat(registry, TOTALS, "sp", "최대 기력");
        registry.AddFormula(hp, (hpBase, life), ApplyRate, name: "생명력");
        registry.AddFormula(mp, (mpBase, manaRate), ApplyRate, name: "마나");
        registry.AddFormula(sp, (spBase, vigor), ApplyRate, name: "활력");
    }

    private static int ResourceBase(int primary, int secondary, int tertiary, int level)
    {
        long growth = 2L * primary + secondary + tertiary / 2;
        return int.CreateSaturating(10L + primary + growth * level / 25);
    }

    private static int StaminaBase(int endurance, int skills)
    {
        long score = (long)endurance + skills;
        for (int threshold = 30; threshold <= 120 && score > threshold; threshold += 10)
        {
            score = threshold + (score - threshold) * 3 / 5;
        }
        return (int)Math.Max(10, score) + 15;
    }

    private static int ApplyRate(int value, int rate) => int.CreateSaturating((long)value * rate / 100);
}
