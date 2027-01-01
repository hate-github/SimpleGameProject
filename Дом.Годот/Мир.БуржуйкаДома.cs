// Буржуйка героя в комнате и в кладовке (25.12.2026, пересмотр мини-игр, 3.6). Модели —
// `конвейер/печь_кодом.py`: старая, ржавая, с дырой в боку (`StoveOld`: Body, Fire, Patch — латка,
// Stub — огрызок трубы, Pipe — труба до потолка, Flue — до колена у окна) и своя (`StoveNew`: Body, Fire, Brick, Pipe).
// Что видно, говорит дом (`Комната.печка`, `Дом.Экран.ПечьДома`): не вытащена — стоит в углу
// кладовки; труба не выведена — огрызок, а дым стелется под потолком; выведена — под потолком
// к окну (`Мир.Ковёр.cs`); заварена — латка; в кирпиче — ряды у боков.
// Печь, о которой правило молчит (старое сохранение), выглядит своей.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string ПЕЧИ = "res://модели/печь/";
    private Node3D? _печь_старая, _печь_своя;
    private StaticBody3D? _печь_кладовки;
    private CpuParticles3D? _дым_комнаты;

    /// <summary>Печь в кладовке под прицелом — подсказку и дело ставит узел.</summary>
    public Предмет? Печь_кладовки { get; private set; }

    /// <summary>Верх плиты у обеих моделей — `ВЕРХ` конвейера и накладка.</summary>
    private const float ВЕРХ_ПЕЧИ = 0.735f;

    /// <summary>Дверцей в комнату, а не в стену: гнездо без поворота смотрит в +Z, а у дальней квартиры
    /// там перегородка — печь стоит к ней спиной и трубой. Повернул автор — как повернул.</summary>
    private static float Лицом_в_комнату(float поворот, float z)
        => Mathf.Abs(поворот) < 1f && z > 0 ? 180f : поворот;

    /// <summary>Обе модели — в коробку печи; видна одна (<see cref="Печь_дома"/>).</summary>
    private void Печи_моделями(StaticBody3D коробка, float поворот)
    {
        Node3D? Одна(string файл)
        {
            if (!ResourceLoader.Exists(ПЕЧИ + файл + ".glb")
                || GD.Load<PackedScene>(ПЕЧИ + файл + ".glb")?.Instantiate() is not Node3D сцена)
                return null;
            сцена.Position = new Vector3(0, -0.375f, 0);
            сцена.RotationDegrees = new Vector3(0, поворот, 0);
            коробка.AddChild(сцена);
            foreach (var н in сцена.FindChildren("Fire*", "MeshInstance3D", true, false))
                ((MeshInstance3D)н).MaterialOverride = _огонь_в_щелях;
            return сцена;
        }
        _огонь_в_щелях = new StandardMaterial3D
        {
            AlbedoColor = new Color("#140c08"),
            EmissionEnabled = true,
            Emission = new Color("#ff7a28"),
            EmissionEnergyMultiplier = 0f,
        };
        (_печь_старая, _печь_своя) = (Одна("StoveOld"), Одна("StoveNew"));
        if (_печь_своя is null)
            return;
        foreach (var н in коробка.GetChildren())
            if (н is MeshInstance3D ящик)
                ящик.Visible = false;
        Печь_дома(Дом.Экран.ПечьДома.ПРЕЖНЯЯ);
    }

    /// <summary>Железо трубы — то же, что у модели печи.</summary>
    private Material? Мат_трубы()
        => _печь_своя?.FindChild("Pipe*", true, false) is MeshInstance3D т ? т.GetActiveMaterial(0) : null;

    private static void Часть(Node3D? модель, string имя, bool видно)
    {
        if (модель is null || !IsInstanceValid(модель))
            return;
        foreach (var н in модель.FindChildren(имя + "*", "MeshInstance3D", true, false))
            ((Node3D)н).Visible = видно;
    }

    /// <summary>Показать печь такой, какая она сейчас.</summary>
    private void Печь_дома(Дом.Экран.ПечьДома п)
    {
        bool старая = п.какая == Дом.Ядро.Печка.КЛАДОВКА && _печь_старая is not null;
        if (_печь_старая is not null)
            _печь_старая.Visible = старая;
        if (_печь_своя is not null)
            _печь_своя.Visible = !старая || п.обложена;
        // кирпич у обеих один — от своей: ряды стоят вокруг печи, а не на ней
        foreach (string что in new[] { "Body", "Fire", "Damper" })
            Часть(_печь_своя, что, !старая);
        // у окна — короткая до колена, далеко — до потолка (`Труба_к_окну`)
        Часть(_печь_своя, "Pipe", !старая && п.труба && !_труба_рядом);
        Часть(_печь_своя, "Flue", !старая && п.труба && _труба_рядом);
        Часть(_печь_своя, "Brick", п.обложена);
        if (_форточка is not null && IsInstanceValid(_форточка))
            _форточка.Visible = п.форточка;
        Часть(_печь_старая, "Patch", п.цела);
        Часть(_печь_старая, "Stub", !п.труба);
        Часть(_печь_старая, "Pipe", п.труба && !_труба_рядом);
        Часть(_печь_старая, "Flue", п.труба && _труба_рядом);
        if (_печь_кладовки is not null && IsInstanceValid(_печь_кладовки))
        {
            _печь_кладовки.Visible = п.в_кладовке;
            _печь_кладовки.CollisionLayer = п.в_кладовке ? 1u : 0u;
            if (Печь_кладовки is not null)
                Печь_кладовки.Активен = п.в_кладовке;
        }
        if (_дым_комнаты is not null && IsInstanceValid(_дым_комнаты) && _дым_комнаты.Emitting != п.дымит)
            _дым_комнаты.Emitting = п.дымит;
    }

    // ---- несут (`ДомУзел.ПечьНесут.cs`) ----

    private enum Несут { НЕТ, В_РУКАХ, СТОИТ }
    private Несут _печь_несут;
    private Дом.Экран.Комната? _дома_видно;

    /// <summary>Откуда и куда несут печь: пол под ней и её поворот, дверца — к +Z. Null — нести нечего.</summary>
    public (Transform3D откуда, Transform3D куда)? Печь_нести
        => _печь_кладовки is { Visible: true } к && IsInstanceValid(к) && _печь_старая is { } с && IsInstanceValid(с)
            ? (к.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(0, -0.375f, 0)), с.GlobalTransform) : null;

    /// <summary>Взяли: в кладовке её больше нет, а эта — у камеры.</summary>
    public Node3D Печь_в_руки()
    {
        var м = (Node3D)_печь_кладовки!.GetChildren().OfType<Node3D>().First(н => н is not CollisionShape3D && н is not Предмет).Duplicate();
        м.Transform = Transform3D.Identity;
        _печь_несут = Несут.В_РУКАХ;
        Дома_заново();
        return м;
    }

    /// <summary>Поставили — стоит у окна, хотя дом ещё не ответил.</summary>
    public void Печь_поставлена()
    {
        _печь_несут = Несут.СТОИТ;
        Дома_заново();
    }

    /// <summary>Дальше — как скажет дом.</summary>
    public void Печь_отпустить() => _печь_несут = Несут.НЕТ;

    private void Дома_заново()
    {
        if (_дома_видно is { } к)
            Дома(к);
    }

    /// <summary>Пока печь в руках или уже стоит, а дом о ней не знает, комната — с этой поправкой.</summary>
    private Дом.Экран.Комната С_печью_в_руках(Дом.Экран.Комната к) => _печь_несут switch
    {
        Несут.В_РУКАХ => к with { печка = (к.печка ?? Дом.Экран.ПечьДома.ПРЕЖНЯЯ) with { в_кладовке = false } },
        Несут.СТОИТ => к with { печь = true, печка = new Дом.Экран.ПечьДома(Дом.Ядро.Печка.КЛАДОВКА, false, false, false, false, false) },
        _ => к,
    };

    /// <summary>Печь в углу кладовки, за стеллажом: дверцей к двери, на боку сажа и дыра.
    /// Стеллаж стоит спиной к наружной стене (`lx` больше), угол — у дальней от двери стены.</summary>
    private void Печь_в_кладовку(float с, float lx, float z, float y)
    {
        if (!ResourceLoader.Exists(ПЕЧИ + "StoveOld.glb")
            || GD.Load<PackedScene>(ПЕЧИ + "StoveOld.glb")?.Instantiate() is not Node3D сцена)
            return;
        var где = Точка(с, lx - 0.79f, y, z + 0.55f);           // в углу у стены к залу, за полкой
        _печь_кладовки = new StaticBody3D
        {
            Name = "печь_кладовки",
            Position = где + new Vector3(0, 0.375f, 0),
            RotationDegrees = new Vector3(0, с * 90f - 9f, 0),
        };
        _печь_кладовки.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.55f, 0.75f, 0.45f) } });
        сцена.Position = new Vector3(0, -0.375f, 0);
        _печь_кладовки.AddChild(сцена);
        Часть(сцена, "Pipe", false);
        Часть(сцена, "Flue", false);
        Часть(сцена, "Patch", false);
        foreach (var н in сцена.FindChildren("Fire*", "MeshInstance3D", true, false))
            ((MeshInstance3D)н).MaterialOverride = Материал(new Color("#0b0908"), 1f);      // холодная
        AddChild(_печь_кладовки);
        Печь_кладовки = Предмет.Вокруг(_печь_кладовки, new Aabb(new Vector3(-0.28f, -0.375f, -0.23f), new Vector3(0.56f, 0.8f, 0.46f)),
                                       0.06f, "буржуйка_в_кладовке");
    }

    private Node3D? _форточка;
    private CpuParticles3D? _снег_в_форточку;

    /// <summary>Где открытая форточка — или null: закрыта; для звука метели (`ДомУзел.Буржуйка.cs`).</summary>
    public Vector3? Форточка_открыта => _форточка is { Visible: true } ф && IsInstanceValid(ф) ? ф.GlobalPosition : null;

    /// <summary>Труба выведена — вместо стекла в этой створке жестяной лист с дырой под неё (01.01.2027: труба обрывалась прямо
    /// в стекле). Виден, пока видна труба.</summary>
    private void Жесть_в_раме(Vector3 место, Vector3 внутрь, Vector2 размер, Vector3 труба)
    {
        var лист = new Node3D { Name = "жесть_под_трубу", Transform = new Transform3D(Basis.LookingAt(-внутрь, Vector3.Up), место + внутрь * 0.028f) };
        AddChild(лист);
        // то же железо, что у трубы: резали из одного листа
        var жесть = Мат_трубы()?.Duplicate() as StandardMaterial3D ?? Материал(new Color("#8d8a84"), 0.65f);
        (жесть.Uv1Triplanar, жесть.Uv1Scale) = (true, Vector3.One * 1.6f);
        void Кусок(Mesh меш, Material чем, Vector3 где, Vector3 повёрнут = default)
            => лист.AddChild(new MeshInstance3D
            {
                Mesh = меш, MaterialOverride = чем, Position = где, RotationDegrees = повёрнут, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        Кусок(new BoxMesh { Size = new Vector3(размер.X, размер.Y, 0.004f) }, жесть, Vector3.Zero);
        // отворот вокруг трубы и гвозди по углам
        var дыра = лист.Transform.AffineInverse() * труба;
        Кусок(new CylinderMesh { TopRadius = ТРУБА_R + 0.030f, BottomRadius = ТРУБА_R + 0.030f, Height = 0.008f, RadialSegments = 20 }, жесть, new Vector3(дыра.X, дыра.Y, 0.004f), new Vector3(90, 0, 0));
        Кусок(new CylinderMesh { TopRadius = ТРУБА_R + 0.008f, BottomRadius = ТРУБА_R + 0.008f, Height = 0.03f, RadialSegments = 20 }, Материал(new Color("#1a1715"), 0.95f), new Vector3(дыра.X, дыра.Y, 0.010f), new Vector3(90, 0, 0));
        foreach (int x in new[] { -1, 1 })
            foreach (int y in new[] { -1, 1 })
                Кусок(new CylinderMesh { TopRadius = 0.006f, BottomRadius = 0.006f, Height = 0.004f, RadialSegments = 8 }, Мат_железа(),
                      new Vector3(x * (размер.X / 2 - 0.022f), y * (размер.Y / 2 - 0.022f), 0.004f), new Vector3(90, 0, 0));
        лист.Visible = false;
        _построено.Add((лист, к => к.печь && к.печка?.труба != false));
    }

    /// <summary>
    /// Форточка — верхнее стекло той половины окна, куда потом выйдет труба (`Окно_трубы`): створка на
    /// петлях, распахнута внутрь, и в метель через неё несёт снег. Закрытая — та же рама, что и была.
    /// Где стекло в раме — доли от `window.glb`: половина окна, верх от середины до перемычки.
    /// </summary>
    private void Форточка()
    {
        if (_труба_окна is not { } окно || _окно_трубы is not { } о)
            return;
        const float БРУС = 0.045f, РАСПАХ = 62f, СТЕКЛО_X = 0.235f, СТЕКЛО_Ш = 0.4465f, СТЕКЛО_Y = 0.747f, СТЕКЛО_В = 0.477f;
        float высота = ПЕРЕМЫЧКА - ПОДОКОННИК, ш = о.ширина * СТЕКЛО_Ш + БРУС, в = высота * СТЕКЛО_В + БРУС;
        var внутрь = -окно.наружу;
        var по_окну = (о.стена.Точка(0f, о.y, 1f) - о.стена.Точка(0f, о.y, 0f)).Normalized();
        var середина_окна = о.стена.Точка(0f, о.y + ПОДОКОННИК + высота * СТЕКЛО_Y, 0f);
        float половина = Mathf.Sign((окно.где - середина_окна).Dot(по_окну));
        var место = середина_окна + по_окну * (половина * о.ширина * СТЕКЛО_X);
        var дерево = Материал(new Color("#d8d2c0"), 0.75f);
        Жесть_в_раме(место, внутрь, new Vector2(ш - БРУС * 0.6f, в - БРУС * 0.6f), окно.где);
        _форточка = new Node3D { Name = "форточка", Transform = new Transform3D(Basis.LookingAt(-внутрь, Vector3.Up), место + внутрь * 0.05f) };
        // проём: рама коробки и темнота за ней — стекла в нём нет
        void Рамка(Node3D куда, Vector3 середина)
        {
            foreach (int бок in new[] { -1, 1 })
            {
                foreach (var (размер, где) in new[]
                {
                    (new Vector3(БРУС, в, БРУС), new Vector3(бок * (ш - БРУС) / 2, 0, 0)),
                    (new Vector3(ш - 2 * БРУС, БРУС, БРУС), new Vector3(0, бок * (в - БРУС) / 2, 0)),
                })
                    куда.AddChild(new MeshInstance3D
                    {
                        Mesh = new BoxMesh { Size = размер }, MaterialOverride = дерево, Position = середина + где,
                        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    });
            }
        }
        Рамка(_форточка, Vector3.Zero);
        // створка: петли сбоку, ручка — с другого края
        var петли = new Node3D
        {
            Position = new Vector3(-ш / 2, 0, БРУС / 2),
            RotationDegrees = new Vector3(0, -РАСПАХ, 0),
        };
        _форточка.AddChild(петли);
        var на_створке = new Vector3(ш / 2, 0, БРУС / 2);
        Рамка(петли, на_створке);
        петли.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(ш - 2 * БРУС, в - 2 * БРУС, 0.004f) },
            MaterialOverride = Стекло(), Position = на_створке,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        петли.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.012f, 0.07f, 0.02f) },
            MaterialOverride = Мат_железа(), Position = на_створке + new Vector3(ш / 2 - БРУС / 2, 0, БРУС / 2 + 0.01f),
        });
        _снег_в_форточку = new CpuParticles3D
        {
            Name = "снег_в_форточку",
            Position = new Vector3(0, 0, 0.05f),
            Emitting = false,
            Amount = 26,
            Lifetime = 2.4,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(ш / 2 - БРУС, в / 2 - БРУС, 0.01f),
            Direction = new Vector3(0, -0.15f, 1),
            Spread = 18f,
            InitialVelocityMin = 0.5f,
            InitialVelocityMax = 1.1f,
            DampingMin = 0.25f,
            DampingMax = 0.5f,
            Gravity = new Vector3(0, -0.7f, 0),
            ScaleAmountMin = 0.5f,
            ScaleAmountMax = 1.2f,
            Mesh = new QuadMesh
            {
                Size = new Vector2(0.028f, 0.028f),
                Material = new StandardMaterial3D
                {
                    // прозрачные: непрозрачным квадратикам контур рисует чёрную рамку
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                    AlbedoColor = new Color(0.95f, 0.97f, 1f, 0.95f),
                    AlbedoTexture = Пятно(),
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _форточка.AddChild(_снег_в_форточку);
        _форточка.Visible = false;
        AddChild(_форточка);
    }

    /// <summary>Метёт ли в неё — каждый кадр (`ДомУзел.Буржуйка.cs`).</summary>
    public void Форточка_кадр()
    {
        if (_снег_в_форточку is { } снег && IsInstanceValid(снег))
        {
            bool несёт = Форточка_открыта is not null && Метёт >= ЗАДУВАЕТ_ОТ;
            if (снег.Emitting != несёт)
                снег.Emitting = несёт;
        }
    }

    /// <summary>Дым в комнате, пока труба не выведена: из огрызка — под потолок, и стелется там.</summary>
    private void Дым_в_комнате(Vector3 огрызок)
    {
        var меняется = new Gradient();
        меняется.SetColor(0, new Color(0.20f, 0.19f, 0.18f, 0f));
        меняется.SetColor(1, new Color(0.30f, 0.29f, 0.27f, 0f));
        меняется.AddPoint(0.12f, new Color(0.20f, 0.19f, 0.18f, 0.42f));
        меняется.AddPoint(0.7f, new Color(0.27f, 0.26f, 0.24f, 0.26f));
        var растёт = new Curve();
        растёт.AddPoint(new Vector2(0, 0.12f));
        растёт.AddPoint(new Vector2(0.25f, 0.45f));
        растёт.AddPoint(new Vector2(1, 1f));
        _дым_комнаты = new CpuParticles3D
        {
            Name = "дым_комнаты",
            Position = огрызок,
            Emitting = false,
            Amount = 46,
            Lifetime = 9.0,
            Preprocess = 8.0,
            Direction = Vector3.Up,
            Spread = 16f,
            InitialVelocityMin = 0.35f,
            InitialVelocityMax = 0.55f,
            // под потолком подъём гаснет, и дым расходится в стороны
            LinearAccelMin = -0.05f,
            LinearAccelMax = -0.03f,
            DampingMin = 0.08f,
            DampingMax = 0.14f,
            Gravity = new Vector3(0, -0.012f, 0),
            RadialAccelMin = 0.03f,
            RadialAccelMax = 0.10f,
            AngleMin = 0,
            AngleMax = 360,
            ScaleAmountMin = 0.8f,
            ScaleAmountMax = 1.5f,
            ScaleAmountCurve = растёт,
            ColorRamp = меняется,
            Mesh = new QuadMesh
            {
                Size = Vector2.One,
                Material = new StandardMaterial3D
                {
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                    VertexColorUseAsAlbedo = true,
                    AlbedoTexture = Пятно(),
                    // без света: огонь и лампа красили его в белое сияние
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_дым_комнаты);
    }

    /// <summary>Пробе: какая печь видна, где и дымит ли.</summary>
    public string Буржуйка_пробе()
    {
        string Видно(Node3D? м, params string[] что) => м is null || !м.Visible ? "—"
            : string.Join("+", что.Where(ч => м.FindChildren(ч + "*", "MeshInstance3D", true, false).Any(н => ((Node3D)н).Visible)));
        return $"старая: {Видно(_печь_старая, "Body", "Patch", "Stub", "Pipe", "Flue")}; своя: {Видно(_печь_своя, "Body", "Brick", "Pipe", "Flue")}; "
               + $"в кладовке: {(_печь_кладовки?.Visible == true ? "стоит" : "нет")}; дым: {(_дым_комнаты?.Emitting == true ? "идёт" : "нет")}; "
               + $"труба к окну: {(GetNodeOrNull<Node3D>("труба_печи")?.Visible == true ? "видна" : "нет")}";
    }
}
