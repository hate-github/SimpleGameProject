// Тридцатый день и прочие концы, которые не просто смерть (23.12.2026, черновик
// сюжета автора): дожил — рассвет, зал и две двери, «играть дальше» и «жить»;
// не дожил никто — тот же зал без гула; рассудок дошёл до невозврата — герой
// не встаёт, и глаз просит одно слово.
//
// Слова и порядок — `data/тридцатый.json`; какой конец был последним, помнит
// наследие (`Сюжет.КОНЕЦ`): вышел в меню посреди зала — вернётся в тот же.

using System.Text.Json.Nodes;
using Дом.Ядро;

namespace Дом.Экран;

/// <summary>Что глаз скажет о доживших и что герой увидит, выбрав «жить».</summary>
public sealed record ДожилиКак(Реплика глаз, IReadOnlyList<ШагЗала> картина);

public sealed class Тридцатый
{
    public const string ФАЙЛ = "тридцатый.json";

    public static readonly IReadOnlySet<string> ДЕЛА = new HashSet<string>(StringComparer.Ordinal)
    {
        "темно", "проснуться", "на_глаз", "встать", "угли", "дверь",                       // общие с залом
        "рассвет", "солнце", "засветить", "остров", "из_света", "вторая_дверь",
        "картина", "кухня", "звонок", "заело", "титры", "в_меню",
        "тихо", "не_греет", "греет", "слово", "следующий",
        "на_остров", "бросить",                                                            // глаз на весь экран
    };

    public static readonly IReadOnlySet<string> СОБЫТИЯ = new HashSet<string>(StringComparer.Ordinal) { "трубка", "титры", "сказал" };

    public static readonly IReadOnlySet<string> МЕТКИ = new HashSet<string>(StringComparer.Ordinal) { "моргнул", "слово", "знает_слово" };

    private static readonly СловаШагов СЛОВА = new(ФАЙЛ, ДЕЛА, СОБЫТИЯ, МЕТКИ);

    public IReadOnlyList<ШагЗала> начало { get; }
    public IReadOnlyList<ШагЗала> впервые { get; }
    public IReadOnlyList<ШагЗала> выбор { get; }
    public IReadOnlyList<ШагЗала> у_света { get; }
    public IReadOnlyList<ШагЗала> дома { get; }
    public IReadOnlyList<ШагЗала> снова { get; }
    public IReadOnlyList<ШагЗала> никто { get; }
    public IReadOnlyList<ШагЗала> не_встаёт { get; }
    /// <summary>Простоял двадцать минут (`Бездействие`): глаз на весь экран — и что потом в зале.</summary>
    public IReadOnlyList<ШагЗала> живой { get; }
    public IReadOnlyList<ШагЗала> живой_впервые { get; }
    public IReadOnlyList<ШагЗала> сломан { get; }
    public IReadOnlyList<ШагЗала> стоял { get; }
    public IReadOnlyList<ШагЗала> стоял_впервые { get; }
    public IReadOnlyDictionary<string, ДожилиКак> концовки { get; }
    /// <summary>Слова титров: «дожили», «один», «счёт», «последняя».</summary>
    public IReadOnlyDictionary<string, string> титры { get; }

    private Тридцатый(JsonObject о)
    {
        IReadOnlyList<ШагЗала> Ш(string ключ) => СЛОВА.Шаги(о[ключ]!.AsArray());
        начало = Ш("начало");
        впервые = Ш("впервые");
        выбор = Ш("выбор");
        у_света = Ш("у_света");
        дома = Ш("дома");
        снова = Ш("снова");
        никто = Ш("никто");
        не_встаёт = Ш("не_встаёт");
        живой = Ш("живой");
        живой_впервые = Ш("живой_впервые");
        сломан = Ш("сломан");
        стоял = Ш("стоял");
        стоял_впервые = Ш("стоял_впервые");
        концовки = о["концовки"]!.AsObject().ToDictionary(к => к.Key,
            к => new ДожилиКак(new Реплика(к.Value!["глаз"]!.GetValue<string>(), СЛОВА.Лицо(к.Value, "лицо")), СЛОВА.Шаги(к.Value["картина"]!.AsArray())),
            StringComparer.Ordinal);
        титры = о["титры"]!.AsObject().ToDictionary(т => т.Key, т => т.Value!.GetValue<string>(), StringComparer.Ordinal);
        if (!концовки.Keys.ToHashSet().SetEquals(Сюжет.ДОЖИЛ))
            throw new InvalidDataException($"{ФАЙЛ}: концовки не те: {string.Join(", ", концовки.Keys)}");
    }

    public static Тридцатый Прочитать(string папка)
        => new(JsonNode.Parse(File.ReadAllText(Path.Combine(папка, ФАЙЛ)))!.AsObject());

    /// <summary>Ход зала после такого конца; null — конец обычный, зал как всегда.
    /// <paramref name="подарок"/> — вторая половина первого зала.</summary>
    public IReadOnlyList<ШагЗала>? Ход(Наследие н, IReadOnlyList<ШагЗала> подарок)
    {
        string? конец = Сюжет.Конец(н.знания);
        if (конец == Сюжет.НЕ_ВСТАЁТ)
            return не_встаёт;
        if (конец == Сюжет.СТОЯЛ)
            return н.был_в_зале ? стоял : стоял_впервые.Concat(подарок).ToList();
        if (конец is null || !концовки.TryGetValue(конец, out var к))
            return null;
        if (н.знания.Contains(Сюжет.ЖИЛ))
            return снова;
        var шаги = начало.Append(ШагЗала.Глаз(к.глаз));
        if (!н.был_в_зале)
            // подарок кончается дверью — она потом, после вопроса
            шаги = шаги.Concat(впервые).Concat(подарок.Where(ш => ш is not { вид: ВидШагаЗала.ДЕЛО, текст: "дверь" }));
        return шаги.Concat(выбор).ToList();
    }

    /// <summary>Глаз на весь экран: шевельнулся игрок или нет.</summary>
    public IReadOnlyList<ШагЗала> Заметил(bool шевельнулся, bool впервые)
        => !шевельнулся ? сломан : впервые ? живой_впервые : живой;

    /// <summary>Герой открыл вторую дверь: свет, картина его конца, кухня, титры.</summary>
    public ХодЗала Жить(Наследие н, HashSet<string> метки, string пол)
        => new(у_света.Concat(концовки[Сюжет.Конец(н.знания)!].картина).Concat(дома).ToList(), метки, пол);
}
