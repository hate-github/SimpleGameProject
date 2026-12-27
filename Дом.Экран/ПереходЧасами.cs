// Переход часами: те же ходики в метели, что на загрузке (`ВремяНазад`), но идут от одного часа до другого — герой
// ушёл и вернулся (27.12.2026, № 52). В конце одной строкой — что принёс. Без движка: рисует `Дом.Годот/Загрузка.cs`.

using Дом.Ядро;

namespace Дом.Экран;

public static class ПереходЧасами
{
    /// <summary>Лист закрывает мир, стрелки идут, лист уходит, с.</summary>
    public const double ЗАКРЫТЬ = 0.3, ИДУТ = 1.9, ОТКРЫТЬ = 0.4;
    public const double ВСЕГО = ЗАКРЫТЬ + ИДУТ + ОТКРЫТЬ;

    /// <summary>Насколько виден лист через столько секунд.</summary>
    public static double Виден(double с)
        => с < ЗАКРЫТЬ ? Math.Clamp(с / ЗАКРЫТЬ, 0, 1) : Math.Clamp((ВСЕГО - с) / ОТКРЫТЬ, 0, 1);

    /// <summary>Который час на ходиках: трогаются и встают плавно. Полночь — не помеха: считают вперёд от ухода.</summary>
    public static double Час(double с, double ушёл, double часов)
    {
        double п = Math.Clamp((с - ЗАКРЫТЬ) / ИДУТ, 0, 1);
        return ушёл + часов * п * п * (3 - 2 * п);
    }

    /// <summary>Обе стрелки, доля оборота от двенадцати.</summary>
    public static (double часовая, double минутная) Стрелки(double час) => (Дробь(час / 12), Дробь(час));

    private static double Дробь(double x) => x - Math.Floor(x);

    /// <summary>Припасы, как их видно в руках: в шкафу они числом, а принёс он доски и дрова.</summary>
    private static readonly IReadOnlyDictionary<string, string> СЛОВА = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [Припасы.ДОСКИ] = "доски", [Припасы.ЖЕЛЕЗО] = "железо", ["топливо"] = "дрова", ["еда"] = "еда",
    };

    /// <summary>Что принёс — предметами: еда — своими именами (<paramref name="еда"/>), остальное — как лежит в руках.</summary>
    public static string Принёс(Сходили с, IReadOnlyList<string> еда)
    {
        var части = new List<string>();
        foreach (var г in еда.GroupBy(имя => имя, StringComparer.Ordinal))
            части.Add(Раз(г.Key.ToLowerInvariant(), г.Count()));
        foreach (var (что, сколько) in с.принёс)
            if (что != "еда" || еда.Count == 0)
                части.Add(Раз(СЛОВА.GetValueOrDefault(что, что), сколько));
        return части.Count == 0 ? "Вернулся пустой." : "Принёс: " + string.Join(", ", части) + ".";
    }

    private static string Раз(string что, double сколько) => сколько <= 1 + 1e-6 ? что : $"{что} ×{Текст.G(Текст.Округлить(сколько, 1))}";
}
