// Касса магазина в мире (08.12.2026, `ошибки.docx` автора: «продукты
// не видно в корзине»; «странно, что кладёшь одну штуку и пробиваешь»).
//
// `Модель_товара` — сама вещь товара, маленькой, низом в нуле: банка — банкой,
// батон — батоном, картошка — картофелиной, вода — баклажкой, молоток
// и монтировка — моделями руки; уголь, плёнка, лекарства, патроны и снегоступы —
// брусками того же вида, что на полке аптеки (`конвейер/магазин.py`).
// Ею заполнена корзинка в руке (`Герой.Ноша`) и выложена лента кассы.
//
// Лента (`точка_транспортёр` из файла зала) одна на всех и едет (26.12, № 26 и 36):
// где чья штука и чью пробивают, решает `ЛентаКассы`, здесь — вещи на этих местах,
// швы на резине, стопка за сканером и табло, на котором покупатель видит, сколько
// вышло. Размеры товара — те же, что на полке (№ 28: «хлеб слишком маленький»).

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
            ["говядина"] = ("res://модели/еда/Canned beef.fbx", "beef unopen fresh", 0.1f),
            ["свинина"] = ("res://модели/еда/Canned pork.fbx", "pork unopen fresh", 0.1f),
            ["шпроты"] = ("res://модели/еда/Canned sprats.fbx", "sprats unopen fresh", 0.1f),
            ["горошек"] = ("res://модели/еда/Canned peas.fbx", "peas unopen fresh", 0.1f),
            ["сгущёнка"] = ("res://модели/еда/Canned condensed milk.fbx", "condensed milk unopen", 0.09f),
            ["батон"] = ("res://модели/еда/Loaf.fbx", "full fresh", 0.28f),
            ["чёрный"] = ("res://модели/еда/Black bread.fbx", "full fresh", 0.22f),
            // берут килограмм, а не штуку (28.12, № 10) — в пакетике (`Пакетик`)
            ["картошка"] = ("res://модели/еда/potato.fbx", "1 kg fresh", 0.19f),
            ["лук"] = ("res://модели/еда/onion.fbx", "1 kg fresh", 0.18f),
            ["морковь"] = ("res://модели/еда/carrot.fbx", "1 kg fresh", 0.2f),
            ["свёкла"] = ("res://модели/еда/beet.fbx", "1 kg fresh", 0.19f),
            ["капуста"] = ("res://модели/еда/cabbage.fbx", "whole fresh", 0.19f),
            ["колбаса"] = ("res://модели/еда/sausage.fbx", "full fresh", 0.24f),
            ["доширак"] = ("res://модели/еда/ramen.fbx", "full fresh", 0.148f),
            ["яйца"] = ("res://модели/еда/eggs.fbx", "ten fresh", 0.244f),
            ["газировка"] = ("res://модели/еда/soda.fbx", "soda unopen fresh", 0.223f),
            ["вода"] = ("Water", "", 0.28f),
        };

    /// <summary>
    /// Товар магазина вещью, низом в нуле и серединой над нулём, длинной
    /// стороной вдоль X. Модели автора — Z-вверх (как `Вещь_модели`); модели
    /// руки укладываются набок: длинная сторона — по X. Нет модели —
    /// брусок, как на полке.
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
                    if (в.вариант.Contains("kg", StringComparison.Ordinal))
                        корень.AddChild(Пакетик(new Vector3(р.Size.X, р.Size.Z, р.Size.Y) * (в.размер / больше)));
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

    private static readonly Dictionary<Vector3, ArrayMesh> _пакетики = new();
    private static StandardMaterial3D? _полиэтилен;

    /// <summary>Тонкий пакетик на развес вокруг кучки (<paramref name="кучка"/> — ширина, высота, глубина):
    /// мешочек по её форме, сверху собран в узел. Складки — от угла, без броска.</summary>
    private static MeshInstance3D Пакетик(Vector3 кучка)
    {
        if (!_пакетики.TryGetValue(кучка, out var меш))
        {
            // снизу вверх: доля высоты и доля полуширины
            (float в, float ш)[] обвод = { (-0.01f, 0.2f), (0f, 0.8f), (0.12f, 1.02f), (0.45f, 1.08f), (0.8f, 0.96f), (1.04f, 0.62f), (1.22f, 0.2f), (1.3f, 0.12f), (1.42f, 0.26f), (1.5f, 0.34f) };
            const int ВОКРУГ = 20;
            var т = new SurfaceTool();
            т.Begin(Mesh.PrimitiveType.Triangles);
            Vector3 Точка(int ряд, int к)
            {
                float а = Mathf.Tau * (к % ВОКРУГ) / ВОКРУГ;
                float мнётся = 1f + 0.05f * Mathf.Sin(а * 3 + ряд * 1.7f) + 0.035f * Mathf.Sin(а * 7 - ряд * 2.3f);
                float r = обвод[ряд].ш * мнётся;
                return new Vector3(Mathf.Cos(а) * r * кучка.X / 2, обвод[ряд].в * кучка.Y, Mathf.Sin(а) * r * кучка.Z / 2);
            }
            for (int ряд = 0; ряд + 1 < обвод.Length; ряд++)
                for (int к = 0; к < ВОКРУГ; к++)
                    foreach (var (р, у) in new[] { (ряд, к), (ряд + 1, к), (ряд + 1, к + 1), (ряд, к), (ряд + 1, к + 1), (ряд, к + 1) })
                        т.AddVertex(Точка(р, у));
            т.GenerateNormals();
            _пакетики[кучка] = меш = т.Commit();
        }
        _полиэтилен ??= new StandardMaterial3D
        {
            AlbedoColor = new Color(0.92f, 0.95f, 0.97f, 0.2f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = 0.12f, MetallicSpecular = 0.7f, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        return new MeshInstance3D { Name = "пакетик", Mesh = меш, MaterialOverride = _полиэтилен, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    private static readonly Dictionary<string, Vector3> _размер_товара = new(StringComparer.Ordinal);

    /// <summary>Сколько места занимает товар вещью: ширина, высота, глубина, м (`Модель_товара`).</summary>
    public static (float x, float y, float z) Размер_товара(string товар)
    {
        if (!_размер_товара.TryGetValue(товар, out var р))
        {
            var образец = Модель_товара(товар);
            образец.GetNodeOrNull("пакетик")?.Free();        // узелок мягкий: места не занимает
            р = _размер_товара[товар] = Рамка_вещи(образец, Transform3D.Identity).Size;
            образец.Free();
        }
        return (р.X, р.Y, р.Z);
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
    internal static Aabb Рамка_вещи(Node3D узел, Transform3D выше)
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

    /// <summary>Брусок — у чего нет модели: белая коробочка лекарств с красной
    /// полосой, как на полке аптеки (хозтоваров здесь нет с 26.12).</summary>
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
            case "лекарства":
                Брус(new Color("#efefea"), new Vector3(0.06f, 0.08f, 0.03f), new Vector3(0, 0.04f, 0));
                Брус(new Color("#b8201a"), new Vector3(0.061f, 0.012f, 0.031f), new Vector3(0, 0.05f, 0));
                break;
            default:
                Брус(new Color("#8a6a4a"), new Vector3(0.07f, 0.06f, 0.05f), new Vector3(0, 0.03f, 0));
                break;
        }
    }

    // ---------------------------------------------------------------- лента

    /// <summary>Чей товар на ленте, если героя.</summary>
    public const string ГЕРОЙ_У_КАССЫ = "герой";

    private ЛентаКассы? _лента;
    private readonly Dictionary<ЛентаКассы.Штука, (Node3D вещь, float вбок)> _вещи_ленты = new();
    private readonly Dictionary<string, List<(float x, float y, float z)>> _на_столе = new(StringComparer.Ordinal);   // чьё пробито, размерами
    private readonly List<MeshInstance3D> _швы = new();
    private float _проехала;
    private Label3D? _табло;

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

    /// <summary>Новый мир: лента, швы и табло остались в прежнем магазине.</summary>
    private void Касса_сначала()
    {
        (_лента, _табло, _проехала) = (null, null, 0f);
        _швы.Clear();
        _вещи_ленты.Clear();
        _на_столе.Clear();
    }

    /// <summary>Лента, швы на ней и табло — когда зал поставлен.</summary>
    private void Лента_завести()
    {
        if (_лента is not null || Лента_кассы() is not { } л)
            return;
        _лента = new ЛентаКассы(л.начало.DistanceTo(л.конец));
        var шов = new StandardMaterial3D { AlbedoColor = new Color("#3b3a38"), Roughness = 0.9f };
        float ширина = Габарит_магазина("точка_транспортёр") is { } г ? Mathf.Min(г.Size.X, г.Size.Z) : 0.4f;
        for (int i = 0; i < 4; i++)
        {
            var ш = new MeshInstance3D { Name = $"шов_ленты_{i}", Mesh = new BoxMesh { Size = new Vector3(0.012f, 0.002f, ширина + 0.06f) }, MaterialOverride = шов };
            AddChild(ш);
            _швы.Add(ш);
        }
        Швы_поставить(л);
        // экран покупателю на кассе: стекло светится само, цифры — тёмные
        if (_точки_магазина.TryGetValue("точка_очередь", out var т))
        {
            var к_покупателю = ((т.Origin - л.конец) with { Y = 0 } * л.поперёк.Abs()).Normalized();
            var вдоль = (л.конец - л.начало).Normalized();
            _табло = new Label3D
            {
                Name = "табло_кассы", Text = "", Font = Стиль.Буквы, FontSize = 48, PixelSize = ТАБЛО_БУКВА, Shaded = false, DoubleSided = false,
                Modulate = new Color("#0b2415"), OutlineSize = 0,
                Position = л.конец + вдоль * ТАБЛО_ДАЛЬШЕ + к_покупателю * ТАБЛО_К_СЕБЕ + Vector3.Up * ТАБЛО_ВЫШЕ,
                RotationDegrees = new Vector3(0, Mathf.RadToDeg(Mathf.Atan2(к_покупателю.X, к_покупателю.Z)), 0),
            };
            AddChild(_табло);
        }
    }

    // экран покупателю из файла зала (`касса` в `конвейер/магазин.py`): от конца ленты
    // дальше, от её оси — к покупателю, от резины — вверх, м
    private const float ТАБЛО_ДАЛЬШЕ = 0.55f, ТАБЛО_К_СЕБЕ = 0.283f, ТАБЛО_ВЫШЕ = 0.168f;

    // стекло — 16 см (`конвейер/магазин.py`, касса), строке — с полями
    private const float ТАБЛО_БУКВА = 0.0016f, ТАБЛО_СТЕКЛО = 0.14f;

    /// <summary>Что горит на табло кассы: сколько вышло у того, чей товар пробивают.</summary>
    public void Табло_кассы(string что)
    {
        if (_табло is not { } т || т.Text == что)
            return;
        т.Text = что;
        // тысячи с пробелом шире стекла: строка ужимается, а не обрезается (F2 02.01.2027, № 5)
        float ширина = Стиль.Буквы.GetStringSize(что, HorizontalAlignment.Left, -1, т.FontSize).X;
        т.PixelSize = Mathf.Min(ТАБЛО_БУКВА, ТАБЛО_СТЕКЛО / Mathf.Max(1f, ширина));
    }

    /// <summary>Проба: что на табло.</summary>
    public string Проба_табло => _табло?.Text ?? "нет";

    /// <summary>Кадр ленты: едет, кассирша пробивает, вещи — там, где они у правила.</summary>
    private void Лента_кадр(double delta)
    {
        Лента_завести();
        if (_лента is not { } лента || Лента_кассы() is not { } л)
            return;
        if (лента.едет)
        {
            _проехала = (_проехала + (float)delta * ЛентаКассы.ЕДЕТ) % лента.длина;
            Швы_поставить(л);
        }
        if (лента.Кадр(delta) is { } пробита)
        {
            За_сканер(л, пробита);
            Пикнуло?.Invoke(пробита.чей, пробита.товар, л.конец);
        }
        var вдоль = (л.конец - л.начало).Normalized();
        foreach (var ш in лента.лежит)
            if (_вещи_ленты.TryGetValue(ш, out var в) && IsInstanceValid(в.вещь))
                в.вещь.Position = л.начало + вдоль * ш.где + л.поперёк * в.вбок;
    }

    private void Швы_поставить((Vector3 начало, Vector3 конец, Vector3 поперёк) л)
    {
        var вдоль = (л.конец - л.начало).Normalized();
        float длина = л.начало.DistanceTo(л.конец);
        for (int i = 0; i < _швы.Count; i++)
        {
            _швы[i].Position = л.начало + вдоль * ((_проехала + длина * i / _швы.Count) % длина);
            _швы[i].Rotation = new Vector3(0, Mathf.Atan2(вдоль.X, вдоль.Z) - Mathf.Pi / 2, 0);
        }
    }

    /// <summary>Штука <paramref name="ш"/> — вещью на ленту, ближе к тому, кто кладёт
    /// (<paramref name="стоит"/>), длинной стороной поперёк хода и не по линейке:
    /// выкладывали руками. Общее у героя и у покупателя.</summary>
    private void Вещь_на_ленту(ЛентаКассы.Штука ш, Vector3 стоит)
    {
        if (Лента_кассы() is not { } л)
            return;
        var вдоль = (л.конец - л.начало).Normalized();
        float к_себе = Mathf.Sign((стоит - л.начало).Dot(л.поперёк));
        float вбок = к_себе * БЛИЖЕ_К_СЕБЕ * 0.6f + ((ш.номер * 37) % 5 - 2) * 0.012f;
        var вещь = Модель_товара(ш.товар);
        вещь.Position = л.начало + вдоль * ш.где + л.поперёк * вбок;
        вещь.Rotation = new Vector3(0, Mathf.Atan2(вдоль.X, вдоль.Z) + ((ш.номер * 53) % 21 - 10) * 0.015f, 0);
        AddChild(вещь);
        _вещи_ленты[ш] = (вещь, вбок);
    }

    /// <summary>Пробитая — за сканер, на стол упаковки (`Касса.За_сканером`): кассирша
    /// двигает её рукой, а не роняет с неба.</summary>
    private void За_сканер((Vector3 начало, Vector3 конец, Vector3 поперёк) л, ЛентаКассы.Штука ш)
    {
        if (!_вещи_ленты.TryGetValue(ш, out var в) || !IsInstanceValid(в.вещь))
            return;
        var вдоль = (л.конец - л.начало).Normalized();
        if (!_на_столе.TryGetValue(ш.чей, out var стол))
            _на_столе[ш.чей] = стол = new List<(float, float, float)>();
        стол.Add(Размер_товара(ш.товар));
        var (по, вбок, выше) = Дом.Экран.Касса.За_сканером(стол)[^1];
        var где = (л.конец + вдоль * по + л.поперёк * вбок) with { Y = л.конец.Y - 0.035f + выше };
        в.вещь.CreateTween().TweenProperty(в.вещь, "position", где, 0.45).SetTrans(Tween.TransitionType.Sine);
    }

    /// <summary>Штуку героя — на ленту, в хвост; занято — ложь: положит, когда отъедет.</summary>
    public bool Героя_на_ленту(string товар, Vector3 стоит)
    {
        Лента_завести();
        if (_лента?.Положить(ГЕРОЙ_У_КАССЫ, товар, ЛентаКассы.КЛАДЁТ_ГЕРОЙ) is not { } ш)
            return false;
        Вещь_на_ленту(ш, _точки_магазина.TryGetValue("точка_очередь", out var т) ? т.Origin : стоит);
        return true;
    }

    /// <summary>Герой выложил всё: пробьют это — и расчёт.</summary>
    public void Герой_всё_выложил() => _лента?.Всё(ГЕРОЙ_У_КАССЫ);

    /// <summary>Сколько штук героя пробито.</summary>
    public int Пробито_героя => _лента?.Пробито_у(ГЕРОЙ_У_КАССЫ) ?? 0;

    /// <summary>Чей товар у сканера: герою говорят и показывают итог, когда дошло до него.</summary>
    public bool Пробивают_героя => _лента?.чей == ГЕРОЙ_У_КАССЫ;

    /// <summary>Проба: лента вперёд на <paramref name="секунд"/>.</summary>
    public void Проба_лента_шаг(double секунд) => Лента_кадр(секунд);

    /// <summary>Кассирша зала — облачку над её головой.</summary>
    public Сосед3D? Кассирша => _кассирша is { } к && IsInstanceValid(к) ? к : null;

    /// <summary>Товар <paramref name="чей"/> с ленты и из-за сканера — долой: унёс или снял.</summary>
    private void Лента_убрать(string чей)
    {
        foreach (var ш in _вещи_ленты.Keys.Where(ш => ш.чей == чей).ToList())
        {
            if (IsInstanceValid(_вещи_ленты[ш].вещь))
                _вещи_ленты[ш].вещь.QueueFree();
            _вещи_ленты.Remove(ш);
        }
        _на_столе.Remove(чей);
        _лента?.Убрать(чей);
        if (_лента?.чей is null)
            Табло_кассы("");
    }

    /// <summary>Лента пуста: зал закрыт или герой ушёл.</summary>
    private void Ленту_очистить()
    {
        foreach (var (вещь, _) in _вещи_ленты.Values)
            if (IsInstanceValid(вещь))
                вещь.QueueFree();
        _вещи_ленты.Clear();
        _на_столе.Clear();
        _лента?.Очистить();
        Табло_кассы("");
    }

    /// <summary>Убрать с ленты товар героя: оплачено (в таре) или забрано в корзинку.</summary>
    public void Ленту_убрать() => Лента_убрать(ГЕРОЙ_У_КАССЫ);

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

    /// <summary>Сколько штук героя на ленте и за сканером (проба).</summary>
    public int На_ленте_штук => _вещи_ленты.Keys.Count(ш => ш.чей == ГЕРОЙ_У_КАССЫ);
}
