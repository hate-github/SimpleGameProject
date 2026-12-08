// Расстановка автора (08.12.2026, «ошибки.docx»: «собери дом в блендере…
// поставь объекты так, как ты считаешь нужным, а дальше я поправлю их
// местоположение»). Файл `data/расстановка.json` пишет `конвейер/расстановка.py`
// из blend автора — и только то, что автор сдвинул или повернул против того,
// как вещь стоит без файла (гнёзда заготовок `квартира_ближняя.tscn`,
// `квартира_дальняя.tscn` и числа `Мир`). Чего в файле нет, стоит, как стояло.
//
// Оси — заготовки: lx вглубь от шахты, z вдоль дома, как у гнёзд. Рыск —
// градусы, как у гнезда (мир по-прежнему прибавляет табурету 12°, бочке 20°);
// левая сторона дома — зеркало правой, как вся заготовка: точку зеркалит
// `Мир.Точка`, рыск — множитель стороны. Кровати, плите и лопате без файла мир
// даёт свой рыск (90°, 180°, 25°) — с файлом берётся рыск автора.
//
// Без движка: тот же файл читает консоль — проходы от двери с мебелью автора
// (`Проверки.Проходы.cs`) и раздел «расстановка».
using System.Text.Json;

namespace Дом.Экран;

public sealed class Расстановка
{
    /// <summary>Где вещь в осях заготовки и как повёрнута.</summary>
    public readonly record struct Место(float lx, float z, float рыск);

    public const string ФАЙЛ = "расстановка.json";

    /// <summary>Что двигается — закрытые списки по заготовкам. Окна и створки
    /// не двигаются: их вырезает стена.</summary>
    public static readonly string[] БЛИЖНЯЯ =
    {
        "печь", "полка", "матрас", "лопата", "стол", "стул", "табурет", "шкаф", "тумба", "бочка", "генератор",
        "холодильник", "раковина", "плита",
    };
    public static readonly string[] ДАЛЬНЯЯ =
    {
        "печь", "полка", "матрас", "лопата", "стол", "стул", "табурет", "шкаф", "тумба", "бочка", "генератор",
    };

    /// <summary>Полка, холодильник и раковина собраны в `Мир` брусками вдоль
    /// осей — их мир не поворачивает, и рыск у них в файле — только ноль.</summary>
    public static readonly string[] БЕЗ_ПОВОРОТА = { "полка", "холодильник", "раковина" };

    private readonly Dictionary<string, Место> _ближняя = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Место> _дальняя = new(StringComparer.Ordinal);

    /// <summary>Файла нет — всё стоит, как без него.</summary>
    public static Расстановка Пусто => new();

    public Место? Где(bool дальняя, string ключ)
        => (дальняя ? _дальняя : _ближняя).TryGetValue(ключ, out var м) ? м : null;

    public IReadOnlyDictionary<string, Место> Заготовка(bool дальняя) => дальняя ? _дальняя : _ближняя;

    public int Сколько => _ближняя.Count + _дальняя.Count;

    /// <summary>Прочитать `расстановка.json` из папки данных; нет файла — пусто.
    /// Сломанный файл — исключение со словами, что не так.</summary>
    public static Расстановка Прочитать(string папка)
    {
        string путь = Path.Combine(папка, ФАЙЛ);
        return File.Exists(путь) ? Разобрать(File.ReadAllText(путь)) : Пусто;
    }

    public static Расстановка Разобрать(string json)
    {
        using var д = JsonDocument.Parse(json);
        if (д.RootElement.ValueKind != JsonValueKind.Object)
            throw new FormatException("расстановка: файл — не объект");
        var р = new Расстановка();
        foreach (var заготовка in д.RootElement.EnumerateObject())
        {
            if (заготовка.Name == "о файле")
                continue;
            bool дальняя = заготовка.Name switch
            {
                "ближняя" => false,
                "дальняя" => true,
                _ => throw new FormatException($"расстановка: «{заготовка.Name}» — не заготовка (ближняя, дальняя)"),
            };
            if (заготовка.Value.ValueKind != JsonValueKind.Object)
                throw new FormatException($"расстановка: {заготовка.Name} — не объект");
            var можно = дальняя ? ДАЛЬНЯЯ : БЛИЖНЯЯ;
            foreach (var вещь in заготовка.Value.EnumerateObject())
            {
                if (Array.IndexOf(можно, вещь.Name) < 0)
                    throw new FormatException($"расстановка: «{вещь.Name}» в {заготовка.Name} — такой вещи там нет " +
                                              $"({string.Join(", ", можно)})");
                float Число(string поле, float? нет = null)
                {
                    if (!вещь.Value.TryGetProperty(поле, out var ч))
                        return нет ?? throw new FormatException($"расстановка: {заготовка.Name}.{вещь.Name} — нет «{поле}»");
                    if (ч.ValueKind != JsonValueKind.Number || !float.IsFinite(ч.GetSingle()))
                        throw new FormatException($"расстановка: {заготовка.Name}.{вещь.Name}.{поле} — не число");
                    return ч.GetSingle();
                }
                var м = new Место(Число("lx"), Число("z"), Число("рыск", 0f));
                if (Array.IndexOf(БЕЗ_ПОВОРОТА, вещь.Name) >= 0 && м.рыск != 0)
                    throw new FormatException($"расстановка: {заготовка.Name}.{вещь.Name} — мир её не поворачивает, " +
                                              $"а в файле рыск {м.рыск}");
                (дальняя ? р._дальняя : р._ближняя)[вещь.Name] = м;
            }
        }
        return р;
    }
}
