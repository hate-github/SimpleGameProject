// Чем отделана своя квартира (23.12.2026): советская хрущёвка по комнатам.
// Правило без движка: какие бывают комнаты, что у них на стенах и на полу
// и чьей комнате принадлежит точка стены. Комнаты — гнёзда заготовок
// `отделка_<комната><n>` (масштаб X и Z — метры, как у забора во дворе),
// и потому двигаются мышью вместе со стенами. То же правило считает шейдер
// отделки (`Мир.Отделка.cs`): точка берётся в шаге перед стеной, со стороны
// того, кто на неё смотрит, — у одной перегородки две комнаты и двое обоев.

namespace Дом.Экран;

/// <summary>Комната в плане: прямоугольник по полу и её вид.</summary>
public readonly record struct КомнатаОтделки(string вид, float x0, float z0, float x1, float z1)
{
    /// <summary>До прямоугольника от точки, метры; внутри — ноль.</summary>
    public float До(float x, float z)
    {
        float dx = MathF.Max(0f, MathF.Max(x0 - x, x - x1)), dz = MathF.Max(0f, MathF.Max(z0 - z, z - z1));
        return MathF.Sqrt(dx * dx + dz * dz);
    }
}

public static class Отделка
{
    public const string ГНЕЗДО = "отделка_", ФАРТУК = "фартук", ДОРОЖКА = "дорожка", ПАТРОН = "патрон";

    /// <summary>Гнездо отделки, а не вещи: в файл расстановки автора не идёт
    /// и мебелью не двигается (`Расстановка`).</summary>
    public static bool Гнездо(string имя)
        => имя.StartsWith(ГНЕЗДО, StringComparison.Ordinal) || имя.StartsWith(ДОРОЖКА, StringComparison.Ordinal)
           || имя.StartsWith(ПАТРОН, StringComparison.Ordinal);

    /// <summary>Комнаты: номер в списке — вид в шейдере; файл обоев; линолеум или доски.
    /// У кухни «обои» — масляная краска до <see cref="ОТБИВКА"/>, выше побелка.</summary>
    public static readonly (string имя, string стены, bool линолеум)[] ВИДЫ =
    {
        ("зал", "room_hall", false), ("спальня", "room_bedroom", false), ("прихожая", "room_corridor", true),
        ("кухня", "room_kitchen", true), ("кладовка", "room_storage", false),
    };

    public const int КУХНЯ = 3;
    /// <summary>Больше комнат и фартуков шейдер не держит.</summary>
    public const int КОМНАТ = 8, ФАРТУКОВ = 2;
    /// <summary>Шаг перед стеной, где спрашивают, чья она; дальше <see cref="НИЧЬЯ"/>
    /// от всякой комнаты — старые обои.</summary>
    public const float ШАГ = 0.09f, НИЧЬЯ = 0.3f;
    public const float ОТБИВКА = 1.5f, ПЛИНТУС = 0.08f, БОРДЮР = 2.5f;

    /// <summary>Вид по имени гнезда: «отделка_кухня0» — 3; фартук и чужое — −1.</summary>
    public static int Вид(string гнездо)
    {
        if (!гнездо.StartsWith(ГНЕЗДО, StringComparison.Ordinal))
            return -1;
        string имя = гнездо[ГНЕЗДО.Length..].TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
        return Array.FindIndex(ВИДЫ, в => в.имя == имя);
    }

    /// <summary>
    /// Лампа зала светит одному залу: теней у неё нет, и сквозь стену она выжигала кухню (F2 30.12). Стена, пол и потолок,
    /// что тянутся через несколько комнат, режутся по границам зала. Куски отрезка [<paramref name="от"/>, <paramref name="до"/>]
    /// по порядку: в зале ли каждый. Короче <paramref name="мелочь"/> куска не бывает.
    /// </summary>
    public static IReadOnlyList<(float от, float до, bool в_зале)> По_залу(float от, float до, float зал_от, float зал_до, float мелочь = 0.15f)
    {
        var края = new List<float> { от };
        foreach (float г in new[] { зал_от, зал_до })
            if (г - края[^1] > мелочь && до - г > мелочь)
                края.Add(г);
        края.Add(до);
        return Enumerable.Range(0, края.Count - 1)
            .Select(i => (края[i], края[i + 1], (края[i] + края[i + 1]) / 2 is var ц && ц > зал_от && ц < зал_до)).ToList();
    }

    /// <summary>Чья точка: ближайшая комната, не дальше <see cref="НИЧЬЯ"/>; ничья — null.</summary>
    public static КомнатаОтделки? Чья(IReadOnlyList<КомнатаОтделки> комнаты, float x, float z)
    {
        КомнатаОтделки? лучшая = null;
        float до = НИЧЬЯ;
        foreach (var к in комнаты)
            if (к.До(x, z) is var д && д < до)
                (лучшая, до) = (к, д);
        return лучшая;
    }
}
