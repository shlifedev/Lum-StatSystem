#nullable enable
using static Lumera.Stats.EStatOperation;

namespace Lumera.Stats.Playground.Samples;

/// <summary>
/// Models a level 60 Classic Era warrior swapping two-handed weapons at full base skill.
/// White swings exclude armor, misses, glancing blows, crits, haste and talents.
/// </summary>
internal sealed class Game02WowClassic : GrowthSource
{
    public Game02WowClassic() : base("02 · WoW 클래식")
    {
    }

    protected override void Register(StatRegistry<int> registry)
    {
        const string ACTOR = "전사 · 60레벨";
        StatKey strength = Stat(registry, ACTOR, "strength", "무기 제외 힘", 148);
        StatKey attackBonus = Stat(registry, ACTOR, "attackBonus", "기타 전투력", 0);
        StatKey health = Stat(registry, ACTOR, "health", "무기 제외 생명력", 3400, 1);

        // Zero selects Arcanite Reaper, one selects Obsidian Edged Blade.
        const string WEAPON = "무기 · 0 도끼 / 1 대검";
        StatKey sword = Stat(registry, WEAPON, "sword", "대검 장착", 0, 0, 1);
        StatKey low = Stat(registry, WEAPON, "low", "최소 무기 피해", 153, 1);
        StatKey high = Stat(registry, WEAPON, "high", "최대 무기 피해", 256, 1);
        StatKey interval = Stat(registry, WEAPON, "interval", "공격 간격 ms", 3800, 1, 10000);
        StatKey weaponAp = Stat(registry, WEAPON, "weaponAp", "무기 전투력", 62);
        StatKey stamina = Stat(registry, WEAPON, "weaponStamina", "무기 체력", 13);
        registry.AddScaling(sword, low, 1, 176, Override);
        registry.AddScaling(sword, high, 1, 264, Override);
        registry.AddScaling(sword, interval, 1, 3400, Override);
        registry.AddScaling(sword, weaponAp, 1, 0, Override);
        registry.AddScaling(sword, stamina, 1, 0, Override);

        const string SHEET = "장비 착용 후";
        StatKey totalStrength = Stat(registry, SHEET, "totalStr", "힘");
        registry.AddScaling(strength, totalStrength, 1, 1, Flat);
        registry.AddScaling(sword, totalStrength, 1, 42, Flat);
        StatKey skill = Stat(registry, SHEET, "skill", "무기 숙련", 60 * 5);
        registry.AddScaling(sword, skill, 1, 8, Flat);
        StatKey maxHp = Stat(registry, SHEET, "maxHp", "최대 생명력");
        registry.AddScaling(health, maxHp, 1, 1, Flat);
        registry.AddScaling(stamina, maxHp, 1, 10, Flat);
        StatKey ap = Stat(registry, SHEET, "ap", "근접 전투력", 60 * 3 - 20);
        registry.AddScaling(totalStrength, ap, 1, 2, Flat);
        registry.AddScaling(weaponAp, ap, 1, 1, Flat);
        registry.AddScaling(attackBonus, ap, 1, 1, Flat);

        // Scale only the displayed results by 100 to keep two decimal places in the integer graph.
        const string OUTPUT = "평타 · 표시값 ÷ 100";
        StatKey hit = Stat(registry, OUTPUT, "hit100", "평균 한 타 ×100");
        StatKey dps = Stat(registry, OUTPUT, "dps100", "평타 DPS ×100");
        registry.AddFormula(hit, (low, high, interval, ap),
            static (min, max, ms, power) => int.CreateSaturating(
                ((long)min + max) * 50 + (long)power * ms / 140), name: "평균 피해");
        registry.AddFormula(dps, (low, high, interval, ap),
            static (min, max, ms, power) => int.CreateSaturating(
                (((long)min + max) * 700000 + (long)power * 100 * ms) / (14L * ms)), name: "DPS");
    }
}
