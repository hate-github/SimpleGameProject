// Жёлтый коридор за миром (23.12.2026): обои бабушкины, линолеум из подъезда,
// двери дерматином, и на всех — двенадцать. Клетки ставятся вокруг героя
// и убираются за ним; какие где стены, знает `Дом.Экран.Коридор`.
//
// Глаз смотрит в дверные глазки — все сразу; а за ключом приходит сам: срывает
// потолок и заглядывает сверху (`Коридор3D.Потолок.cs`). Ключ на гвозде
// и клавиатура за стеной — у одной двери: на стук и выходишь.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Коридор3D : Место3D
{
    public static readonly Vector3 ГДЕ = new(0, -60, -2400);
    private const float П = Коридор.ШИРИНА / 2, Ш = Коридор.ШАГ, В = Коридор.ВЫСОТА;
    private const int ВИДНО = 5;                    // клеток вокруг героя

    public override МестоЦвета Цвет => МестоЦвета.Коридор;

    private sealed class Клетка
    {
        public required Node3D узел;
        public required OmniLight3D свет;
        public required MeshInstance3D лампа;
        public MeshInstance3D? потолок;            // сорвали — null
        public float мигает;                        // сколько ещё дрожит, гаснув
        public bool горит = true;
        public readonly List<Предмет> двери = new();
    }

    private readonly Dictionary<(int x, int z), Клетка> _клетки = new();
    private readonly HashSet<(int, int)> _был = new();
    private readonly HashSet<ulong> _открыты = new();
    private StandardMaterial3D _обои = null!, _пол = null!, _потолок = null!, _плинтус = null!, _косяк = null!,
                               _горит = null!, _потухла = null!, _кладка = null!, _глазок = null!;
    private PackedScene? _дверь;
    private ((int x, int z) где, int сторона)? _ключ;
    private Node3D? _ключ_вещь;
    private AudioStreamPlayer? _гул;
    private AudioStreamPlayer3D? _печатает, _звенит;
    private readonly Queue<(double когда, Vector3 где)> _эхо = new();
    private double _t, _гаснет = -1;
    private bool _бежит, _темно;
    private float _далеко = 100f;

    /// <summary>Ключ под прицелом — его и берут; null, пока не повешен или уже снят.</summary>
    public Предмет? Ключ { get; private set; }
    /// <summary>Что сделать, когда открыли дверь: сколько уже открыто.</summary>
    public System.Action<int> Открыли { get; set; } = _ => { };
    public System.Func<string> Подсказка_ключа { get; set; } = () => "";
    public System.Func<string> Подсказка_двери { get; set; } = () => "";
    public int Клеток_обошёл => _был.Count;
    /// <summary>Сколько до ключа, м; не повешен или снят — null.</summary>
    public float? До_ключа { get; private set; }
    /// <summary>Слышно ли отсюда клавиатуру.</summary>
    public bool Слышно_клавиатуру { get; private set; }
    public double Секунд => _t;
    public double Гаснет_секунд => _гаснет;

    public Коридор3D() => Name = "коридор";

    public override void Построить()
    {
        Position = ГДЕ;
        Воздух = Новый_воздух("#1a1405", "#cfc088", 0.36f, "#2a2008", 0.035f);
        _обои = Плиткой(ОБОИ + "wallpaper_flowers.jpg", 1.05f, "#e2d6a6");
        _пол = Плиткой(ОБОИ + "linoleum.jpg", 1.2f, "#c2b598", 0.7f);
        _потолок = Плиткой(ДОМ + "ceiling.jpg", 1.2f, "#d8d2b4");
        _плинтус = Краска("#5a3a22", шерох: 0.6f);
        _косяк = Краска("#4a3020", шерох: 0.6f);
        _горит = Краска("#fff3c4", 2.6f);
        _потухла = Краска("#4a4530");
        _кладка = Плиткой("res://модели/дом/отделка/brick.jpg", 0.9f, "#b9a98c");
        _глазок = Краска("#8f7a4a", шерох: 0.3f);
        _дверь = ResourceLoader.Exists(МЕБЕЛЬ + "door_apartment.glb") ? GD.Load<PackedScene>(МЕБЕЛЬ + "door_apartment.glb") : null;
        Баги_загрузить();
        _гул = Гул("лампа", -13f);
        Обставить((0, 0), сразу: true);     // под тёмным экраном — весь разом
    }

    // ----------------------------------------------------------- клетка

    private static readonly Vector3[] ВПЕРЁД = { new(0, 0, -1), new(1, 0, 0), new(0, 0, 1), new(-1, 0, 0) };

    /// <summary>Клетки, которых ещё нет, — по одной за кадр (`Коридор.Очередь`): одиннадцать
    /// разом на каждом переходе и были рывком в четверть секунды (замечание автора № 42).</summary>
    private readonly List<(int x, int z)> _ждут = new();
    private (int x, int z)? _очередь_от;

    /// <summary>Герой в клетке <paramref name="тут"/>: дальние — убрать, недостающие — в очередь;
    /// рядом пустоты не бывает — соседние ставятся сразу.</summary>
    private void Обставить((int x, int z) тут, bool сразу = false)
    {
        _очередь_от = тут;
        foreach (var к in _клетки.Keys.Where(к => Коридор.Шагов(к, тут) > ВИДНО + 1).ToList())
        {
            _предметы.RemoveAll(_клетки[к].двери.Contains);
            if (Ключ is not null && _ключ is { } где && где.где == к)
                Убрать_вещь();                      // место помнят: вернулся — висит там же
            _клетки[к].узел.QueueFree();
            _клетки.Remove(к);
        }
        Коридор.Очередь(тут, ВИДНО, _клетки.ContainsKey, _ждут);
        while (_ждут.Count > 0 && (сразу || Коридор.Шагов(_ждут[0], тут) <= 1))
            Следующая();
        while (сразу && _баги_ждут.Count > 0)
            Следующий_баг();
    }

    private void Следующая()
    {
        var к = _ждут[0];
        _ждут.RemoveAt(0);
        if (!_клетки.ContainsKey(к))
            Поставить(к);
    }

    // Меши — общие: новый меш — это буфер в видеокарте, две трети миллисекунды каждый,
    // а их выходило по пять на дверь. Клеток же всего шестнадцать видов — по сторонам.
    private readonly Dictionary<Vector3, BoxMesh> _брусья = new();
    private readonly Dictionary<int, (Mesh стены, Mesh плинтус, Mesh пол, Mesh потолок)> _листы = new();
    private CylinderMesh? _глазок_меш;

    private BoxMesh Брусок(Vector3 размер)
    {
        if (!_брусья.TryGetValue(размер, out var м))
            _брусья[размер] = м = new BoxMesh { Size = размер };
        return м;
    }

    private void Общий(Vector3 размер, Vector3 где, Material м, Node3D куда)
        => куда.AddChild(new MeshInstance3D { Mesh = Брусок(размер), Position = где, MaterialOverride = м });

    /// <summary>Стены, плинтус, пол и потолок клетки: <paramref name="открыто"/> — битами, по сторонам.</summary>
    private (Mesh стены, Mesh плинтус, Mesh пол, Mesh потолок) Листы(int открыто)
    {
        if (_листы.TryGetValue(открыто, out var готовы))
            return готовы;
        var стены = new SurfaceTool();
        стены.Begin(Mesh.PrimitiveType.Triangles);
        var плинтус = new SurfaceTool();
        плинтус.Begin(Mesh.PrimitiveType.Triangles);
        var пол = new SurfaceTool();
        пол.Begin(Mesh.PrimitiveType.Triangles);
        var потолок = new SurfaceTool();
        потолок.Begin(Mesh.PrimitiveType.Triangles);
        void Лежит(Vector3 а, Vector3 б)            // прямоугольник пола и потолка
        {
            Лист(пол, new(а.X, 0, а.Z), new(б.X, 0, а.Z), new(б.X, 0, б.Z), new(а.X, 0, б.Z), Vector3.Up);
            Лист(потолок, new(а.X, В, а.Z), new(б.X, В, а.Z), new(б.X, В, б.Z), new(а.X, В, б.Z), Vector3.Down);
        }
        void Стена(Vector3 от, Vector3 до, Vector3 лицо)
        {
            Лист(стены, от, до, до + Vector3.Up * В, от + Vector3.Up * В, лицо);
            var в = лицо * 0.012f;
            Лист(плинтус, от + в, до + в, до + в + Vector3.Up * 0.09f, от + в + Vector3.Up * 0.09f, лицо);
        }
        Лежит(new(-П, 0, -П), new(П, 0, П));
        for (int с = 0; с < 4; с++)
        {
            var вперёд = ВПЕРЁД[с];
            var вбок = new Vector3(-вперёд.Z, 0, вперёд.X);
            if ((открыто & 1 << с) == 0)
            {
                Стена(вперёд * П - вбок * П, вперёд * П + вбок * П, -вперёд);
                continue;
            }
            var а = вперёд * П - вбок * П;
            var б = вперёд * (Ш / 2) + вбок * П;
            Лежит(new(Mathf.Min(а.X, б.X), 0, Mathf.Min(а.Z, б.Z)), new(Mathf.Max(а.X, б.X), 0, Mathf.Max(а.Z, б.Z)));
            foreach (int бок in new[] { -1, 1 })
                Стена(вперёд * П + вбок * (П * бок), вперёд * (Ш / 2) + вбок * (П * бок), вбок * -бок);
        }
        return _листы[открыто] = (стены.Commit(), плинтус.Commit(), пол.Commit(), потолок.Commit());
    }

    private void Поставить((int x, int z) к)
    {
        long т = Куски.Начать();
        var узел = new Node3D { Position = new(к.x * Ш, 0, к.z * Ш), Name = $"клетка_{к.x}_{к.z}" };
        AddChild(узел);
        var твёрдо = new List<(Vector3, Vector3)> { (new(Ш, 0.4f, Ш), new(0, -0.2f, 0)) };
        float угол = Ш / 2 - П;
        foreach (int сx in new[] { -1, 1 })
            foreach (int сz in new[] { -1, 1 })
                твёрдо.Add((new(угол, В, угол), new(сx * (П + угол / 2), В / 2, сz * (П + угол / 2))));
        var клетка = new Клетка
        {
            узел = узел,
            свет = new OmniLight3D { Position = new(0, В - 0.35f, 0), LightColor = new Color("#fff0bc"), LightEnergy = 1.0f, OmniRange = 5.4f, OmniAttenuation = 0.8f },
            лампа = new MeshInstance3D { Mesh = Брусок(new(0.22f, 0.07f, 1.25f)), Position = new(0, В - 0.05f, 0), MaterialOverride = _горит },
        };
        if (Коридор.Открыто(к.x, к.z, 1) && !Коридор.Открыто(к.x, к.z, 0))
            клетка.лампа.RotationDegrees = new(0, 90, 0);
        узел.AddChild(клетка.свет);
        узел.AddChild(клетка.лампа);
        int открыто = 0;
        for (int с = 0; с < 4; с++)
        {
            var вперёд = ВПЕРЁД[с];
            var вбок = new Vector3(-вперёд.Z, 0, вперёд.X);        // вправо, если смотреть туда
            if (Коридор.Открыто(к.x, к.z, с))
            {
                открыто |= 1 << с;
                foreach (int бок in new[] { -1, 1 })
                    if (Коридор.Дверь(к.x, к.z, с, бок < 0 ? 1 : 2))
                        Дверь(клетка, вперёд * (П + угол / 2) + вбок * (П * бок), вбок * -бок);
            }
            else
            {
                var поперёк = new Vector3(Mathf.Abs(вбок.X) * Коридор.ШИРИНА + Mathf.Abs(вперёд.X) * угол, В,
                                          Mathf.Abs(вбок.Z) * Коридор.ШИРИНА + Mathf.Abs(вперёд.Z) * угол);
                твёрдо.Add((поперёк, вперёд * (П + угол / 2) + Vector3.Up * (В / 2)));
                bool с_ключом = _ключ is { } кл && кл.где == к && кл.сторона == с;
                if (с_ключом || Коридор.Дверь(к.x, к.z, с, 0))
                    Дверь(клетка, вперёд * П, -вперёд);
                if (с_ключом)
                    Повесить(узел, вперёд * П, -вперёд, -вбок);
            }
        }
        var л = Листы(открыто);
        узел.AddChild(клетка.потолок = new MeshInstance3D { Mesh = л.потолок, MaterialOverride = _потолок });
        foreach (var (меш, м) in new[] { (л.стены, _обои), (л.плинтус, _плинтус), (л.пол, _пол) })
            узел.AddChild(new MeshInstance3D { Mesh = меш, MaterialOverride = м });
        Твердь(узел, Поверхность.БЕТОН, твёрдо.ToArray());
        _клетки[к] = клетка;
        if (БагиМира.У(к.x, к.z).что != БагМира.НЕТ)
            _баги_ждут.Add(к);                      // `Коридор3D.Баги.cs`
        if (_темно || _гаснет >= 0)
            Гореть(клетка, false);
        Куски.Отметить(т, "клетка коридора");
    }

    private static void Лист(SurfaceTool куда, Vector3 а, Vector3 б, Vector3 в, Vector3 г, Vector3 лицо)
    {
        // обход — по часовой, если смотреть на лицо
        if ((б - а).Cross(в - а).Dot(лицо) > 0)
            (б, г) = (г, б);
        foreach (var т in new[] { а, б, в, а, в, г })
        {
            куда.SetNormal(лицо);
            куда.AddVertex(т);
        }
    }

    /// <summary>Дверь №12 на стене: петля слева, за полотном — кладка.</summary>
    private void Дверь(Клетка клетка, Vector3 где, Vector3 лицо, float боком = 0f)
    {
        var у = new Node3D { Position = где, Basis = new Basis(Vector3.Up, Mathf.Atan2(лицо.X, лицо.Z)) * new Basis(Vector3.Back, Mathf.DegToRad(боком)) };
        клетка.узел.AddChild(у);
        Общий(new(0.86f, 2.0f, 0.01f), new(0, 1.0f, 0.006f), _кладка, у);
        foreach (int с in new[] { -1, 1 })
            Общий(new(0.08f, 2.1f, 0.09f), new(с * 0.48f, 1.05f, 0.03f), _косяк, у);
        Общий(new(1.04f, 0.08f, 0.09f), new(0, 2.08f, 0.03f), _косяк, у);
        var петля = new Node3D { Position = new(-0.44f, 0, 0.045f) };
        у.AddChild(петля);
        if (_дверь?.Instantiate() is Node3D м)
        {
            // модель автора — 0.2 × 4.4 × 2 его единиц, лицом по X
            м.Scale = new(0.05f / 0.2f, 2.02f / 4.4f, 0.88f / 2f);
            м.RotationDegrees = new(0, -90, 0);
            м.Position = new(0.44f, 0, 0);
            петля.AddChild(м);
        }
        else
            Общий(new(0.88f, 2.02f, 0.05f), new(0.44f, 1.02f, 0), _косяк, петля);
        петля.AddChild(new MeshInstance3D
        {
            Mesh = _глазок_меш ??= new CylinderMesh { TopRadius = 0.021f, BottomRadius = 0.021f, Height = 0.02f, RadialSegments = 10, Rings = 0 },
            Position = new(0.44f, 1.5f, 0.034f), RotationDegrees = new(90, 0, 0), MaterialOverride = _глазок,
        });
        петля.AddChild(new Label3D
        {
            Text = "12", FontSize = 80, PixelSize = 0.0012f, Position = new(0.44f, 1.68f, 0.038f), Modulate = new Color("#efe2b4"),
            OutlineSize = 8, OutlineModulate = new Color("#241a10"), DoubleSided = false,
        });
        var п = Предмет.Вокруг(у, new Aabb(new(-0.44f, 0, 0), new(0.88f, 2.0f, 0.08f)), 0.05f, "дверь_за_миром");
        ulong какая = петля.GetInstanceId();
        п.Подсказка = () => _открыты.Contains(какая) || _гаснет >= 0 ? "" : Подсказка_двери();
        п.Действие = () =>
        {
            if (_гаснет >= 0 || !_открыты.Add(какая))
                return;
            var т = петля.CreateTween();
            т.TweenProperty(петля, "rotation:y", -Mathf.DegToRad(104), 0.9).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            Точка("дверь_открыть", петля.GlobalPosition - GlobalPosition + Vector3.Up, -9f, 2f, 14f, false);
            Открыли(_открыты.Count);
        };
        клетка.двери.Add(п);
        _предметы.Add(п);
    }

    // ------------------------------------------------------------- ключ

    private void Повесить(Node3D узел, Vector3 где, Vector3 лицо, Vector3 вбок)
    {
        var у = new Node3D { Position = где + вбок * 0.68f + Vector3.Up * 1.42f, Rotation = new(0, Mathf.Atan2(лицо.X, лицо.Z), 0) };
        узел.AddChild(у);
        var сталь = Краска("#b9bdb4", шерох: 0.35f);
        Брус(new(0.008f, 0.008f, 0.07f), new(0, 0.05f, 0.035f), сталь, у).RotationDegrees = new(-14, 0, 0);
        Брус(new(0.02f, 0.02f, 0.006f), new(0, 0.058f, 0.07f), сталь, у);
        // ключ висит на кольце: головка, стержень, бородка; бирка фанерная
        var к = Ключ_с_биркой();
        к.Position = new(0, 0.046f, 0.05f);
        к.RotationDegrees = new(0, 0, 7);
        у.AddChild(к);
        _ключ_вещь = у;
        Ключ = Предмет.Вокруг(у, new Aabb(new(-0.07f, -0.14f, 0), new(0.14f, 0.2f, 0.08f)), 0.12f, "ключ_12");
        Ключ.Подсказка = () => Подсказка_ключа();
        _предметы.Add(Ключ);
        // звякает изредка и слышно только рядом: петлёй на тридцать метров он вёл за руку
        // (автор 26.12: «теперь, когда есть звук, его легко найти»)
        _звон_через = 2.5;
        _печатает = Точка("клавиатура", где - лицо * 0.5f + Vector3.Up * 1.0f, -7f, 1.4f, 8f, true, узел);
    }

    private double _звон_через;
    private int _звон_раз;

    /// <summary>Звяканье ключа: когда — `Коридор.Молчит`, каким слышно — `Коридор.Звон`.</summary>
    private void Звон_кадр(float dt, Vector3 глаза)
    {
        if (Ключ is null || !IsInstanceValid(_ключ_вещь) || (_звон_через -= dt) > 0)
            return;
        _звон_через = Коридор.Молчит(++_звон_раз);
        var где = _ключ_вещь!.GlobalPosition + _ключ_вещь.GlobalBasis.Z * 0.12f;
        bool видно = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(глаза, где, 1u)).Count == 0;
        if (Коридор.Звон(где.DistanceTo(глаза), видно) is not { } з)
            return;
        if (IsInstanceValid(_звенит))
            _звенит!.QueueFree();
        _звенит = Точка("ключ_звенит", где - GlobalPosition, з.дБ, 2.2f, Коридор.ЗВОН_ДАЛЬШЕ + 4f, false);
        _звенит.PitchScale = 0.95f + 0.02f * (_звон_раз * 3 % 6);
        if (з.глухо)
            _звенит.Bus = Шины.ЗА_СТЕНОЙ;
    }

    /// <summary>Ключ с биркой «12» — на гвозде и на острове среди найденного: кольцом
    /// к нулю, вниз по −Y, лицом к +Z.</summary>
    internal static Node3D Ключ_с_биркой()
    {
        var сталь = Краска("#b9bdb4", шерох: 0.35f);
        var латунь = Краска("#c9a24a", 0.12f, 0.35f);
        var к = new Node3D { Name = "ключ_12" };
        к.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.016f, OuterRadius = 0.021f, Rings = 14, RingSegments = 6 }, RotationDegrees = new(90, 0, 0), Position = new(0, -0.02f, 0), MaterialOverride = сталь });
        к.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.012f, OuterRadius = 0.022f, Rings = 14, RingSegments = 6 }, RotationDegrees = new(90, 0, 0), Position = new(0, -0.058f, 0), MaterialOverride = латунь });
        Брусок(new(0.009f, 0.085f, 0.007f), new(0, -0.118f, 0), латунь, к);
        Брусок(new(0.024f, 0.010f, 0.006f), new(0.014f, -0.150f, 0), латунь, к);
        Брусок(new(0.018f, 0.008f, 0.006f), new(0.011f, -0.134f, 0), латунь, к);
        var бирка = Брусок(new(0.055f, 0.075f, 0.006f), new(-0.036f, -0.085f, 0.004f), Краска("#d9b98a"), к);
        бирка.RotationDegrees = new(0, 0, -16);
        бирка.AddChild(new Label3D { Text = "12", FontSize = 64, PixelSize = 0.0006f, Position = new(0, -0.006f, 0.004f), Modulate = new Color("#2c2430"), OutlineSize = 0, DoubleSided = false });
        return к;

        static MeshInstance3D Брусок(Vector3 размер, Vector3 где, Material м, Node3D куда)
        {
            var б = new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где, MaterialOverride = м };
            куда.AddChild(б);
            return б;
        }
    }

    /// <summary>Ключа на гвозде больше нет — и печатать за стеной перестали.</summary>
    public void Снять_ключ()
    {
        Убрать_вещь();
        _ключ = null;
    }

    /// <summary>Клетку с ключом убрали: вещь и звуки — долой, а место за ним остаётся.</summary>
    private void Убрать_вещь()
    {
        if (Ключ is null)
            return;
        _предметы.Remove(Ключ);
        Ключ = null;
        if (IsInstanceValid(_ключ_вещь))
            _ключ_вещь!.QueueFree();
        _ключ_вещь = null;
        if (IsInstanceValid(_печатает))
            _печатает!.Stop();
        _печатает = null;
        if (IsInstanceValid(_звенит))
            _звенит!.Stop();
        _звенит = null;
    }

    private bool _снят;
    /// <summary>Ключ взяли: второго не повесят. <paramref name="в_карман"/> — прямо с гвоздя
    /// вне времени: сжался и вспыхнул, как коробок в зале (`ВещьУходит`).</summary>
    public void Взяли_ключ(bool в_карман = false)
    {
        _снят = true;
        if (в_карман && IsInstanceValid(_ключ_вещь) && _ключ_вещь!.GetNodeOrNull<Node3D>("ключ_12") is { } к)
        {
            var гвоздь = _ключ_вещь;
            var уходит = new ВещьУходит(к);
            гвоздь.AddChild(уходит);
            var т = CreateTween();
            т.TweenMethod(Callable.From<float>(уходит.В), 0f, 1f, Дом.Экран.УходВКарман.СЕКУНД);
            т.TweenCallback(Callable.From(() => { к.QueueFree(); уходит.QueueFree(); }));
            _ключ_вещь = null;              // гвоздь остаётся в стене
        }
        Снять_ключ();
    }

    // ------------------------------------------------------------- глаз

    /// <summary>Во все глазки смотрят: тлеют, как уголь.</summary>
    public void Глазки()
    {
        // без света и бликов: ярче своего цвета уголь уходит в жёлтое
        _глазок.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        var т = CreateTween();
        т.TweenProperty(_глазок, "albedo_color", new Color("#ff3c08"), 0.7);
        if (_гул is not null)
            т.Parallel().TweenProperty(_гул, "pitch_scale", 0.72, 1.6);
    }

    /// <summary>Глазок, который отсюда видно: туда герой и обернётся на голос.</summary>
    public Vector3? Ближний_глазок(Vector3 глаза)
    {
        var мир = GetWorld3D().DirectSpaceState;
        return _клетки.Values.SelectMany(к => к.двери)
            .Where(п => п.GlobalBasis.Y.Y > 0.9f)       // у двери боком глазок не там
            .Select(п => п.GlobalPosition with { Y = GlobalPosition.Y + 1.5f } + п.GlobalBasis.Z * 0.12f)
            .Where(г => г.DistanceTo(глаза) is > 0.6f and < 9f
                        && мир.IntersectRay(PhysicsRayQueryParameters3D.Create(глаза, г, 1u)).Count == 0)
            .OrderBy(г => г.DistanceTo(глаза)).Select(г => (Vector3?)г).FirstOrDefault();
    }

    /// <summary>Проба: повесить ключ сейчас, не обходя клеток.</summary>
    public void Проба_повесить((int x, int z) тут)
    {
        while (_был.Count < Коридор.ОБОЙТИ)
            _был.Add((100 + _был.Count, 100));
        if (_ключ is null)
            Повесить_где_нибудь(тут);
        if (Ключ is null && _ключ is { } далеко)
            Обставить(далеко.где, сразу: true);     // проба сейчас встанет туда
    }

    /// <summary>Лампы гаснут — от дальней к ближней.</summary>
    public void Гаснет() => _гаснет = 0;
    public void Бежать()
    {
        // свет снова отступает подальше — и опять бежит следом
        Глаз_убрать();
        _бежит = true;
        _гаснет = 0;
        foreach (var к in _клетки.Values)
            Гореть(к, true);
    }

    public void Темно()
    {
        _темно = true;
        Глаз_убрать();
        foreach (var к in _клетки.Values)
            Гореть(к, false);
        _гул?.Stop();
        Точка("выключатель", Vector3.Up * 2f, -4f, 20f, 60f, false);
    }

    private void Гореть(Клетка к, bool да)
    {
        к.горит = да;
        к.мигает = 0;
        к.свет.Visible = да;
        к.лампа.MaterialOverride = да ? _горит : _потухла;
    }

    /// <summary>Выбрать место ключа и перестроить ту клетку — уже с ним.</summary>
    private void Повесить_где_нибудь((int x, int z) отсюда)
    {
        _ключ = Коридор.Ключ(отсюда, _был);
        if (_клетки.Remove(_ключ.Value.где, out var старая))
        {
            _предметы.RemoveAll(старая.двери.Contains);
            старая.узел.QueueFree();
            Поставить(_ключ.Value.где);
        }
    }

    // -------------------------------------------------------------- кадр

    public override void Кадр(float dt, Герой герой)
    {
        _t += dt;
        Глаз_кадр(dt, герой);
        var от = герой.GlobalPosition - GlobalPosition;
        var тут = Коридор.Клетка(от.X, от.Z);
        _был.Add(тут);
        if (_очередь_от != тут)
            Обставить(тут);
        else if (_ждут.Count > 0)
            Следующая();
        else if (_баги_ждут.Count > 0)
            Следующий_баг();
        if (_ключ is { } висит && Коридор.Шагов(тут, висит.где) > Коридор.ПЕРЕВЕСЯТ)
            Снять_ключ();                           // ушёл совсем не туда — повесят ближе
        if (_ключ is null && !_снят && _гаснет < 0 && _был.Count >= Коридор.ОБОЙТИ)
            Повесить_где_нибудь(тут);
        До_ключа = Ключ is not null && IsInstanceValid(_ключ_вещь)
            ? _ключ_вещь!.GlobalPosition.DistanceTo(герой.глаза.GlobalPosition) : null;
        Звон_кадр(dt, герой.глаза.GlobalPosition);
        Слышно_клавиатуру = IsInstanceValid(_печатает) && _печатает!.GlobalPosition.DistanceTo(герой.GlobalPosition) < 4.5f;
        Рык_кадр(dt, от);
        if (_гаснет >= 0 && !_темно)
        {
            _гаснет += dt;
            _далеко = Коридор.Горят(_гаснет, _бежит);
        }
        foreach (var (к, кл) in _клетки)
        {
            if (!кл.горит)
                continue;
            float до = new Vector2(к.x * Ш - от.X, к.z * Ш - от.Z).Length();
            if (_гаснет >= 0 && до > _далеко)
            {
                // дрогнула — и погасла
                if ((кл.мигает += dt) > 0.22f)
                {
                    Гореть(кл, false);
                    if (до < 20f)
                        Точка("выключатель", new(к.x * Ш, В, к.z * Ш), -10f, 3f, 24f, false);
                }
                else
                    кл.свет.Visible = (int)(кл.мигает * 30) % 2 == 0;
                continue;
            }
            // одна из дюжины ламп моргает сама
            if (((к.x * 7 + к.z * 13) % 12 + 12) % 12 == 5)
            {
                bool да = Mathf.Sin((float)_t * 9f + к.x) + Mathf.Sin((float)_t * 23f + к.z) > -1.1f;
                кл.свет.Visible = да;
                кл.лампа.MaterialOverride = да ? _горит : _потухла;
            }
        }
        // шаги возвращаются через секунду — оттуда, где тебя уже нет
        if (герой.Шагов != _шагов)
        {
            _шагов = герой.Шагов;
            var назад = герой.GlobalBasis.Z * 11f;
            _эхо.Enqueue((_t + Коридор.ЭХО, от + new Vector3(назад.X, 0.1f, назад.Z)));
        }
        while (_эхо.TryPeek(out var ш) && ш.когда <= _t)
        {
            _эхо.Dequeue();
            var з = Точка("шаги_пол", ш.где, -4f, 6f, 40f, false);
            з.Bus = Шины.ЗА_СТЕНОЙ;
            з.PitchScale = 0.9f;
            з.Finished += з.QueueFree;
        }
    }

    private int _шагов;
}
