#nullable enable
using System;
using static Lumera.Stats.EStatOperation;

namespace Lumera.Stats.Playground.Samples;

/// <summary>
/// Models a level 90 Path of Exile 1 character against Tier 16 (monster level 84) benchmarks,
/// demonstrating attribute scaling, additive increased (Percent) vs multiplicative more (Multiply)
/// modifiers, ^0.9 accuracy/evasion scaling, A / (A + 5 * D) armour reduction, and Kitava resistance caps.
/// </summary>
internal sealed class Game05PathOfExile1 : GrowthSource
{
    public Game05PathOfExile1() : base("05 · Path of Exile 1")
    {
    }

    protected override void Register(StatRegistry<int> registry)
    {
        const string CHARACTER = "캐릭터 · 90레벨";
        StatKey level = Stat(registry, CHARACTER, "level", "캐릭터 레벨", 90, 1, 100);
        StatKey strength = Stat(registry, CHARACTER, "strength", "힘 STR", 180, 14, 2000);
        StatKey dexterity = Stat(registry, CHARACTER, "dexterity", "민첩 DEX", 150, 14, 2000);
        StatKey intelligence = Stat(registry, CHARACTER, "intelligence", "지능 INT", 120, 14, 2000);

        const string POOLS = "생명력 · 마나 · 보호막";
        StatKey incLife = Stat(registry, POOLS, "incLife", "생명력 증가 %", 130, -99, 1000);
        // 38 base + 500 gear flat life; 38 + 12 * 1 = 50 at level 1.
        StatKey maxLife = Stat(registry, POOLS, "maxLife", "최대 생명력", 538, 1);
        registry.AddScaling(level, maxLife, 1, 12, Flat);
        registry.AddScaling(strength, maxLife, 2, 1, Flat);
        registry.AddScaling(incLife, maxLife, 1, 1, Percent);

        StatKey maxMana = Stat(registry, POOLS, "maxMana", "최대 마나", 34, 1);
        registry.AddScaling(level, maxMana, 1, 6, Flat);
        registry.AddScaling(intelligence, maxMana, 2, 1, Flat);

        StatKey energyShield = Stat(registry, POOLS, "energyShield", "최대 에너지 보호막", 400, 0);
        registry.AddScaling(intelligence, energyShield, 10, 1, Percent);

        const string OFFENCE = "피해 · 증가 vs 증폭";
        StatKey incDamage = Stat(registry, OFFENCE, "incDamage", "피해 증가 % (Increased)", 250, -99, 2000);
        StatKey moreSupport1 = Stat(registry, OFFENCE, "moreSupport1", "보조 젬 1 증폭 % (More)", 40, -99, 500);
        StatKey moreSupport2 = Stat(registry, OFFENCE, "moreSupport2", "보조 젬 2 증폭 % (More)", 35, -99, 500);
        StatKey hitDamage = Stat(registry, OFFENCE, "hitDamage", "단일 타격 피해", 500, 1);
        registry.AddScaling(strength, hitDamage, 5, 1, Percent);
        registry.AddScaling(incDamage, hitDamage, 1, 1, Percent);
        registry.AddScaling(moreSupport1, hitDamage, 1, 1, Multiply);
        registry.AddScaling(moreSupport2, hitDamage, 1, 1, Multiply);

        StatKey critMulti = Stat(registry, OFFENCE, "critMulti", "치명타 피해 배율 %", 280, 150, 1500);
        StatKey critHit = Stat(registry, OFFENCE, "critHit", "치명타 피해", 0, 1);
        registry.AddFormula(critHit, (hitDamage, critMulti),
            static (hit, multi) => int.CreateSaturating((long)hit * multi / 100), name: "치명타 배율");

        const string EVASION_HIT = "명중과 회피 · 84레벨";
        StatKey accuracy = Stat(registry, EVASION_HIT, "accuracy", "명중도", 2000, 0);
        registry.AddScaling(level, accuracy, 1, 2, Flat);
        registry.AddScaling(dexterity, accuracy, 1, 2, Flat);

        // Datamined monsterEvasionTable[84] = 8120.
        StatKey enemyEvasion = Stat(registry, EVASION_HIT, "enemyEvasion", "몬스터 회피 · T16 84레벨", 8120, 0);
        StatKey hitChance = Stat(registry, EVASION_HIT, "hitChance", "명중 확률 %", 0, 5, 100);
        registry.AddFormula(hitChance, (accuracy, enemyEvasion), HitChance, name: "명중 공식");

        // 15 base evasion + 12000 gear/Grace; +1% increased evasion per 5 DEX.
        StatKey evasion = Stat(registry, EVASION_HIT, "evasion", "회피", 12015, 0);
        registry.AddScaling(dexterity, evasion, 5, 1, Percent);

        // Datamined monsterAccuracyTable[84] = 538.
        StatKey enemyAccuracy = Stat(registry, EVASION_HIT, "enemyAccuracy", "몬스터 명중 · T16 84레벨", 538, 1);
        StatKey evadeChance = Stat(registry, EVASION_HIT, "evadeChance", "회피 확률 %", 0, 0, 95);
        registry.AddFormula(evadeChance, (evasion, enemyAccuracy),
            static (eva, acc) => 100 - HitChance(acc, eva), name: "회피 공식");

        const string DEFENCE = "방어도와 저항력";
        StatKey armour = Stat(registry, DEFENCE, "armour", "방어도", 15000, 0);
        StatKey incomingPhys = Stat(registry, DEFENCE, "incomingPhys", "받는 물리 타격", 3000, 1);
        StatKey physDr = Stat(registry, DEFENCE, "physDr", "방어도 물리 감면 %", 0, 0, 90);
        registry.AddFormula(physDr, (armour, incomingPhys), ArmourReduction, name: "방어도 5×");

        StatKey resPenalty = Stat(registry, DEFENCE, "resPenalty", "키타바 저항 페널티 %", -60, -60, 0);
        StatKey maxRes = Stat(registry, DEFENCE, "maxRes", "최대 원소 저항 %", 75, 1, 90);
        StatKey elementalRes = Stat(registry, DEFENCE, "elementalRes", "적용 원소 저항 %", 150, -200, 90);
        registry.AddScaling(resPenalty, elementalRes, 1, 1, Flat);
        registry.AddScaling(maxRes, elementalRes, 1, 1, Max);
    }

    private static int HitChance(int acc, int eva)
    {
        if (acc <= 0)
        {
            return 5;
        }
        double denominator = acc + Math.Pow(Math.Max(0, eva) / 5.0, 0.9);
        return Math.Clamp((int)Math.Round(125.0 * acc / denominator, MidpointRounding.AwayFromZero), 5, 100);
    }

    private static int ArmourReduction(int armour, int raw)
    {
        if (armour <= 0 || raw <= 0)
        {
            return 0;
        }
        return Math.Clamp((int)Math.Round(100.0 * armour / (armour + 5.0 * raw), MidpointRounding.AwayFromZero), 0, 90);
    }
}
