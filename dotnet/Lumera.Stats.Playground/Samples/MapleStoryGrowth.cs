#nullable enable
using System;
using static Lumera.Stats.EStatOperation;

namespace Lumera.Stats.Playground.Samples;

/// <summary>
/// Models a STR class with all six Arcane Symbols and unspent Hyper Stat points assigned to Arcane Force.
/// All regular AP after level 200 goes into STR. The subtotal excludes other gear, buffs and job advancement bonuses.
/// </summary>
internal sealed class Game01MapleStory : GrowthSource
{
    public Game01MapleStory() : base("01 · MapleStory")
    {
    }

    protected override void Register(StatRegistry<int> registry)
    {
        const string GROWTH = "성장 · STR 직업";
        StatKey level = Stat(registry, GROWTH, "level", "캐릭터 레벨", 240, 235, 300);
        StatKey start = Stat(registry, GROWTH, "startStr", "200레벨 STR", 1018);
        StatKey ap = Stat(registry, GROWTH, "earnedAp", "200 이후 획득 AP");
        registry.AddFormula(ap, new StatKey[] { level }, static v => (v[0] - 200) * 5, name: "AP");
        StatKey strength = Stat(registry, GROWTH, "baseStr", "AP 반영 STR");
        registry.AddScaling(start, strength, 1, 1, Flat);
        registry.AddScaling(ap, strength, 1, 1, Flat);

        const string HYPER = "하이퍼 스탯";
        StatKey budget = Stat(registry, HYPER, "budget", "누적 포인트");
        registry.AddFormula(budget, new StatKey[] { level }, static v => HyperPoints(v[0]), name: "누적");
        StatKey spent = Stat(registry, HYPER, "spent", "타 항목 투자", 570);
        StatKey rank = Stat(registry, HYPER, "rank", "포스 투자 레벨", 0, 0, 15);
        registry.AddFormula(rank, (budget, spent), static (total, used) => AffordableRank(total - used), name: "최대 투자");
        StatKey hyperForce = Stat(registry, HYPER, "hyperForce", "하이퍼 포스");
        registry.AddFormula(hyperForce, new StatKey[] { rank },
            static v => 5 * (v[0] + Math.Max(0, v[0] - 10)), name: "단계 보너스");

        const string SYMBOLS = "아케인심볼 · 레벨";
        StatKey journey = Stat(registry, SYMBOLS, "journey", "소멸의 여로", 10, 1, 20);
        StatKey chuchu = Stat(registry, SYMBOLS, "chuchu", "츄츄 아일랜드", 9, 1, 20);
        StatKey lachelein = Stat(registry, SYMBOLS, "lachelein", "레헬른", 8, 1, 20);
        StatKey arcana = Stat(registry, SYMBOLS, "arcana", "아르카나", 7, 1, 20);
        StatKey morass = Stat(registry, SYMBOLS, "morass", "모라스", 6, 1, 20);
        StatKey esfera = Stat(registry, SYMBOLS, "esfera", "에스페라", 5, 1, 20);

        // An equipped symbol starts at 30 force and 300 STR, then adds 10 force and 100 STR per level.
        const string TOTALS = "심볼과 주스탯";
        StatKey symbols = Stat(registry, TOTALS, "symbolForce", "심볼 포스", 120);
        StatKey[] equipped = [journey, chuchu, lachelein, arcana, morass, esfera];
        foreach (StatKey symbol in equipped)
        {
            registry.AddScaling(symbol, symbols, 1, 10, Flat);
        }
        StatKey symbolStr = Stat(registry, TOTALS, "symbolStr", "심볼 STR");
        registry.AddScaling(symbols, symbolStr, 1, 10, Flat);
        StatKey subtotal = Stat(registry, TOTALS, "str", "STR 소계");
        registry.AddScaling(strength, subtotal, 1, 1, Flat);
        registry.AddScaling(symbolStr, subtotal, 1, 1, Flat);

        const string FIELD = "아케인리버 사냥터";
        StatKey force = Stat(registry, FIELD, "force", "아케인포스");
        registry.AddScaling(symbols, force, 1, 1, Flat);
        registry.AddScaling(hyperForce, force, 1, 1, Flat);
        StatKey required = Stat(registry, FIELD, "required", "요구 포스", 480, 1);
        StatKey ratio = Stat(registry, FIELD, "ratio", "충족률 %");
        registry.AddFormula(ratio, (force, required),
            static (owned, need) => int.CreateSaturating((long)owned * 100 / need), name: "포스 비율");
        StatKey dealt = Stat(registry, FIELD, "dealt", "주는 피해 %");
        StatKey taken = Stat(registry, FIELD, "taken", "받는 피해 %");
        StatKey[] ratioInput = [ratio];
        registry.AddFormula(dealt, ratioInput, static v => FieldRates(v[0]).Dealt, name: "사냥터");
        registry.AddFormula(taken, ratioInput, static v => FieldRates(v[0]).Taken, name: "사냥터");
    }

    private static int HyperPoints(int level)
    {
        int count = level - 140 + 1;
        int decades = count / 10;
        return 5 * decades * (decades + 5) + count % 10 * (decades + 3);
    }

    private static int AffordableRank(int points)
    {
        ReadOnlySpan<int> cumulative = [1, 3, 7, 15, 25, 40, 60, 85, 115, 150, 200, 265, 345, 440, 550];
        int rank = 0;
        while (rank < cumulative.Length && points >= cumulative[rank])
        {
            rank++;
        }
        return rank;
    }

    private static (int Dealt, int Taken) FieldRates(int ratio) => ratio switch
    {
        < 10 => (10, 280),
        < 30 => (30, 240),
        < 50 => (60, 180),
        < 70 => (70, 160),
        < 100 => (80, 140),
        < 110 => (100, 100),
        < 130 => (110, 80),
        < 150 => (130, 40),
        _ => (150, 0)
    };
}
