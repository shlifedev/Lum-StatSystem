#nullable enable
using System;
using static Lumera.Stats.EStatOperation;

namespace Lumera.Stats.Playground.Samples;

/// <summary>
/// Models a level 85 Diablo II Expansion/Resurrected Paladin across life, Expansion shield block,
/// Paladin ToHitFactor (+20) attack rating and chance to hit, Grief + off-weapon enhanced damage,
/// 25 FPS sub-frame FCR diminishing returns, and Hell elemental resistance caps.
/// </summary>
internal sealed class Game04Diablo2 : GrowthSource
{
    public Game04Diablo2() : base("04 · Diablo II 팔라딘")
    {
    }

    protected override void Register(StatRegistry<int> registry)
    {
        const string ATTRIBUTES = "팔라딘 · 85레벨";
        StatKey level = Stat(registry, ATTRIBUTES, "level", "캐릭터 레벨", 85, 1, 99);
        StatKey strength = Stat(registry, ATTRIBUTES, "strength", "힘", 130, 25, 500);
        StatKey dexterity = Stat(registry, ATTRIBUTES, "dexterity", "민첩", 149, 20, 500);
        StatKey vitality = Stat(registry, ATTRIBUTES, "vitality", "활력", 325, 25, 600);

        const string SURVIVAL = "생명력과 방패 막기";
        StatKey boLevel = Stat(registry, SURVIVAL, "boLevel", "전투 지시 레벨", 12, 0, 40);
        StatKey boBonus = Stat(registry, SURVIVAL, "boBonus", "전투 지시 %", 0, 0);
        registry.AddFormula(boBonus, new StatKey[] { boLevel },
            static v => v[0] > 0 ? 32 + 3 * v[0] : 0, name: "전투 지시");

        StatKey maxLife = Stat(registry, SURVIVAL, "maxLife", "최대 생명력", 0, 1);
        registry.AddFormula(maxLife, (level, vitality),
            static (lvl, vit) => int.CreateSaturating(55L + (lvl - 1L) * 2 + (vit - 25L) * 3),
            name: "팔라딘 성장");
        registry.AddScaling(boBonus, maxLife, 1, 1, Percent);

        // Sacred Targe (60%) + Level 20 Holy Shield (+35%) = 95% shield block.
        StatKey shieldBlock = Stat(registry, SURVIVAL, "shieldBlock", "방패+신성한 방패 막기 %", 95, 0, 150);
        StatKey blockChance = Stat(registry, SURVIVAL, "blockChance", "최종 막기 확률 %", 0, 0, 75);
        registry.AddFormula(blockChance, (shieldBlock, dexterity, level), BlockChance, name: "막기 공식");

        const string COMBAT = "명중과 물리 피해";
        StatKey targetLevel = Stat(registry, COMBAT, "targetLevel", "대상 레벨", 85, 1, 110);
        StatKey targetDef = Stat(registry, COMBAT, "targetDef", "대상 방어력", 1500, 0);
        StatKey arBonus = Stat(registry, COMBAT, "arBonus", "명중률 보너스 %", 335, 0);
        StatKey attackRating = Stat(registry, COMBAT, "attackRating", "명중률", 500, 0);
        // Paladin ToHitFactor is +20: (Dex - 7) * 5 + 20 = 5 * Dex - 15.
        registry.AddFormula(attackRating, new StatKey[] { dexterity },
            static v => Math.Max(0, 5 * v[0] - 15), name: "팔라딘 기본 명중");
        registry.AddScaling(arBonus, attackRating, 1, 1, Percent);

        StatKey hitChance = Stat(registry, COMBAT, "hitChance", "명중 확률 %", 0, 5, 95);
        registry.AddFormula(hitChance, (attackRating, targetDef, level, targetLevel), ChanceToHit, name: "명중 공식");

        // Lv 20 Fanaticism (+373%) + Fortitude (+300%) = +673% off-weapon ED; Grief Phase Blade avg 33 + 370 = 403.
        StatKey offEd = Stat(registry, COMBAT, "offEd", "장비·오라 증뎀 %", 673, 0);
        StatKey physDamage = Stat(registry, COMBAT, "physDamage", "물리 한 타 피해", 403, 1);
        registry.AddScaling(strength, physDamage, 1, 1, Percent);
        registry.AddScaling(offEd, physDamage, 1, 1, Percent);

        const string CASTING = "시전 프레임 · 25 FPS";
        StatKey fcr = Stat(registry, CASTING, "fcr", "빠른 시전 속도 %", 74, 0, 200);
        StatKey efcr = Stat(registry, CASTING, "efcr", "유효 시전 속도 %", 0, 0, 75);
        registry.AddFormula(efcr, new StatKey[] { fcr },
            static v => v[0] <= 0 ? 0 : (int)Math.Min(75L, 120L * v[0] / (120L + v[0])), name: "점감");

        StatKey castFrames = Stat(registry, CASTING, "castFrames", "시전 프레임", 0, 1);
        registry.AddFormula(castFrames, new StatKey[] { efcr }, static v => CastFrames(v[0]), name: "25 FPS");

        const string RESIST = "지옥 저항력";
        StatKey resPenalty = Stat(registry, RESIST, "resPenalty", "난이도 저항 페널티 %", -100, -100, 0);
        StatKey maxRes = Stat(registry, RESIST, "maxRes", "최대 저항 상한 %", 75, 1, 95);
        StatKey resistance = Stat(registry, RESIST, "resistance", "적용 원소 저항 %", 190, -100, 95);
        registry.AddScaling(resPenalty, resistance, 1, 1, Flat);
        registry.AddScaling(maxRes, resistance, 1, 1, Max);
    }

    private static int BlockChance(int block, int dex, int lvl)
    {
        if (lvl <= 0 || dex <= 15 || block <= 0)
        {
            return 0;
        }
        return (int)Math.Clamp((long)block * (dex - 15) / (2L * lvl), 0, 75);
    }

    private static int ChanceToHit(int ar, int def, int alvl, int dlvl)
    {
        long levelSum = (long)alvl + dlvl;
        if (alvl <= 0 || levelSum <= 0)
        {
            return 5;
        }
        long ratingSum = (long)ar + def;
        long raw = ratingSum <= 0
            ? 200L * alvl / levelSum
            : 200L * ar * alvl / (ratingSum * levelSum);
        return (int)Math.Clamp(raw, 5, 95);
    }

    // Paladin base casting FramesPerDirection = 16, AnimationSpeed = 256.
    private static int CastFrames(int effectiveFcr)
    {
        long speed = 256L * (100L + effectiveFcr) / 100;
        return (int)((256L * 16 + speed - 1) / speed - 1);
    }
}
