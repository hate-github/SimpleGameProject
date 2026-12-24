// Ролики дел (24.12.2026; автор: «когда мини-игры выполнялись сами из-за навыка
// персонажа, иногда проскакивали реальные ролики этого действа, где-то с 10%
// шансом… в первый раз проигрывания видео будет наложен звук с продиктованной
// цифрой, дальше этот звук проигрываться не будет… собрать пароль»).
//
// Здесь — правило без движка: какому делу какой ролик, выпал ли и говорить ли
// цифру. Данные — `data/ролики.json`, показывает `Дом.Годот.РоликUI`. Дома это
// не касается: ни часов, ни исхода ролик не меняет, бросок — не из дома.

using System.Text.Json;

namespace Дом.Экран;

/// <summary>Ролик дела: файл без расширения, цифра и сценки, к которым он идёт.</summary>
public sealed record РоликДела(string ролик, int цифра, IReadOnlyList<string> ключи);

public sealed class Ролики
{
    public const string ФАЙЛ = "ролики.json";

    /// <summary>Папка съёмок рядом с данными и папка голоса в ней.</summary>
    public const string ПАПКА = "ролики", ЦИФРЫ = "цифры";

    /// <summary>Ключ взлома: у сценок замка своих ключей нет — их решает инструмент.</summary>
    public const string ВЗЛОМ = "взлом";

    public double шанс { get; private init; }
    public double секунд { get; private init; }
    public IReadOnlyList<РоликДела> дела { get; private init; } = Array.Empty<РоликДела>();

    /// <summary>Сценки, к которым съёмки нет и не просили: новая цифра — длиннее пароль, это решает автор.</summary>
    public IReadOnlyList<string> без_ролика { get; private init; } = Array.Empty<string>();

    /// <summary>Чьи цифры уже сказаны: в этой игре их больше не слышно.</summary>
    public HashSet<string> сказаны { get; } = new(StringComparer.Ordinal);

    public static Ролики Прочитать(string каталог)
    {
        string путь = Path.Combine(каталог, ФАЙЛ);
        if (!File.Exists(путь))
            return new Ролики();
        using var док = JsonDocument.Parse(File.ReadAllText(путь));
        var о = док.RootElement;
        return new Ролики
        {
            шанс = о.GetProperty("шанс").GetDouble(),
            секунд = о.GetProperty("секунд").GetDouble(),
            дела = о.GetProperty("дела").EnumerateArray().Select(д => new РоликДела(
                д.GetProperty("ролик").GetString()!, д.GetProperty("цифра").GetInt32(),
                д.GetProperty("ключи").EnumerateArray().Select(к => к.GetString()!).ToArray())).ToArray(),
            без_ролика = о.GetProperty("без_ролика").EnumerateArray().Select(к => к.GetString()!).ToArray(),
        };
    }

    /// <summary>Ролик к сценке <paramref name="ключ"/> — или его нет.</summary>
    public РоликДела? Для(string? ключ)
    {
        if (ключ is not null && Ломаемое.Из_ключа(ключ) is not null)
            ключ = "разбор";                           // что ни ломают и чем — съёмка одна
        return ключ is null ? null : дела.FirstOrDefault(д => д.ключи.Contains(ключ));
    }

    /// <summary>Показать ли: <paramref name="бросок"/> — от нуля до единицы.</summary>
    public bool Выпал(double бросок) => бросок < шанс;

    /// <summary>Сказать ли цифру этого ролика — один раз за игру. Нет записи
    /// голоса (<paramref name="есть_голос"/>) — не сказана и ждёт.</summary>
    public bool Сказать(РоликДела р, bool есть_голос) => есть_голос && сказаны.Add(р.ролик);
}
