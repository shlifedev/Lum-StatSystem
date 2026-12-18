#nullable enable
using System;
using static Lumera.Stats.EStatOperation;

namespace Lumera.Stats.Playground.Samples;

/// <summary>
/// Models a level 85 Path of Exile 2 character in patch 0.3+ endgame (monster level 80),
/// contrasting PoE 2's streamlined attributes (+2 Life/STR, +6 Acc/DEX, +2 Mana/INT),
/// multiplicative +100% Critical Damage Bonus, 2–9 m distance accuracy falloff (up to 90% less),
/// linear player hit chance, A / (A + 10 * D) armour reduction, and monster evasion against PoE 1.
/// </summary>
internal sealed class Game06PathOfExile2 : GrowthSource
{
    public Game06PathOfExile2() : base("06 · Path of Exile 2")
    {
    }

    protected override void Register(StatRegistry<int> registry)
    {
        const string CHARACTER = "캐릭터 · 85레벨";
        StatKey level = Stat(registry, CHARACTER, "level", "캐릭터 레벨", 85, 1, 100);
        StatKey strength = Stat(registry, CHARACTER, "strength", "힘 STR", 180, 7, 2000);
        StatKey dexterity = Stat(registry, CHARACTER, "dexterity", "민첩 DEX", 150, 7, 2000);
        StatKey intelligence = Stat(registry, CHARACTER, "intelligence", "지능 INT", 120, 7, 2000);

        const string POOLS = "생명력 · 마나";
        // 16 base offset + 700 gear flat life; 16 + 12 * 1 = 28 at level 1.
        StatKey maxLife = Stat(registry, POOLS, "maxLife", "최대 생명력", 716, 1);
        registry.AddScaling(level, maxLife, 1, 12, Flat);
        registry.AddScaling(strength, maxLife, 1, 2, Flat);

        // 30 base offset + 150 gear flat mana; 30 + 4 * 1 = 34 at level 1.
        StatKey maxMana = Stat(registry, POOLS, "maxMana", "최대 마나", 180, 1);
        registry.AddScaling(level, maxMana, 1, 4, Flat);
        registry.AddScaling(intelligence, maxMana, 1, 2, Flat);

        const string OFFENCE = "피해 · 치명타 보너스";
        StatKey incDamage = Stat(registry, OFFENCE, "incDamage", "피해 증가 % (Increased)", 250, -99, 2000);
        StatKey moreSupport1 = Stat(registry, OFFENCE, "moreSupport1", "보조 젬 1 증폭 % (More)", 35, -99, 500);
        StatKey moreSupport2 = Stat(registry, OFFENCE, "moreSupport2", "보조 젬 2 증폭 % (More)", 30, -99, 500);
        StatKey hitDamage = Stat(registry, OFFENCE, "hitDamage", "일반 타격 피해", 500, 1);
        registry.AddScaling(incDamage, hitDamage, 1, 1, Percent);
        registry.AddScaling(moreSupport1, hitDamage, 1, 1, Multiply);
        registry.AddScaling(moreSupport2, hitDamage, 1, 1, Multiply);

        StatKey incCritBonus = Stat(registry, OFFENCE, "incCritBonus", "치명타 보너스 증가 %", 80, -99, 1000);
        StatKey critBonus = Stat(registry, OFFENCE, "critBonus", "치명타 피해 보너스 %", 100, 0);
        registry.AddScaling(incCritBonus, critBonus, 1, 1, Percent);

        StatKey critHit = Stat(registry, OFFENCE, "critHit", "치명타 피해", 0, 1);
        registry.AddFormula(critHit, (hitDamage, critBonus),
            static (hit, bonus) => int.CreateSaturating((long)hit * (100 + bonus) / 100), name: "치명타 보너스");

        const string ACCURACY = "거리 명중 · 80레벨";
        StatKey baseAccuracy = Stat(registry, ACCURACY, "baseAccuracy", "기본 명중도", 150, 0);
        registry.AddFormula(baseAccuracy, new StatKey[] { level },
            static v => Math.Max(0, (v[0] - 1) * 6), name: "레벨 명중");
        registry.AddScaling(dexterity, baseAccuracy, 1, 6, Flat);

        StatKey distance = Stat(registry, ACCURACY, "distance", "공격 거리 m", 2, 0, 12);
        StatKey effectiveAccuracy = Stat(registry, ACCURACY, "effectiveAccuracy", "거리 보정 명중도", 0, 0);
        registry.AddFormula(effectiveAccuracy, (baseAccuracy, distance), DistanceAccuracy, name: "거리 감쇠");

        // Datamined monsterEvasionTable[80] = 905.
        StatKey enemyEvasion = Stat(registry, ACCURACY, "enemyEvasion", "몬스터 회피 · 80레벨", 905, 0);
        StatKey hitChance = Stat(registry, ACCURACY, "hitChance", "명중 확률 %", 0, 5, 100);
        registry.AddFormula(hitChance, (effectiveAccuracy, enemyEvasion), PlayerHitChance, name: "선형 명중");

        const string DEFENCE = "방어도 · 회피 · 저항력";
        StatKey armour = Stat(registry, DEFENCE, "armour", "방어도", 15000, 0);
        StatKey incomingPhys = Stat(registry, DEFENCE, "incomingPhys", "받는 물리 타격", 3000, 1);
        StatKey physDr = Stat(registry, DEFENCE, "physDr", "방어도 물리 감면 %", 0, 0, 90);
        registry.AddFormula(physDr, (armour, incomingPhys), ArmourReduction, name: "방어도 10×");

        // 7 base evasion + 12000 gear/passives; DEX no longer grants % evasion in PoE 2.
        StatKey evasion = Stat(registry, DEFENCE, "evasion", "회피", 12007, 7);
        // Datamined monsterAccuracyTable[80] = 1964.
        StatKey enemyAccuracy = Stat(registry, DEFENCE, "enemyAccuracy", "몬스터 명중 · 80레벨", 1964, 1);
        StatKey evadeChance = Stat(registry, DEFENCE, "evadeChance", "회피 확률 %", 0, 0, 95);
        registry.AddFormula(evadeChance, (evasion, enemyAccuracy), EvadeChance, name: "몬스터 회피");

        StatKey resPenalty = Stat(registry, DEFENCE, "resPenalty", "액트·엔드게임 페널티 %", -60, -60, 0);
        StatKey maxRes = Stat(registry, DEFENCE, "maxRes", "최대 원소 저항 %", 75, 1, 90);
        StatKey elementalRes = Stat(registry, DEFENCE, "elementalRes", "적용 원소 저항 %", 150, -200, 90);
        registry.AddScaling(resPenalty, elementalRes, 1, 1, Flat);
        registry.AddScaling(maxRes, elementalRes, 1, 1, Max);
    }

    // No penalty up to 2 m, ramping linearly to 90% less accuracy at 9 m+.
    private static int DistanceAccuracy(int acc, int dist)
    {
        int clamped = Math.Clamp(dist, 2, 9);
        return (int)((long)Math.Max(0, acc) * (70 - 9 * (clamped - 2)) / 70);
    }

    private static int PlayerHitChance(int acc, int eva)
    {
        double denominator = acc + Math.Max(0, eva) * 0.3;
        if (acc <= 0 || denominator <= 0)
        {
            return 5;
        }
        return Math.Clamp((int)Math.Round(125.0 * acc / denominator, MidpointRounding.AwayFromZero), 5, 100);
    }

    private static int ArmourReduction(int armour, int raw)
    {
        if (armour <= 0 || raw <= 0)
        {
            return 0;
        }
        return Math.Clamp((int)Math.Round(100.0 * armour / (armour + 10.0 * raw), MidpointRounding.AwayFromZero), 0, 90);
    }

    private static int EvadeChance(int eva, int enemyAcc)
    {
        if (enemyAcc <= 0)
        {
            return 95;
        }
        double denominator = Math.Max(0, eva) + 4.0 * enemyAcc;
        if (denominator <= 0)
        {
            return 0;
        }
        int enemyHit = Math.Clamp((int)Math.Round((1.0 - 0.95 * Math.Max(0, eva) / denominator) * 100.0, MidpointRounding.AwayFromZero), 5, 100);
        return 100 - enemyHit;
    }
}
