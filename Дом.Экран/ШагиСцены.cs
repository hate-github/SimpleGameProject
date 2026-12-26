// Шаги сцен, которые идут мимо дома: зал между жизнями (`Зал`), и дальше
// по сюжету — белое за воротами, коридор, колония (`Сюжет`). Формат один, слова
// в своём файле у каждого, а закрытые списки (дела, события, метки) — свои:
// незнакомое слово — ошибка файла, а не молча пропущенный шаг.
//
// мысль — герой про себя; глаз — глаз; голос — кто-то ещё («кто»); пауза —
// секунды; дело — что делает место; ждать — чего ждём от игрока; выбор — что
// скажет герой и что будет в ответ. «если» — метки через пробел (все сразу),
// с «!» — наоборот. У реплик глаза всегда есть лицо; «ложь» — договорив, он
// моргает. Больше он не моргает никогда.

using System.Text.Json.Nodes;

namespace Дом.Экран;

public enum ВидШагаЗала { МЫСЛЬ, ГЛАЗ, ГОЛОС, ПАУЗА, ДЕЛО, ЖДАТЬ, ВЫБОР }

/// <summary>Что может сказать герой и что будет в ответ. <paramref name="если"/> —
/// при какой метке это вообще приходит в голову; <paramref name="ключ"/> — что
/// запомнить, раз спросил; <paramref name="хватит"/> — им кончаются расспросы.</summary>
public sealed record ОтветЗалу(string сказать, IReadOnlyList<ШагЗала> ответ, string? если = null, string? ключ = null,
                                bool хватит = false);

/// <summary>Что говорит глаз и с каким лицом.</summary>
public sealed record Реплика(string текст, Настроение лицо);

/// <summary>Шаг сцены. <paramref name="если"/> — метка жизни, при которой он есть;
/// <paramref name="лицо"/> — у реплик глаза; <paramref name="ложь"/> — врёт;
/// <paramref name="кто"/> — чей это голос, если не глаз; <paramref name="все"/> —
/// спросить можно обо всём по очереди: выбор возвращается, пока не «хватит».</summary>
public sealed record ШагЗала(ВидШагаЗала вид, string текст, double секунд, string? если, IReadOnlyList<ОтветЗалу> выбор,
                             Настроение лицо = Настроение.ПОКОЙ, bool ложь = false, string? кто = null, bool все = false)
{
    public static ШагЗала Глаз(Реплика р) => new(ВидШагаЗала.ГЛАЗ, р.текст, 0, null, Array.Empty<ОтветЗалу>(), р.лицо);
    public static ШагЗала Дело(string что) => new(ВидШагаЗала.ДЕЛО, что, 0, null, Array.Empty<ОтветЗалу>());
    public static ШагЗала Пауза(double с) => new(ВидШагаЗала.ПАУЗА, "", с, null, Array.Empty<ОтветЗалу>());
    public static ШагЗала Выбор(IReadOnlyList<ОтветЗалу> что) => new(ВидШагаЗала.ВЫБОР, "", 0, null, что);
}

/// <summary>Чем сцены файла <paramref name="файл"/> умеют говорить с узлом.</summary>
public sealed record СловаШагов(string файл, IReadOnlySet<string> дела, IReadOnlySet<string> события, IReadOnlySet<string> метки)
{
    /// <summary>Лицо реплики. Забытое — ошибка файла: глаз без лица говорил бы
    /// с тем, что осталось от прошлой строки.</summary>
    public Настроение Лицо(JsonNode о, string ключ)
        => о[ключ]?.GetValue<string>() is { } л && л == л.ToLowerInvariant() && Enum.TryParse(л.ToUpperInvariant(), out Настроение н)
            && Enum.IsDefined(н) ? н
            : throw new InvalidDataException($"{файл}: у реплики нет лица или оно незнакомое: {о.ToJsonString()}");

    public IReadOnlyList<ШагЗала> Шаги(JsonArray а) => а.Select(x => Шаг(x!.AsObject())).ToList();

    private string? Если(JsonNode о)
    {
        string? если = о["если"]?.GetValue<string>();
        foreach (string м in если?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>())
            if (!метки.Contains(м.TrimStart('!')))
                throw new InvalidDataException($"{файл}: неизвестная метка «{м}»");
        return если;
    }

    public ОтветЗалу Ответ(JsonNode о)
        => new(о["сказать"]!.GetValue<string>(), Шаги(о["ответ"]!.AsArray()), Если(о), о["ключ"]?.GetValue<string>(),
               о["хватит"]?.GetValue<bool>() == true);

    private ШагЗала Шаг(JsonObject о)
    {
        string? если = Если(о);
        var виды = о.Select(п => п.Key).Where(к => к is not ("если" or "лицо" or "ложь" or "кто" or "все")).ToList();
        if (виды.Count != 1)
            throw new InvalidDataException($"{файл}: в шаге не одно дело, а {виды.Count}: {о.ToJsonString()}");
        var пусто = Array.Empty<ОтветЗалу>();
        string С() => о[виды[0]]!.GetValue<string>();
        bool ложь = о["ложь"]?.GetValue<bool>() == true;
        if (ложь && виды[0] != "глаз")
            throw new InvalidDataException($"{файл}: врёт только глаз: {о.ToJsonString()}");
        return виды[0] switch
        {
            "мысль" => new(ВидШагаЗала.МЫСЛЬ, С(), 0, если, пусто),
            "глаз" => new(ВидШагаЗала.ГЛАЗ, С(), 0, если, пусто, Лицо(о, "лицо"), ложь),
            "голос" => new(ВидШагаЗала.ГОЛОС, С(), 0, если, пусто, кто: о["кто"]?.GetValue<string>()
                           ?? throw new InvalidDataException($"{файл}: чей это голос: {о.ToJsonString()}")),
            "пауза" => new(ВидШагаЗала.ПАУЗА, "", о["пауза"]!.GetValue<double>(), если, пусто),
            "дело" when дела.Contains(С()) => new(ВидШагаЗала.ДЕЛО, С(), 0, если, пусто),
            "ждать" when события.Contains(С()) => new(ВидШагаЗала.ЖДАТЬ, С(), 0, если, пусто),
            "выбор" => Выбор(о, если),
            _ => throw new InvalidDataException($"{файл}: неизвестный шаг {о.ToJsonString()}"),
        };
    }

    private ШагЗала Выбор(JsonObject о, string? если)
    {
        var ответы = о["выбор"]!.AsArray().Select(x => Ответ(x!)).ToList();
        bool все = о["все"]?.GetValue<bool>() == true;
        if (ответы.Count(в => в.хватит) != (все ? 1 : 0))
            throw new InvalidDataException($"{файл}: расспросы кончаются одним «хватит»: {о.ToJsonString()}");
        return new(ВидШагаЗала.ВЫБОР, "", 0, если, ответы, все: все);
    }
}

/// <summary>
/// Ход сцены: по шагам, с выбором и ожиданием. Узел спрашивает текущий шаг,
/// показывает его и зовёт `Дальше`; ответ игрока вставляет свои шаги сразу
/// за выбором.
/// </summary>
public sealed class ХодЗала
{
    private readonly List<ШагЗала> _шаги;
    private readonly HashSet<string> _метки;
    private readonly string _пол;
    private readonly HashSet<string> _заранее = new(StringComparer.Ordinal);
    private int _i;

    public ХодЗала(IReadOnlyList<ШагЗала> шаги, HashSet<string> метки, string пол)
    {
        _шаги = шаги.ToList();
        _метки = метки;
        _пол = пол;
        Пропустить();
    }

    /// <summary>Шаг сейчас — слова уже в роде героя; null — ход кончился.</summary>
    public ШагЗала? шаг => _i >= _шаги.Count ? null
        : _шаги[_i] with { текст = Зал.По_роду(_шаги[_i].текст, _пол) };

    private List<ОтветЗалу> Можно => _шаги[_i].выбор.Where(о => Есть(о.если)).ToList();

    /// <summary>Что можно сказать на шаге «выбор».</summary>
    public IReadOnlyList<string> сказать
        => _i >= _шаги.Count ? Array.Empty<string>() : Можно.Select(о => Зал.По_роду(о.сказать, _пол)).ToList();

    private bool Есть(string? если)
        => если is null || если.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .All(м => м.StartsWith('!') ? !_метки.Contains(м[1..]) : _метки.Contains(м));

    private void Пропустить()
    {
        // шаг не про эту жизнь — мимо; выбор, где выбирать не из чего, — тоже;
        // чего ждут — уже сделано, пока говорили (`Случилось`) — и его мимо
        while (_i < _шаги.Count && (!Есть(_шаги[_i].если) || _шаги[_i].вид == ВидШагаЗала.ВЫБОР && Можно.Count == 0
                                    || _шаги[_i].вид == ВидШагаЗала.ЖДАТЬ && _заранее.Remove(_шаги[_i].текст)))
            _i++;
    }

    /// <summary>Шаг сделан.</summary>
    public void Дальше()
    {
        if (_i >= _шаги.Count)
            return;
        _i++;
        Пропустить();
    }

    /// <summary>Герой выбрал, что сказать; ответ — что об этом запомнить.</summary>
    public string? Выбрать(int номер)
    {
        if (_i >= _шаги.Count || _шаги[_i].вид != ВидШагаЗала.ВЫБОР)
            return null;
        var можно = Можно;
        var о = можно[Math.Clamp(номер, 0, можно.Count - 1)];
        var ш = _шаги[_i];
        _шаги.InsertRange(_i + 1, ш.все && !о.хватит ? о.ответ.Append(ш with { выбор = ш.выбор.Where(в => !ReferenceEquals(в, о)).ToList() }) : о.ответ);
        Дальше();
        return о.ключ;
    }

    /// <summary>С этой минуты есть и такая метка: дальше шаги смотрят и на неё.</summary>
    public void Метка(string м) => _метки.Add(м);

    /// <summary>Игрок сделал то, чего ждали? Ждут другого — ничего. А если ещё
    /// говорят и следующим ждут именно этого — запомнить: поднял коробок, пока
    /// глаз договаривал «подними», и зал стоял навсегда (автор, 26.12, № 77).</summary>
    public bool Случилось(string что)
    {
        if (шаг is not { вид: ВидШагаЗала.ЖДАТЬ } ш)
        {
            if (_шаги.Skip(_i).FirstOrDefault(ш => ш.вид is ВидШагаЗала.ЖДАТЬ or ВидШагаЗала.ВЫБОР && Есть(ш.если)) is { вид: ВидШагаЗала.ЖДАТЬ } ждут && ждут.текст == что)
                _заранее.Add(что);
            return false;
        }
        if (ш.текст != что)
            return false;
        Дальше();
        return true;
    }
}
