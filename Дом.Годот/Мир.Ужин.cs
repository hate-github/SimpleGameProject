// Стол по ходу пролога (ночь 11.12): «разложить покупки» и «заварить доширак»
// показывали только шкалу и мысль, а на столе ничего не менялось. Теперь после
// «разложить» на разделочной доске — батон и банка тушёнки, на тарелке — пачка
// доширака; после «заварить» доширак открыт (крышка отогнута, лапша), над ним пар —
// с минуту, если заварили только что, — а на доске рядом с батоном бутерброд
// с колбасой. Резали бутерброд — батон начат: видно срез, а ломоть под колбасой
// тот же (26.12, F2 № 45; половина и ломоть — виды модели автора). С нового дня стол убран. Что на столе — по ходу сценария
// (`Сценарий.Стол_по_ходу`); вещи — на самой посуде, её детьми: разберут стол
// на дрова — упадут вместе с ней.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private string _стол_что = "пусто";
    private Node3D? _на_доске, _на_тарелке;
    private CpuParticles3D? _пар_доширака;

    /// <summary>Батон на доске — длина настоящего (30 см); модель магазина — 17 см (`ВИД_ТОВАРА`).</summary>
    public const float БАТОН_ДЛИНА = 0.30f, БАТОН_МОДЕЛЬ = 0.28f;

    /// <summary>Сколько осталось от батона, с которого срезали ломоть на бутерброд.</summary>
    public const float НАЧАТ = 0.8f;

    /// <summary>
    /// Вид батона автора (половина, ломоть), низом в нуле, вдоль X, в мере целого батона длиной
    /// <paramref name="целый"/>; <paramref name="доля"/> — какой длины этот кусок от целого.
    /// </summary>
    private static Node3D Хлеб(string вариант, float целый, float доля)
    {
        const string ФАЙЛ = "res://модели/еда/Loaf.fbx";
        var корень = new Node3D { Name = "хлеб" };
        if (МоделиАвтора.Меш(ФАЙЛ, "full fresh") is not { } весь || МоделиАвтора.Меш(ФАЙЛ, вариант) is not { } м)
            return корень;
        bool по_x = весь.рамка.Size.X >= весь.рамка.Size.Y;
        float к = целый / Mathf.Max(весь.рамка.Size.X, весь.рамка.Size.Y);
        float вдоль = целый * доля / (по_x ? м.рамка.Size.X : м.рамка.Size.Y);
        var ц = м.рамка.GetCenter();
        // модель — Z вверх: положить, растянуть вдоль батона до своей доли, повернуть длинной стороной по X
        var узел = new Node3D { Basis = new Basis(Vector3.Up, по_x ? 0f : Mathf.Pi / 2) * new Basis(Vector3.Right, -Mathf.Pi / 2) * Basis.FromScale(по_x ? new Vector3(вдоль, к, к) : new Vector3(к, вдоль, к)) };
        узел.AddChild(new MeshInstance3D { Mesh = м.меш, Position = new Vector3(-ц.X, -ц.Y, -м.рамка.Position.Z) });
        корень.AddChild(узел);
        return корень;
    }

    /// <summary>Пар над дошираком — столько секунд после того, как заварили.</summary>
    public const float ПАР_СЕКУНД = 70f;

    /// <summary>Что сейчас на столе: «покупки», «ужин», «съедено» или «пусто» — пробе.</summary>
    public string Стол_виден => _стол_что + (_пар_доширака is { } п && IsInstanceValid(п) && п.Emitting ? ", пар" : "");

    /// <summary>Середина того, что на столе (между доской и тарелкой), — пробе: встать и смотреть.</summary>
    public Vector3? На_столе_где
        => _на_доске is { } д && IsInstanceValid(д) && _на_тарелке is { } т && IsInstanceValid(т)
           ? (д.GlobalPosition + т.GlobalPosition) / 2 : null;

    /// <summary>Поставить на стол то, что на нём по ходу пролога (зовётся каждый кадр
    /// сценария; то же самое и вещи целы — сразу назад). Пар — только если ужин
    /// появился сейчас, из покупок: загрузились сразу к ужину — доширак давно остыл.</summary>
    public void Стол_по_ходу(string что)
    {
        bool целы = (_на_доске is null || IsInstanceValid(_на_доске)) && (_на_тарелке is null || IsInstanceValid(_на_тарелке));
        if (что == _стол_что && целы)
            return;
        bool свежий = _стол_что == "покупки" && что == "ужин" && целы;
        _стол_что = что;
        // прежние — из дерева сразу: иначе до конца кадра они ещё в рамке посуды,
        // и новые встали бы поверх батона, а не доски
        foreach (var старое in new[] { _на_доске, _на_тарелке })
            if (старое is { } с && IsInstanceValid(с))
            {
                с.GetParent()?.RemoveChild(с);
                с.QueueFree();
            }
        _на_доске = _на_тарелке = null;
        _пар_доширака = null;
        if (что == "пусто" || !_на_дрова.TryGetValue("стол", out var стол) || !стол.опора.Visible)
            return;
        Node3D? Посуда(string файл)
        {
            foreach (var (н, _) in стол.посуда)
                if (IsInstanceValid(н) && н.Name.ToString() == "мебель_" + файл)
                    return н;
            return null;
        }
        if (Посуда("cutting_board") is { } доска)
        {
            _на_доске = На_посуду(доска, "на_доске", 1f, out float длина, out float ширина);
            // съедено: на доске начатый батон, в тарелке — пустое корытце
            // батон — настоящей длины, вдоль доски у её края (замечание автора 11.12:
            // модель магазина в 17 см на доске была «скорее пирожок, чем хлеб»);
            // банка и бутерброд — рядом, по другую сторону ширины
            float д_батона = Mathf.Min(БАТОН_ДЛИНА, длина - 0.06f);
            var батон = что == "покупки" ? Модель_товара("батон") : Хлеб("half fresh", д_батона, НАЧАТ);
            if (что == "покупки")
                батон.Scale = Vector3.One * (д_батона / БАТОН_МОДЕЛЬ);
            else
                батон.RotationDegrees = new Vector3(0, 180, 0);          // срезом к стулу
            батон.Position = new Vector3(0, 0, -ширина * 0.2f);
            _на_доске.AddChild(батон);
            if (что == "ужин")
            {
                var б = Бутерброд();
                б.Position = new Vector3(длина * 0.2f, 0, ширина * 0.25f);
                б.RotationDegrees = new Vector3(0, 12, 0);
                _на_доске.AddChild(б);
            }
            else if (что == "покупки")
            {
                var банка = Модель_товара("свинина");
                банка.Position = new Vector3(длина * 0.24f, 0, ширина * 0.27f);
                _на_доске.AddChild(банка);
            }
        }
        if (Посуда("plate") is { } тарелка)
        {
            _на_тарелке = На_посуду(тарелка, "на_тарелке", 0.35f, out _, out _);     // в тарелке — ниже края
            _на_тарелке.AddChild(Доширак(что != "покупки", съеден: что == "съедено"));
            if (что == "ужин" && свежий)
            {
                _пар_доширака = Пар_доширака();
                _на_тарелке.AddChild(_пар_доширака);
                _пар_доширака.Position = new Vector3(0, 0.06f, 0);
                var пар = _пар_доширака;
                GetTree().CreateTimer(ПАР_СЕКУНД).Timeout += () =>
                {
                    if (IsInstanceValid(пар))
                        пар.Emitting = false;
                };
            }
        }
        На_свой_свет(_на_доске);
        На_свой_свет(_на_тарелке);
    }

    /// <summary>Узел поверх посуды: в середине, на доле <paramref name="высоты"/> её высоты
    /// (доска — по верху, тарелка — ниже края), длинной стороной — по X узла.</summary>
    private static Node3D На_посуду(Node3D посуда, string имя, float высоты, out float длина, out float ширина)
    {
        var р = Рамка_вещи(посуда, посуда.Transform.AffineInverse());     // в осях самой посуды
        bool вдоль_x = р.Size.X >= р.Size.Z;
        длина = Mathf.Max(р.Size.X, р.Size.Z);
        ширина = Mathf.Min(р.Size.X, р.Size.Z);
        var ц = р.GetCenter();
        var узел = new Node3D
        {
            Name = имя,
            Position = new Vector3(ц.X, р.Position.Y + р.Size.Y * высоты, ц.Z),
            RotationDegrees = new Vector3(0, вдоль_x ? 0 : 90, 0),
        };
        посуда.AddChild(узел);
        return узел;
    }

    /// <summary>Доширак: красное корытце; закрыт — жёлтая крышка, открыт — лапша
    /// вровень с краем и крышка, отогнутая назад.</summary>
    private static Node3D Доширак(bool открыт, bool съеден = false)
    {
        var д = new Node3D { Name = открыт ? "доширак_открыт" : "доширак" };
        var крышка = new StandardMaterial3D { AlbedoColor = new Color("#e8c23a"), Roughness = 0.5f };
        д.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.13f, 0.05f, 0.09f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#c62f2a"), Roughness = 0.6f },
            Position = new Vector3(0, 0.025f, 0),
        });
        if (!открыт)
        {
            // закрытая пачка — та же модель, что в магазине
            if (МоделиАвтора.Меш("res://модели/еда/ramen.fbx", "full fresh") is not null)
            {
                var пачка = Модель_товара("доширак");
                пачка.Name = "доширак";
                д.Free();
                return пачка;
            }
            д.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.132f, 0.005f, 0.092f) }, MaterialOverride = крышка, Position = new Vector3(0, 0.0525f, 0) });
            return д;
        }
        д.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.12f, 0.004f, 0.08f) },
            // съеден — на дне тёмный остаток бульона, лапши нет
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(съеден ? "#5a2417" : "#d9b46a"), Roughness = 0.3f },
            Position = new Vector3(0, съеден ? 0.0502f : 0.047f, 0),
        });
        var петля = new Node3D { Position = new Vector3(0, 0.052f, -0.045f), RotationDegrees = new Vector3(-110, 0, 0) };
        петля.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.132f, 0.003f, 0.092f) }, MaterialOverride = крышка, Position = new Vector3(0, 0, 0.046f) });
        д.AddChild(петля);
        return д;
    }

    private const float ЛОМОТЬ = 0.014f;      // толщина ломтя

    /// <summary>Бутерброд: ломоть хлеба и три кружка колбасы.</summary>
    private static Node3D Бутерброд()
    {
        var б = new Node3D { Name = "бутерброд" };
        // ломоть того же батона (вид модели автора «slice»), плашмя: срезом вверх, шириной по X
        var ломоть = Хлеб("slice fresh", БАТОН_ДЛИНА, ЛОМОТЬ / БАТОН_ДЛИНА);
        ломоть.Transform = new Transform3D(new Basis(new Vector3(0, 1, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 0)), new Vector3(0, ЛОМОТЬ / 2, -0.026f));
        б.AddChild(ломоть);
        var колбаса = new StandardMaterial3D { AlbedoColor = new Color("#b8655a"), Roughness = 0.6f };
        for (int i = 0; i < 3; i++)
            б.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.021f, BottomRadius = 0.021f, Height = 0.004f, RadialSegments = 12 },
                MaterialOverride = колбаса,
                Position = new Vector3(-0.034f + 0.034f * i, ЛОМОТЬ + 0.002f + 0.0012f * i, i % 2 == 0 ? 0.004f : -0.004f),
            });
        return б;
    }

    /// <summary>Пар над горячим: редкие светлые клубы, медленно вверх и вширь.</summary>
    private static CpuParticles3D Пар_доширака() => new()
    {
        Name = "пар_доширака",
        Amount = 16,
        Lifetime = 2.4,
        EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
        EmissionBoxExtents = new Vector3(0.045f, 0.004f, 0.03f),
        Direction = Vector3.Up,
        Spread = 14,
        InitialVelocityMin = 0.05f,
        InitialVelocityMax = 0.11f,
        Gravity = new Vector3(0, 0.025f, 0),
        ScaleAmountMin = 0.7f,
        ScaleAmountMax = 1.5f,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        Mesh = new QuadMesh
        {
            Size = new Vector2(0.07f, 0.07f),
            Material = new StandardMaterial3D
            {
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                AlbedoColor = new Color(1f, 1f, 1f, 0.16f),
                AlbedoTexture = Пятно(),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            },
        },
    };
}
