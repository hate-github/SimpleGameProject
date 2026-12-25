// Колония (23.12.2026, истинная концовка; замысел автора): заключённых подключают
// к виртуальной реальности. Палата №12, коридор с одиннадцатью такими же, пост.
// Здание — не лаборатория будущего, а бывшая больница или тюрьма: кафель,
// масляная краска, линолеум, лампы, стальные двери с кормушкой, капсулы с
// шильдиком нашего завода. План и слова — `Дом.Экран.Колония`, модели —
// `конвейер/колония_кодом.py`, экраны — `ЭкранКолонии`, ведёт `ДомУзел.Колония.cs`.
//
// Коридор идёт от палаты (z = 0) к посту (−Z): справа 11, 9 … 1, слева 10 … 2.

using Godot;
using Дом.Экран;
using План = Дом.Экран.Колония;

namespace Дом.Годот;

public partial class Колония3D : Место3D
{
    public static readonly Vector3 ГДЕ = new(0, -60, -3600);
    private const string МОДЕЛИ = "res://модели/колония/";
    private const float СТЕНА = 0.12f, В = План.ВЫСОТА, П = План.ШИРИНА / 2, НИЗ = 1.5f;
    // палата №12 — за торцом коридора; пост — за другим
    private const float ПАЛАТА_X = 2.1f, ПАЛАТА_Z = 4.5f, КАПСУЛА_Z = 2.5f;
    private const float ПОСТ_X = 3.2f, ПОСТ_Z = -План.КОРИДОР - 5.6f;
    // экраны моделей: ширина, высота, середина по высоте, лицо вперёд, сдвиг вбок
    private static readonly (float ш, float в, float y, float z, float x) CRT = (0.33f, 0.25f, 0.225f, 0.213f, 0f),
                                                                          TV = (0.88f, 0.66f, 0.60f, 0.292f, -0.15f);
    private static readonly Vector3 ПЕТЛЯ_КРЫШКИ = new(0.45f, 0.75f, 0);
    private const float РАСПАХНУТА = -1.25f, ЛОЖЕ = 0.58f, ЛЕЖАК = 0.42f;

    public override МестоЦвета Цвет => МестоЦвета.Колония;
    /// <summary>Лежит в капсуле головой от двери: ноги и взгляд — к коридору.</summary>
    public override (Vector3 где, float рыск) Начало => (GlobalPosition + new Vector3(0, ЛЕЖАК + 0.01f, КАПСУЛА_Z + 0.70f), 0f);

    private StandardMaterial3D _кафель = null!, _краска = null!, _побелка = null!, _линолеум = null!, _плитка_пола = null!, _бетон = null!,
                               _сталь = null!, _тёмное = null!, _лампа = null!, _лампа_тухнет = null!, _стекло = null!, _полоса = null!, _свет_снаружи = null!;
    private readonly Dictionary<(Material, int), SurfaceTool> _куски = new();
    private readonly List<(Vector3, Vector3)> _твёрдо = new();
    private readonly List<(MeshInstance3D экран, ShaderMaterial м, string картина)> _экраны = new();
    private readonly List<StandardMaterial3D> _огоньки = new();
    private Node3D _крышка = null!, _дверь_поста = null!, _дверь_наружу = null!;
    private StaticBody3D? _лежак;
    private StaticBody3D? _твердь_двери_поста, _твердь_выхода;
    private ShaderMaterial _дыхание = null!, _глаз = null!, _большой_зал = null!;
    private MeshInstance3D _большой = null!;
    private OmniLight3D _мигает = null!, _от_большого = null!, _снаружи = null!;
    private float _t, _крышка_сейчас, _крышка_куда, _крышка_ход = 1f, _моргнёт = -1f, _всплеск, _открыт_пост, _выход, _дверь_скрип = -1f;
    private readonly float[] _лицо = ЛицоГлаза.У(Настроение.ПОКОЙ).Числа();
    private Настроение _какое = Настроение.ПОКОЙ;
    private bool _глаз_на_большом, _глаз_везде, _говорит, _отвёл, _пост_открыт, _выход_открыт;

    // ------------------------------------------------------------- для узла

    public Предмет Капсула { get; private set; } = null!;
    public Предмет Выход { get; private set; } = null!;
    /// <summary>Вещи, на которые можно посмотреть: «мысль» по имени.</summary>
    public readonly Dictionary<string, Предмет> Вещи = new(System.StringComparer.Ordinal);

    public Vector3 Большой_экран => GlobalPosition + new Vector3(-0.15f, 1.55f, ПОСТ_Z + 0.95f);
    /// <summary>Середина стены малых экранов — слева от большого.</summary>
    public Vector3 Малые_экраны => GlobalPosition + new Vector3(-1.72f, 1.4f, ПОСТ_Z + 0.7f);
    public Vector3 Стул_где => GlobalPosition + new Vector3(0.1f, 0.5f, ПОСТ_Z + 2.9f);
    public Vector3 Дверь_где => GlobalPosition + new Vector3(ПОСТ_X, 1.2f, ВЫХОД_Z);
    /// <summary>Куда герой встаёт у своей капсулы.</summary>
    public Vector3 У_капсулы => GlobalPosition + new Vector3(1.12f, 0.03f, КАПСУЛА_Z - 0.35f);
    public Vector3 В_капсуле => Начало.где;
    public static bool На_посту(Vector3 место) => место.Z < -План.КОРИДОР - 1.35f;
    private const float ВЫХОД_Z = -План.КОРИДОР - 1.7f;

    // ------------------------------------------------------------ построить

    public override void Построить()
    {
        Position = ГДЕ;
        Воздух = Новый_воздух("#050807", "#a9c4bd", 0.30f, "#0c1413", 0.018f);
        _кафель = Плиткой(МОДЕЛИ + "tile_white.jpg", 1.2f, "#e4e8e2", 0.35f);
        _краска = Плиткой(ДОМ + "painted_wood.jpg", 1.6f, "#6f9a8c", 0.45f);
        _побелка = Плиткой(ОБОИ + "whitewash.jpg", 1.8f, "#d5d8cd");
        _линолеум = Плиткой(МОДЕЛИ + "lino.jpg", 2.0f, "#f0e6da", 0.55f);
        _плитка_пола = Плиткой(МОДЕЛИ + "tile_white.jpg", 1.2f, "#9aa39c", 0.45f);
        _бетон = Плиткой(ДОМ + "concrete.jpg", 1.6f, "#a5a69c");
        _сталь = Краска("#8d9692", шерох: 0.4f);
        _тёмное = Краска("#1b1f1e");
        _полоса = Краска("#33564d", шерох: 0.5f);
        _лампа = Краска("#eefcf4", 2.1f);
        _лампа_тухнет = Краска("#eefcf4", 2.1f);
        _свет_снаружи = new() { AlbedoColor = new Color("#ffffff"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        _стекло = new()
        {
            AlbedoColor = new Color(0.62f, 0.80f, 0.76f, 0.07f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        _глаз = Зал3D.Глаз_краска(Настроение.ПОКОЙ);
        _дыхание = new ShaderMaterial { Shader = new Shader { Code = ДЫХАНИЕ } };
        Палата_своя();
        Коридор_построить();
        foreach (var п in План.ПАЛАТЫ)
            Палата_чужая(п);
        Пост();
        foreach (var ((м, _), что) in _куски)
            AddChild(new MeshInstance3D { Mesh = что.Commit(), MaterialOverride = м });
        _куски.Clear();
        Твердь(this, Поверхность.БЕТОН, _твёрдо.ToArray());
        Лежак(true);
        Гул("лампа", -19f, 0.9f);
        Гул("машинный_зал", -23f, 0.8f);
    }

    /// <summary>Коробка здания: сетки сшиваются по материалу и по четырём метрам
    /// коридора — на одну сетку не больше восьми ламп.</summary>
    private void Короб(Vector3 размер, Vector3 где, Material м, bool твёрд = false)
    {
        var ключ = (м, Mathf.FloorToInt((где.Z - 0.01f) / План.ПАЛАТА) * 3 + Math.Sign(где.X) * (Mathf.Abs(где.X) > П + 0.3f ? 1 : 0));
        if (!_куски.TryGetValue(ключ, out var что))
        {
            _куски[ключ] = что = new SurfaceTool();
            что.Begin(Mesh.PrimitiveType.Triangles);
        }
        что.AppendFrom(new BoxMesh { Size = размер }, 0, new Transform3D(Basis.Identity, где));
        if (твёрд)
            _твёрдо.Add((размер, где));
    }

    /// <summary>Стена в две краски: низ — кафель или масло, верх — побелка.
    /// <paramref name="от"/> и <paramref name="до"/> — углы по полу, толщина — поперёк.</summary>
    private void Стена(Vector3 от, Vector3 до, Material низ, float y0 = 0f, float? y1 = null)
    {
        float верх = y1 ?? В;
        var р = new Vector3(Mathf.Max(Mathf.Abs(до.X - от.X), СТЕНА), 0, Mathf.Max(Mathf.Abs(до.Z - от.Z), СТЕНА));
        var с = (от + до) / 2;
        if (y0 < НИЗ)
            Короб(р with { Y = Mathf.Min(верх, НИЗ) - y0 }, с with { Y = (y0 + Mathf.Min(верх, НИЗ)) / 2 }, низ);
        if (верх > НИЗ)
            Короб(р with { Y = верх - Mathf.Max(y0, НИЗ) }, с with { Y = (Mathf.Max(y0, НИЗ) + верх) / 2 }, _побелка);
        if (y0 < НИЗ && верх > НИЗ)
            Короб((р + new Vector3(0.006f, 0, 0.006f)) with { Y = 0.03f }, с with { Y = НИЗ }, _полоса);
        _твёрдо.Add((р with { Y = верх - y0 }, с with { Y = (y0 + верх) / 2 }));
    }

    private void Плиты(float x0, float x1, float z0, float z1, Material пол)
    {
        // кусками: длинный коридор одной плитой собрал бы на себя все лампы
        int n = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / План.ПАЛАТА - 0.01f));
        for (int i = 0; i < n; i++)
        {
            float а = Mathf.Lerp(z0, z1, i / (float)n), б = Mathf.Lerp(z0, z1, (i + 1) / (float)n);
            Короб(new(x1 - x0, 0.2f, б - а), new((x0 + x1) / 2, -0.1f, (а + б) / 2), пол);
            Короб(new(x1 - x0, 0.2f, б - а), new((x0 + x1) / 2, В + 0.1f, (а + б) / 2), _побелка);
        }
        _твёрдо.Add((new(x1 - x0, 0.4f, z1 - z0), new((x0 + x1) / 2, -0.2f, (z0 + z1) / 2)));
    }

    private OmniLight3D Лампа(Vector3 где, float сила, float далеко, bool вдоль, StandardMaterial3D? м = null)
    {
        Брус(вдоль ? new(0.16f, 0.06f, 1.2f) : new(1.2f, 0.06f, 0.16f), где with { Y = В - 0.04f }, м ?? _лампа);
        Брус(вдоль ? new(0.24f, 0.02f, 1.3f) : new(1.3f, 0.02f, 0.24f), где with { Y = В - 0.005f }, _сталь);
        var с = new OmniLight3D { Position = где with { Y = В - 0.95f }, LightColor = new Color("#e2fff0"), LightEnergy = сила, OmniRange = далеко, OmniAttenuation = 0.9f };
        AddChild(с);
        return с;
    }

    private Label3D Надпись(string что, Vector3 где, float рыск, float размер, string цвет, Node3D? куда = null)
    {
        var н = new Label3D
        {
            Text = что, Font = Стиль.Буквы, FontSize = 64, PixelSize = размер / 64f, Position = где, RotationDegrees = new(0, рыск, 0),
            Modulate = new Color(цвет), OutlineSize = 0, DoubleSided = false, Shaded = true,
        };
        (куда ?? this).AddChild(н);
        return н;
    }

    private Предмет Вещь(string имя, Node3D куда, Vector3 размер, Vector3 где)
    {
        var п = Предмет.Вокруг(куда, new Aabb(где - размер / 2, размер), 0.06f, "колония_" + имя);
        _предметы.Add(п);
        Вещи[имя] = п;
        return п;
    }

    // --------------------------------------------------------- палата №12

    private void Палата_своя()
    {
        const float X = ПАЛАТА_X, Z = ПАЛАТА_Z;
        Плиты(-X - СТЕНА, X + СТЕНА, 0, Z + СТЕНА, _плитка_пола);
        Стена(new(-X - СТЕНА / 2, 0, 0), new(-X - СТЕНА / 2, 0, Z), _кафель);
        Стена(new(X + СТЕНА / 2, 0, 0), new(X + СТЕНА / 2, 0, Z), _кафель);
        Стена(new(-X, 0, Z + СТЕНА / 2), new(X, 0, Z + СТЕНА / 2), _кафель);
        Лампа(new(0.75f, 0, 2.1f), 1.05f, 4.6f, true);

        var к = Капсула_поставить(new(0, 0, КАПСУЛА_Z), 180f, true);
        _крышка = к.GetNode<Node3D>("крышка");
        // дыхание на стекле — видно только изнутри, снизу
        _крышка.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new(0.62f, 0.62f) }, Position = new(-0.45f, 0.168f, -0.62f), RotationDegrees = new(90, 0, 0), MaterialOverride = _дыхание,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        Надпись("НПО «ВЕКТОР-3» · изд. 12", new(0, 0.630f, 1.2285f), 0, 0.021f, "#26302c", к);
        Вещь("шильдик", к, new(0.44f, 0.2f, 0.06f), new(0, 0.62f, 1.23f));
        Капсула = Предмет.Вокруг(к, new Aabb(new(-0.5f, 0.3f, -1.18f), new(1.0f, 0.8f, 2.36f)), 0.02f, "капсула_12");
        _предметы.Add(Капсула);

        Экран_на_стене(new(0, 1.72f, Z - 0.30f), 180f, "кухня", 1.7f);
        Вещь("экран_12", this, new(0.7f, 0.6f, 0.3f), new(0, 2.1f, Z - 0.28f));

        // снятая плитка: ниша, жгуты, сам лист — у стены на полу
        Брус(new(0.03f, 0.92f, 0.82f), new(-X + 0.012f, 1.02f, 1.35f), _тёмное);
        var цвета = new[] { "#b8433a", "#c9a24a", "#3f6f8f", "#dcdcd0", "#4d7a4a" };
        for (int i = 0; i < 9; i++)
        {
            var жила = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.008f, BottomRadius = 0.008f, Height = 0.9f - 0.05f * (i % 3), RadialSegments = 6, Rings = 1 },
                Position = new(-X + 0.04f + 0.012f * (i % 2), 1.02f, 1.03f + i * 0.078f), RotationDegrees = new(((i * 37) % 11) - 5, 0, 0),
                MaterialOverride = Краска(цвета[i % цвета.Length], шерох: 0.5f),
            };
            AddChild(жила);
        }
        Брус(new(0.05f, 0.14f, 0.24f), new(-X + 0.05f, 1.2f, 1.38f), _сталь);
        var лист = Брус(new(0.025f, 0.9f, 0.8f), new(-X + 0.18f, 0.44f, 2.45f), _кафель);
        лист.RotationDegrees = new(0, 0, -11);
        Вещь("панель", this, new(0.12f, 0.95f, 0.85f), new(-X + 0.05f, 1.02f, 1.35f));

        // раковина с одним краном и сток посреди пола
        Брус(new(0.36f, 0.16f, 0.46f), new(X - 0.2f, 0.8f, 0.75f), Краска("#dfe5df", шерох: 0.25f));
        Брус(new(0.26f, 0.02f, 0.34f), new(X - 0.21f, 0.878f, 0.75f), Краска("#93a09a", шерох: 0.4f));
        Брус(new(0.16f, 0.03f, 0.03f), new(X - 0.1f, 1.06f, 0.75f), _сталь);
        Брус(new(0.05f, 0.7f, 0.05f), new(X - 0.08f, 0.38f, 0.75f), _сталь);
        Брус(new(0.24f, 0.006f, 0.24f), new(1.25f, 0.003f, 1.0f), _тёмное);

        Дверь_камеры(new(-0.43f, 0, 0), -98f);
    }

    /// <summary>Капсула: головой к −Z своих осей. Крышка — узел «крышка» на петле.</summary>
    private Node3D Капсула_поставить(Vector3 где, float рыск, bool своя)
    {
        var к = new Node3D { Position = где, RotationDegrees = new(0, рыск, 0) };
        AddChild(к);
        Модель(МОДЕЛИ + "Capsule.glb", Vector3.Zero, 0, 1f, к);
        var крышка = new Node3D { Name = "крышка", Position = ПЕТЛЯ_КРЫШКИ };
        к.AddChild(крышка);
        Модель(МОДЕЛИ + "CapsuleLid.glb", Vector3.Zero, 0, 1f, крышка);
        if (Модель(МОДЕЛИ + "CapsuleGlass.glb", Vector3.Zero, 0, 1f, крышка) is { } с)
            foreach (var м in с.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                м.MaterialOverride = _стекло;
        var поперёк = Mathf.Abs(Mathf.Sin(Mathf.DegToRad(рыск))) > 0.5f;
        var размер = поперёк ? new Vector3(2.3f, 1.0f, 0.92f) : new Vector3(0.92f, 1.0f, 2.3f);
        if (своя)
            _капсула_твердь = (размер, где + Vector3.Up * 0.5f);
        else
            _твёрдо.Add((размер, где + Vector3.Up * 0.5f));
        return к;
    }

    private (Vector3 размер, Vector3 где) _капсула_твердь;
    private StaticBody3D? _капсула_тело;

    /// <summary>Лежит ли герой: под ним лежак, а борта его не выталкивают.</summary>
    public void Лежак(bool да)
    {
        if (да == (_лежак is not null))
            return;
        if (да)
        {
            _капсула_тело?.QueueFree();
            _капсула_тело = null;
            _лежак = Твердь(this, Поверхность.БЕТОН, (new Vector3(0.9f, 0.1f, 2.1f), new Vector3(0, ЛЕЖАК - 0.05f, КАПСУЛА_Z)));
        }
        else
        {
            _лежак!.QueueFree();
            _лежак = null;
        }
    }

    public void Капсула_твёрдая() => _капсула_тело ??= Твердь(this, Поверхность.БЕТОН, _капсула_твердь);

    /// <summary>Крышка своей капсулы: открыть или закрыть за <paramref name="секунд"/>.</summary>
    public void Крышка(bool открыта, float секунд)
    {
        _крышка_куда = открыта ? 1f : 0f;
        _крышка_ход = 1f / Mathf.Max(0.01f, секунд);
    }

    /// <summary>Есть ли дыхание на стекле: 0 — нет.</summary>
    public void Дышит(float сила) => _дыхание.SetShaderParameter("power", сила);

    private MeshInstance3D Экран(Node3D на, (float ш, float в, float y, float z, float x) м, string картина, float сдвиг)
    {
        var краска = ЭкранКолонии.Краска(картина, сдвиг);
        var э = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new(м.ш, м.в) }, Position = new(м.x, м.y, м.z + 0.004f), MaterialOverride = краска,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        на.AddChild(э);
        _экраны.Add((э, краска, картина));
        return э;
    }

    private void Экран_на_стене(Vector3 где, float рыск, string картина, float мерка)
    {
        var у = new Node3D { Position = где, RotationDegrees = new(0, рыск, 0), Scale = Vector3.One * мерка };
        AddChild(у);
        var наклон = new Node3D { RotationDegrees = new(9, 0, 0) };
        у.AddChild(наклон);
        Модель(МОДЕЛИ + "Crt.glb", Vector3.Zero, 0, 1f, наклон);
        Экран(наклон, CRT, картина, где.Z * 3.1f + где.X);
        Брус(new(0.34f, 0.02f, 0.40f), new(0, -0.015f, -0.02f), _сталь, наклон);
        Брус(new(0.03f, 0.16f, 0.24f), new(0, -0.09f, -0.10f), _сталь, у);
    }

    private Node3D Дверь_камеры(Vector3 петля, float рыск)
    {
        var у = new Node3D { Position = петля, RotationDegrees = new(0, рыск, 0) };
        AddChild(у);
        Модель(МОДЕЛИ + "CellDoor.glb", Vector3.Zero, 0, 1f, у);
        return у;
    }

    // ------------------------------------------------------------- коридор

    private void Коридор_построить()
    {
        const float K = План.КОРИДОР;
        Плиты(-П - СТЕНА, П + СТЕНА, -K, 0, _линолеум);
        // торцы: дверь палаты №12 и дверь поста — проёмы по 0.92
        foreach (float z in new[] { 0f, -K })
        {
            float край = z == 0f ? ПАЛАТА_X : ПОСТ_X;
            Стена(new(-край, 0, z - СТЕНА / 2), new(-0.46f, 0, z - СТЕНА / 2), _краска);
            Стена(new(0.46f, 0, z - СТЕНА / 2), new(край, 0, z - СТЕНА / 2), _краска);
            Стена(new(-0.46f, 0, z - СТЕНА / 2), new(0.46f, 0, z - СТЕНА / 2), _краска, 2.06f);
        }
        // шестое место слева — глухая дверь: туда никто не ходит
        float глухо = -5.5f * План.ПАЛАТА;
        Стена(new(-П - СТЕНА / 2, 0, глухо - План.ПАЛАТА / 2), new(-П - СТЕНА / 2, 0, глухо + План.ПАЛАТА / 2), _краска);
        Дверь_камеры(new(-П + 0.04f, 0, глухо + 0.43f), 90f);
        Надпись("НЕ БУДИТЬ", new(-П + 0.008f, 1.86f, глухо - 1.05f), 90, 0.17f, "#8f3a30");
        for (int i = 0; i < 6; i++)
        {
            bool мигает = i == 3;
            var с = Лампа(new(0, 0, -(i + 0.5f) * План.ПАЛАТА), 0.95f, 4.4f, true, мигает ? _лампа_тухнет : null);
            if (мигает)
                _мигает = с;
        }
        // трубы и жгут от капсул к посту — под потолком
        foreach (var (x, r, м) in new[] { (-П + 0.14f, 0.055f, _краска), (-П + 0.30f, 0.035f, _сталь), (П - 0.16f, 0.045f, _тёмное), (П - 0.26f, 0.03f, _тёмное) })
            for (int i = 0; i < 6; i++)
                AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = План.ПАЛАТА, RadialSegments = 8, Rings = 1 },
                    Position = new(x, В - 0.16f, -(i + 0.5f) * План.ПАЛАТА), RotationDegrees = new(90, 0, 0), MaterialOverride = м,
                });
        // журнал обхода на верёвочке — у двери поста
        var журнал = new Node3D { Position = new(0.86f, 1.32f, -K + 0.012f) };
        AddChild(журнал);
        Брус(new(0.26f, 0.34f, 0.022f), new(0, 0, 0.012f), Краска("#6b4a34"), журнал);
        Брус(new(0.235f, 0.31f, 0.01f), new(0.004f, 0, 0.026f), Краска("#ddd6bf"), журнал);
        Надпись("ЖУРНАЛ ОБХОДА\n\nспит ___ спит\nспит ___ спит\nспит ___ спит\nспит", new(0.004f, 0.02f, 0.0325f), 0, 0.021f, "#3a3f55", журнал);
        Брус(new(0.004f, 0.32f, 0.004f), new(0, 0.32f, 0.01f), Краска("#b9a98c"), журнал);
        Брус(new(0.008f, 0.008f, 0.02f), new(0, 0.48f, 0.01f), _сталь, журнал);
        Вещь("журнал", журнал, new(0.28f, 0.36f, 0.05f), new(0, 0, 0.02f));
        // скамья, на которой никто не ждёт
        Брус(new(0.32f, 0.04f, 1.3f), new(-П + 0.2f, 0.45f, глухо - 0.95f), Краска("#7a5a3c"));
        foreach (float z in new[] { -0.55f, 0.55f })
            Брус(new(0.28f, 0.43f, 0.04f), new(-П + 0.2f, 0.215f, глухо - 0.95f + z), _сталь);
        _твёрдо.Add((new(0.34f, 0.5f, 1.3f), new(-П + 0.2f, 0.25f, глухо - 0.95f)));
    }

    // ------------------------------------------------------- чужие палаты

    private void Палата_чужая(Палата п)
    {
        int с = п.сторона;
        const float Ш = План.ПАЛАТА / 2;
        float x0 = П + СТЕНА, x1 = x0 + План.ВГЛУБЬ;
        Плиты(с > 0 ? x0 : -x1, с > 0 ? x1 : -x0, п.z - Ш, п.z + Ш, _плитка_пола);
        // перегородка — одна на двоих; дальняя стена
        Стена(new(с * x0, 0, п.z + Ш), new(с * x1, 0, п.z + Ш), _кафель);
        if (п.номер <= 2)
            Стена(new(с * x0, 0, п.z - Ш), new(с * x1, 0, п.z - Ш), _кафель);
        Стена(new(с * (x1 + СТЕНА / 2), 0, п.z - Ш), new(с * (x1 + СТЕНА / 2), 0, п.z + Ш), _кафель);
        // в коридор: окно от пояса и дверь
        float x = с * (П + СТЕНА / 2), окно0 = п.z - 1.62f, окно1 = п.z + 0.42f, дверь0 = п.z + 0.66f, дверь1 = п.z + 1.52f;
        void Кусок(float а, float б, float y0 = 0f, float? y1 = null) => Стена(new(x, 0, а), new(x, 0, б), _краска, y0, y1);
        Кусок(п.z - Ш, окно0);
        Кусок(окно0, окно1, 0f, 0.92f);
        Кусок(окно0, окно1, 2.16f);
        Кусок(окно1, дверь0);
        Кусок(дверь0, дверь1, 2.06f);
        Кусок(дверь1, п.z + Ш);
        var стекло = Брус(new(0.012f, 1.24f, окно1 - окно0), new(x, 1.54f, (окно0 + окно1) / 2), _стекло);
        стекло.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _твёрдо.Add((new(СТЕНА, 1.24f, окно1 - окно0), new(x, 1.54f, (окно0 + окно1) / 2)));
        Брус(new(СТЕНА + 0.05f, 0.035f, окно1 - окно0 + 0.06f), new(x, 0.93f, (окно0 + окно1) / 2), _сталь);
        Брус(new(СТЕНА + 0.02f, 1.24f, 0.035f), new(x, 1.54f, (окно0 + окно1) / 2 + 0.34f), _сталь);
        // дверь лицом в коридор; у старика распахнута в коридор: мимо не пройдёшь
        bool открыта = п.номер == План.СТАРИК;
        Дверь_камеры(new(с * (П + 0.05f), 0, с > 0 ? дверь0 : дверь1), открыта ? -205f : -90f * с);
        if (открыта)
            _твёрдо.Add((new(0.8f, 2.06f, 0.36f), new(П + 0.05f - 0.40f, 1.03f, дверь0 - 0.19f)));
        else
            _твёрдо.Add((new(СТЕНА, 2.06f, дверь1 - дверь0), new(x, 1.03f, (дверь0 + дверь1) / 2)));
        var бирка = Брус(new(0.012f, 0.2f, 0.26f), new(с * (П - 0.004f), 2.32f, (дверь0 + дверь1) / 2), Краска("#e4e2d2", шерох: 0.4f));
        Надпись($"№ {п.номер}", new(с * (П - 0.012f), 2.32f, (дверь0 + дверь1) / 2), -90f * с, 0.13f, "#2b3a36");

        // вдоль окна: человек виден из коридора весь, с лицом; у пустой — петлёй от окна
        bool петлёй = п.номер == План.ПУСТАЯ && с < 0;
        float кx = с * (x0 + 1.35f), кz = п.z - 0.58f;
        var к = Капсула_поставить(new(кx, 0, кz), петлёй ? 180f : 0f, false);
        var крышка = к.GetNode<Node3D>("крышка");
        bool пусто = п.номер == План.ПУСТАЯ;
        if (пусто)
            крышка.Rotation = new(0, 0, РАСПАХНУТА);
        else
            Лежит(к, п.номер);
        Надпись($"изд. {п.номер}", new(0, 0.630f, 1.2285f), 0, 0.028f, "#26302c", к);
        Экран_на_стене(new(с * (x1 - 0.32f), 1.62f, кz), -90f * с, п.экран, 2.1f);
        var свет = new OmniLight3D
        {
            Position = new(с * (x0 + 1.9f), В - 0.7f, п.z), LightColor = пусто ? new Color("#c8d8d0") : ЭкранКолонии.Свет(п.экран).Lerp(new Color("#e2fff0"), 0.45f),
            LightEnergy = пусто ? 0.35f : 0.75f, OmniRange = 3.4f, OmniAttenuation = 0.9f,
        };
        AddChild(свет);
        Брус(new(1.2f, 0.06f, 0.16f), new(с * (x0 + 1.7f), В - 0.04f, п.z), пусто ? _сталь : _лампа);
    }

    private static readonly Color[] РОБЫ = { new("#7d8a86"), new("#75837f"), new("#84908b") };

    /// <summary>Человек в капсуле: на спине, руки вдоль тела, лицо под стеклом.</summary>
    private void Лежит(Node3D капсула, int номер)
    {
        bool старик = номер == План.СТАРИК;
        var роба = РОБЫ[номер % РОБЫ.Length];
        var кожа = new Color("#b3a08e").Lerp(new Color("#8f8478"), (номер * 37 % 10) / 10f);
        var цвета = System.Enum.GetValues<Дом.Экран.Краска>().ToDictionary(к => к, _ => роба);
        цвета[Дом.Экран.Краска.КОЖА] = цвета[Дом.Экран.Краска.ОБУВЬ] = кожа;
        if (Люди.Собрать(new Люди.Цвета(цвета)) is not { } м)
            return;
        var у = new Node3D { Position = new(0, ЛОЖЕ + 0.13f, 0.86f), RotationDegrees = new(-90, 0, 0) };
        капсула.AddChild(у);
        var спиной = new Node3D { RotationDegrees = new(0, 180, 0) };      // человек смотрит в −Z своих осей: лицом вверх
        у.AddChild(спиной);
        спиной.AddChild(м.корень);
        Люди.Без_верхнего(м);               // верхней одежды здесь не выдают
        if (м.проигрыватель.HasAnimation("Idle"))
        {
            м.проигрыватель.Play("Idle");
            м.проигрыватель.Seek(0.2, true);
            м.проигрыватель.Pause();
        }
        if (м.тело is { } тело)
            Люди.Лицо(тело, Черты.Для("колония" + номер, номер % 3 == 0 ? "ж" : "м", старик ? 74 : 32 + номер * 3) with { глаза = 0.12f, рот = -0.25f }, false, номер);
        if (старик)
        {
            _старик = у;
            Борода(м);
        }
    }

    /// <summary>Борода по грудь: клин из прядей на кости головы. В чертах лица
    /// её нет — у жильцов дома бород не бывает, а он здесь дольше всех.</summary>
    private static void Борода(Люди.Модель м)
    {
        var голова = new BoneAttachment3D { BoneName = "mixamorig_Head" };
        м.скелет.AddChild(голова);
        var на = new Node3D { Scale = Vector3.One / Mathf.Max(м.корень.Scale.X, 0.0001f) };
        голова.AddChild(на);
        var седая = Краска("#8f918a", шерох: 1f);
        for (int i = -3; i <= 3; i++)
        {
            float к = 1f - Mathf.Abs(i) / 4.5f;             // к подбородку длиннее
            на.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.026f, BottomRadius = 0.004f, Height = 0.09f + 0.13f * к, RadialSegments = 7, Rings = 1 },
                Position = new(i * 0.021f, 0.045f - 0.075f * к, 0.105f - 0.006f * i * i), RotationDegrees = new(-12, 0, i * 4f), MaterialOverride = седая,
            });
        }
    }

    private Node3D? _старик;
    /// <summary>Вошёл к старику: в его палате и у самой капсулы.</summary>
    public bool У_старика(Vector3 место)
        => _старик is { } с && место.X > П + 0.35f && (место - (с.GlobalPosition - GlobalPosition)) is var от && new Vector2(от.X, от.Z).Length() < 2.6f;
    public Vector3 Старик_где => _старик is { } с ? с.GlobalPosition + с.GlobalBasis.Y * 1.55f : GlobalPosition;

    // ---------------------------------------------------------------- пост

    private void Пост()
    {
        const float K = -План.КОРИДОР, X = ПОСТ_X, Z = ПОСТ_Z;
        Плиты(-X - СТЕНА, X + СТЕНА, Z - СТЕНА, K - СТЕНА, _линолеум);
        Стена(new(-X - СТЕНА / 2, 0, Z), new(-X - СТЕНА / 2, 0, K), _краска);
        Стена(new(-X, 0, Z - СТЕНА / 2), new(X, 0, Z - СТЕНА / 2), _краска);
        // справа — дверь наружу
        const float д0 = ВЫХОД_Z - 0.46f, д1 = ВЫХОД_Z + 0.46f;
        Стена(new(X + СТЕНА / 2, 0, Z), new(X + СТЕНА / 2, 0, д0), _краска);
        Стена(new(X + СТЕНА / 2, 0, д1), new(X + СТЕНА / 2, 0, K), _краска);
        Стена(new(X + СТЕНА / 2, 0, д0), new(X + СТЕНА / 2, 0, д1), _краска, 2.06f);
        Лампа(new(0.9f, 0, K - 2.4f), 0.6f, 5.0f, false);

        _дверь_поста = Дверь_камеры(new(-0.43f, 0, K - 0.06f), 0);
        _твердь_двери_поста = Твердь(this, Поверхность.БЕТОН, (new Vector3(0.92f, 2.06f, 0.1f), new Vector3(0, 1.03f, K - 0.06f)));
        // из-под двери поста — тёплая полоска
        Брус(new(0.84f, 0.012f, 0.02f), new(0, 0.008f, K - 0.03f), Краска("#ffcf94", 1.6f));

        _дверь_наружу = Дверь_камеры(new(X + 0.05f, 0, д0 + 0.03f), -90f);
        _твердь_выхода = Твердь(this, Поверхность.БЕТОН, (new Vector3(0.1f, 2.06f, 0.92f), new Vector3(X + 0.06f, 1.03f, ВЫХОД_Z)));
        Брус(new(0.02f, 2.2f, 1.1f), new(X + 0.4f, 1.1f, ВЫХОД_Z), _свет_снаружи);
        Брус(new(0.03f, 0.014f, 0.86f), new(X + 0.0f, 0.009f, ВЫХОД_Z), _свет_снаружи);
        AddChild(_снаружи = new OmniLight3D { Position = new(X - 0.3f, 0.12f, ВЫХОД_Z), LightColor = new Color("#eef6ff"), LightEnergy = 0.55f, OmniRange = 1.7f });
        Брус(new(0.05f, 0.2f, 0.56f), new(X - 0.03f, 2.3f, ВЫХОД_Z), Краска("#35614c", 0.25f));
        Надпись("ВЫХОД", new(X - 0.058f, 2.3f, ВЫХОД_Z), -90, 0.125f, "#dfeee0");
        Выход = Предмет.Вокруг(this, new Aabb(new(X - 0.02f, 0.05f, ВЫХОД_Z - 0.43f), new(0.1f, 1.95f, 0.86f)), 0.04f, "выход_колонии");
        _предметы.Add(Выход);

        // стеллаж с мониторами во всю стену
        float сz = Z + 0.42f;
        Брус(new(5.4f, 0.05f, 0.66f), new(0, 0.93f, сz), _сталь);
        Брус(new(5.4f, 0.05f, 0.66f), new(0, 0.12f, сz), _сталь);
        foreach (float x in new[] { -2.66f, -0.9f, 0.9f, 2.66f })
            Брус(new(0.05f, x is -2.66f or 2.66f ? 2.05f : 0.93f, 0.6f), new(x, x is -2.66f or 2.66f ? 1.02f : 0.46f, сz), _сталь);
        foreach (int с in new[] { -1, 1 })
            Брус(new(1.75f, 0.04f, 0.6f), new(с * 1.79f, 1.42f, сz), _сталь);
        _твёрдо.Add((new(5.4f, 1.9f, 0.7f), new(0, 0.95f, сz)));
        var тв = new Node3D { Position = new(0, 0.955f, сz + 0.06f) };
        AddChild(тв);
        Модель(МОДЕЛИ + "BigTv.glb", Vector3.Zero, 0, 1f, тв);
        _большой = Экран(тв, TV, "помехи", 0f);
        _большой_зал = _экраны[^1].м;
        _экраны.RemoveAt(_экраны.Count - 1);        // большой живёт сам
        AddChild(_от_большого = new OmniLight3D { Position = new(-0.15f, 1.5f, сz + 1.0f), LightColor = new Color("#9fc8c4"), LightEnergy = 0.7f, OmniRange = 3.4f });
        var на_посту = План.ПАЛАТЫ.Where(п => п.номер != План.ПУСТАЯ).ToList();
        int n = 0;
        foreach (int с in new[] { -1, 1 })
            foreach (float y in new[] { 0.955f, 1.44f })
                foreach (float x in new[] { 1.18f, 1.72f, 2.26f })
                {
                    if (n >= на_посту.Count)
                        break;
                    var у = new Node3D { Position = new(с * x, y, сz + 0.02f), RotationDegrees = new(0, -с * 7f * (x - 0.6f), 0) };
                    AddChild(у);
                    Модель(МОДЕЛИ + "Crt.glb", Vector3.Zero, 0, 1f, у);
                    Экран(у, CRT, на_посту[n].экран, на_посту[n].номер * 3.3f);
                    Надпись($"{на_посту[n].номер}", new(0.165f, 0.055f, 0.222f), 0, 0.028f, "#e8e2c4", у);
                    n++;
                }

        // стол, пустой стул, чай, дело, табличка
        var стол = new Node3D { Position = new(0.1f, 0, Z + 1.95f) };
        AddChild(стол);
        Модель(МОДЕЛИ + "Desk.glb", Vector3.Zero, 0, 1f, стол);
        _твёрдо.Add((new(1.5f, 0.76f, 0.72f), new(0.1f, 0.38f, Z + 1.95f)));
        var стул = new Node3D { Position = new(0.22f, 0, Z + 2.72f), RotationDegrees = new(0, 24, 0) };
        AddChild(стул);
        Модель(МОДЕЛИ + "Seat.glb", Vector3.Zero, 0, 1f, стул);
        _твёрдо.Add((new(0.5f, 0.9f, 0.5f), new(0.22f, 0.45f, Z + 2.72f)));
        Вещь("стул", стул, new(0.5f, 0.5f, 0.5f), new(0, 0.62f, 0));
        Модель(МЕБЕЛЬ + "cup.glb", new(0.38f, 0.755f, 0.10f), 60, 1f, стол);
        AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.043f, BottomRadius = 0.043f, Height = 0.004f, RadialSegments = 16, Rings = 0 },
            Position = стол.Position + new Vector3(0.38f, 0.826f, 0.10f), MaterialOverride = Краска("#4a2a16", шерох: 0.25f),
        });
        Вещь("чай", стол, new(0.17f, 0.14f, 0.17f), new(0.38f, 0.81f, 0.10f));
        var дело = new Node3D { Position = new(-0.08f, 0.757f, 0.12f), RotationDegrees = new(0, 9, 0) };
        стол.AddChild(дело);
        Брус(new(0.235f, 0.016f, 0.32f), new(0, 0.008f, 0), Краска("#a8794a"), дело);
        Брус(new(0.215f, 0.004f, 0.30f), new(0.006f, 0.018f, 0), Краска("#e0d8c0"), дело);
        var надпись = Надпись("ДЕЛО № 12\n\nстатья ______\nсрок: ______", new(0.004f, 0.0215f, -0.02f), 0, 0.027f, "#33302a", дело);
        надпись.RotationDegrees = new(-90, 0, 0);
        дело.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.062f, BottomRadius = 0.062f, Height = 0.001f, RadialSegments = 18, Rings = 0 }, Position = new(0.02f, 0.0225f, 0.015f), Scale = new(1.25f, 1, 0.8f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#6b3f1cb0"), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.9f },
        });
        Вещь("дело", дело, new(0.24f, 0.05f, 0.32f), new(0, 0.02f, 0));
        var табличка = Брус(new(0.26f, 0.07f, 0.03f), new(0.42f, 0.79f, 0.31f), Краска("#6b4a34", шерох: 0.5f), стол);
        табличка.RotationDegrees = new(-14, 0, 0);
        var должность = Надпись("Администратор", new(0, 0, 0.0165f), 0, 0.026f, "#f0dfbd", табличка);
        должность.Font = ЗалUI.ШРИФТ;
        Модель(МОДЕЛИ + "Printer.glb", new(-0.52f, 0.755f, -0.06f), 0, 1f, стол);

        // машина: шкафы у левой стены, лампочки мигают
        for (int i = 0; i < 3; i++)
        {
            var ш = new Node3D { Position = new(-X + 0.36f, 0, Z + 1.35f + i * 0.74f), RotationDegrees = new(0, 90, 0) };
            AddChild(ш);
            Модель(МОДЕЛИ + "Cabinet.glb", Vector3.Zero, 0, 1f, ш);
            for (int k = 0; k < 4; k++)
            {
                var м = Краска(k % 3 == 0 ? "#e8b04a" : "#7fe0a0", 1.4f);
                _огоньки.Add(м);
                for (int j = 0; j < 4; j++)
                    Брус(new(0.022f, 0.022f, 0.008f), new(-0.27f + ((j * 5 + k * 3) % 13) * 0.045f, 1.34f + ((j * 7 + k * 2) % 9) * 0.05f, 0.336f), м, ш);
            }
            _твёрдо.Add((new(0.68f, 1.9f, 0.72f), new(-X + 0.36f, 0.95f, Z + 1.35f + i * 0.74f)));
        }
        Точка("машинный_зал", new(-X + 0.5f, 1.2f, Z + 2f), -13f, 1.6f, 9f, true);
        Точка("клавиатура", new(-0.4f, 0.9f, Z + 1.9f), -20f, 1.2f, 7f, true);
        Большой("зал");
    }

    // -------------------------------------------------------------- экраны

    /// <summary>Большой монитор: зал с чашами — или сам глаз.</summary>
    public void Большой(string что)
    {
        _глаз_на_большом = что == "глаз";
        _всплеск = 1f;
        if (!_глаз_на_большом)
            ЭкранКолонии.Картина(_большой_зал, что);
        _от_большого.LightColor = new Color(_глаз_на_большом ? "#e08048" : "#d08a5c");
        if (_t > 0.2f)
            Точка("радио_помехи", Большой_экран - GlobalPosition, -12f, 1.4f, 8f, false);
    }

    /// <summary>На малых экранах прибавляется помех — глаз кивает на них.</summary>
    public void Люди_на_экранах() => _всплеск_малых = 1f;
    private float _всплеск_малых;

    /// <summary>Глаз — на всех экранах: провожает, куда бы герой ни шёл.</summary>
    public void Глаз_везде()
    {
        _глаз_везде = true;
        foreach (var (экран, _, _) in _экраны)
            экран.MaterialOverride = _глаз;
    }

    public void Лицо(Настроение н)
    {
        _какое = н;
        _отвёл = false;
    }
    public void Отвёл() => _отвёл = true;
    public void Говорит(bool да) => _говорит = да;
    public void Моргнуть() => _моргнёт = 0f;

    public void Наружу()
    {
        if (_выход_открыт)
            return;
        _выход_открыт = true;
        _твердь_выхода?.QueueFree();
        _твердь_выхода = null;
        Точка("дверь_открыть", Дверь_где - GlobalPosition, -6f, 2f, 14f, false);
    }

    // ---------------------------------------------------------------- кадр

    public override void Кадр(float dt, Герой герой)
    {
        _t += dt;
        var г = герой.GlobalPosition - GlobalPosition;
        // крышка: сперва щёлкнет и приподнимется, потом уйдёт
        _крышка_сейчас = Mathf.MoveToward(_крышка_сейчас, _крышка_куда, dt * _крышка_ход);
        _крышка.Rotation = new(0, 0, РАСПАХНУТА * Mathf.SmoothStep(0f, 1f, _крышка_сейчас));
        _дыхание.SetShaderParameter("t", _t);
        // лампа, которую не чинят
        float миг = Mathf.PosMod(_t, 6.3f) is > 5.2f and var ф ? (Mathf.Sin(ф * 57f) > -0.2f ? 1f : 0.15f) : 1f;
        _мигает.LightEnergy = 0.95f * миг;
        _лампа_тухнет.EmissionEnergyMultiplier = 2.1f * миг;
        for (int i = 0; i < _огоньки.Count; i++)
            _огоньки[i].EmissionEnergyMultiplier = Mathf.Sin(_t * (1.7f + i * 0.61f) + i * 2.3f) > 0.1f ? 1.5f : 0.05f;

        if (!_пост_открыт && г.Z < -План.КОРИДОР + 2.1f)
        {
            _пост_открыт = true;
            _твердь_двери_поста?.QueueFree();
            _твердь_двери_поста = null;
            Точка("дверь_открыть", new(0, 1f, -План.КОРИДОР), -8f, 2f, 14f, false);
        }
        _открыт_пост = Mathf.MoveToward(_открыт_пост, _пост_открыт ? 1f : 0f, dt / 1.5f);
        _дверь_поста.Rotation = new(0, 1.78f * Mathf.SmoothStep(0f, 1f, _открыт_пост), 0);
        _выход = Mathf.MoveToward(_выход, _выход_открыт ? 1f : 0f, dt / 2.4f);
        _дверь_наружу.Rotation = new(0, -Mathf.Pi / 2 + 1.7f * Mathf.SmoothStep(0f, 1f, _выход), 0);
        _снаружи.LightEnergy = 0.55f + 5f * _выход;
        _снаружи.OmniRange = 1.7f + 5f * _выход;

        // малые экраны рябят, когда глаз кивает на них
        _всплеск_малых = Mathf.MoveToward(_всплеск_малых, 0f, dt / 1.6f);
        foreach (var (_, м, _) in _экраны)
            м.SetShaderParameter("burst", _всплеск_малых);
        _всплеск = Mathf.MoveToward(_всплеск, 0f, dt / 0.7f);
        _большой_зал.SetShaderParameter("burst", _всплеск);
        bool глаз = _глаз_на_большом && _всплеск < 0.35f;
        if (глаз != ReferenceEquals(_большой.MaterialOverride, _глаз))
            _большой.MaterialOverride = глаз ? _глаз : _большой_зал;
        Глаз_кадр(dt, герой);
    }

    private void Глаз_кадр(float dt, Герой герой)
    {
        if (!_глаз_на_большом && !_глаз_везде)
            return;
        var цель = ЛицоГлаза.У(_какое).Числа();
        float к = 1f - Mathf.Exp(-dt * 5.5f);
        for (int i = 0; i < _лицо.Length; i++)
            _лицо[i] = Mathf.Lerp(_лицо[i], цель[i], к);
        Зал3D.Глаз_лицом(_глаз, ЛицоГлаза.Из(_лицо));
        // смотрит туда, где герой; «отвёл» — мимо
        var от = герой.глаза.GlobalPosition - Большой_экран;
        var взгляд = _отвёл ? new Vector2(-0.9f, -0.55f) : new Vector2(Mathf.Clamp(от.X / 2.6f, -1f, 1f), Mathf.Clamp(от.Y / 1.6f, -0.6f, 0.6f));
        _взгляд = _взгляд.Lerp(взгляд, 1f - Mathf.Exp(-dt * 4f));
        _глаз.SetShaderParameter("gaze", _взгляд * ЛицоГлаза.ХОД);
        _глаз.SetShaderParameter("t", _t);
        if (_говорит)
            _глаз.SetShaderParameter("pupil", _лицо_зрачок() * (1f + 0.10f * Mathf.Sin(_t * 17f)));
        float веко = 1f;
        if (_моргнёт >= 0f)
        {
            _моргнёт += dt;
            веко = Mathf.Abs(Mathf.Clamp(_моргнёт / 0.34f, 0f, 1f) * 2f - 1f);
            if (_моргнёт > 0.34f)
                _моргнёт = -1f;
        }
        _глаз.SetShaderParameter("lid", веко);
        _от_большого.LightEnergy = 0.7f * (0.35f + 0.65f * веко);
    }

    private Vector2 _взгляд;
    private float _лицо_зрачок() => ЛицоГлаза.Из(_лицо).зрачок;

    private const string ДЫХАНИЕ = @"
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled, depth_draw_never;
uniform float t = 0.0;
uniform float power = 1.0;
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y); }
void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float beat = fract(t / 3.4);
	float breath = smoothstep(0.0, 0.32, beat) * smoothstep(1.0, 0.40, beat);
	float r = length(p * vec2(1.0, 1.25)) + 0.30 * (n(p * 4.0) - 0.5);
	float fog = smoothstep(0.42 + 0.50 * breath, 0.10, r) * (0.16 + 0.38 * breath);
	float drop = smoothstep(0.80, 0.86, n(p * 26.0)) * smoothstep(0.9, 0.3, r) * 0.35;
	ALBEDO = vec3(0.60, 0.68, 0.68);
	ALPHA = clamp(fog + drop, 0.0, 0.9) * power;
}";
}
