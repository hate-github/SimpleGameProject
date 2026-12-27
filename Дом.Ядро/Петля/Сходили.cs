// Герой сходил с соседом вдвоём (27.12.2026, № 52: «меня позвали на мусорки, пусть будет типа тайм скип
// с часами, типо мы сходили, и хотелось бы знать что получил я»). Сам поход считает дом (`Улица.Вылазка`), а что
// из него досталось герою, прежде нигде не говорилось: пакет делят по одной вещи, и она ложится прямо в шкаф.
// Здесь — разница «до и после»; дом про неё не знает, на жребий и на сохранение она не влияет.

namespace Дом.Ядро;

/// <summary>Чем кончился поход вдвоём. <paramref name="номер_до"/> — последняя вещь из еды, что была до него:
/// всё, что новее, — оттуда.</summary>
public sealed record Сходили(int день, string с_кем, string место, double часов, int номер_до,
                             IReadOnlyDictionary<string, double> принёс);

/// <summary>Снимок героя перед походом и счёт после.</summary>
public sealed class СходилиВдвоём
{
    private Dictionary<string, double>? _было;
    private int _номер_до, _одежда;
    private Оружие _оружие;

    /// <summary>Последний поход; забирают один раз.</summary>
    public Сходили? чем_кончилось { get; private set; }

    public void Вышли(NPC я)
    {
        _было = я.stock.ToDictionary(п => п.Key, п => п.Value, StringComparer.Ordinal);
        (_одежда, _оружие, _номер_до) = (я.одежда, я.weapon, Продукты.У(я)?.последний ?? 0);
    }

    public void Вернулись(House h, NPC я, NPC с_кем, double часов, Место м)
    {
        if (_было is not { } было)
            return;
        _было = null;
        var принёс = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var (что, стало) in я.stock.ToList())
            if (стало - было.GetValueOrDefault(что) > 1e-6)
                принёс[что] = стало - было.GetValueOrDefault(что);
        if (я.одежда > _одежда)
            принёс["тулуп"] = 1;
        if (я.weapon != _оружие && я.weapon != Оружие.НЕТ)
            принёс[я.weapon.Текст()] = 1;
        чем_кончилось = new Сходили(h.day, с_кем.id, м.имя, часов, _номер_до, принёс);
    }

    public Сходили? Забрать()
    {
        var с = чем_кончилось;
        чем_кончилось = null;
        return с;
    }
}
