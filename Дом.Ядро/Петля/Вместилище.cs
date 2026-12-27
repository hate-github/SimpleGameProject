// Вместилище — место, которое открывают и в котором роются руками (27.12.2026, замечания
// автора № 14 и № 32): пакет, оставленный дома на полу («эти пакеты будут доп местами для
// хранений в квартире»), и обысканный шкаф в чужой квартире («открывается его окошко, я могу
// забрать из него то что мне нужно, а также положить то что мне не нужно»).
//
// Внутри — числа, как в доме, еда — вещами (`Продукты`), инструменты — по id. Открыто бывает
// одно (`Открыть`): пока открыто, оно — ещё одно место для рук (`Лежит.ТУТ`), и всё
// перекладывание идёт теми же правилами (`Перекладывание`, `Продукты.Переложить`). Закрыли —
// сумма еды вещами по-прежнему равна числу «еда», и банки старятся, когда откроют снова.
//
// Дом о нём не знает: в шкафу этого нет, и съесть из него сам герой не догадается.

using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

namespace Дом.Ядро;

public sealed class Вместилище
{
    private const double ТОЧНО = 1e-9;

    private readonly Словарь<string, double> _вещи = Словари.Числа();
    private readonly SortedDictionary<string, double> _инструменты = new(StringComparer.Ordinal);    // и сколько места просит
    private readonly List<Продукт> _еда = new();

    public Вместилище(string имя, double мест, string откуда, int день)
        => (this.имя, this.мест, this.откуда, this.день) = (имя, мест, откуда, день);

    /// <summary>Как зовётся в окне: «пакет», «сервант».</summary>
    public string имя { get; }

    /// <summary>Сколько влезает.</summary>
    public double мест { get; }

    /// <summary>Какая тут бывает еда — ключ «откуда» в `еда.json`.</summary>
    public string откуда { get; }

    /// <summary>Когда его последний раз трогали: до этого дня состарена еда.</summary>
    public int день { get; private set; }

    /// <summary>Дошёл до него в этот день: еда постояла, пока его не было.</summary>
    public void Тронул(int сегодня)
    {
        foreach (var п in _еда)
            Продукты.Состарить(п, Math.Max(0, сегодня - день));
        день = сегодня;
    }

    /// <summary>Кладут ли сюда инструмент: в чужой кладовой им распоряжается дом, а он инструментов не знает.</summary>
    public bool с_инструментом { get; init; } = true;

    public IReadOnlyList<string> ресурсы => _вещи.Ключи;
    public IReadOnlyCollection<string> инструменты => _инструменты.Keys;
    public bool пусто => _вещи.Ключи.Count == 0 && _инструменты.Count == 0;

    public double Сколько(string ресурс) => _вещи.Взять(ресурс, 0.0);

    /// <summary>Сколько занято: числа и место под инструмент.</summary>
    public double занято => Util.Sum(_вещи.Ключи.Select(р => _вещи[р])) + _инструменты.Values.Sum();

    public double свободно => Math.Max(0.0, мест - занято);

    /// <summary>Что внутри — числами: копия.</summary>
    public Словарь<string, double> Числа()
    {
        var @out = Словари.Числа();
        foreach (string р in _вещи.Ключи)
            @out[р] = _вещи[р];
        return @out;
    }

    public void Добавить(string ресурс, double сколько)
    {
        if (сколько > ТОЧНО)
            _вещи[ресурс] = Сколько(ресурс) + сколько;
    }

    public void Добавить(Словарь<string, double> что)
    {
        foreach (string р in что.Ключи)
            Добавить(р, что[р]);
    }

    public double Вынуть(string ресурс, double сколько)
    {
        сколько = Math.Min(сколько, Сколько(ресурс));
        if (сколько <= 0.0)
            return 0.0;
        _вещи[ресурс] = Сколько(ресурс) - сколько;
        if (_вещи[ресурс] <= ТОЧНО)
            _вещи.Убрать(ресурс);
        return сколько;
    }

    public bool Положить(string id, double места) => _инструменты.TryAdd(id, места);
    public bool Вынуть(string id) => _инструменты.Remove(id);

    /// <summary>Еда, что лежит внутри, вещами — список один и тот же, пока открыто и пока закрыто.</summary>
    internal List<Продукт> еда => _еда;

    /// <summary>Лежит ли здесь эта вещь.</summary>
    public bool Лежит(Продукт п) => _еда.Contains(п);

    /// <summary>Пропало всё, что было.</summary>
    public void Опустошить()
    {
        _вещи.Очистить();
        _инструменты.Clear();
        _еда.Clear();
    }

    // ------------------------------------------------------------ открыто у героя

    private static readonly ConditionalWeakTable<NPC, Вместилище> _открыты = new();

    /// <summary>Что герой сейчас открыл, — или null.</summary>
    public static Вместилище? У(NPC? я) => я is not null && _открыты.TryGetValue(я, out var в) ? в : null;

    /// <summary>Открыть: еда внутри состарена до сегодня, и вещей в ней ровно на число.</summary>
    public void Открыть(House h, NPC я)
    {
        _открыты.AddOrUpdate(я, this);
        Тронул(h.day);
        Продукты.У(я)?.Открыли(this);
    }

    public static void Закрыть(NPC я)
    {
        _открыты.Remove(я);
        Продукты.У(я)?.Закрыли();
    }

    // ------------------------------------------------------------ сохранение игры

    public JsonObject Сложить() => new()
    {
        ["имя"] = имя,
        ["мест"] = мест,
        ["откуда"] = откуда,
        ["день"] = день,
        ["вещи"] = Карман.Числа_в(_вещи.Ключи.Select(к => new KeyValuePair<string, double>(к, _вещи[к]))),
        ["инструменты"] = Карман.Числа_в(_инструменты),
        ["еда"] = Продукты.Вещи_в(_еда),
    };

    public static Вместилище Из(JsonObject о)
    {
        var в = new Вместилище(о["имя"]!.GetValue<string>(), о["мест"]!.GetValue<double>(),
                               о["откуда"]!.GetValue<string>(), о["день"]!.GetValue<int>());
        foreach (var (к, v) in о["вещи"]!.AsObject())
            в.Добавить(к, v!.GetValue<double>());
        foreach (var (id, места) in о["инструменты"]!.AsObject())
            в._инструменты[id] = места!.GetValue<double>();
        в._еда.AddRange(Продукты.Вещи_из(о["еда"]!.AsArray()));
        return в;
    }
}
