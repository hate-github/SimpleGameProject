// Концы картинами (23.12.2026, черновик сюжета автора): рассвет тридцатого дня
// у своего окна; что стало с домом — двор, подъезд, площадка; и кухня, где
// впервые за месяц звонит телефон. Когда какая — `ДомУзел.Концы.cs`, слова —
// `data/тридцатый.json`.
//
// Не сон: пробуждать нечего, щелчок только торопит слова. Голову герой
// повернуть может — чуть-чуть, как сидя.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Конец3D : Диорама
{
    public const string РАССВЕТ = "рассвет", КУХНЯ = "кухня";

    /// <summary>Сколько людей помещается в картину: лавка и рядом с ней.</summary>
    public const int ВИДНО_ЛЮДЕЙ = 9;

    private const string ОБОИ = "res://модели/квартиры/прихожая_hall_", ДОМ = "res://модели/дом/дом_",
                         МЕБЕЛЬ = "res://модели/мебель/", ДВОР = "res://модели/двор/";

    private string _что = "";
    private IReadOnlyList<string> _кто = Array.Empty<string>();     // id доживших, кроме героя
    private Vector2 _голова;                    // куда повёл мышью: рыск и тангаж, градусы
    private Vector3 _стоит;
    private float _рыск, _тангаж;
    private readonly List<Фигура> _люди = new();
    private DirectionalLight3D? _солнце;
    private MeshInstance3D? _диск;
    private float _светает = -1f;
    private Node3D? _телефон, _дверь_чья;
    private StandardMaterial3D? _экран;
    private AudioStreamPlayer? _звонок;
    private bool _звонит;
    private float _снял = -1f;

    /// <summary>Человек картины: модель, где стоит и чем занят.</summary>
    private sealed class Фигура
    {
        public required Люди.Модель м;
        public required Node3D где;
        public Взгляд3D? взгляд;
        public string клип = "";
        public float смотрит;                   // куда ведёт голову, градусы
    }

    public bool Идёт => _что.Length > 0;
    public string Что => _что;

    public override void _Ready()
    {
        Name = "конец";
        Visible = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Окно_в_картину();
    }

    /// <summary>Поставить картину: рассвет, конец («все», «чума»…) или кухню.</summary>
    public void Показать(string что, IReadOnlyList<string> кто)
    {
        Убрать();
        _что = что;
        _кто = кто;
        _t = 0f;
        _было.Clear();
        _голова = Vector2.Zero;
        (_глаза.Fov, _глаза.Far) = (72, 60);
        _сцена = new Node3D { Name = "картина" };
        _вид.AddChild(_сцена);
        Построить();
        Visible = true;
        Кадр(0);
    }

    public void Убрать()
    {
        _что = "";
        Visible = false;
        _сцена?.QueueFree();
        _сцена = _створка = _телефон = _дверь_чья = null;
        _солнце = null;
        _диск = null;
        _экран = null;
        _звонок = null;
        _звонит = false;
        _светает = _снял = -1f;
        Не_заело();
        _люди.Clear();
        Стихло();
    }

    /// <summary>Солнце выходит из-за дома напротив.</summary>
    public void Солнце() => _светает = 0f;

    public void Звонок()
    {
        _звонит = true;
        _звонок = Звук(СвойРингтон.Звонок, СвойРингтон.Громко);      // телефон тот же — и звонок
    }

    /// <summary>Герой взял трубку: телефон — к уху, трель обрывается.</summary>
    public void Снять()
    {
        _звонит = false;
        _снял = 0f;
        _звонок?.Stop();
        Звук("телефон_достать", -10f);
    }

    public override void _Input(InputEvent e)
    {
        if (!Идёт || !Visible || e is not InputEventMouseMotion м || Input.MouseMode != Input.MouseModeEnum.Captured)
            return;
        _голова += new Vector2(-м.Relative.X, -м.Relative.Y) * 0.06f;
        _голова = new(Mathf.Clamp(_голова.X, -24f, 24f), Mathf.Clamp(_голова.Y, -12f, 12f));
    }

    public void Кадр(double delta)
    {
        if (!Идёт)
            return;
        float dt = Mathf.Min((float)delta, 0.05f);
        _t += dt;
        Движется(dt);
        Заело_кадр(dt);
        // стоит живой человек: дышит и чуть переступает
        _глаза.Position = _стоит + new Vector3(0.012f * Mathf.Sin(_t * 0.7f), 0.010f * Mathf.Sin(_t * 1.5f), 0);
        _глаза.RotationDegrees = new(_тангаж + _голова.Y + 0.35f * Mathf.Sin(_t * 0.9f), _рыск + _голова.X, 0.3f * Mathf.Sin(_t * 0.53f));
        foreach (var ф in _люди)
            if (ф.взгляд is { } в)
                в.Поворот = Mathf.LerpAngle(в.Поворот, Mathf.DegToRad(ф.смотрит), 1f - Mathf.Exp(-3.2f * dt));
    }

    private void Глаза(Vector3 где, float рыск, float тангаж)
        => (_стоит, _рыск, _тангаж) = (где, рыск, тангаж);

    // ------------------------------------------------------------ постройка

    private void Построить()
    {
        switch (_что)
        {
            case РАССВЕТ: Своё_окно(); break;
            case КУХНЯ: Кухня(); break;
            case ОКРАИНА: За_дверью(); break;
            case "некоторые" or "выстоял": Двор(); Лавка(); break;
            case "все": Двор(); Качели(); break;
            case "чума": Двор(); Белые(); break;
            case "один": Площадка(); Двери_по_очереди(); break;
            case "тёмная": Площадка(); Моют(); break;
        }
    }

    private void Движется(float dt)
    {
        switch (_что)
        {
            case РАССВЕТ: Рассветает(dt); break;
            case КУХНЯ: Кухня_живёт(dt); break;
            case ОКРАИНА: Выходит(dt); break;
            case "некоторые" or "выстоял" or "все": Двор_живёт(); break;
            case "чума": Белые_работают(); break;
            case "один": Стучит(); break;
            case "тёмная": Моют_дальше(); break;
        }
    }

    // --------------------------------------------------- тридцатый день: окно

    private const float ОКНО_Z = -1.7f;

    private void Своё_окно()
    {
        Воздух("#3b4350", "#4c5666", 0.75f, 0.004f);
        var обои = Зал3D.Текстура(ОБОИ + "wallpaper_beige.jpg", 1.2f, new Color("#d8cdb8"), 1f);
        Стена_с_окном(new(0, 0, ОКНО_Z), 4.2f, 2.6f, 1.5f, 0.85f, 1.45f, обои);
        foreach (int с in new[] { -1, 1 })
            Плита(new(0.1f, 2.6f, 4.4f), new(с * 2.15f, 1.3f, 0.45f), обои);
        Плита(new(4.4f, 0.1f, 4.4f), new(0, -0.05f, 0.45f), Зал3D.Текстура(ОБОИ + "floorboards.jpg", 1.4f, new Color("#c9b59b"), 0.8f));
        Плита(new(4.4f, 0.1f, 4.4f), new(0, 2.65f, 0.45f), Зал3D.Текстура(ОБОИ + "whitewash.jpg", 1.6f, Colors.White, 1f));
        Поставить(МЕБЕЛЬ + "radiator.glb", new(0, 0.12f, ОКНО_Z + 0.17f), 0, часть: "7 section");
        Плита(new(1.8f, 0.05f, 0.26f), new(0, 0.84f, ОКНО_Z + 0.16f), Краска("#d9d4c8"));
        Поставить(МЕБЕЛЬ + "cup.glb", new(0.55f, 0.865f, ОКНО_Z + 0.17f), 40);
        Свечной_огарок(new(-0.52f, 0.865f, ОКНО_Z + 0.16f));
        foreach (int с in new[] { -1, 1 })
            Штора(new(с * 1.0f, 1.42f, ОКНО_Z + 0.24f), 0.46f, 2.1f, "#8c5a48");
        // за окном — двор с третьего этажа: снег, дом напротив, голые деревья
        Плита(new(120, 0.2f, 90), new(0, -7.2f, -48), Краска("#aab4bf"));
        Напротив(new(0, -7.1f, -34), 46f);
        foreach (var (x, z) in new[] { (-5f, -15f), (6.5f, -19f), (-12f, -22f) })
            Дерево(new(x, -7.1f, z), 6.4f, (int)Mathf.Abs(x) % 3);
        _диск = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 2.6f, Height = 5.2f }, Position = new(6.5f, 5f, -52f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("#fffbe6"), DisableFog = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha },
        };
        _сцена!.AddChild(_диск);
        _солнце = Солнечный(new(-14f, 187f, 0), "#ffd79a", 0f);
        Снег(new(0, 3f, -6f), new(5f, 0.4f, 3f), 26, 0.35f, 0.02f);
        Глаза(new(0.12f, 1.56f, 0.55f), 0f, -3f);
        Звук("капель", -34f, петля: true);
    }

    private static readonly Color НОЧЬЮ = new("#3b4350"), УТРОМ = new("#e2a565");

    private void Рассветает(float dt)
    {
        // подходит к окну
        _стоит = _стоит with { Z = Mathf.Lerp(0.55f, -0.35f, Доля(_t, 0.8f, 7f)) };
        if (_светает < 0f)
            return;
        _светает += dt;
        float с = Доля(_светает, 0f, 5.5f);
        _воздух.BackgroundColor = _воздух.FogLightColor = НОЧЬЮ.Lerp(УТРОМ, с);
        _воздух.AmbientLightColor = new Color("#4c5666").Lerp(new Color("#c9ad84"), с);
        _воздух.AmbientLightEnergy = Mathf.Lerp(0.75f, 0.95f, с);
        if (_солнце is { } л)
            л.LightEnergy = 2.3f * с;
        if (_диск is { } д)
            д.Position = д.Position with { Y = Mathf.Lerp(5f, 14.5f, Доля(_светает, 0f, 9f)) };
        if (Раз(1, 0f))
            Звук("голуби", -20f);
        // щурится: солнце в глаза — взгляд уходит вниз и чуть в сторону
        _тангаж = Mathf.Lerp(-3f, -8f, Доля(_светает, 2.2f, 3.4f));
    }

    // -------------------------------------------------------------- двор

    private static readonly Vector3 ЛАВКА = new(-3.3f, 0, -9.4f), КАЧЕЛИ = new(3.4f, 0, -11.6f);

    /// <summary>Двор после метели: тот же дом из того же файла, осевший снег,
    /// лужи, с козырька течёт.</summary>
    private void Двор()
    {
        Воздух("#a9c3d6", "#8f98a6", 0.75f, 0.006f);
        _солнце = Солнечный(new(-26f, 152f, 0), "#ffe2b0", 1.05f);
        if (GD.Load<PackedScene>("res://модели/дом/дом.glb")?.Instantiate() is Node3D дом)
        {
            foreach (var н in дом.FindChildren("*", "MeshInstance3D", true, false))
                ((Node3D)н).Visible = !н.Name.ToString().Contains("подвал", StringComparison.Ordinal)
                                      && !(_что == "все" && н.Name.ToString().StartsWith("квартира1", StringComparison.Ordinal)
                                           && н.Name.ToString().Contains("стекло") && н.Name.ToString()["квартира1".Length] is '|' or '_');
            _сцена!.AddChild(дом);
        }
        var снег = Краска("#cfd8e0");
        Плита(new(80, 0.3f, 60), new(0, -0.15f, -33f), снег);
        // проталины: асфальт у подъезда и дорожкой к лавке
        var мокро = new StandardMaterial3D { AlbedoColor = new Color("#7d7f80"), Roughness = 0.35f };
        foreach (var (x, z, r) in new[] { (0f, -7f, 1.7f), (-1.6f, -8.2f, 1.1f), (-3.1f, -10.4f, 1.5f), (3.2f, -10.6f, 1.0f), (1.4f, -12.8f, 0.8f) })
            Пятно(new(x, 0.006f, z), r, мокро);
        // сугробы осели и посерели
        foreach (var (x, z, r, h) in new[] { (-7.5f, -7.0f, 1.9f, 0.7f), (5.2f, -7.1f, 1.6f, 0.6f), (9.5f, -8.0f, 2.2f, 0.9f), (-11f, -10f, 2.4f, 0.8f), (8.2f, -15f, 2.0f, 0.7f) })
            Сугроб(new(x, 0, z), r, h);
        if (_что != "чума")
            Поставить(ДВОР + "lamp_post.glb", new(-1.3f, 0, -8f), 0);
        Поставить(ДВОР + "car_snow.glb", new(-17.5f, 0, -12f), 12);
        foreach (var (x, z, к) in new[] { (-9.5f, -13f, 0), (11f, -12f, 1), (6.4f, -18f, 2) })
            Дерево(new(x, 0, z), 4.6f, к);
        Капает(new(0, 2.6f, -6.9f), 1.0f);
        Капает(new(-4.4f, 13.4f, -6.1f), 2.6f);
        Звук("капель", -15f, петля: true);
        Звук("город", -30f, петля: true);
        Звук("воробьи", -22f);
    }

    private void Лавка()
    {
        // скамейка — та же и так же повёрнута: спинкой к дому
        if (МоделиАвтора.Меш("res://модели/двор/Bench.fbx", "Bench", true) is { } м)
        {
            float масштаб = 1.8f / Mathf.Max(м.рамка.Size.X, Mathf.Max(м.рамка.Size.Y, м.рамка.Size.Z));
            var с = м.рамка.GetCenter();
            var у = new Node3D { RotationDegrees = new(-90, 0, 0), Scale = new(масштаб, масштаб, масштаб * Мир.СКАМЕЙКА_НИЖЕ), Position = ЛАВКА };
            у.AddChild(new MeshInstance3D { Mesh = м.меш, Position = new(-с.X, -с.Y, -м.рамка.Position.Z) });
            _сцена!.AddChild(у);
        }
        string[] сидя = { "Sit_Listen", "Sit", "Sit" };
        for (int i = 0; i < Mathf.Min(_кто.Count, ВИДНО_ЛЮДЕЙ); i++)
            if (i < 3)
                Человек(_кто[i], ЛАВКА + new Vector3((1 - i) * 0.58f, 0, -(Мир.СИДЕНЬЕ_СКАМЕЙКИ + Мир.Сидя_назад)), 0, сидя[i], i * 1.7f);
            else
            {
                // не хватило лавки — стоят рядом, полукругом к сидящим
                int k = i - 3;
                float бок = k % 2 == 0 ? 1f : -1f, шаг = 1.35f + 0.62f * (k / 2);
                Человек(_кто[i], ЛАВКА + new Vector3(бок * шаг, 0, -0.25f - 0.38f * (k / 2)), бок * 38f, k % 3 == 0 ? "Idle" : "Idle_Wait", i * 0.9f);
            }
        Глаза(ЛАВКА + new Vector3(0.35f, 1.5f, _кто.Count > 3 ? -4.3f : -3.4f), 180f, _кто.Count > 3 ? -5f : -8f);
    }

    private void Качели()
    {
        // качели стояли в снегу по перекладину: яма вокруг них уже вырыта
        Поставить(ДВОР + "swing.glb", КАЧЕЛИ + new Vector3(0, -0.02f, 0), 0);
        foreach (var (x, z, r, h) in new[] { (-2.3f, 0.7f, 1.0f, 0.95f), (2.3f, 0.5f, 1.05f, 1.0f), (0.2f, 1.9f, 1.3f, 0.9f), (-1.5f, 2.1f, 1.0f, 0.75f) })
            Сугроб(КАЧЕЛИ + new Vector3(x, 0, z), r, h);
        (float x, float z, float рыск, string клип)[] места =
        {
            (-1.25f, -0.75f, -150f, "UseTool"), (1.35f, -0.55f, 160f, "UseTool"), (0.35f, 1.05f, 175f, "UseTool"),
            (-2.7f, -1.5f, -110f, "Idle"), (2.8f, -1.3f, 115f, "Idle_Wait"), (1.9f, -2.3f, 150f, "Idle"),
            (3.6f, 0.4f, 100f, "Talk"), (-3.6f, -0.3f, -90f, "Idle_Wait"),
        };
        const string старик = "аркадий";
        int n = 0;
        foreach (string к in _кто.Where(к => к != старик))
        {
            if (n >= места.Length)
                break;
            var м = места[n];
            var ф = Человек(к, КАЧЕЛИ + new Vector3(м.x, 0, м.z), м.рыск, м.клип, n * 0.8f);
            if (ф is not null && м.клип == "UseTool")
                Лопата(ф);
            n++;
        }
        // старик — у своего окна на первом этаже: створка открыта, и он не кричит
        Свет(new(-3.4f, 2.0f, -4.6f), "#ffcf8a", 1.2f, 3.4f).ShadowEnabled = false;
        Человек(старик, new(-3.4f, 0.15f, -5.0f), 0, "Idle_Old", 0.4f);
        Глаза(КАЧЕЛИ + new Vector3(-0.9f, 1.55f, -5.4f), 172f, -5f);
    }

    private void Двор_живёт()
    {
        // молчат — но живые: поглядывают друг на друга, один раз — на героя
        for (int i = 0; i < _люди.Count; i++)
        {
            float ф = _t * 0.23f + i * 2.1f;
            _люди[i].смотрит = _что != "все" && Mathf.PosMod(ф, 3f) < 0.7f ? (i % 2 == 0 ? 28f : -24f) : 0f;
        }
        if (_что == "все" && _t > 8f)
        {
            // к старику: герой поднимает глаза на его окно
            float д = Доля(_t, 8f, 9.6f);
            _рыск = Mathf.Lerp(172f, 155f, д);
            _тангаж = Mathf.Lerp(-5f, 0.5f, д);
            _глаза.Fov = Mathf.Lerp(72f, 30f, Доля(_t, 9f, 11.5f));     // вглядывается
        }
    }

    // --------------------------------------------------------------- чума

    private void Белые()
    {
        Воздух("#aab4b8", "#a4a49c", 0.9f, 0.012f);
        if (_солнце is { } с)
            с.LightEnergy = 0.7f;
        // дверь подъезда крест-накрест; доски — и у стены, ещё не прибитые
        var доски = Зал3D.Текстура(ДОМ + "boards.jpg", 0.9f, new Color("#c2a077"), 1f);
        Плита(new(1.24f, 2.15f, 0.08f), new(0, 1.08f, -5.72f), Зал3D.Текстура(МЕБЕЛЬ + "door_entrance_paint.jpg", 0.8f, new Color("#5d7a68"), 0.6f));
        foreach (var (y, крен) in new[] { (0.55f, 4f), (1.12f, -7f), (1.7f, 6f) })
            Плита(new(1.75f, 0.17f, 0.035f), new(0, y, -5.8f), доски).RotationDegrees = new(0, 0, крен);
        for (int i = 0; i < 3; i++)
            Плита(new(0.17f, 1.8f, 0.035f), new(1.55f + i * 0.2f, 0.9f, -5.95f), доски).RotationDegrees = new(8, 0, 3 - i * 4);
        Поставить(ДВОР + "car_snow.glb", new(4.9f, 0, -9.0f), 78);
        // мигалка на крыше
        Плита(new(0.3f, 0.14f, 0.16f), new(4.88f, 1.4f, -8.9f), Краска("#ff9a2e", 2.4f));
        _свет_мигает = Свет(new(4.4f, 1.9f, -8.6f), "#ff9a2e", 0f, 9f);
        _свет_мигает.ShadowEnabled = false;
        Белый(new(-0.55f, 0, -6.45f), 180f, "UseTool", "Hammer", 0f);
        Белый(new(0.75f, 0, -6.5f), 172f, "UseTool", "Hammer", 0.9f);
        Белый(new(2.3f, 0, -8.3f), 25f, "Idle", null, 0.3f);
        Глаза(new(0.5f, 1.58f, -12.2f), 180f, -2f);
    }

    private OmniLight3D? _свет_мигает;

    /// <summary>Костюм белый, капюшон, стекло и коробка фильтра — лица нет.</summary>
    private void Белый(Vector3 где, float рыск, string клип, string? вещь, float фаза)
    {
        var белое = Enum.GetValues<Дом.Экран.Краска>().ToDictionary(к => к, _ => new Color("#e4e8e6"));
        белое[Дом.Экран.Краска.ПЕРЧАТКИ] = белое[Дом.Экран.Краска.ОБУВЬ] = new Color("#2f3a34");
        белое[Дом.Экран.Краска.КОЖА] = new Color("#dfe3e0");
        if (Поставить_человека(new Люди.Цвета(белое), где, рыск, клип, фаза) is not { } ф)
            return;
        // костюм — одним полотном: своя ткань куртки и красок просвечивала бы серым
        foreach (var н in ф.м.корень.FindChildren("*", "MeshInstance3D", true, false))
            if (!н.Name.ToString().Contains("boots", StringComparison.OrdinalIgnoreCase) && !н.Name.ToString().Contains("gloves", StringComparison.OrdinalIgnoreCase))
                ((MeshInstance3D)н).MaterialOverride = Краска("#e4e8e6");
        var голова = new BoneAttachment3D { BoneName = "mixamorig_Head" };
        ф.м.скелет.AddChild(голова);
        // кости — в мерах скелета: вещи на голове держат свой размер сами
        var на = new Node3D { TopLevel = false, Scale = Vector3.One / Mathf.Max(ф.м.скелет.GlobalBasis.Scale.X, 0.0001f) };
        голова.AddChild(на);
        на.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.165f, Height = 0.36f }, Position = new(0, 0.09f, 0), MaterialOverride = Краска("#e4e8e6") });
        на.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new(0.19f, 0.11f, 0.05f) }, Position = new(0, 0.11f, 0.145f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#10161a"), Roughness = 0.08f, Metallic = 0.5f },
        });
        на.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 0.07f }, Position = new(0, 0.0f, 0.17f), RotationDegrees = new(90, 0, 0),
            MaterialOverride = Краска("#4a5550"),
        });
        if (вещь is not null && Руки3D.Модель(вещь) is { } в)
        {
            в.Scale = Vector3.One / Mathf.Max(ф.м.скелет.GlobalBasis.Scale.X, 0.0001f);
            в.RotationDegrees = new(-90, 0, 0);
            ф.м.кисть.AddChild(в);
        }
    }

    private void Белые_работают()
    {
        if (_свет_мигает is { } м && IsInstanceValid(м))
            м.LightEnergy = Mathf.Max(0f, Mathf.Sin(_t * 7.5f)) * 2.6f;
        for (int i = 0; i < 9; i++)
            if (Раз(20 + i, 0.8f + i * 1.15f))
                Звук($"молоток_дерево_{i % 3 + 1}", -14f);
        // третий смотрит на героя — и не отворачивается
        if (_люди.Count > 2)
        {
            var ф = _люди[2];
            float д = Доля(_t, 5.2f, 6.6f);
            ф.где.RotationDegrees = new(0, Mathf.Lerp(-155f, -335f, д), 0);
        }
    }

    // ---------------------------------------------------------- площадка

    private const float ПОЛ = 2.9f;             // ширина площадки

    /// <summary>Своя площадка: краска до плеча, выше побелка, плитка, четыре двери.</summary>
    private void Площадка()
    {
        Воздух("#0c0d0e", "#6d6a60", 0.7f, 0.02f);
        var низ = Зал3D.Текстура(ДОМ + "painted_wood.jpg", 1.5f, new Color("#4f7a62"), 0.55f);
        var верх = Зал3D.Текстура(ОБОИ + "whitewash.jpg", 1.5f, new Color("#e2ddd0"), 1f);
        Плита(new(ПОЛ + 0.4f, 0.1f, 5f), new(0, -0.05f, -1.2f), Зал3D.Текстура(ДОМ + "tile.jpg", 0.9f, Colors.White, 0.7f));
        Плита(new(ПОЛ + 0.4f, 0.1f, 5f), new(0, 2.65f, -1.2f), верх);
        foreach (int с in new[] { -1, 1 })
        {
            Плита(new(0.12f, 1.35f, 5f), new(с * (ПОЛ / 2 + 0.06f), 0.675f, -1.2f), низ);
            Плита(new(0.12f, 1.3f, 5f), new(с * (ПОЛ / 2 + 0.06f), 2.0f, -1.2f), верх);
        }
        Плита(new(ПОЛ, 1.35f, 0.12f), new(0, 0.675f, -3.7f), низ);
        Плита(new(ПОЛ, 1.3f, 0.12f), new(0, 2.0f, -3.7f), верх);
        int кв = 9;
        foreach (var (x, z) in new[] { (-1f, -0.4f), (-1f, -2.3f), (1f, -2.3f), (1f, -0.4f) })
            Дверь_квартиры(new(x * (ПОЛ / 2 - 0.02f), 0, z), x < 0 ? 90f : -90f, кв++);
        // окно торца: утро светит по полу
        Поставить(МЕБЕЛЬ + "window.glb", new(0, 0.95f, -3.62f), 0);
        Плита(new(0.95f, 1.45f, 0.01f), new(0, 1.7f, -3.655f), Краска("#e9f0f2", 1.5f));
        Свет(new(0, 1.8f, -3.0f), "#e8eef0", 1.7f, 5.5f);
        var лампа = Свет(new(0, 2.35f, -0.6f), "#ffdca8", 0.8f, 5f);
        лампа.ShadowEnabled = false;
        Плита(new(0.1f, 0.14f, 0.1f), new(0, 2.5f, -0.6f), Краска("#ffe6b0", 2f));
        Звук("воздух_подъезд", -16f, петля: true);
        Звук("лампа", -26f, петля: true);
    }

    private void Дверь_квартиры(Vector3 где, float рыск, int кв)
    {
        var у = new Node3D { Position = где, RotationDegrees = new(0, рыск, 0) };
        _сцена!.AddChild(у);
        if (GD.Load<PackedScene>(МЕБЕЛЬ + "door_apartment.glb")?.Instantiate() is Node3D м)
        {
            // модель автора — 0.2 × 4.4 × 2 его единиц, лицом по X
            м.Scale = new(0.06f / 0.2f, 2.05f / 4.4f, 0.9f / 2f);
            м.RotationDegrees = new(0, -90, 0);
            у.AddChild(м);
        }
        foreach (int с in new[] { -1, 1 })
            Плита(new(0.07f, 2.12f, 0.1f), new(с * 0.49f, 1.06f, 0), Краска("#4a3527"), у);
        Плита(new(1.05f, 0.07f, 0.1f), new(0, 2.1f, 0), Краска("#4a3527"), у);
        у.AddChild(new Label3D
        {
            Text = кв.ToString(), FontSize = 72, PixelSize = 0.0011f, Position = new(0, 1.72f, 0.06f), Modulate = new Color("#e6d9b0"),
            OutlineSize = 8, OutlineModulate = new Color("#241a10"), DoubleSided = false,
        });
    }

    // -------------------------------------------------------------- один

    /// <summary>Постоял у двери, постучал, подождал — к следующей.</summary>
    private static readonly (Vector3 где, float рыск)[] ОБХОД =
    {
        (new(-0.55f, 1.6f, -0.4f), 90f), (new(-0.55f, 1.6f, -2.3f), 90f), (new(0.55f, 1.6f, -2.3f), -90f), (new(0.55f, 1.6f, -0.4f), -90f),
    };

    private const float У_ДВЕРИ = 4.4f;

    private void Двери_по_очереди() => Глаза(ОБХОД[0].где, ОБХОД[0].рыск, -1f);

    private void Стучит()
    {
        int i = Mathf.Min((int)(_t / У_ДВЕРИ), ОБХОД.Length - 1), было = Mathf.Max(i - 1, 0);
        float t = _t - i * У_ДВЕРИ;
        float д = i == 0 ? 1f : Доля(t, 0f, 1.5f);
        _стоит = ОБХОД[было].где.Lerp(ОБХОД[i].где, д);
        // к двери наклоняется: ухом
        float рыск_был = ОБХОД[было].рыск, рыск_стал = ОБХОД[i].рыск;
        _рыск = Mathf.Lerp(рыск_был, рыск_стал, д);
        _тангаж = -1f - 3f * Доля(t, 2.8f, 3.6f);
        if (i > 0 && Раз(40 + i, i * У_ДВЕРИ + 0.35f))
            Звук("шаги_пол", -20f);
        for (int с = 0; с < 3; с++)
        {
            float когда = 1.8f + с * 0.26f;
            if (Раз(60 + i * 4 + с, i * У_ДВЕРИ + когда) && с == 0)
                Звук("стук_дерево", -8f);
            // удар виден: голова вздрагивает вместе с рукой
            float удар = t - когда;
            if (удар is > 0f and < 0.12f)
                _тангаж += 0.5f * Mathf.Sin(удар / 0.12f * Mathf.Pi);
        }
    }

    // ------------------------------------------------------------ тёмная

    private void Моют()
    {
        // пятно, которого не отмыть
        Пятно(new(0.15f, 0.004f, -2.2f), 0.45f, new StandardMaterial3D { AlbedoColor = new Color("#5a1f1a"), Roughness = 0.25f });
        Поставить(МЕБЕЛЬ + "bucket.glb", new(-0.62f, 0, -2.0f), 20, часть: "bucket_3");
        string кто(int i, string иначе) => i < _кто.Count ? _кто[i] : иначе;
        Человек(кто(0, "лида"), new(0.25f, 0, -2.75f), 180f, "Loot", 0f);
        Человек(кто(1, "нина"), new(-0.85f, 0, -2.85f), 215f, "Loot", 1.3f);
        Глаза(new(0.1f, 1.6f, 0.75f), 0f, -13f);
        Звук("тряпка", -13f, петля: true);
    }

    private void Моют_дальше()
    {
        // поздоровался — руки встали; и опять моют, головы не подняв
        bool замерли = _t is > 9.2f and < 11.4f;
        foreach (var ф in _люди)
            ф.м.проигрыватель.SpeedScale = замерли ? 0f : 1f;
        if (_звучит.LastOrDefault() is { } з && IsInstanceValid(з))
            з.StreamPaused = замерли;
    }

    // ------------------------------------------------------------- кухня

    private void Кухня()
    {
        Воздух("#d9e6ec", "#c4b496", 0.8f, 0.0f);
        var краска = Зал3D.Текстура(ДОМ + "painted_wood.jpg", 1.4f, new Color("#9fc4b4"), 0.6f);
        var верх = Зал3D.Текстура(ОБОИ + "whitewash.jpg", 1.5f, new Color("#f2ece0"), 1f);
        const float Z = -2.1f;
        Стена_с_окном(new(0, 0, Z), 3.2f, 2.6f, 1.35f, 0.88f, 1.4f, верх);
        foreach (int с in new[] { -1, 1 })
        {
            Плита(new(0.1f, 1.3f, 4.2f), new(с * 1.65f, 0.65f, 0), краска);
            Плита(new(0.1f, 1.3f, 4.2f), new(с * 1.65f, 1.95f, 0), верх);
        }
        Плита(new(3.4f, 0.1f, 4.4f), new(0, -0.05f, 0), Зал3D.Текстура(ОБОИ + "linoleum.jpg", 1.1f, Colors.White, 0.5f));
        Плита(new(3.4f, 0.1f, 4.4f), new(0, 2.65f, 0), верх);
        foreach (int с in new[] { -1, 1 })
            Штора(new(с * 0.86f, 1.62f, Z + 0.14f), 0.42f, 1.5f, "#e8d9a8");
        Плита(new(1.6f, 0.05f, 0.24f), new(0, 0.87f, Z + 0.15f), Краска("#f0ece2"));
        // стол у окна, за столом — герой
        Поставить(МЕБЕЛЬ + "table.glb", new(0, 0, Z + 0.78f), 90);
        Плита(new(1.5f, 0.008f, 0.9f), new(0, 0.757f, Z + 0.78f), Зал3D.Текстура(ОБОИ + "wallpaper_lattice.jpg", 0.5f, new Color("#f4e7d0"), 0.35f));
        Поставить(МЕБЕЛЬ + "cup.glb", new(0.34f, 0.762f, Z + 0.86f), 30);
        Поставить(МЕБЕЛЬ + "plate.glb", new(-0.4f, 0.762f, Z + 0.82f), 0);
        Поставить(МЕБЕЛЬ + "stool.glb", new(-0.95f, 0, Z + 0.95f), 15);
        // плита и чайник
        Поставить("res://модели/кухня/GasStove.glb", new(1.28f, 0, Z + 0.62f), -90);
        Чайник(new(1.2f, 0.89f, Z + 0.5f));
        // телефон — экраном вверх, у чашки
        _телефон = new Node3D { Position = new(0.06f, 0.768f, Z + 0.98f), RotationDegrees = new(0, 12, 0) };
        _сцена!.AddChild(_телефон);
        Плита(new(0.076f, 0.009f, 0.155f), Vector3.Zero, Краска("#15171a"), _телефон);
        _экран = Краска("#0c1014");
        Плита(new(0.068f, 0.002f, 0.142f), new(0, 0.0055f, 0), _экран, _телефон);
        _телефон.AddChild(new Label3D
        {
            Name = "кто", Text = "Мама", FontSize = 64, PixelSize = 0.0003f, Position = new(0, 0.0075f, -0.025f), RotationDegrees = new(-90, 0, 0),
            Modulate = Colors.White, OutlineSize = 0, Visible = false,
        });
        // за окном — тот же двор, но в солнце
        Плита(new(100, 0.2f, 80), new(0, -7.2f, -45), Краска("#e6edf2"));
        Напротив(new(0, -7.1f, -30), 42f);
        Дерево(new(-4f, -7.1f, -13f), 6.6f, 1);
        _солнце = Солнечный(new(-30f, 196f, 0), "#ffe0a4", 3.0f);
        Глаза(new(0.05f, 1.28f, Z + 1.75f), 0f, -12f);
        Звук("кипение", -26f, петля: true);
        Звук("холодильник", -30f, петля: true);
        Звук("воробьи", -26f);
    }

    private void Чайник(Vector3 где)
    {
        var у = new Node3D { Position = где, RotationDegrees = new(0, -140, 0) };
        _сцена!.AddChild(у);
        var эмаль = new StandardMaterial3D { AlbedoColor = new Color("#c8412f"), Roughness = 0.25f };
        var чёрное = Краска("#1c1a18");
        void Часть(Mesh м, Vector3 г, Material к, Vector3? поворот = null, Vector3? как = null)
            => у.AddChild(new MeshInstance3D { Mesh = м, Position = г, MaterialOverride = к, RotationDegrees = поворот ?? Vector3.Zero, Scale = как ?? Vector3.One });
        Часть(new CylinderMesh { TopRadius = 0.085f, BottomRadius = 0.115f, Height = 0.13f }, new(0, 0.065f, 0), эмаль);
        Часть(new SphereMesh { Radius = 0.086f, Height = 0.09f }, new(0, 0.132f, 0), эмаль);
        Часть(new SphereMesh { Radius = 0.016f, Height = 0.032f }, new(0, 0.19f, 0), чёрное);
        Часть(new CylinderMesh { TopRadius = 0.013f, BottomRadius = 0.024f, Height = 0.14f }, new(0.135f, 0.1f, 0), эмаль, new(0, 0, -46));
        Часть(new TorusMesh { InnerRadius = 0.085f, OuterRadius = 0.1f }, new(0, 0.18f, 0), чёрное, new(90, 0, 0), new(1, 1, 0.9f));
        var пар = new CpuParticles3D
        {
            Amount = 16, Lifetime = 1.6, Position = new(0.2f, 0.17f, 0), Direction = Vector3.Up, Spread = 14, Gravity = new(0, 0.12f, 0),
            InitialVelocityMin = 0.12f, InitialVelocityMax = 0.24f, ScaleAmountMin = 0.5f, ScaleAmountMax = 1.6f,
            Mesh = new QuadMesh
            {
                Size = new(0.07f, 0.07f),
                Material = new StandardMaterial3D
                {
                    AlbedoColor = new Color(1, 1, 1, 0.16f), AlbedoTexture = Мир.Пятно(), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
                },
            }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        у.AddChild(пар);
    }

    private void Кухня_живёт(float dt)
    {
        if (_телефон is not { } т)
            return;
        if (_экран is { } э)
        {
            bool горит = _звонит || _снял >= 0f;
            э.AlbedoColor = горит ? new Color("#274a5e") : new Color("#0c1014");
            э.EmissionEnabled = горит;
            э.Emission = new Color("#2f6f8e");
            э.EmissionEnergyMultiplier = 1.4f;
            if (т.GetNodeOrNull<Label3D>("кто") is { } кто)
                кто.Visible = горит;
        }
        if (_звонит)
        {
            // вибрирует — по чуть-чуть ползёт по клеёнке
            bool жужжит = Mathf.PosMod(_t, 1.6f) < 0.9f;
            т.RotationDegrees = new(0, 12f + (жужжит ? 1.6f * Mathf.Sin(_t * 95f) : 0f), 0);
            _тангаж = Mathf.Lerp(_тангаж, -18f, 1f - Mathf.Exp(-2f * dt));
        }
        if (_снял < 0f)
            return;
        _снял += dt;
        float д = Доля(_снял, 0f, 0.75f);
        // к правому уху: мимо глаз, экраном к щеке
        var ухо = _стоит + new Vector3(0.27f, -0.06f, 0.02f);
        т.Position = new Vector3(0.06f, 0.768f, -1.12f).Lerp(ухо, д) + new Vector3(0, 0.07f * Mathf.Sin(д * Mathf.Pi), 0);
        т.RotationDegrees = new Vector3(0, 12, 0).Lerp(new(70, -35, 65), д);
        _тангаж = Mathf.Lerp(_тангаж, 2f, 1f - Mathf.Exp(-1.6f * dt));
    }

    // ------------------------------------------------------------- кирпичи

    private MeshInstance3D Плита(Vector3 размер, Vector3 где, Material чем, Node3D? куда = null)
    {
        var м = new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где, MaterialOverride = чем };
        (куда ?? _сцена!).AddChild(м);
        return м;
    }

    /// <summary>Стена поперёк с окном посередине; рама — моделью.</summary>
    private void Стена_с_окном(Vector3 где, float ширина, float высота, float окно, float подоконник, float вверх, Material чем)
    {
        float бок = (ширина - окно) / 2, над = высота - подоконник - вверх;
        foreach (int с in new[] { -1, 1 })
            Плита(new(бок, высота, 0.3f), где + new Vector3(с * (окно + бок) / 2, высота / 2, -0.1f), чем);
        Плита(new(окно, подоконник, 0.3f), где + new Vector3(0, подоконник / 2, -0.1f), чем);
        Плита(new(окно, над, 0.3f), где + new Vector3(0, высота - над / 2, -0.1f), чем);
        Поставить(МЕБЕЛЬ + "window.glb", где + new Vector3(0, подоконник, -0.08f), 0, вписать: new(окно, вверх, 0.09f));
    }

    /// <summary>Модель из файла: низом и серединой на точку, как мебель в мире.</summary>
    private Node3D? Поставить(string путь, Vector3 где, float рыск, string? часть = null, Vector3? вписать = null)
    {
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь)?.Instantiate() is not Node3D сцена)
            return null;
        if (часть is not null)
            foreach (var н in сцена.FindChildren("*", "MeshInstance3D", true, false))
                ((Node3D)н).Visible = н.Name.ToString().Contains(часть, StringComparison.OrdinalIgnoreCase);
        // стекло у картины прозрачное вовсе: за ним светает
        foreach (var н in сцена.FindChildren("*glass*", "MeshInstance3D", true, false))
            ((Node3D)н).Visible = false;
        var р = Мир.Рамка_сцены(сцена);
        var опора = new Node3D { Position = где, RotationDegrees = new(0, рыск, 0) };
        var держит = new Node3D { Scale = вписать is { } в ? new(в.X / р.Size.X, в.Y / р.Size.Y, в.Z / Mathf.Max(р.Size.Z, 0.01f)) : Vector3.One };
        _сцена!.AddChild(опора);
        опора.AddChild(держит);
        держит.AddChild(сцена);
        сцена.Position = new(-(р.Position.X + р.Size.X / 2), -р.Position.Y, -(р.Position.Z + р.Size.Z / 2));
        return опора;
    }

    private void Дерево(Vector3 где, float высота, int какое)
    {
        // в файле их три, и лежат они в одной точке: берётся одно
        if (GD.Load<PackedScene>("res://модели/деревья_мёртвые.fbx")?.Instantiate() is not Node3D сцена)
            return;
        var меши = сцена.FindChildren("*", "MeshInstance3D", true, false).Select(н => ((MeshInstance3D)н).Mesh).ToList();
        сцена.Free();
        if (меши.Count == 0)
            return;
        var меш = меши[какое % меши.Count];
        var р = меш.GetAabb();
        float к = высота / р.Size.Z;
        var с = р.GetCenter();
        var у = new Node3D { Position = где, RotationDegrees = new(-90, 37 * какое + где.X * 11, 0), Scale = Vector3.One * к };
        у.AddChild(new MeshInstance3D { Mesh = меш, Position = new(-с.X, -с.Y, -р.Position.Z), MaterialOverride = Краска("#3a332c") });
        _сцена!.AddChild(у);
    }

    /// <summary>Пятно на земле — рваное: пять кругов внахлёст.</summary>
    private void Пятно(Vector3 где, float r, Material чем)
    {
        for (int i = 0; i < 5; i++)
        {
            float а = i * 2.4f + где.X * 3f, к = i == 0 ? 0.85f : 0.42f + 0.07f * i;
            _сцена!.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = r * к, BottomRadius = r * к, Height = 0.008f, RadialSegments = 26 },
                Position = где + (i == 0 ? Vector3.Zero : new Vector3(Mathf.Cos(а), 0, Mathf.Sin(а) * 0.7f) * r * 0.75f), Scale = new(1.25f, 1, 0.85f), MaterialOverride = чем,
            });
        }
    }

    private void Сугроб(Vector3 где, float r, float высота)
        => _сцена!.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = r, Height = r * 2, RadialSegments = 14, Rings = 8 }, Position = где - new Vector3(0, высота * 0.25f, 0),
            Scale = new(1, высота * 1.25f / r, 0.8f), MaterialOverride = Краска("#cfd7dd"),
        });

    /// <summary>Дом напротив: серая панель и ряды окон — половина в солнце.</summary>
    private void Напротив(Vector3 где, float ширина)
    {
        Плита(new(ширина, 14f, 8f), где + new Vector3(0, 7f, 0), Зал3D.Текстура(ДОМ + "facade.jpg", 3f, new Color("#c9c4ba"), 1f));
        var окно = new StandardMaterial3D { AlbedoColor = new Color("#5a6874"), Roughness = 0.2f, Metallic = 0.3f };
        int n = (int)(ширина / 2.8f);
        var мн = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Size = new(1.4f, 1.4f, 0.1f), Material = окно }, InstanceCount = n * 5 };
        for (int э = 0; э < 5; э++)
            for (int i = 0; i < n; i++)
                мн.SetInstanceTransform(э * n + i, new Transform3D(Basis.Identity, где + new Vector3((i - (n - 1) / 2f) * 2.8f, 1.7f + э * 2.7f, 4.02f)));
        _сцена!.AddChild(new MultiMeshInstance3D { Multimesh = мн });
    }

    private void Штора(Vector3 где, float ширина, float высота, string цвет)
    {
        // складками: пять полос с шагом по глубине
        for (int i = 0; i < 5; i++)
            Плита(new(ширина / 5 + 0.01f, высота, 0.035f), где + new Vector3((i - 2) * ширина / 5, 0, i % 2 == 0 ? 0.02f : -0.012f), Краска(цвет));
    }

    private void Свечной_огарок(Vector3 где)
    {
        var воск = Краска("#e8dcc0");
        _сцена!.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.022f, BottomRadius = 0.026f, Height = 0.035f }, Position = где + new Vector3(0, 0.018f, 0), MaterialOverride = воск });
        _сцена!.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.055f, Height = 0.006f }, Position = где + new Vector3(0, 0.003f, 0), MaterialOverride = воск });
    }

    private DirectionalLight3D Солнечный(Vector3 углы, string цвет, float сила)
    {
        var л = new DirectionalLight3D
        {
            RotationDegrees = углы, LightColor = new Color(цвет), LightEnergy = сила, ShadowEnabled = true, DirectionalShadowMaxDistance = 45f,
        };
        _сцена!.AddChild(л);
        return л;
    }

    private static readonly StandardMaterial3D КАПЛЯ = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("#eaf4fa"), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
    };

    /// <summary>С края капает: редкие тяжёлые капли полосой.</summary>
    private void Капает(Vector3 где, float полширины)
        => _сцена!.AddChild(new CpuParticles3D
        {
            Amount = (int)(14 * полширины), Lifetime = Mathf.Sqrt(2f * где.Y / 9.8f), Position = где, Randomness = 1f,
            Mesh = new SphereMesh { Radius = 0.009f, Height = 0.05f, RadialSegments = 5, Rings = 3, Material = КАПЛЯ },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new(полширины, 0.01f, 0.08f),
            Direction = Vector3.Down, Spread = 0, InitialVelocityMin = 0f, InitialVelocityMax = 0.1f, Gravity = new(0, -9.8f, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

    private Фигура? Человек(string id, Vector3 где, float рыск, string клип, float фаза)
        => Поставить_человека(Люди.Цвета_соседа(id, Мир.Пальто(id), new Color("#c9a58c")), где, рыск, клип, фаза);

    private Фигура? Поставить_человека(Люди.Цвета цвета, Vector3 где, float рыск, string клип, float фаза)
    {
        if (Люди.Собрать(цвета) is not { } м)
            return null;
        var у = new Node3D { Position = где, RotationDegrees = new(0, рыск, 0) };
        _сцена!.AddChild(у);
        у.AddChild(м.корень);
        var ф = new Фигура { м = м, где = у, клип = м.проигрыватель.HasAnimation(клип) ? клип : "Idle" };
        if (м.проигрыватель.HasAnimation(ф.клип))
        {
            м.проигрыватель.Play(ф.клип);
            м.проигрыватель.Seek(фаза % Mathf.Max(0.1f, (float)м.проигрыватель.CurrentAnimationLength), true);
        }
        if (Взгляд3D.Можно(м.скелет))
            м.скелет.AddChild(ф.взгляд = new Взгляд3D());
        _люди.Add(ф);
        return ф;
    }

    private static void Лопата(Фигура ф)
    {
        float к = 1f / Mathf.Max(ф.м.скелет.GlobalBasis.Scale.X, 0.0001f);
        var у = new Node3D { Scale = Vector3.One * к, RotationDegrees = new(-90, 0, 0) };
        ф.м.кисть.AddChild(у);
        var дерево = Краска("#8a6a44");
        var сталь = new StandardMaterial3D { AlbedoColor = new Color("#6d7278"), Roughness = 0.4f, Metallic = 0.7f };
        у.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.017f, BottomRadius = 0.017f, Height = 1.15f }, Position = new(0, 0.35f, 0), MaterialOverride = дерево });
        у.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.24f, 0.3f, 0.018f) }, Position = new(0, 1.05f, 0.01f), MaterialOverride = сталь });
    }

    /// <summary>Проба: что на экране.</summary>
    public string Сейчас()
        => $"картина «{_что}», t {_t:0.0}{(Заела ? ", заело" : "")}, людей {_люди.Count}: {string.Join(", ", _люди.Select(ф => $"{ф.клип}@{ф.где.Position}"))}";
}
