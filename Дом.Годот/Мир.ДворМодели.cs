// Двор живее (план ночи 30.11.2026, блок 13). Был снегом, деревьями,
// урнами и гаражом — пусто, как макет. Теперь по гнёздам двора в
// `локация.tscn`: `фонарь…` — бетонный столб с плафоном у подъезда,
// `машина…` — легковушка под снегом, `качели…` — лодочка на стойках.
// Модели — кодом (`конвейер/двор_модели.py`), `модели/двор/*.glb`;
// гнёзда двигаются мышью, как урны и скамейка.
//
// Фонарь горит, когда в доме ток (та же сеть, что лампы подъезда, —
// город отключают целиком) и на улице темно (тот же час, что окна).
// Днём и после отключения — тёмный плафон.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string ДВОР_GLB = "res://модели/двор/";

    private readonly List<(StandardMaterial3D плафон, SpotLight3D свет)> _фонари = new();
    private double _фонари_сеть = 1;
    private float _фонари_ночь;

    /// <summary>Фонари, машины, качели — по гнёздам двора.</summary>
    private void Двор_модели()
    {
        foreach (var (_, где) in Гнёзда("фонарь"))
            Фонарь(где.Origin, Mathf.RadToDeg(где.Basis.Orthonormalized().GetEuler().Y));
        _машина_где = null;
        _машины.Clear();
        foreach (var (_, где) in Гнёзда("машина"))
        {
            _машина_где ??= где.Origin;
            if (Мебель_в_мир("car_snow", null, где.Origin,
                             Mathf.RadToDeg(где.Basis.Orthonormalized().GetEuler().Y), папка: ДВОР_GLB) is Aabb р)
                _машины.Add((_последняя_мебель!, р.Size));
        }
        foreach (var (_, где) in Гнёзда("качели"))
            if (Мебель_в_мир("swing", null, где.Origin,
                             Mathf.RadToDeg(где.Basis.Orthonormalized().GetEuler().Y), папка: ДВОР_GLB) is Aabb р)
            {
                var шарнир = Качели_на_шарнир(_последняя_мебель!);
                // раскачать (вечер 02.12, `ДомУзел.Качели.cs`): область над моделью
                Качели_предметы.Add((Предмет.Вокруг(_последняя_мебель!, р, 0.05f, $"качели{Качели_предметы.Count}"), шарнир));
            }
        // снеговик — сбоку от первых качелей (ночь 02.12, блок 49)
        foreach (var (_, где) in Гнёзда("качели"))
        {
            Снеговик_слепить(где.Origin + где.Basis.Orthonormalized() * new Vector3(2.3f, 0f, 0.8f));
            break;
        }
    }

    // Снеговик (ночь 02.12, блок 49): три кома, нос-морковка, угольки, ведро
    // набекрень. Не твёрдый — это снег. Метель заносит его по дням
    // (`Фон.Снеговик`): уходит в сугроб, с седьмого дня не видно.
    private Node3D? _снеговик;
    private float _снеговик_низ;

    private void Снеговик_слепить(Vector3 где)
    {
        var снег = new StandardMaterial3D { AlbedoColor = new Color("#e9eef2"), Roughness = 0.95f };
        var уголь = new StandardMaterial3D { AlbedoColor = new Color("#151515"), Roughness = 0.9f };
        var морковь = new StandardMaterial3D { AlbedoColor = new Color("#d0661c"), Roughness = 0.7f };
        var ведро = new StandardMaterial3D { AlbedoColor = new Color("#4f6b8a"), Roughness = 0.5f, Metallic = 0.4f };
        // лицом (−Z узла) — к дому: дом от двора в сторону +Z мира
        var с = new Node3D { Name = "снеговик", Position = где, RotationDegrees = new Vector3(0, 180, 0) };
        void Ком(float r, float y)
            => с.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = r, Height = r * 1.9f, RadialSegments = 12, Rings = 6 },
                                               MaterialOverride = снег, Position = new Vector3(0, y, 0) });
        Ком(0.4f, 0.34f);
        Ком(0.29f, 0.88f);
        Ком(0.2f, 1.27f);
        foreach (float x in new[] { -0.07f, 0.07f })
            с.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.025f, Height = 0.05f },
                                            MaterialOverride = уголь, Position = new Vector3(x, 1.33f, -0.17f) });
        for (int i = 0; i < 3; i++)
            с.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.03f, Height = 0.06f },
                                            MaterialOverride = уголь, Position = new Vector3(0, 0.98f - i * 0.15f, -0.27f + i * 0.01f) });
        с.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.0f, BottomRadius = 0.03f, Height = 0.18f, RadialSegments = 6 },
            MaterialOverride = морковь,
            Position = new Vector3(0, 1.27f, -0.27f),
            RotationDegrees = new Vector3(-90, 0, 0),
        });
        _ведро = new MeshInstance3D
        {
            Name = "ведро",
            Mesh = new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.15f, Height = 0.18f, RadialSegments = 10 },
            MaterialOverride = ведро,
        };
        с.AddChild(_ведро);
        _сбито = 0;
        Ведро_по_сбитому();
        // посмотреть и поправить ведро (вечер 02.12, `ДомУзел.Снеговик.cs`)
        Снеговик_предмет = Предмет.Вокруг(с, new Aabb(new Vector3(-0.4f, 0f, -0.4f), new Vector3(0.8f, СНЕГОВИК_ВЫСОТА, 0.8f)),
                                          0.05f, "снеговик_предмет");
        AddChild(с);
        _снеговик = с;
        _снеговик_низ = где.Y;
    }

    // Снежок в снеговика (вечер 02.12): ведро съезжает набок, с `Тишина.ВЕДРО_ПАДАЕТ`-го
    // попадания слетает в снег; «поправить ведро» — обратно набекрень, как лепили.
    private MeshInstance3D? _ведро;
    private int _сбито;
    private const float СНЕГОВИК_ШИРЕ = 0.42f, СНЕГОВИК_ВЫСОТА = 1.65f;

    /// <summary>Посмотреть на снеговика и поправить ведро — подсказку и колесо ставит узел.</summary>
    public Предмет? Снеговик_предмет { get; private set; }

    /// <summary>Сколько раз в снеговика попали снежком с тех пор, как ведро поправляли.</summary>
    public int Снеговик_сбито => _сбито;

    /// <summary>Снежок в точке <paramref name="где"/> — в снеговика ли: у его оси,
    /// от земли до макушки, и пока его видно. Да — ведро съезжает или слетает.</summary>
    public bool В_снеговика(Vector3 где)
    {
        if (_снеговик is null || !IsInstanceValid(_снеговик) || !_снеговик.Visible)
            return false;
        var н = _снеговик.GlobalPosition;
        if (new Vector2(н.X - где.X, н.Z - где.Z).Length() > СНЕГОВИК_ШИРЕ || где.Y < _снеговик_низ || где.Y > н.Y + СНЕГОВИК_ВЫСОТА)
            return false;
        _сбито++;
        Ведро_по_сбитому();
        return true;
    }

    /// <summary>Надеть ведро обратно — набекрень, как было.</summary>
    public void Поправить_ведро()
    {
        _сбито = 0;
        Ведро_по_сбитому();
    }

    private void Ведро_по_сбитому()
    {
        if (_ведро is null || !IsInstanceValid(_ведро))
            return;
        if (_сбито >= Дом.Экран.Тишина.ВЕДРО_ПАДАЕТ)
        {
            _ведро.Position = new Vector3(-0.5f, 0.12f, 0.15f);     // лежит на боку у ног
            _ведро.RotationDegrees = new Vector3(0, 30, 95);
            return;
        }
        _ведро.Position = new Vector3(0.03f - 0.05f * _сбито, 1.5f - 0.03f * _сбито, 0.02f);
        _ведро.RotationDegrees = new Vector3(0, 0, 14 + 22 * _сбито);
    }

    /// <summary>Сколько снеговика занесло, метров (`Фон.Снеговик`).</summary>
    public void Снеговик(double глубина)
    {
        if (_снеговик is null || !IsInstanceValid(_снеговик))
            return;
        _снеговик.Visible = глубина < 1.5;
        if (Снеговик_предмет is not null && IsInstanceValid(Снеговик_предмет))
            Снеговик_предмет.Активен = _снеговик.Visible;
        _снеговик.Position = _снеговик.Position with { Y = _снеговик_низ - (float)глубина };
    }

    /// <summary>Где стоит снеговик (у земли) — или null.</summary>
    public Vector3? Снеговик_точка
        => _снеговик is null || !IsInstanceValid(_снеговик) ? null : _снеговик.GlobalPosition with { Y = _снеговик_низ };

    /// <summary>Где снеговик и виден ли (проба).</summary>
    public string Снеговик_где()
        => _снеговик is null || !IsInstanceValid(_снеговик) ? "нет"
         : $"{_снеговик.GlobalPosition.X:0.0} {_снеговик.GlobalPosition.Y:0.00} {_снеговик.GlobalPosition.Z:0.0}, виден {_снеговик.Visible}";

    private Vector3? _машина_где;

    // машины под снегом: опора (низ посередине, `Мебель_в_мир`) и размер — куда попал снежок
    private readonly List<(Node3D опора, Vector3 размер)> _машины = new();
    private const float МАШИНА_ЗАПАС = 0.15f;

    /// <summary>Снежок в точке <paramref name="где"/> — в машину ли (в её осях, с запасом
    /// в ладонь: тело твёрдое, снежок рассыпается у самой обшивки). Да — где она.</summary>
    public Vector3? В_машину(Vector3 где)
    {
        foreach (var (опора, размер) in _машины)
        {
            if (!IsInstanceValid(опора))
                continue;
            var л = опора.ToLocal(где);
            if (Mathf.Abs(л.X) <= размер.X / 2 + МАШИНА_ЗАПАС && Mathf.Abs(л.Z) <= размер.Z / 2 + МАШИНА_ЗАПАС
                && л.Y >= -0.1f && л.Y <= размер.Y + МАШИНА_ЗАПАС)
                return опора.GlobalPosition;
        }
        return null;
    }

    /// <summary>Где стоит машина под снегом — первая из гнёзд (звук сигнализации).</summary>
    public Vector3? Машина_где => _машина_где;

    /// <summary>Столб с плафоном. Твёрдый только столб: рамка всей модели
    /// с кронштейном встала бы стеной в воздухе у двери.</summary>
    private void Фонарь(Vector3 где, float поворот)
    {
        if (Мебель_в_мир("lamp_post", null, где, поворот, твёрдо: false, папка: ДВОР_GLB) is not { } рамка)
            return;
        var опора = _последняя_мебель!;
        var столб = new StaticBody3D { Position = new Vector3(0, 2.15f, 0) };
        столб.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.11f, Height = 4.3f } });
        опора.AddChild(столб);
        var плафон = new StandardMaterial3D
        {
            AlbedoColor = new Color("#3a3833"),
            EmissionEnabled = true,
            Emission = new Color("#ffd8a0"),
            EmissionEnergyMultiplier = 0f,
        };
        foreach (var н in опора.FindChildren("lamp*", "MeshInstance3D", true, false))
            ((MeshInstance3D)н).MaterialOverride = плафон;
        // плафон — на кронштейне вперёд (+Z опоры), свет вниз
        var свет = new SpotLight3D
        {
            Position = new Vector3(0, рамка.End.Y - 0.45f, 0.87f),
            RotationDegrees = new Vector3(-90, 0, 0),
            LightColor = new Color("#ffcf90"),
            LightEnergy = 0f,
            SpotRange = 9f,
            SpotAngle = 55f,
            ShadowEnabled = false,
        };
        опора.AddChild(свет);
        _фонари.Add((плафон, свет));
        Фонари_обновить();
    }

    // Качели качает ветер (ночь 30.11, блок 38): доска с подвесами — своя
    // деталь модели (`seat`), висит на шарнире на высоте перекладины.
    private const float ПЕРЕКЛАДИНА = 2.17f;
    private readonly List<Node3D> _качели = new();
    private double _ветер;

    /// <summary>Качели под прицелом (вечер 02.12): область и шарнир доски (нет доски — null).</summary>
    public List<(Предмет п, Node3D? шарнир)> Качели_предметы { get; } = new();

    // толчок героя поверх ветра: сила (затухает) и своё время качания
    private readonly Dictionary<Node3D, (float сила, double t)> _толчок = new();
    private const float ТОЛЧОК_РАД = 0.5f;          // размах от толчка, радиан
    private const float ТОЛЧОК_ГАСНЕТ = 5f;          // секунд до e-кратного затухания

    /// <summary>Раскачать качели <paramref name="i"/>: размах от толчка, гаснет сам.</summary>
    public void Раскачать(int i)
    {
        if (i >= 0 && i < Качели_предметы.Count && Качели_предметы[i].шарнир is { } ш && IsInstanceValid(ш))
            _толчок[ш] = (1f, 0);
    }

    /// <summary>Размах доски качелей <paramref name="i"/> сейчас, радиан (проба).</summary>
    public float Размах(int i)
        => i >= 0 && i < Качели_предметы.Count && Качели_предметы[i].шарнир is { } ш && _толчок.TryGetValue(ш, out var т) ? т.сила * ТОЛЧОК_РАД : 0f;

    private Node3D? Качели_на_шарнир(Node3D опора)
    {
        if (опора.FindChildren("seat*", "MeshInstance3D", true, false).FirstOrDefault() is not MeshInstance3D доска)
            return null;
        var шарнир = new Node3D { Name = "шарнир_качелей", Position = new Vector3(0, ПЕРЕКЛАДИНА, 0) };
        опора.AddChild(шарнир);
        var было = доска.GlobalTransform;
        доска.GetParent().RemoveChild(доска);
        шарнир.AddChild(доска);
        доска.GlobalTransform = было;
        _качели.Add(шарнир);
        return шарнир;
    }

    /// <summary>Ветер качает доску: неровно, то сильнее, то почти стоит.</summary>
    private void Качели_кадр(double delta)
    {
        _ветер += delta;
        for (int i = 0; i < _качели.Count; i++)
        {
            var ш = _качели[i];
            if (!IsInstanceValid(ш))
                continue;
            double t = _ветер + i * 2.1;
            float порыв = (float)(0.5 + 0.5 * Math.Sin(t * 0.23));
            float угол = (float)(Math.Sin(t * 1.9) * (0.03 + 0.09 * порыв));
            if (_толчок.TryGetValue(ш, out var т))
            {
                // толкнули: от покоя вперёд, размах гаснет; погас — снова один ветер
                т = (т.сила * (float)Math.Exp(-delta / ТОЛЧОК_ГАСНЕТ), т.t + delta);
                угол += т.сила * ТОЛЧОК_РАД * (float)Math.Sin(т.t * 2.4);
                if (т.сила < 0.02f)
                    _толчок.Remove(ш);
                else
                    _толчок[ш] = т;
            }
            ш.Rotation = ш.Rotation with { X = угол };
        }
    }

    /// <summary>Сеть дома: сколько горят лампы подъезда.</summary>
    private void Фонари_ток(double сколько)
    {
        _фонари_сеть = сколько;
        Фонари_обновить();
    }

    /// <summary>Темнота на улице, 0 — день, 1 — ночь.</summary>
    private void Фонари_ночью(float ночь)
    {
        if (Mathf.Abs(ночь - _фонари_ночь) < 0.02f)
            return;
        _фонари_ночь = ночь;
        Фонари_обновить();
    }

    private void Фонари_обновить()
    {
        bool горит = _фонари_сеть >= 0.2 && _фонари_ночь > 0.5f;
        foreach (var (плафон, свет) in _фонари)
        {
            плафон.EmissionEnergyMultiplier = горит ? 3.0f : 0f;
            плафон.AlbedoColor = горит ? new Color("#fff0d0") : new Color("#3a3833");
            свет.LightEnergy = горит ? 2.2f : 0f;
        }
    }
}
