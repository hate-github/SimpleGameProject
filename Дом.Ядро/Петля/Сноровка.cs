// Набитая рука (автор 25.12.2026: «Сами последствия мини-игр можно сделать неопытностью
// игрока. То есть, если он новичок в каком-либо действии, то он, вероятнее, получит какую-нибудь
// ссадину или что-нибудь неправильно сделает»). У каждого орудия свой счёт сделанного; чем
// больше сделал, тем реже рука подводит и обдирается. Навыки петли (`МиниИгры.Зона`) помогают
// с первого раза: они переходят из жизни в жизнь, а счёт — нет (ГДД 8: переносятся три вещи).
//
// Ссадина — не рана дома: саднит, стоит капли здоровья и заживает сама; изредка порез глубокий —
// тогда это обычная рана (`NPC.injuries`). Только у героя, мимо `h.rng`; живёт в округе.

using System.Text.Json.Nodes;

namespace Дом.Ядро;

/// <summary>Ссадина: в какой день, на какой руке и где на ней (0…2).</summary>
public readonly record struct Ссадина(int день, bool левая, int место);

public sealed class Сноровка
{
    public const int МЕСТ = 3;

    private readonly SortedDictionary<string, int> _раз = new(StringComparer.Ordinal);
    private readonly List<Ссадина> _ссадины = new();

    public IReadOnlyList<Ссадина> ссадины => _ссадины;

    /// <summary>Сколько раз сделал этим.</summary>
    public int Раз(string чем) => _раз.TryGetValue(чем, out int н) ? н : 0;

    /// <summary>1 — впервые, к нулю — рука набита. <paramref name="лёгкость"/> — навык петли.</summary>
    public double Неопытность(string чем, double лёгкость, РучкиПетли ручки)
        => Math.Exp(-Раз(чем) / ручки["сноровка_раз"]) / Math.Max(1.0, лёгкость);

    /// <summary>Доделал — рука запомнила.</summary>
    public void Сделал(string чем) => _раз[чем] = Раз(чем) + 1;

    /// <summary>Ободрал руку. Ответ — рана дома, если порез глубокий, иначе null.</summary>
    public string? Ободрал(NPC я, bool левая, int день, long зерно, РучкиПетли ручки)
    {
        int номер = _ссадины.Count;
        double Бросок(string что) => Округа.Бросок(зерно, $"ссадина_{что}_{номер}", я.id, день);
        _ссадины.Add(new Ссадина(день, левая, _ссадины.Count(с => с.левая == левая) % МЕСТ));
        // от ссадины не умирают: ниже десяти она здоровье не роняет
        double стоит = ручки["ссадина_здоровье"] * (0.5 + Бросок("сколько"));
        я.health = Math.Max(Math.Min(я.health, 10.0), я.health - стоит);
        if (Бросок("глубоко") >= ручки["ссадина_глубокая"])
            return null;
        string рана = левая ? "порез руки" : "ушиб руки";
        я.injuries.Add(рана);
        return рана;
    }

    /// <summary>Насколько видна: 1 — сегодняшняя, 0 — зажила.</summary>
    public double Видно(bool левая, int место, int день, РучкиПетли ручки)
        => _ссадины.Where(с => с.левая == левая && с.место == место)
                   .Select(с => Math.Clamp(1.0 - (день - с.день) / ручки["ссадина_дней"], 0.0, 1.0))
                   .DefaultIfEmpty(0.0).Max();

    public JsonObject Сложить() => new()
    {
        ["раз"] = new JsonObject(_раз.Select(п => KeyValuePair.Create(п.Key, (JsonNode?)п.Value))),
        ["ссадины"] = new JsonArray(_ссадины.Select(с => (JsonNode?)new JsonArray(с.день, с.левая, с.место)).ToArray()),
    };

    public void Разложить(JsonObject? о)
    {
        _раз.Clear();
        _ссадины.Clear();
        if (о is null)
            return;                                  // старое сохранение: рука ещё ничего не делала
        foreach (var (чем, раз) in о["раз"]!.AsObject())
            _раз[чем] = раз!.GetValue<int>();
        foreach (var с in о["ссадины"]!.AsArray())
            _ссадины.Add(new Ссадина(с![0]!.GetValue<int>(), с[1]!.GetValue<bool>(), с[2]!.GetValue<int>()));
    }
}
