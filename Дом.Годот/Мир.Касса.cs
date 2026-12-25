// Касса магазина в мире (08.12.2026, `ошибки.docx` автора: «продукты
// не видно в корзине»; «странно, что кладёшь одну штуку и пробиваешь»).
//
// `Модель_товара` — сама вещь товара, маленькой, низом в нуле: банка — банкой,
// батон — батоном, картошка — картофелиной, вода — баклажкой, молоток
// и монтировка — моделями руки; уголь, плёнка, лекарства, патроны и снегоступы —
// брусками того же вида, что на полке хозтоваров (`конвейер/магазин.py`).
// Ею заполнена корзинка в руке (`Герой.Ноша`) и выложена лента кассы.
//
// Лента (`точка_транспортёр` из файла зала): корзинку выкладывают вдоль ленты,
// первая штука — у сканера (`Касса.На_ленте`); пробитая уезжает за сканер,
// на столик упаковки. Что и когда пробито — решает узел (`ДомУзел.Корзина.cs`).

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Вид товара: модель автора (fbx, вариант, Z-вверх) или модель
    /// руки (glb), размер по большей стороне в метрах. Нет пути — бруском
    /// (`Брусок_товара`).</summary>
    private static readonly Dictionary<string, (string? путь, string вариант, float размер)> ВИД_ТОВАРА =
        new(StringComparer.Ordinal)
        {
            ["говядина"] = ("res://модели/еда/Canned beef.fbx", "beef unopen fresh", 0.075f),
            ["свинина"] = ("res://модели/еда/Canned pork.fbx", "pork unopen fresh", 0.075f),
            ["шпроты"] = ("res://модели/еда/Canned sprats.fbx", "sprats unopen fresh", 0.075f),
            ["горошек"] = ("res://модели/еда/Canned peas.fbx", "peas unopen fresh", 0.075f),
            ["сгущёнка"] = ("res://модели/еда/Canned condensed milk.fbx", "condensed milk unopen", 0.07f),
            ["батон"] = ("res://модели/еда/Loaf.fbx", "full fresh", 0.17f),
            ["чёрный"] = ("res://модели/еда/Black bread.fbx", "full fresh", 0.13f),
            ["картошка"] = ("res://модели/еда/potato.fbx", "single fresh", 0.07f),
            ["лук"] = ("res://модели/еда/onion.fbx", "1 fresh", 0.065f),
            ["морковь"] = ("res://модели/еда/carrot.fbx", "single fresh", 0.12f),
            ["свёкла"] = ("res://модели/еда/beet.fbx", "single fresh", 0.07f),
            ["капуста"] = ("res://модели/еда/cabbage.fbx", "whole fresh", 0.11f),
            ["колбаса"] = ("res://модели/еда/sausage.fbx", "full fresh", 0.24f),
            ["доширак"] = ("res://модели/еда/ramen.fbx", "full fresh", 0.148f),
            ["яйца"] = ("res://модели/еда/eggs.fbx", "ten fresh", 0.244f),
            ["газировка"] = ("res://модели/еда/soda.fbx", "soda unopen fresh", 0.2f),
            ["вода"] = ("Water", "", 0.2f),
            ["молоток"] = ("Hammer", "", 0.2f),
            ["монтировка"] = ("Crowbar", "", 0.3f),
            ["пила"] = ("Saw", "", 0.3f),
            ["дрель"] = ("Drill", "", 0.3f),
            ["сварка"] = ("Welder", "", 0.36f),
        };

    /// <summary>
    /// Товар магазина вещью, низом в нуле и серединой над нулём, длинной
    /// стороной вдоль X. Модели автора — Z-вверх (как `Вещь_модели`); модели
    /// руки укладываются набок: длинная сторона — по X. Нет модели —
    /// брусок вида полки хозтоваров.
    /// </summary>
    public static Node3D Модель_товара(string товар)
    {
        var корень = new Node3D { Name = "товар_" + товар };
        if (ВИД_ТОВАРА.TryGetValue(товар, out var в) && в.путь is string путь)
        {
            if (путь.StartsWith("res://", StringComparison.Ordinal)
                && МоделиАвтора.Меш(путь, в.вариант) is { } м)
            {
                var р = м.рамка;
                float больше = Math.Max(р.Size.X, Math.Max(р.Size.Y, р.Size.Z));
                if (больше > 1e-6f)
                {
                    var середина = р.GetCenter();
                    var узел = new Node3D { RotationDegrees = new Vector3(-90, 0, 0), Scale = Vector3.One * (в.размер / больше) };
                    узел.AddChild(new MeshInstance3D { Mesh = м.меш, Position = new Vector3(-середина.X, -середина.Y, -р.Position.Z) });
                    корень.AddChild(узел);
                    return корень;
                }
            }
            else if (!путь.StartsWith("res://", StringComparison.Ordinal) && Руки3D.Модель(путь) is { } вещь)
            {
                Уложить(корень, вещь, в.размер);
                return корень;
            }
        }
        Брусок_товара(корень, товар);
        return корень;
    }

    /// <summary>Модель руки — набок: длинную сторону по X, низ в нуле,
    /// середину над нулём, большая сторона — <paramref name="размер"/>.</summary>
    private static void Уложить(Node3D корень, Node3D вещь, float размер)
    {
        var р = Рамка_вещи(вещь, Transform3D.Identity);
        var с = р.Size;
        var поворот = с.Y >= с.X && с.Y >= с.Z ? new Vector3(0, 0, 90)      // стоит — положить
                    : с.Z >= с.X ? new Vector3(0, 90, 0)                     // вдоль Z — развернуть
                    : Vector3.Zero;
        var уложено = new Node3D { RotationDegrees = поворот };
        уложено.AddChild(вещь);
        var р2 = Рамка_вещи(уложено, Transform3D.Identity);
        float больше = Math.Max(р2.Size.X, Math.Max(р2.Size.Y, р2.Size.Z));
        float масштаб = больше > 1e-6f ? размер / больше : 1f;
        var середина = р2.GetCenter();
        уложено.Position = new Vector3(-середина.X, -р2.Position.Y, -середина.Z);
        var мера = new Node3D { Scale = Vector3.One * масштаб };
        мера.AddChild(уложено);
        корень.AddChild(мера);
    }

    /// <summary>Рамка всех сеток узла в осях <paramref name="выше"/> (узел
    /// ещё не в дереве — считается по своим преобразованиям).</summary>
    private static Aabb Рамка_вещи(Node3D узел, Transform3D выше)
    {
        var т = выше * узел.Transform;
        Aabb? итог = null;
        if (узел is MeshInstance3D mi && mi.Mesh is { } меш)
            итог = т * меш.GetAabb();
        foreach (var ребёнок in узел.GetChildren())
            if (ребёнок is Node3D н)
            {
                var р = Рамка_вещи(н, т);
                if (р.Size != Vector3.Zero)
                    итог = итог is { } и ? и.Merge(р) : р;
            }
        return итог ?? new Aabb();
    }

    /// <summary>Брусок хозтовара — как на полке: мешок угля с чёрной полосой,
    /// синий рулон плёнки, белая коробочка лекарств с красной полосой,
    /// коробочка патронов, рама снегоступа.</summary>
    private static void Брусок_товара(Node3D корень, string товар)
    {
        void Брус(Color c, Vector3 размер, Vector3 где)
            => корень.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = размер },
                Position = где,
                MaterialOverride = new StandardMaterial3D { AlbedoColor = c, Roughness = 0.8f },
            });
        switch (товар)
        {
            case "топливо":
                Брус(new Color("#e6e2d6"), new Vector3(0.11f, 0.13f, 0.08f), new Vector3(0, 0.065f, 0));
                Брус(new Color("#141414"), new Vector3(0.08f, 0.04f, 0.082f), new Vector3(0, 0.06f, 0));
                break;
            case "материалы":
                корень.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.035f, Height = 0.12f, RadialSegments = 10 },
                    Position = new Vector3(0, 0.035f, 0),
                    RotationDegrees = new Vector3(0, 0, 90),
                    MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#2f4f86"), Roughness = 0.5f },
                });
                break;
            case "лекарства":
                Брус(new Color("#efefea"), new Vector3(0.06f, 0.08f, 0.03f), new Vector3(0, 0.04f, 0));
                Брус(new Color("#b8201a"), new Vector3(0.061f, 0.012f, 0.031f), new Vector3(0, 0.05f, 0));
                break;
            case "патроны":
                Брус(new Color("#8a6a44"), new Vector3(0.07f, 0.03f, 0.045f), new Vector3(0, 0.015f, 0));
                Брус(new Color("#d8b030"), new Vector3(0.05f, 0.016f, 0.046f), new Vector3(0, 0.016f, 0));
                break;
            case "снегоступы":
                Брус(new Color("#6a4a2a"), new Vector3(0.2f, 0.018f, 0.1f), new Vector3(0, 0.009f, 0));
                Брус(new Color("#1c1c1c"), new Vector3(0.03f, 0.02f, 0.1f), new Vector3(0.03f, 0.012f, 0));
                break;
            default:
                Брус(new Color("#8a6a4a"), new Vector3(0.07f, 0.06f, 0.05f), new Vector3(0, 0.03f, 0));
                break;
        }
    }

    // ---------------------------------------------------------------- лента

    private readonly List<Node3D> _на_ленте = new();

    /// <summary>Лента кассы в осях мира: начало (у покупателя), конец (у сканера),
    /// поперёк — единичный, верх резины. Нет зала из файла — null.</summary>
    private (Vector3 начало, Vector3 конец, Vector3 поперёк)? Лента_кассы()
    {
        if (Габарит_магазина("точка_транспортёр") is not { } г)
            return null;
        var с = г.GetCenter();
        float верх = г.End.Y;
        bool вдоль_x = г.Size.X >= г.Size.Z;
        var полу = вдоль_x ? new Vector3(г.Size.X / 2, 0, 0) : new Vector3(0, 0, г.Size.Z / 2);
        var а = (с + полу) with { Y = верх };
        var б = (с - полу) with { Y = верх };
        // сканер — у кассирши: дальний от неё конец — начало
        if (_точки_магазина.TryGetValue("точка_кассир", out var к) && а.DistanceTo(к.Origin) < б.DistanceTo(к.Origin))
            (а, б) = (б, а);
        var поперёк = вдоль_x ? Vector3.Back : Vector3.Right;
        return (а, б, поперёк);
    }

    /// <summary>Корзинку — на ленту: штуки вдоль ленты, первая — у сканера,
    /// длинной стороной поперёк хода. Лента не стоит — ничего.</summary>
    public void На_ленту(IReadOnlyList<string> товары)
    {
        Ленту_убрать();
        if (Лента_кассы() is not { } л)
            return;
        for (int i = 0; i < товары.Count; i++)
            _на_ленте.Add(Положить_на_ленту(л, товары[i], i, товары.Count));
    }

    /// <summary>Штука <paramref name="i"/> из <paramref name="штук"/> — на ленту
    /// (`Касса.На_ленте`), длинной стороной поперёк хода и не по линейке:
    /// выкладывали руками. Общее у героя и у покупателя.</summary>
    private Node3D Положить_на_ленту((Vector3 начало, Vector3 конец, Vector3 поперёк) л, string товар, int i, int штук)
    {
        var вдоль = (л.конец - л.начало).Normalized();
        float рыск = Mathf.Atan2(вдоль.X, вдоль.Z) + Mathf.Pi / 2;     // длинной стороной поперёк
        var вещь = Модель_товара(товар);
        float д = Дом.Экран.Касса.На_ленте(i, штук);
        float вбок = ((i * 37) % 5 - 2) * 0.02f;                        // не по линейке: выкладывали руками
        вещь.Position = л.начало.Lerp(л.конец, д) + л.поперёк * вбок;
        вещь.Rotation = new Vector3(0, рыск + ((i * 53) % 21 - 10) * 0.02f, 0);
        AddChild(вещь);
        return вещь;
    }

    /// <summary>Пробито <paramref name="n"/> штук: пробитые — за сканером,
    /// на столике упаковки (на 3.5 см ниже ленты), по четыре в ряд.</summary>
    public void Пробито_на_ленте(int n) => За_сканер(_на_ленте, n);

    private void За_сканер(List<Node3D> штуки, int n)
    {
        if (Лента_кассы() is not { } л)
            return;
        var вдоль = (л.конец - л.начало).Normalized();
        for (int i = 0; i < штуки.Count && i < n; i++)
        {
            if (!IsInstanceValid(штуки[i]))
                continue;
            var (по, вбок) = Дом.Экран.Касса.За_сканером(i);
            var где = л.конец + вдоль * по + л.поперёк * вбок;
            штуки[i].Position = где with { Y = л.конец.Y - 0.035f };
        }
    }

    // ---------------------------------------------------------------- лента покупателя

    private readonly List<Node3D> _лента_покупателя = new();

    /// <summary>Покупатель у кассы выложил штуку <paramref name="i"/>
    /// из <paramref name="штук"/>: товар — по плану (`ЗалМагазина.План`), чего
    /// в плане нет — последним взятым.</summary>
    private void Покупатель_выложил(IReadOnlyList<string> план, int i, int штук)
    {
        if (Лента_кассы() is not { } л)
            return;
        string товар = план.Count == 0 ? "" : план[Math.Min(i, план.Count - 1)];
        _лента_покупателя.Add(Положить_на_ленту(л, товар, i, штук));
    }

    /// <summary>Кассирша пробила покупателю <paramref name="n"/> штук.</summary>
    private void Покупателю_пробито(int n) => За_сканер(_лента_покупателя, n);

    /// <summary>Расплатился и унёс в пакете (или ушёл, бросив): ленту — пустой.</summary>
    private void Ленту_покупателя_убрать()
    {
        foreach (var в in _лента_покупателя)
            if (IsInstanceValid(в))
                в.QueueFree();
        _лента_покупателя.Clear();
    }

    /// <summary>Сколько штук покупателя на ленте и за сканером (проба).</summary>
    public int На_ленте_покупателя => _лента_покупателя.Count;

    /// <summary>Убрать всё с ленты: оплачено (в таре) или забрано в корзинку.</summary>
    public void Ленту_убрать()
    {
        foreach (var в in _на_ленте)
            if (IsInstanceValid(в))
                в.QueueFree();
        _на_ленте.Clear();
    }

    /// <summary>Сколько от <paramref name="где"/> до ленты кассы по полу
    /// (до отрезка от начала до конца, без высоты). Ленты нет — ноль.</summary>
    public float От_ленты(Vector3 где)
    {
        if (Лента_кассы() is not { } л)
            return 0f;
        var а = new Vector2(л.начало.X, л.начало.Z);
        var б = new Vector2(л.конец.X, л.конец.Z);
        var т = new Vector2(где.X, где.Z);
        var аб = б - а;
        float доля = аб.LengthSquared() < 1e-6f ? 0f : Mathf.Clamp((т - а).Dot(аб) / аб.LengthSquared(), 0f, 1f);
        return т.DistanceTo(а + аб * доля);
    }

    /// <summary>Сколько штук на ленте (проба).</summary>
    public int На_ленте_штук => _на_ленте.Count;
}
