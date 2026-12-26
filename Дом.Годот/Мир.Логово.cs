// Логово психа — квартира Аркадия (кв.1) изнутри, сцена пролога по заметкам
// автора 08.12 (раскладка и числа — `Дом.Экран.Логово`). Отдельная комната
// далеко от дома, как бункер: с площадки за его дверь не заглянуть (чужая
// комната — чужая правда), сюда переносит только сцена — затемнением.
//
// Бетон вместо обоев, окно с решёткой «в два пальца» и листами железа,
// занавеска от потолка до пола; слева кресло, телевизор и стеллаж с книгами
// и кассетами; справа стеклянный сервант с ружьём, маленький генератор, кухня;
// за занавеской — ящики с подписями, бочка на пятьсот литров и доска с бумагами
// на красных нитках. Прожектор под потолком смотрит на занавеску — включается,
// когда её открыли.
//
// Старик в сцене — своя фигура (`_логово_псих`), не та, что ходит по подъезду:
// та остаётся жить своей жизнью у дома, а эта стоит здесь, пока идёт сцена.
// `Сосед_по_id` в логове отдаёт её — окно с его лицом, кивок и «смотреть»
// работают, как с любым соседом.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Где логово — далеко от двора и от бункера, ниже земли.</summary>
    private static readonly Vector3 ЛОГОВО = new(0, -60, 360);

    private Node3D? _логово;
    private Сосед3D? _логово_псих;
    private readonly List<MeshInstance3D> _занавес = new();
    private bool _занавес_открыт;
    private SpotLight3D? _прожектор;
    private Node3D? _ружьё_в_шкафу;
    private Node3D? _дверца_шкафа;
    private MeshInstance3D? _фото_комплекса;
    private readonly List<MeshInstance3D> _листы_доски = new();
    private float _занавес_край = Логово.ЗАНАВЕС_ДО;
    private float _занавес_рука;             // край от старика, м: плюс — тащит за собой
    private bool _занавес_ведёт, _дверцу_ведёт;
    private Node3D? _стул_логова;
    private int _логово_ход;                 // номер похода старика: старый срок не трогает новый путь

    /// <summary>Точка логова по полу (оси `Дом.Экран.Логово`).</summary>
    public static Vector3 Логово_точка(float x, float z, float y = 0f) => ЛОГОВО + new Vector3(x, y, z);

    /// <summary>В логове ли — внутри комнаты, с запасом в полметра.</summary>
    public bool ВЛогове(Vector3 где)
        => Math.Abs(где.X - ЛОГОВО.X) < Логово.Ш / 2 + 0.5f && Math.Abs(где.Z - ЛОГОВО.Z) < Логово.Г / 2 + 0.5f
           && где.Y > ЛОГОВО.Y - 1 && где.Y < ЛОГОВО.Y + Логово.В + 1;

    /// <summary>Старик в логове — фигура сцены, пока она идёт.</summary>
    public Сосед3D? Логово_псих => _логово_псих is { } п && GodotObject.IsInstanceValid(п) ? п : null;

    /// <summary>Стул, к которому привязан герой: середина сиденья по полу и само
    /// тело стула (его луч героя не видит).</summary>
    public Vector3 Логово_стул => Логово_точка(Логово.СТУЛ.x, Логово.СТУЛ.z, 0.1f);

    private void Логово_построить()
    {
        _логово = new Node3D { Name = "логово" };
        AddChild(_логово);
        var бетон = Триплан("res://модели/дом/дом_concrete.jpg", 1.4f);
        var пол = Триплан("res://модели/дом/отделка/floor_wood.jpg", 1.0f, 0.8f);
        var потолок = Триплан("res://модели/дом/дом_ceiling.jpg", 1.5f);
        var железо = Триплан("res://модели/мебель/stove_stove_iron.jpg", 0.6f, 0.6f);
        var дерево = Триплан("res://модели/мебель/closet_veneer.jpg", 0.8f, 0.7f);
        var шпон = Триплан("res://модели/мебель/table_veneer.jpg", 0.8f, 0.7f);
        var ткань = Триплан("res://модели/мебель/chair_upholstery.jpg", 0.5f);
        var штора = Триплан("res://модели/мебель/bed_blanket_wool.jpg", 0.7f);
        штора.AlbedoColor = new Color("#6d5a45");
        var рама = Триплан("res://модели/мебель/window_painted_wood.jpg", 0.6f);
        var пластик = Триплан("res://модели/мебель/pc_plastic_dark.jpg", 0.4f);
        var дерматин = Триплан("res://модели/мебель/door_leather.jpg", 0.6f);
        var пробка = Триплан("res://модели/дом/отделка/cork.jpg", 0.8f);
        float ш = Логово.Ш / 2, г = Логово.Г / 2, в = Логово.В;
        Vector3 О(float x, float y, float z) => ЛОГОВО + new Vector3(x, y, z);

        // пол, потолок, стены; в правой стене ничего, в левой — окно, во входной — дверь
        var п = Коробка(пол, new Vector3(Логово.Ш + 0.4f, 0.2f, Логово.Г + 0.4f), О(0, -0.1f, 0));
        п.Name = "пол_логова";
        Поверхность.Пометить(п, Поверхность.ДЕРЕВО);
        Коробка(потолок, new Vector3(Логово.Ш + 0.4f, 0.2f, Логово.Г + 0.4f), О(0, в + 0.1f, 0));
        Коробка(бетон, new Vector3(Логово.Ш, в, 0.2f), О(0, в / 2, -г - 0.1f));
        Коробка(бетон, new Vector3(0.2f, в, Логово.Г), О(ш + 0.1f, в / 2, 0));
        // левая стена с окном: четыре куска вокруг проёма
        float оз0 = Логово.ОКНО_Z - Логово.ОКНО_Ш / 2, оз1 = Логово.ОКНО_Z + Логово.ОКНО_Ш / 2;
        Коробка(бетон, new Vector3(0.2f, в, оз0 + г), О(-ш - 0.1f, в / 2, (-г + оз0) / 2));
        Коробка(бетон, new Vector3(0.2f, в, г - оз1), О(-ш - 0.1f, в / 2, (оз1 + г) / 2));
        Коробка(бетон, new Vector3(0.2f, Логово.ОКНО_НИЗ, Логово.ОКНО_Ш), О(-ш - 0.1f, Логово.ОКНО_НИЗ / 2, Логово.ОКНО_Z));
        Коробка(бетон, new Vector3(0.2f, в - Логово.ОКНО_ВЕРХ, Логово.ОКНО_Ш), О(-ш - 0.1f, (в + Логово.ОКНО_ВЕРХ) / 2, Логово.ОКНО_Z));
        // входная стена с дверью
        float д0 = Логово.ДВЕРЬ_X - Логово.ДВЕРЬ_Ш / 2, д1 = Логово.ДВЕРЬ_X + Логово.ДВЕРЬ_Ш / 2;
        Коробка(бетон, new Vector3(д0 + ш, в, 0.2f), О((-ш + д0) / 2, в / 2, г + 0.1f));
        Коробка(бетон, new Vector3(ш - д1, в, 0.2f), О((д1 + ш) / 2, в / 2, г + 0.1f));
        Коробка(бетон, new Vector3(Логово.ДВЕРЬ_Ш, в - Логово.ДВЕРЬ_В, 0.2f), О(Логово.ДВЕРЬ_X, (в + Логово.ДВЕРЬ_В) / 2, г + 0.1f));

        Логово_окно(рама, железо);
        Логово_дверь(дерматин, железо);
        Логово_слева(ткань, пластик, шпон);
        Логово_справа(дерево, железо, шпон);
        Логово_за_занавеской(пробка, железо);
        Логово_занавес(штора, железо);

        // стул посередине — тот, к которому привяжут
        if (Мебель_в_мир("chair", null, Логово_стул with { Y = ЛОГОВО.Y }, 180f, твёрдо: false) is not null)
            _стул_логова = _последняя_мебель;
        if (_стул_логова is not null)
        {
            // верёвки на ножках и на спинке — видно, если опустить глаза
            var верёвка = new StandardMaterial3D { AlbedoColor = new Color("#8a7350"), Roughness = 1f };
            foreach (var (x, y, z) in new[] { (-0.17f, 0.12f, -0.17f), (0.17f, 0.12f, -0.17f), (0f, 0.62f, 0.2f) })
                _стул_логова.AddChild(new MeshInstance3D
                {
                    Mesh = new TorusMesh { InnerRadius = x == 0 ? 0.2f : 0.035f, OuterRadius = x == 0 ? 0.225f : 0.055f },
                    MaterialOverride = верёвка,
                    Position = new Vector3(x, y, z),
                    Rotation = x == 0 ? new Vector3(Mathf.Pi / 2, 0, 0) : Vector3.Zero,
                });
        }

        // свет: лампочка под потолком — тускло; прожектор на занавеску — выключен
        _логово.AddChild(new OmniLight3D
        {
            Position = О(0.1f, в - 0.55f, 0.4f),
            LightColor = new Color("#e8c48a"),
            LightEnergy = 0.55f,
            OmniRange = 6.5f,
        });
        _логово.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.045f, Height = 0.09f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#fff1c8"), EmissionEnabled = true,
                                                         Emission = new Color("#ffe3a0"), EmissionEnergyMultiplier = 2f },
            Position = О(0.1f, в - 0.5f, 0.4f),
        });
        _логово.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.004f, BottomRadius = 0.004f, Height = 0.45f },
            MaterialOverride = пластик,
            Position = О(0.1f, в - 0.25f, 0.4f),
        });
        var где_прожектор = О(0.65f, в - 0.18f, 0.75f);
        Меш(железо, new Vector3(0.16f, 0.12f, 0.2f), где_прожектор).Reparent(_логово);
        // светит на всё, что показывают: от ящиков слева до старика у доски справа
        _прожектор = new SpotLight3D
        {
            Transform = new Transform3D(Basis.Identity, где_прожектор).LookingAt(О(-0.55f, 1.1f, -2.3f), Vector3.Up),
            LightColor = new Color("#fff3dc"),
            LightEnergy = 4.5f,
            SpotRange = 7.5f,
            SpotAngle = 48f,
            SpotAngleAttenuation = 0.6f,
            ShadowEnabled = true,
            Visible = false,
        };
        _логово.AddChild(_прожектор);
    }

    /// <summary>Окно в левой стене: рама, тёмное стекло, ночь за ним, листы
    /// железа по краям и решётка прутьями «в два пальца» с комнатной стороны.</summary>
    private void Логово_окно(StandardMaterial3D рама, StandardMaterial3D железо)
    {
        float x = -Логово.Ш / 2;
        float низ = Логово.ОКНО_НИЗ, верх = Логово.ОКНО_ВЕРХ, ш = Логово.ОКНО_Ш, з = Логово.ОКНО_Z;
        Vector3 О(float dx, float y, float z) => ЛОГОВО + new Vector3(x + dx, y, z);
        var ночь = new StandardMaterial3D
        {
            AlbedoColor = new Color("#1b2433"),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        Меш(ночь, new Vector3(0.02f, верх - низ, ш), О(-0.35f, (низ + верх) / 2, з)).Reparent(_логово);
        var стекло = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.55f, 0.65f, 0.75f, 0.22f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = 0.05f,
        };
        Меш(стекло, new Vector3(0.01f, верх - низ, ш), О(-0.12f, (низ + верх) / 2, з)).Reparent(_логово);
        // рама: четыре бруса и средник
        foreach (var (размер, где) in new[]
                 {
                     (new Vector3(0.08f, 0.07f, ш), О(-0.1f, низ + 0.035f, з)),
                     (new Vector3(0.08f, 0.07f, ш), О(-0.1f, верх - 0.035f, з)),
                     (new Vector3(0.08f, верх - низ, 0.07f), О(-0.1f, (низ + верх) / 2, з - ш / 2 + 0.035f)),
                     (new Vector3(0.08f, верх - низ, 0.07f), О(-0.1f, (низ + верх) / 2, з + ш / 2 - 0.035f)),
                     (new Vector3(0.08f, верх - низ, 0.05f), О(-0.1f, (низ + верх) / 2, з)),
                 })
            Меш(рама, размер, где).Reparent(_логово);
        // железо внахлёст по краям проёма — «окна укреплены»
        Меш(железо, new Vector3(0.012f, верх - низ + 0.3f, 0.2f), О(0.02f, (низ + верх) / 2, з - ш / 2 - 0.05f)).Reparent(_логово);
        Меш(железо, new Vector3(0.012f, верх - низ + 0.3f, 0.2f), О(0.02f, (низ + верх) / 2, з + ш / 2 + 0.05f)).Reparent(_логово);
        Меш(железо, new Vector3(0.012f, 0.18f, ш + 0.5f), О(0.02f, верх + 0.06f, з)).Reparent(_логово);
        Меш(железо, new Vector3(0.012f, 0.18f, ш + 0.5f), О(0.02f, низ - 0.06f, з)).Reparent(_логово);
        // решётка: прутья в четыре сантиметра через 11 см, две поперечины
        var прут = new CylinderMesh { TopRadius = Логово.ПРУТ / 2, BottomRadius = Логово.ПРУТ / 2, Height = верх - низ + 0.1f };
        for (float zz = з - ш / 2 + 0.06f; zz <= з + ш / 2 - 0.05f; zz += 0.11f)
            _логово!.AddChild(new MeshInstance3D { Mesh = прут, MaterialOverride = железо, Position = О(0.1f, (низ + верх) / 2, zz) });
        foreach (float y in new[] { низ + 0.35f, верх - 0.35f })
            Меш(железо, new Vector3(0.03f, Логово.ПРУТ, ш + 0.1f), О(0.1f, y, з)).Reparent(_логово);
    }

    /// <summary>Входная дверь изнутри: дерматин, три замка, засов и цепочка.</summary>
    private void Логово_дверь(StandardMaterial3D дерматин, StandardMaterial3D железо)
    {
        float г = Логово.Г / 2;
        Vector3 О(float x, float y, float z) => ЛОГОВО + new Vector3(x, y, z);
        Коробка(дерматин, new Vector3(Логово.ДВЕРЬ_Ш - 0.04f, Логово.ДВЕРЬ_В - 0.03f, 0.06f),
                О(Логово.ДВЕРЬ_X, Логово.ДВЕРЬ_В / 2, г - 0.03f)).Reparent(_логово);
        float край = Логово.ДВЕРЬ_X + Логово.ДВЕРЬ_Ш / 2 - 0.12f;
        foreach (float y in new[] { 0.8f, 1.05f, 1.35f })
            Меш(железо, new Vector3(0.09f, 0.12f, 0.04f), О(край, y, г - 0.08f)).Reparent(_логово);
        Меш(железо, new Vector3(0.45f, 0.04f, 0.04f), О(Логово.ДВЕРЬ_X + 0.15f, 1.65f, г - 0.08f)).Reparent(_логово);
        for (int i = 0; i < 5; i++)
            _логово!.AddChild(new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = 0.008f, OuterRadius = 0.016f },
                MaterialOverride = железо,
                Position = О(край - 0.04f - i * 0.03f, 1.5f - Mathf.Sin(i * 0.6f) * 0.05f, г - 0.09f),
                Rotation = new Vector3(0, 0, i % 2 == 0 ? 0 : Mathf.Pi / 2),
            });
    }

    /// <summary>Слева: кресло лицом к телевизору, телевизор на тумбе, за ним
    /// стеллаж — книги и кассеты, много кассет.</summary>
    private void Логово_слева(StandardMaterial3D ткань, StandardMaterial3D пластик, StandardMaterial3D шпон)
    {
        Vector3 О(float x, float y, float z) => ЛОГОВО + new Vector3(x, y, z);
        var к = Логово.Найти("кресло");
        Коробка(ткань, new Vector3(0.7f, 0.42f, 0.7f), О(к.x, 0.21f, к.z)).Reparent(_логово);
        Меш(ткань, new Vector3(0.18f, 0.6f, 0.78f), О(к.x + 0.33f, 0.72f, к.z)).Reparent(_логово);          // спинка — от телевизора
        Меш(ткань, new Vector3(0.72f, 0.22f, 0.14f), О(к.x + 0.02f, 0.52f, к.z - 0.36f)).Reparent(_логово);  // подлокотники
        Меш(ткань, new Vector3(0.72f, 0.22f, 0.14f), О(к.x + 0.02f, 0.52f, к.z + 0.36f)).Reparent(_логово);
        var т = Логово.Найти("телевизор");
        Коробка(шпон, new Vector3(т.x1 - т.x0, 0.55f, т.z1 - т.z0), О(т.x, 0.275f, т.z)).Reparent(_логово);
        Меш(пластик, new Vector3(0.42f, 0.48f, 0.56f), О(т.x, 0.79f, т.z)).Reparent(_логово);
        var экран = new StandardMaterial3D { AlbedoColor = new Color("#1c2420"), Roughness = 0.15f, Metallic = 0.2f };
        Меш(экран, new Vector3(0.01f, 0.36f, 0.46f), О(т.x1 - 0.02f, 0.8f, т.z)).Reparent(_логово);
        // стеллаж: пять полок, книги на двух, кассеты на трёх
        var с = Логово.Найти("стеллаж");
        float глубина = с.x1 - с.x0, длина = с.z1 - с.z0;
        Меш(шпон, new Vector3(глубина, с.верх, 0.03f), О(с.x, с.верх / 2, с.z0)).Reparent(_логово);
        Меш(шпон, new Vector3(глубина, с.верх, 0.03f), О(с.x, с.верх / 2, с.z1)).Reparent(_логово);
        var полки = new[] { 0.05f, 0.45f, 0.85f, 1.25f, 1.65f };
        foreach (float y in полки)
            Меш(шпон, new Vector3(глубина, 0.025f, длина), О(с.x, y, с.z)).Reparent(_логово);
        var книги = new[] { "#6b2f2a", "#2f4a63", "#4a5a2c", "#7a6a3a", "#3a3a3a", "#5b3b5e", "#8a5a2a" };
        var кассеты = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = new BoxMesh { Size = new Vector3(0.07f, 0.105f, 0.017f) },
        };
        var места = new List<(Transform3D, Color)>();
        for (int п = 0; п < полки.Length - 1; п++)
        {
            float z = с.z0 + 0.04f;
            int i = 0;
            while (z < с.z1 - 0.05f)
            {
                int хэш = (п * 131 + i * 17) & 0x7fffffff;
                if (п is 1 or 3)
                {
                    float толщина = 0.025f + (хэш % 5) * 0.008f, высота = 0.2f + (хэш % 7) * 0.02f;
                    var книга = new StandardMaterial3D { AlbedoColor = new Color(книги[хэш % книги.Length]), Roughness = 0.9f };
                    Меш(книга, new Vector3(0.18f, высота, толщина), О(с.x - 0.02f, полки[п] + 0.012f + высота / 2, z + толщина / 2)).Reparent(_логово);
                    z += толщина + 0.003f;
                }
                else
                {
                    // кассеты корешком в комнату, стоймя
                    var м = new Transform3D(Basis.Identity, О(с.x - 0.03f, полки[п] + 0.065f, z + 0.009f) - ЛОГОВО);
                    места.Add((м, (хэш % 3) switch { 0 => new Color("#202020"), 1 => new Color("#e6e0d0"), _ => new Color("#3a4a6a") }));
                    z += 0.019f;
                }
                i++;
            }
        }
        кассеты.InstanceCount = места.Count;
        for (int i = 0; i < места.Count; i++)
        {
            кассеты.SetInstanceTransform(i, места[i].Item1);
            кассеты.SetInstanceColor(i, места[i].Item2);
        }
        _логово!.AddChild(new MultiMeshInstance3D
        {
            Multimesh = кассеты,
            Position = ЛОГОВО,
            MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.6f },
        });
    }

    /// <summary>Справа: стеклянный сервант с ружьём в углу, генератор рядом,
    /// кухня вдоль стены — тумба, плита, столик с табуретом.</summary>
    private void Логово_справа(StandardMaterial3D дерево, StandardMaterial3D железо, StandardMaterial3D шпон)
    {
        Vector3 О(float x, float y, float z) => ЛОГОВО + new Vector3(x, y, z);
        var ш = Логово.Найти("шкаф");
        float гл = ш.x1 - ш.x0, дл = ш.z1 - ш.z0;
        // корпус: задник, бока, верх, низ, полка; лицо — к −X, в комнату
        Коробка(дерево, new Vector3(0.03f, ш.верх, дл), О(ш.x1 - 0.015f, ш.верх / 2, ш.z)).Reparent(_логово);
        Коробка(дерево, new Vector3(гл, ш.верх, 0.03f), О(ш.x, ш.верх / 2, ш.z0 + 0.015f)).Reparent(_логово);
        Коробка(дерево, new Vector3(гл, ш.верх, 0.03f), О(ш.x, ш.верх / 2, ш.z1 - 0.015f)).Reparent(_логово);
        Коробка(дерево, new Vector3(гл, 0.04f, дл), О(ш.x, ш.верх - 0.02f, ш.z)).Reparent(_логово);
        Коробка(дерево, new Vector3(гл, 0.12f, дл), О(ш.x, 0.06f, ш.z)).Reparent(_логово);
        Меш(дерево, new Vector3(гл - 0.04f, 0.02f, дл - 0.06f), О(ш.x, 1.45f, ш.z)).Reparent(_логово);
        // ружьё стоймя: ствол вверх (модель — стволом в −Z, хват в нуле)
        if (ResourceLoader.Exists("res://модели/в_руках/код/Rifle.glb")
            && GD.Load<PackedScene>("res://модели/в_руках/код/Rifle.glb")?.Instantiate() is Node3D ружьё)
        {
            ружьё.Position = О(ш.x, 0.62f, ш.z);
            ружьё.RotationDegrees = new Vector3(90, 0, 0);   // профилем в комнату
            _логово!.AddChild(ружьё);
            _ружьё_в_шкафу = ружьё;
        }
        // стеклянная дверца на петле у ближнего к комнате края (z0)
        var петля = new Node3D { Position = О(ш.x0 - 0.01f, 0, ш.z0 + 0.02f) };
        _логово!.AddChild(петля);
        var стекло = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.75f, 0.85f, 0.9f, 0.18f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = 0.04f,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        петля.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.01f, ш.верх - 0.2f, дл - 0.06f) },
                                             MaterialOverride = стекло,
                                             Position = new Vector3(0, ш.верх / 2 + 0.04f, (дл - 0.06f) / 2) });
        петля.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.025f, ш.верх - 0.2f, 0.03f) },
                                             MaterialOverride = дерево,
                                             Position = new Vector3(0, ш.верх / 2 + 0.04f, дл - 0.075f) });
        _дверца_шкафа = петля;
        // генератор — модель мебели, рядом со шкафом
        var ген = Логово.Найти("генератор");
        if (Мебель_в_мир("generator", null, О(ген.x, 0, ген.z), -90f, вписать: new Vector3(0.6f, 0.48f, 0.5f)) is not null)
            _последняя_мебель!.Reparent(_логово);
        // кухня: мойка (модель, как дома), тумба и плита у стены, столик с табуретом
        var кух = Логово.Найти("кухня");
        const float МОЙКА = 0.54f;
        var мойка = new Node3D { Position = О(кух.x1 - 0.23f, 0, кух.z0 + МОЙКА / 2), RotationDegrees = new Vector3(0, -90f, 0) };
        _логово.AddChild(мойка);
        bool есть = Сантехника(мойка, "KitchenSink") && Сантехника(мойка, "SinkBack");
        if (есть)
            Твёрдо(мойка, new Vector3(0.5f, 0.86f, 0.46f), new Vector3(0, 0.43f, 0));
        float тумба_от = есть ? МОЙКА : 0f;
        Коробка(шпон, new Vector3(кух.x1 - кух.x0, 0.86f, 1.2f - тумба_от), О(кух.x, 0.43f, кух.z0 + (1.2f + тумба_от) / 2)).Reparent(_логово);
        if (!есть)
            Меш(железо, new Vector3(0.4f, 0.02f, 0.45f), О(кух.x, 0.87f, кух.z0 + 0.45f)).Reparent(_логово);
        _логово.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.09f, Height = 0.2f },
            MaterialOverride = железо,
            Position = О(кух.x, 0.97f, кух.z0 + 1.0f),
        });
        if (Мебель_в_мир("GasStove", null, О(кух.x + 0.02f, 0, кух.z1 - 0.45f), -90f, папка: "res://модели/кухня/") is not null)
            _последняя_мебель!.Reparent(_логово);
        var ст = Логово.Найти("столик");
        if (Мебель_в_мир("table", null, О(ст.x, 0, ст.z), 0f, вписать: new Vector3(0.6f, 0.75f, 0.6f)) is not null)
            _последняя_мебель!.Reparent(_логово);
        if (Мебель_в_мир("stool", null, О(ст.x - 0.45f, 0, ст.z + 0.05f), 90f) is not null)
            _последняя_мебель!.Reparent(_логово);
    }

    /// <summary>За занавеской: ящики стопками с подписями (со стула не разобрать),
    /// бочка на пятьсот литров, доска во всю стену — бумаги, фото, красные нитки.</summary>
    private void Логово_за_занавеской(StandardMaterial3D пробка, StandardMaterial3D железо)
    {
        Vector3 О(float x, float y, float z) => ЛОГОВО + new Vector3(x, y, z);
        var я = Логово.Найти("ящики");
        int n = 0;
        // пятнадцать: три стопки по пять, до потолка (автор, 26.12, № 66)
        var ящик = new Vector3(0.52f, Логово.ЯЩИК_В - 0.01f, я.z1 - я.z0 - 0.05f);
        for (int столб = 0; столб < Логово.ЯЩИКОВ_В_РЯД; столб++)
            for (int ярус = 0; ярус < Логово.ЯЩИКОВ_ВВЕРХ; ярус++)
            {
                float x = я.x0 + 0.28f + столб * 0.55f, z = я.z, y = ярус * Логово.ЯЩИК_В;
                float поворот = ((n * 37) % 9 - 4) * 0.5f;
                if (Мебель_в_мир("Crate", null, О(x, y, z), поворот, вписать: ящик, папка: БУНКЕР_МОДЕЛИ) is not null)
                    _последняя_мебель!.Reparent(_логово);
                else
                    Коробка(железо, ящик, О(x, y + ящик.Y / 2, z)).Reparent(_логово);
                // подпись на торце к комнате — маркером
                _логово!.AddChild(new Label3D
                {
                    Text = Логово.ЯЩИКИ_ПОДПИСИ[n],
                    Font = Стиль.Почерк(жирно: true),
                    FontSize = 34,
                    PixelSize = 0.0016f,
                    Modulate = new Color("#1a1a1a"),
                    OutlineSize = 0,
                    Position = О(x, y + ящик.Y * 0.63f, z + ящик.Z / 2 + 0.005f),
                    RotationDegrees = new Vector3(0, поворот, 0),
                });
                n++;
            }
        // бочка: модель мебели, растянутая до пятисот с лишним литров
        if (Мебель_в_мир("barrel", null, О(Логово.БОЧКА.x, 0, Логово.БОЧКА.z), 15f,
                         вписать: new Vector3(Логово.БОЧКА_R * 2, Логово.БОЧКА_В, Логово.БОЧКА_R * 2)) is not null)
            _последняя_мебель!.Reparent(_логово);
        // доска на задней стене
        float x0 = Логово.ДОСКА_X0, x1 = Логово.ДОСКА_X1, н = Логово.ДОСКА_НИЗ, в = Логово.ДОСКА_ВЕРХ;
        float стена = -Логово.Г / 2;
        Меш(пробка, new Vector3(x1 - x0, в - н, 0.03f), О((x0 + x1) / 2, (н + в) / 2, стена + 0.015f)).Reparent(_логово);
        var рейка = Триплан("res://модели/мебель/table_veneer.jpg", 0.6f);
        foreach (var (размер, где) in new[]
                 {
                     (new Vector3(x1 - x0 + 0.08f, 0.04f, 0.04f), О((x0 + x1) / 2, н - 0.02f, стена + 0.02f)),
                     (new Vector3(x1 - x0 + 0.08f, 0.04f, 0.04f), О((x0 + x1) / 2, в + 0.02f, стена + 0.02f)),
                     (new Vector3(0.04f, в - н, 0.04f), О(x0 - 0.02f, (н + в) / 2, стена + 0.02f)),
                     (new Vector3(0.04f, в - н, 0.04f), О(x1 + 0.02f, (н + в) / 2, стена + 0.02f)),
                 })
            Меш(рейка, размер, где).Reparent(_логово);
        // фотография комплекса — та, в которую он тычет; от неё и расходятся нитки
        var снимок = Логово.ФОТО;
        _фото_комплекса = Меш(new StandardMaterial3D { AlbedoTexture = Снимок_комплекса(), Roughness = 0.8f },
                              new Vector3(снимок.ш, снимок.в, 0.004f), О(снимок.x, снимок.y, стена + 0.036f));
        _фото_комплекса.Mesh = new QuadMesh { Size = new Vector2(снимок.ш, снимок.в) };
        _фото_комплекса.RotationDegrees = new Vector3(0, 0, -2.5f);
        _фото_комплекса.Reparent(_логово);
        _листы_доски.Add(_фото_комплекса);
        // бумаги — сеткой со сбоем, по хэшу (без броска): листы, вырезки, фото
        var бумаги = new List<Vector3> { О(снимок.x, снимок.y + снимок.в / 2 - 0.02f, стена + 0.042f) };
        var листы = new[] { new Color("#e9e4d6"), new Color("#ddd3b4"), new Color("#c9c2b0"), new Color("#f1efe8") };
        for (int i = 0; i < 26; i++)
        {
            int х = (i * 2654435761u % 1000) is var хх ? (int)хх : 0;
            float px = x0 + 0.15f + (i % 7) * ((x1 - x0 - 0.3f) / 6) + ((х % 13) - 6) * 0.008f;
            float py = н + 0.2f + (i / 7) * 0.36f + ((х % 11) - 5) * 0.01f;
            if (py > в - 0.15f || Math.Abs(px - снимок.x) < снимок.ш / 2 + 0.08f && Math.Abs(py - снимок.y) < снимок.в / 2 + 0.09f)
                continue;
            bool фото = i % 5 == 3;
            var цвет = фото ? new Color("#2b2b2b") : листы[х % листы.Length];
            var размер = фото ? new Vector3(0.12f, 0.09f, 0.004f) : new Vector3(0.16f + (х % 3) * 0.03f, 0.21f, 0.004f);
            var лист = Меш(new StandardMaterial3D { AlbedoColor = цвет, Roughness = 0.95f }, размер, О(px, py, стена + 0.034f + (i % 3) * 0.001f));
            лист.RotationDegrees = new Vector3(0, 0, ((х % 15) - 7) * 1.1f);
            лист.Reparent(_логово);
            _листы_доски.Add(лист);
            бумаги.Add(О(px, py + размер.Y / 2 - 0.02f, стена + 0.04f));
        }
        // кнопки и нитки — между листами, по правилу «через два, и каждый пятый с первым»
        var красная = new StandardMaterial3D { AlbedoColor = new Color("#b3201c"), Roughness = 0.7f };
        foreach (var т in бумаги)
            _логово!.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.008f, Height = 0.016f },
                                                   MaterialOverride = красная, Position = т });
        for (int i = 0; i + 2 < бумаги.Count; i += 2)
            Нитка(бумаги[i], бумаги[i + 2], красная);
        for (int i = 5; i < бумаги.Count; i += 5)
            Нитка(бумаги[0], бумаги[i], красная);
        for (int i = 1; i + 9 < бумаги.Count; i += 4)
            Нитка(бумаги[i], бумаги[i + 9], красная);
    }

    /// <summary>Снимок «комплекса» — кодом: чёрно-белый, с белым полем; корпуса
    /// с рядами окон, труба и забор. Без имён и надписей.</summary>
    private static ImageTexture Снимок_комплекса()
    {
        const int Ш = 144, В = 104, П = 6;
        var к = Image.CreateEmpty(Ш, В, true, Image.Format.Rgb8);
        к.Fill(new Color("#ece6d6"));
        void Пятно(int x, int y, int ш, int в, float серый) => к.FillRect(new Rect2I(x, y, ш, в), new Color(серый, серый * 0.98f, серый * 0.93f));
        for (int y = П; y < 70; y++)
            Пятно(П, y, Ш - 2 * П, 1, 0.52f + 0.16f * (y - П) / 64f);            // небо
        Пятно(П, 70, Ш - 2 * П, В - П - 70, 0.36f);                             // двор
        Пятно(П, 62, 40, 9, 0.30f);                                             // лес за забором
        void Корпус(int x, int верх, int ш, float серый, int шаг)
        {
            Пятно(x, верх, ш, 76 - верх, серый);
            Пятно(x, верх, ш, 2, серый * 0.6f);
            for (int oy = верх + 6; oy < 70; oy += 8)
                for (int ox = x + 4; ox < x + ш - 4; ox += шаг)
                    Пятно(ox, oy, шаг - 3, 4, 0.12f);
        }
        Корпус(18, 44, 40, 0.70f, 7);
        Корпус(56, 26, 34, 0.80f, 6);
        Корпус(88, 50, 44, 0.62f, 8);
        Пятно(108, 12, 6, 40, 0.24f);                                           // труба и дым
        for (int i = 0; i < 9; i++)
            Пятно(112 + i * 2, 11 - i / 2, 8, 3 + i / 3, 0.72f);
        for (int x = П; x < Ш - П; x += 6)
            Пятно(x, 78, 1, 9, 0.14f);                                          // забор
        Пятно(П, 80, Ш - 2 * П, 1, 0.14f);
        Пятно(П, 85, Ш - 2 * П, 1, 0.14f);
        Пятно(0, 0, Ш, П, 0.90f);                                           // поле снимка — поверх дыма
        Пятно(Ш - П, 0, П, В, 0.90f);
        к.GenerateMipmaps();
        return ImageTexture.CreateFromImage(к);
    }

    /// <summary>Красная нитка от кнопки до кнопки.</summary>
    private void Нитка(Vector3 от, Vector3 до, StandardMaterial3D материал)
    {
        var к = до - от;
        float длина = к.Length();
        if (длина < 0.05f)
            return;
        var середина = (от + до) / 2 + new Vector3(0, 0, 0.002f);
        var н = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(длина, 0.003f, 0.003f) },
            MaterialOverride = материал,
            Position = середина,
            Rotation = new Vector3(0, 0, Mathf.Atan2(к.Y, к.X)),
        };
        _логово!.AddChild(н);
    }

    /// <summary>Занавеска складками от потолка до пола и карниз над ней.</summary>
    private void Логово_занавес(StandardMaterial3D штора, StandardMaterial3D железо)
    {
        float от = Логово.ЗАНАВЕС_ОТ, до = Логово.ЗАНАВЕС_ДО, z = Логово.ЗАНАВЕС_Z;
        Меш(железо, new Vector3(до - от + 0.1f, 0.03f, 0.03f), ЛОГОВО + new Vector3((от + до) / 2, Логово.В - 0.06f, z)).Reparent(_логово);
        int складок = (int)Mathf.Ceil((до - от) / 0.24f);
        float шаг = (до - от) / складок;
        for (int i = 0; i < складок; i++)
        {
            float x = от + шаг * (i + 0.5f);
            var с = Меш(штора, new Vector3(шаг + 0.02f, Логово.В - 0.1f, 0.03f),
                        ЛОГОВО + new Vector3(x, (Логово.В - 0.1f) / 2 + 0.02f, z + (i % 2 == 0 ? 0.025f : -0.025f)));
            с.RotationDegrees = new Vector3(0, i % 2 == 0 ? 12f : -12f, 0);
            с.Reparent(_логово);
            _занавес.Add(с);
        }
    }

    /// <summary>Сцена с начала: занавеска задёрнута, прожектор выключен, ружьё
    /// в шкафу за закрытой дверцей, стул стоит; старика здесь нет.</summary>
    public void Логово_сначала()
    {
        _логово_ход++;
        if (Логово_псих is { } п)
            п.QueueFree();
        _логово_псих = null;
        _занавес_открыт = _занавес_ведёт = _дверцу_ведёт = false;
        Занавес_край(Логово.ЗАНАВЕС_ДО);
        if (_прожектор is not null)
            _прожектор.Visible = false;
        if (_ружьё_в_шкафу is not null)
            _ружьё_в_шкафу.Visible = true;
        if (_дверца_шкафа is not null)
            _дверца_шкафа.Rotation = Vector3.Zero;
        Логово_стул_наклон(0f);
    }

    /// <summary>
    /// Старик встаёт в логове: «у_двери» — у входной двери лицом к герою (запирает
    /// за ним), «сзади» и прочие места `Логово.ПОКАЗАТЬ` — там же, лицом
    /// к <paramref name="герой"/>. Фигура — своя, сцены (`Логово_псих`).
    /// </summary>
    public void Логово_встать(string id, string имя, string где, Vector3 герой)
    {
        if (Логово_псих is not { } ф)
        {
            ф = Сосед3D.Собрать(id, имя, Пальто(id), new Color("#8a6f56"));
            ф.Без_шапки();                    // у себя дома — без шапки
            _логово!.AddChild(ф);
            _логово_псих = ф;
            ф.Держать(Руки.ПУСТЫ, new Движение(Анимация.Idle));
        }
        _логово_ход++;
        (float x, float z) место = где == "у_двери" ? Логово.ПСИХ_У_ДВЕРИ
                     : Логово.ПОКАЗАТЬ.TryGetValue(где, out var м) ? (м.x, м.z)
                     : (Логово.ПОКАЗАТЬ["сзади"].x, Логово.ПОКАЗАТЬ["сзади"].z);
        var (x, z) = место;
        var точка = Логово_точка(x, z);
        ф.Position = точка;
        ф.Встать(точка, Лицом_к(точка, герой), $"сосед_{id}", твёрдый: false);
    }

    private static float Лицом_к(Vector3 откуда, Vector3 куда)
        => Mathf.RadToDeg(Mathf.Atan2(-(куда.X - откуда.X), -(куда.Z - откуда.Z)));

    /// <summary>Правый край занавески — на <paramref name="край"/> (`Логово.Складка`).</summary>
    private void Занавес_край(float край)
    {
        _занавес_край = край;
        for (int i = 0; i < _занавес.Count; i++)
        {
            if (!GodotObject.IsInstanceValid(_занавес[i]))
                continue;
            var (x, сжата) = Логово.Складка(i, _занавес.Count, край);
            _занавес[i].Position = _занавес[i].Position with { X = ЛОГОВО.X + x };
            _занавес[i].Scale = new Vector3(сжата, 1f, 1f);
        }
    }

    /// <summary>Кадр логова: занавеска идёт за рукой старика, рука — за ручкой дверцы.</summary>
    public void Логово_кадр(double delta)
    {
        if (Логово_псих is not { } ф)
            return;
        if (_занавес_ведёт)
        {
            const float СОБРАНА = Логово.ЗАНАВЕС_ОТ + Логово.ЗАНАВЕС_СОБРАН;
            // дошёл — дожимает складки к стене вытянутой рукой
            if (!ф.идёт && ф.GlobalPosition.X - ЛОГОВО.X < 0f)
                _занавес_рука = Mathf.MoveToward(_занавес_рука, -0.4f, 0.8f * (float)delta);
            float край = Mathf.Clamp(ф.GlobalPosition.X - ЛОГОВО.X + _занавес_рука, СОБРАНА, _занавес_край);
            Занавес_край(Mathf.MoveToward(_занавес_край, край, 3f * (float)delta));
            ф.Держит = Логово_точка(_занавес_край - 0.03f, Логово.ЗАНАВЕС_Z + 0.05f, 1.28f);
        }
        else if (_дверцу_ведёт && _дверца_шкафа is not null)
        {
            var (x, z) = Логово.Ручка(-Mathf.RadToDeg(_дверца_шкафа.Rotation.Y));
            ф.Держит = Логово_точка(x, z, 1.15f);
        }
    }

    /// <summary>Через <paramref name="секунд"/>, если старик ещё в том же походе.</summary>
    private void Логово_через(double секунд, int ход, Сосед3D ф, System.Action дело)
        => GetTree().CreateTimer(секунд).Timeout += () =>
        {
            if (ход == _логово_ход && GodotObject.IsInstanceValid(ф))
                дело();
        };

    /// <summary>Старик идёт по точкам; дошёл — <paramref name="пришёл"/>. Шёл дольше срока
    /// (что-то на пути) — встаёт на место сам: сцена не должна встать.</summary>
    private void Логово_дойти(Сосед3D ф, int ход, Vector3[] точки, System.Action пришёл)
    {
        bool готово = false;
        float путь = 0f;
        for (int i = 1; i < точки.Length; i++)
            путь += точки[i - 1].DistanceTo(точки[i]);
        void Пришёл()
        {
            if (готово || ход != _логово_ход || !GodotObject.IsInstanceValid(ф))
                return;
            готово = true;
            пришёл();
        }
        if (путь < 0.15f)
        {
            Пришёл();
            return;
        }
        ф.Идти(точки, бегом: false, Пришёл);
        Логово_через(путь / 0.7f + 3.0, ход, ф, () =>
        {
            if (!готово)
                GD.Print($"[логово] {ф.id} не дошёл за срок — встал сам");
            Пришёл();
        });
    }

    /// <summary>
    /// Старик идёт к месту <paramref name="что"/> (`Логово.ПОКАЗАТЬ`), там
    /// делает своё — уводит занавеску к стене и включает прожектор, открывает
    /// дверцу шкафа и берёт ружьё — и поворачивается к герою; тогда
    /// <paramref name="дошёл"/>.
    /// </summary>
    public void Логово_показать(string что, Vector3 герой, System.Action дошёл, Vector3? место = null)
    {
        if (Логово_псих is not { } ф || !Логово.ПОКАЗАТЬ.TryGetValue(что, out var м))
        {
            дошёл();
            return;
        }
        int ход = ++_логово_ход;
        _занавес_ведёт = _дверцу_ведёт = false;
        ф.Держит = null;
        var куда = место is { } своё ? своё with { Y = ЛОГОВО.Y } : Логово_точка(м.x, м.z);
        var откуда = ф.GlobalPosition with { Y = куда.Y };
        void Встал(Vector3 где, float лицом) => ф.Встать(где, лицом, $"сосед_{ф.id}", твёрдый: false);
        void К_герою(Vector3 где)
        {
            Встал(где, Лицом_к(где, герой));
            дошёл();
        }
        // мимо занавески — через проход у её края (`Логово.Путь`)
        var точки = Логово.Путь((откуда.X - ЛОГОВО.X, откуда.Z - ЛОГОВО.Z), (куда.X - ЛОГОВО.X, куда.Z - ЛОГОВО.Z), _занавес_открыт)
                          .Select(т => Логово_точка(т.x, т.z)).ToArray();
        Логово_дойти(ф, ход, точки, () =>
        {
            // у вещи — лицом к ней, сделать своё; потом — к герою
            Встал(куда, м.на is { } в ? Лицом_к(куда, Логово_точка(в.x, в.z)) : Лицом_к(куда, герой));
            var конец = место is null ? Логово_точка(м.конец.x, м.конец.z) : куда;
            switch (что)
            {
                case "занавес" when !_занавес_открыт:
                    Занавеску_убрать(ф, ход, куда, конец, () => К_герою(конец));
                    break;
                case "шкаф":
                    Ружьё_взять(ф, ход, куда, конец, () => К_герою(конец));
                    break;
                default:                  // встал у вещи, глянул — повернулся
                    Логово_через(м.на is null ? 0.1 : 0.6, ход, ф, () => К_герою(конец));
                    break;
            }
        });
    }

    /// <summary>Берёт занавеску за край и уходит с ней к левой стене (автор, № 68: прежде
    /// она собиралась у прохода и заслоняла его); дошёл — щёлкает прожектором.</summary>
    private void Занавеску_убрать(Сосед3D ф, int ход, Vector3 от, Vector3 до, System.Action дальше)
    {
        _занавес_рука = _занавес_край - (от.X - ЛОГОВО.X);
        _занавес_ведёт = true;
        Логово_через(0.55, ход, ф, () =>
        {
            _занавес_открыт = true;
            Звуки.Сыграть(this, "шторы", -7f, 0f, 0.05f);
            Логово_через(1.9, ход, ф, () => Звуки.Сыграть(this, "шторы", -10f, 0f, 0.05f));
            Логово_дойти(ф, ход, new[] { от, до }, () =>
            {
                ф.Встать(до, Лицом_к(до, до + Vector3.Left), $"сосед_{ф.id}", твёрдый: false);
                Логово_через(1.0, ход, ф, () =>
                {
                    _занавес_ведёт = false;
                    ф.Держит = null;
                    Занавес_край(Логово.ЗАНАВЕС_ОТ + Логово.ЗАНАВЕС_СОБРАН);
                    // свет — когда открыл: сначала ничего не видно, потом щелчок
                    Логово_через(0.4, ход, ф, () =>
                    {
                        if (_прожектор is not null)
                            _прожектор.Visible = true;
                        Звуки.Сыграть(this, "выключатель", -8f);
                        Логово_через(0.5, ход, ф, дальше);
                    });
                });
            });
        });
    }

    /// <summary>Дверцу — на себя, стоя вне её круга, подошёл, взял ружьё (автор, № 72:
    /// «прошёл сквозь стеклянную дверцу серванта при открытии»).</summary>
    private void Ружьё_взять(Сосед3D ф, int ход, Vector3 от, Vector3 до, System.Action дальше)
    {
        var (rx, rz) = Логово.Ручка(0f);
        ф.Встать(от, Лицом_к(от, Логово_точка(rx, rz)), $"сосед_{ф.id}", твёрдый: false);
        _дверцу_ведёт = true;
        Логово_через(0.6, ход, ф, () =>
        {
            Звуки.Сыграть(this, "стекло", -18f);
            var ведёт = CreateTween();
            if (_дверца_шкафа is not null)
            {
                ведёт.TweenProperty(_дверца_шкафа, "rotation:y", -Mathf.DegToRad(Логово.СТВОРКА_РУКОЙ), 0.55)
                     .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
                ведёт.TweenProperty(_дверца_шкафа, "rotation:y", -Mathf.DegToRad(Логово.СТВОРКА_ОТКРЫТА), 0.6)
                     .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
            }
            Логово_через(0.55, ход, ф, () =>
            {
                _дверцу_ведёт = false;       // дальше створка идёт сама
                ф.Держит = null;
            });
            Логово_через(1.0, ход, ф, () => Логово_дойти(ф, ход, new[] { от, до }, () =>
            {
                var ружьё = _ружьё_в_шкафу is { } р ? р.GlobalPosition + Vector3.Up * 0.35f : до + Vector3.Right * 0.7f + Vector3.Up;
                ф.Встать(до, Лицом_к(до, ружьё), $"сосед_{ф.id}", твёрдый: false);
                bool взял = false;
                void Взял()
                {
                    if (взял || ход != _логово_ход || !GodotObject.IsInstanceValid(ф))
                        return;
                    взял = true;
                    if (_ружьё_в_шкафу is not null)
                        _ружьё_в_шкафу.Visible = false;
                    ф.Держать(new Руки("винтовка", "Rifle", true), new Движение(Анимация.Idle, "Rifle"));
                    Логово_через(0.4, ход, ф, () => Звуки.Сыграть(this, "перезарядка_винтовка", -6f));
                    Логово_через(0.9, ход, ф, дальше);
                }
                ф.К_вещи(new Движение(Анимация.Pick), ружьё, Взял);
                Логово_через(3.0, ход, ф, Взял);     // жест не сыграл — ружьё всё равно в руках
            }));
        });
    }

    /// <summary>Жест посреди рассказа у доски (`Логово.ЖЕСТЫ`): повернулся к ней, рука — в точку;
    /// удар — со звуком, и листы на доске вздрагивают. Возвращает точку — куда смотреть герою.</summary>
    public Vector3? Логово_жест(string какой)
    {
        if (Логово_псих is not { } ф || !Логово.ЖЕСТЫ.TryGetValue(какой, out var ж))
            return null;
        var точка = Логово_точка(ж.x, -Логово.Г / 2 + 0.045f, ж.y);
        ф.К_вещи(ж.дело, точка, ж.дело.ассет != Анимации.КУЛАКОМ ? null : () =>
        {
            Звуки.Сыграть(this, Слух.По_доске(0), -3f);
            Звуки.Сыграть(this, "бумага", -12f, 0f, 0.05f);
            Листы_вздрогнули();
        });
        return точка;
    }

    private void Листы_вздрогнули()
    {
        for (int i = 0; i < _листы_доски.Count; i++)
        {
            var лист = _листы_доски[i];
            if (!GodotObject.IsInstanceValid(лист))
                continue;
            float было = лист.Rotation.Z, на = (i % 2 == 0 ? 1f : -1f) * Mathf.DegToRad(3f + i % 4);
            var т = CreateTween();
            т.TweenProperty(лист, "rotation:z", было + на, 0.05);
            т.TweenProperty(лист, "rotation:z", было - на * 0.5f, 0.09);
            т.TweenProperty(лист, "rotation:z", было, 0.12);
        }
    }

    /// <summary>Стул под героем кренится на <paramref name="крен"/> (рад; плюс —
    /// влево от сидящего, к −X мира: он смотрит в −Z) вокруг ножек с той
    /// стороны, куда кренится, — так же, как глаза героя (`Герой.Глаза_связанного`).</summary>
    public void Логово_стул_наклон(float крен)
    {
        if (_стул_логова is null || !GodotObject.IsInstanceValid(_стул_логова))
            return;
        // стул повёрнут на 180°: крен мира вокруг Z — его собственный с обратным знаком
        _стул_логова.Rotation = new Vector3(0, Mathf.Pi, -крен);
        var сдвиг = Герой.Глаза_связанного(крен, 0f);
        _стул_логова.Position = (Логово_стул with { Y = ЛОГОВО.Y }) + new Vector3(сдвиг.X, сдвиг.Y, 0);
    }
}
