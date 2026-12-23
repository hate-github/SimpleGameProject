// Фасады зданий походов (23.12.2026; автор: «для остального мира должен быть
// сеттинг пост советского пространства»): школа с мозаикой, горнистом и буквами
// на козырьке, больница с панно и брошенной скорой, соседний подъезд с балконами
// и копотью над окнами. Здесь — что где стоит, без движка; строит
// `Мир.Фасады.cs`, модели — `конвейер/здания_кодом.py`, картинки —
// `конвейер/здания_картинки.py`.
//
// Оси — от середины фасада: x вправо, y вверх, z — от стены во двор.

namespace Дом.Экран;

/// <summary>Окно фасада: целое, выбитое, забитое фанерой, выгоревшее.</summary>
public enum ВидОкнаФасада { СТЕКЛО, РАЗБИТО, ФАНЕРА, ВЫГОРЕЛО }

public readonly record struct ОкноФасада(float x, int этаж, ВидОкнаФасада вид);

/// <summary>Мозаика на стене: середина по x, низ, размер, м.</summary>
public readonly record struct Панно(string картинка, float x, float низ, float ширина, float высота);

/// <summary>Вещь перед зданием: файл в модели/здания, место, рыск, твёрдые ящики (центр и размер по осям вещи).</summary>
public sealed record ВещьФасада(string файл, float x, float z, float рыск,
    params (float x, float y, float z, float ш, float в, float г)[] твёрдо);

public sealed record Фасад(bool крыльцо, Панно? панно, ВещьФасада[] вещи, (float x, int этаж)[] балконы);

public static class Фасады
{
    public const float ЭТАЖ = 3.2f, ОКНО_ШАГ = 3.0f, ОКНО_Ш = 1.4f, ОКНО_В = 1.6f, ОКНО_Y = 1.65f;
    /// <summary>Вход — не окно; крыльцо и рама букв — как в `здания_кодом.py`.</summary>
    public const float ВХОД_Ш = 1.6f, КРЫЛЬЦО_Ш = 5.6f, КРЫЛЬЦО_Г = 1.7f, БУКВЫ_НИЗ = 3.12f, БУКВЫ_ВЕРХ = 3.62f;
    public const float БАЛКОН_Ш = 2.4f, БАЛКОН_Г = 0.95f;

    private static readonly Фасад ПРОСТОЙ = new(true, null, Array.Empty<ВещьФасада>(), Array.Empty<(float, int)>());

    private static readonly IReadOnlyDictionary<string, Фасад> ЧТО = new Dictionary<string, Фасад>(StringComparer.Ordinal)
    {
        ["школа"] = new(true, new("mosaic_school", 6.5f, 3.62f, 6.0f, 5.5f), new ВещьФасада[]
        {
            new("Bugler", -4.0f, 1.9f, 12f, (0, 0.55f, 0, 0.84f, 1.1f, 0.84f)),
            new("Flagpole", 4.4f, 2.4f, 0f, (0, 0.09f, 0, 0.9f, 0.18f, 0.9f), (0, 1.5f, 0, 0.12f, 3.0f, 0.12f)),
            new("Hoop", -10.5f, 2.2f, 25f, (0, 1.4f, -0.5f, 0.14f, 2.8f, 0.14f)),
        }, Array.Empty<(float, int)>()),
        ["больница"] = new(true, new("mosaic_hospital", -4.0f, 3.62f, 3.0f, 5.5f), new ВещьФасада[]
        {
            new("Ambulance", 6.0f, 3.4f, 14f, (0, 1.1f, 0, 4.5f, 2.2f, 1.95f), (-2.53f, 1.2f, 0.95f, 0.64f, 1.2f, 0.34f)),
        }, Array.Empty<(float, int)>()),
        ["пепелище"] = new(false, null, Array.Empty<ВещьФасада>(), new[] { (-4f, 1), (-4f, 2), (5f, 1), (5f, 2) }),
    };

    public static Фасад У(string здание) => ЧТО.TryGetValue(здание, out var ф) ? ф : ПРОСТОЙ;

    /// <summary>Окна фасада полушириной <paramref name="ш"/>; под панно их нет — глухая стена.</summary>
    public static List<ОкноФасада> Окна(string здание, float ш, int этажей, bool горело)
    {
        var панно = У(здание).панно;
        var окна = new List<ОкноФасада>();
        int столбец = 0;
        for (float x = -ш + 2.0f; x < ш - 1.0f; x += ОКНО_ШАГ, столбец++)
            for (int э = 0; э < этажей; э++)
            {
                if (э == 0 && Math.Abs(x) <= ВХОД_Ш)
                    continue;
                float y = ОКНО_Y + э * ЭТАЖ;
                if (панно is { } п && Math.Abs(x - п.x) < (п.ширина + ОКНО_Ш) / 2 && y + ОКНО_В / 2 > п.низ && y - ОКНО_В / 2 < п.низ + п.высота)
                    continue;
                int жребий = (столбец * 5 + э * 3) % 7;
                var вид = горело ? (жребий < 4 ? ВидОкнаФасада.ВЫГОРЕЛО : ВидОкнаФасада.РАЗБИТО)
                    : жребий switch { 0 => ВидОкнаФасада.ФАНЕРА, 1 or 4 or 5 => ВидОкнаФасада.РАЗБИТО, _ => ВидОкнаФасада.СТЕКЛО };
                окна.Add(new(x, э, вид));
            }
        return окна;
    }
}
