// Вещи-баги на острове (23.12.2026, замысел автора: «на острове все вещи, которые
// не принадлежат или являются багами, будут там появляться… нашёл последнюю —
// и сразу очутился на острове»; дальше гигантская дверь и истинная концовка).
//
// Найденное помнит наследие («сюжет:вещь:ключ»), поэтому вещи копятся через
// жизни. Список — `data/вещи_острова.json`; там же сколько вещей автор ещё
// не придумал: пока не ноль, собрать все нельзя.

using System.Text.Json.Nodes;

namespace Дом.Экран;

public sealed class ВещиОстрова
{
    public const string ФАЙЛ = "вещи_острова.json";
    /// <summary>Знание «вещь найдена»: «сюжет:вещь:ключ».</summary>
    public const string ВЕЩЬ = Сюжет.ПРИСТАВКА + "вещь:";

    public IReadOnlyList<string> ключи { get; }
    public int не_придумано { get; }

    public ВещиОстрова(IReadOnlyList<string> ключи, int не_придумано)
    {
        if (ключи.Distinct(StringComparer.Ordinal).Count() != ключи.Count || ключи.Any(к => к.Length == 0 || к.Contains(':')))
            throw new InvalidDataException($"{ФАЙЛ}: ключ вещи повторён, пуст или с двоеточием");
        if (не_придумано < 0 || ключи.Count + не_придумано > МЕСТА.Count)
            throw new InvalidDataException($"{ФАЙЛ}: вещей {ключи.Count} и ещё {не_придумано}, а мест на острове {МЕСТА.Count}");
        (this.ключи, this.не_придумано) = (ключи, не_придумано);
    }

    public static ВещиОстрова Прочитать(string папка)
    {
        var о = JsonNode.Parse(File.ReadAllText(Path.Combine(папка, ФАЙЛ)))!.AsObject();
        return new(о["вещи"]!.AsArray().Select(в => в!["ключ"]!.GetValue<string>()).ToList(), о["не_придумано"]!.GetValue<int>());
    }

    /// <summary>Что из списка уже найдено — в порядке списка: у каждой вещи своё место.</summary>
    public IReadOnlyList<(string ключ, int место)> Найдены(IReadOnlySet<string> знания)
        => ключи.Select((к, i) => (к, i)).Where(в => знания.Contains(ВЕЩЬ + в.к)).ToList();

    /// <summary>Собраны ли все: ни одной не осталось — ни в мире, ни у автора в голове.</summary>
    public bool Все(IReadOnlySet<string> знания)
        => не_придумано == 0 && ключи.Count > 0 && ключи.All(к => знания.Contains(ВЕЩЬ + к));

    /// <summary>Места на острове: по бокам, мимо чаш, дверей и дороги к ним.</summary>
    public static readonly IReadOnlyList<(float x, float z)> МЕСТА = new[]
    {
        (-6.0f, 0.4f), (6.0f, 0.4f), (-4.4f, 3.7f), (4.4f, 3.7f), (-5.6f, -2.0f), (5.6f, -2.0f), (-2.6f, 5.6f), (2.6f, 5.6f),
    };

    // ------------------------------------------------------------------ врата

    /// <summary>Гигантская дверь: где стоит, ширина и высота проёма, м. Порог — на острове,
    /// полотно выше всего, что на нём есть.</summary>
    public const float ВРАТА_Z = -5.6f, ВРАТА_ШИРИНА = 6.0f, ВРАТА_ВЫСОТА = 12f;
    /// <summary>Подошёл ближе этого — пошли створки.</summary>
    public const float ВРАТА_ПОДОШЁЛ = 2.6f;
    /// <summary>Открываются столько, с.</summary>
    public const double ВРАТА_ХОД = 5.0;

    public static bool У_врат(float x, float z) => MathF.Abs(x) < ВРАТА_ШИРИНА / 2 + 0.5f && z - ВРАТА_Z < ВРАТА_ПОДОШЁЛ;
}
