// Голос героя в узле (23.12.2026; слова — `data/голос.json`, выбор — `Дом.Экран.ГолосГероя`):
// кто герой сейчас, что он об этом думает и который раз. Счёт — за жизнь;
// с каждой новой жизнью круг начинается со следующей фразы.

using Godot;
using Дом.Ядро;
using Дом.Экран;

namespace Дом.Годот;

public partial class ДомУзел
{
    private ГолосГероя? _голос;
    private ГолосГероя Голос_ => _голос ??= ГолосГероя.Прочитать(Пути.Данные);
    private readonly Dictionary<string, int> _голос_раз = new(System.StringComparer.Ordinal);

    private bool До_метели => _пролог is not null;
    private int День_сейчас => _пролог?.день ?? _партия?.сеанс.дом.day ?? 0;
    private int Голос_с => System.Math.Max(0, _наследие.жизней - 1);

    /// <summary>Герой, каким он сейчас думает: метель, прожитые жизни, рассудок, тело, пол.</summary>
    private КтоГоворит Кто_говорит(params string[] признаки)
    {
        var я = _партия!.сеанс.я;
        bool болен = Округа_?.заражение.Стадия(я.id) is Стадия.БОЛЕН or Стадия.ТЯЖЕЛО;
        return new КтоГоворит(До_метели, _наследие.жизней, Рассудок.Где(_наследие.рассудок, _ручки),
                              болен ? "болен" : Беседы.Нужда(я), я.sex, признаки);
    }

    /// <summary>Что герой думает о поводе сейчас — и в следующий раз подумает другое.
    /// null — нечего.</summary>
    private string? Голос_о(string повод, params string[] признаки)
    {
        if (_партия is null)
            return null;
        return Голос_.Сказать(повод, Кто_говорит(признаки), Который_раз(повод) + Голос_с);
    }

    /// <summary>Который раз герой делает это за жизнь: слова идут по кругу.</summary>
    private int Который_раз(string что)
    {
        int раз = _голос_раз.GetValueOrDefault(что);
        _голос_раз[что] = раз + 1;
        return раз;
    }

    /// <summary>Подумать вслух: строка с тире внизу; сказать нечего — молчит.</summary>
    private void Подумать(string повод, double секунд, params string[] признаки)
    {
        if (Голос_о(повод, признаки) is string слова)
            На_ходу("— " + слова, секунд);
    }

    /// <summary>Первая из фраз повода, которой в этой жизни ещё не было; все сказаны — null.</summary>
    private string? Новое_о(string повод, HashSet<string> было)
    {
        var из = Голос_.Подходят(повод, Кто_говорит());
        return Enumerable.Range(0, из.Count).Select(i => из[(i + Голос_с) % из.Count]).FirstOrDefault(с => !было.Contains(с));
    }

    /// <summary>Проба (только песочница): что герой подумает о поводе <paramref name="раз"/> раз подряд.</summary>
    public string Проба_голос(string повод, int раз, string признаки)
        => !Пути.Песочница || _партия is null ? "не песочница"
         : повод + ": " + string.Join(" / ", Enumerable.Range(0, раз).Select(_ => Голос_о(повод, признаки.Split(' ', System.StringSplitOptions.RemoveEmptyEntries)) ?? "молчит"));
}
