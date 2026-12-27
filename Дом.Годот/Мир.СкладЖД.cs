// Склад у железной дороги (25.12.2026): что где стоит, где держит и где нет — `Дом.Экран.СкладЖД`,
// модели и картинки — `модели/склад/` (`конвейер/склад_кодом.py`, `склад_картинки.py`). Комнаты,
// калитку и вход кладёт туда же, куда прочие здания (`Мир.Строения.cs`): узел про них один.
// Сетка — картинкой с просветами: в глубину не пишет, и тушь её не обводит.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private const string СКЛАД_GLB = "res://модели/склад/";
    private const float ПЛИТКА_СЕТКИ = 0.6f;     // восемь ячеек картинки

    /// <summary>Ограда против лестницы и решётка инструменталки: режут и перелезают здесь.</summary>
    public Предмет? Сетка_склада { get; private set; }
    public Предмет? Решётка_склада { get; private set; }

    // целое и взятое: видно и держит то одно, то другое
    private readonly List<Node3D> _сетка_целая = new(), _сетка_дыра = new(), _решётка_целая = new(), _решётка_дыра = new();

    private AudioStreamPlayer3D? _сквозняк_склада;

    /// <summary>Ветер в дыре крыши — пока герой здесь.</summary>
    public void Склад_слышно(bool да)
    {
        if (_сквозняк_склада is not { } с || с.Playing == да)
            return;
        if (да)
            с.Play();
        else
            с.Stop();
    }

    /// <summary>Показать, что уже взято: дыра в сетке, выкушенный прут.</summary>
    public void Склад_показать(bool прорезано, bool решётка_открыта)
    {
        Одно_из(_сетка_целая, _сетка_дыра, прорезано);
        Одно_из(_решётка_целая, _решётка_дыра, решётка_открыта);
    }

    private static void Одно_из(List<Node3D> целое, List<Node3D> взятое, bool взято)
    {
        foreach (var (список, есть) in new[] { (целое, !взято), (взятое, взято) })
            foreach (var у in список)
            {
                у.Visible = есть;
                if (у is StaticBody3D т)
                    т.CollisionLayer = есть ? 1u : 0u;
            }
    }

    private void СкладЖД_построить(Дом.Ядро.ДанныеСтроения д, Vector3 Б)
    {
        foreach (var список in new[] { _сетка_целая, _сетка_дыра, _решётка_целая, _решётка_дыра })
            список.Clear();
        Vector3 О(float x, float y, float z) => Б + new Vector3(x, y, z);
        var снег = Триплан("res://модели/двор/car_snow_snow.jpg", 1.5f, 1.0f);
        var ржа = Триплан("res://модели/мебель/generator_engine_dark.jpg", 0.8f, 0.6f);
        var бетон = Триплан(СКЛАД_GLB + "floor.jpg", 2.4f, 0.95f);
        var доска = Триплан("res://модели/склад/Crates_depot_rotten.jpg", 1.1f, 0.95f);
        var железо = Триплан(СКЛАД_GLB + "roof_iron.jpg", 1.2f, 0.85f);
        var стены = new Dictionary<СтенаСклада, StandardMaterial3D>
        {
            [СтенаСклада.КИРПИЧ] = Триплан(СКЛАД_GLB + "wall_brick.jpg", 1.3f),
            [СтенаСклада.БЕЛЁНЫЙ] = Триплан(СКЛАД_GLB + "wall_white.jpg", 1.7f),
            [СтенаСклада.БЕТОН] = бетон,
            [СтенаСклада.ДОСКА] = доска,
        };

        // ---- земля и улица ----
        var земля = Коробка(снег, new Vector3(64, 0.4f, 44), О(0, -0.2f, 3.4f));
        Поверхность.Пометить(земля, Поверхность.СНЕГ);
        foreach (float s in new[] { -1f, 1f })
            Меш(снег, new Vector3(43, 0.1f, 44), О(s * 53.5f, -0.05f, 3.4f));
        Меш(снег, new Vector3(150, 0.1f, 50), О(0, -0.05f, -43.6f));
        Улица_напротив(д.id, О, СкладЖД.ДОРОГА_Z, земля: 2f, снег);

        // ---- коробка ----
        var коробки = СкладЖД.Стены();
        foreach (var группа in коробки.GroupBy(к => к.из))
            Слить(стены[группа.Key], группа.Select(к => (В3(к.Размер), Б + В3(к.Середина))).ToList());
        Твердь("склад_стены", коробки, Б);
        foreach (float s in new[] { -1f, 1f })           // фронтоны
        {
            var ф = Меш(стены[СтенаСклада.КИРПИЧ], Vector3.One, О(s * (СкладЖД.ПОЛ_Д + СкладЖД.СТЕНА / 2), (СкладЖД.КАРНИЗ + СкладЖД.КОНЁК) / 2, -СкладЖД.ГЛУБИНА / 2));
            ф.Mesh = new PrismMesh { Size = new Vector3(СкладЖД.ГЛУБИНА + 2 * СкладЖД.СТЕНА, СкладЖД.КОНЁК - СкладЖД.КАРНИЗ, СкладЖД.СТЕНА) };
            ф.RotationDegrees = new Vector3(0, 90, 0);
        }
        Склад_лестница(О, бетон, ржа, снег);
        Склад_кровля(Б, железо, снег, ржа);
        Склад_окна(О);

        // ---- ворота и вывеска ----
        foreach (var (проём, створка) in СкладЖД.ВОРОТА)
        {
            if (Вещь_здания("SlideGate", О(створка, СкладЖД.ПОЛ - 0.02f, СкладЖД.СТЕНА + 0.07f), 0, СКЛАД_GLB) is { } ств)
                Твёрдость_вещи(ств, new[] { (new Vector3(0, 1.75f, 0), new Vector3(3.3f, 3.5f, 0.1f)) }, "ворота");
            float x0 = проём - СкладЖД.ПРОЁМ_Ш / 2 - 0.2f, x1 = Math.Max(проём, створка) + 1.75f;
            Меш(ржа, new Vector3(x1 - x0, 0.09f, 0.05f), О((x0 + x1) / 2, СкладЖД.ПОЛ + 3.54f, СкладЖД.СТЕНА + 0.05f));
        }
        const int КЕГЛЬ = 160;
        AddChild(new Label3D
        {
            Name = "вывеска_склада",
            Text = д.вывеска, Font = Стиль.Буквы, FontSize = КЕГЛЬ, OutlineSize = 0, PixelSize = 0.62f / (КЕГЛЬ * 0.72f),
            Modulate = new Color("#b6b1a3"), Shaded = true, Position = О(7f, 4.78f, СкладЖД.СТЕНА + 0.012f),
        });

        // ---- ограда, тупик, вещи, снег ----
        Склад_ограда(О, Б, ржа);
        Склад_решётка(О, Б, ржа);
        Пачкой("Track", СкладЖД.ПУТЬ.Select(x => new Transform3D(Basis.Identity, О(x, 0, СкладЖД.ПУТЬ_Z))).ToList());
        Пачкой("Truss", СкладЖД.ФЕРМЫ.Select(x => new Transform3D(Basis.Identity, О(x, СкладЖД.КАРНИЗ, -СкладЖД.ГЛУБИНА / 2))).ToList());
        foreach (var в in СкладЖД.ВЕЩИ)
            Вещь_склада(в, Б);
        foreach (var с in СкладЖД.СУГРОБЫ)
        {
            var размер = new Vector3(с.ш, с.в, с.г);
            var куча = Меш(снег, Vector3.One, О(с.x, с.y + с.в / 2 - 0.04f, с.z));
            куча.Mesh = Сугроб_сетка(размер, false, куча.Position);
            куча.RotationDegrees = new Vector3(0, с.рыск, 0);
        }
        foreach (var (x, z, высота) in СкладЖД.ДЕРЕВЬЯ)
            Модель("res://модели/деревья_мёртвые.fbx", О(x, 0, z), поворот: x * 17 % 360, высота: высота, какое: (int)Math.Abs(x) % 3);
        Склад_следы(О);
        foreach (var л in СкладЖД.ЛУЖИ)
            AddChild(new MeshInstance3D
            {
                Mesh = new QuadMesh { Size = new Vector2(л.размер, л.размер) },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoTexture = GD.Load<Texture2D>(СКЛАД_GLB + "stain.png"), AlbedoColor = new Color("#5b5a3a"),
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.95f, MetallicSpecular = 0.1f,
                },
                Position = О(л.x, СкладЖД.ПОЛ + 0.006f, л.z), RotationDegrees = new Vector3(-90, л.рыск, 0),
            });

        // ---- комнаты ----
        foreach (var к in д.комнаты)
        {
            var части = new List<Node3D>();
            var центр = О(СкладЖД.Клеть_x(к.номер), СкладЖД.ПОЛ, -СкладЖД.ГЛУБИНА + СкладЖД.КЛЕТЬ / 2);
            Обставить(к.обстановка, центр, части);
            var внутри = Предмет.Вокруг(this, new Aabb(центр + new Vector3(-2.7f, 0, -2.8f), new Vector3(5.4f, 2.3f, 5.2f)), 0.02f, $"обстановка_склад_{к.номер}");
            _комнаты_строений[(д.id, к.номер)] = new List<Предмет> { внутри };
            _обстановка[(д.id, к.номер)] = части;
            _штабеля[(д.id, к.номер)] = Штабель(центр + new Vector3(0.3f, 0, 2.2f));
        }
        foreach (var с in СкладЖД.СВЕТ)
            AddChild(new OmniLight3D
            {
                Position = О(с.x, с.y, с.z), OmniRange = с.радиус, LightEnergy = с.сила,
                LightColor = new Color(с.зелень ? "#aebf9c" : "#b9c6d4"),
            });
        Склад_провал(О);

        var дорога = Предмет.Вокруг(this, new Aabb(О(СкладЖД.ЛАЗ_СЕТКИ_X - 3.2f, 0, СкладЖД.ДОРОГА_Z - 0.1f), new Vector3(6.4f, 2.4f, 0.8f)), 0.02f, "калитка_" + д.id);
        _калитки_строений[д.id] = дорога;
        _вход_строений[д.id] = О(СкладЖД.ПРИШЁЛ.x, 0.1f, СкладЖД.ПРИШЁЛ.z);
        _внутри_строений[д.id] = new Aabb(О(-СкладЖД.ПОЛ_Д - 0.2f, 0.6f, -СкладЖД.ГЛУБИНА - 0.2f), new Vector3(2 * СкладЖД.ПОЛ_Д + 0.4f, 7f, СкладЖД.ГЛУБИНА + 0.4f));
        Склад_показать(false, false);
    }

    /// <summary>Точка в осях склада — в мире (перелез, пробы).</summary>
    public Vector3 На_складе((float x, float z) где) => СТРОЕНИЯ_ГДЕ[СкладЖД.ID] + new Vector3(где.x, СкладЖД.Высота(где.x, где.z) + 0.1f, где.z);

    private static Vector3 В3((float x, float y, float z) т) => new(т.x, т.y, т.z);

    /// <summary>Много твёрдых коробок одним телом, без вида.</summary>
    private StaticBody3D Твердь(string имя, IEnumerable<КоробСклада> коробки, Vector3 Б)
    {
        var тело = new StaticBody3D { Name = имя, CollisionLayer = 1 };
        foreach (var к in коробки)
            тело.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = В3(к.Размер) }, Position = Б + В3(к.Середина) });
        Поверхность.Пометить(тело, Поверхность.БЕТОН);
        AddChild(тело);
        return тело;
    }

    /// <summary>Вещь из правила: папка — до косой черты; ставится от <paramref name="Б"/>.</summary>
    private Node3D? Вещь_склада(ВещьСклада в, Vector3 Б)
    {
        int черта = в.файл.LastIndexOf('/');
        if (Вещь_здания(в.файл[(черта + 1)..], Б + new Vector3(в.x, в.y, в.z), в.рыск, "res://модели/" + в.файл[..(черта + 1)]) is not { } опора)
            return null;
        Твёрдость_вещи(опора, в.твёрдо.Select(т => (new Vector3(т.x, т.y, т.z), new Vector3(т.ш, т.в, т.г))).ToArray(), в.файл[(черта + 1)..]);
        return опора;
    }

    /// <summary>Одна модель много раз — пачкой.</summary>
    private MultiMeshInstance3D? Пачкой(string файл, IReadOnlyList<Transform3D> где, string папка = СКЛАД_GLB)
    {
        string путь = папка + файл + ".glb";
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь)?.Instantiate() is not Node3D сцена)
        {
            GD.PrintErr($"нет модели {путь}");
            return null;
        }
        var меш = сцена.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().FirstOrDefault()?.Mesh;
        сцена.QueueFree();
        return меш is null ? null : Пачкой(файл, меш, null, где);
    }

    private MultiMeshInstance3D Пачкой(string имя, Mesh меш, Material? м, IReadOnlyList<Transform3D> где)
    {
        var пачка = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = меш, InstanceCount = где.Count };
        for (int i = 0; i < где.Count; i++)
            пачка.SetInstanceTransform(i, где[i]);
        var узел = new MultiMeshInstance3D { Name = "пачка_" + имя, Multimesh = пачка, MaterialOverride = м };
        AddChild(узел);
        return узел;
    }

    /// <summary>Повёрнутые коробки одного материала — одной сеткой.</summary>
    private void Слить(Material материал, List<(Vector3 размер, Transform3D где)> коробки)
    {
        if (коробки.Count == 0)
            return;
        var нить = new Склейка();
        foreach (var (размер, где) in коробки)
            нить.Коробка(размер, где);
        AddChild(new MeshInstance3D { Mesh = нить.Готово(), MaterialOverride = материал });
    }

    private void Склад_лестница(Func<float, float, float, Vector3> О, StandardMaterial3D бетон, StandardMaterial3D ржа, StandardMaterial3D снег)
    {
        float ш = СкладЖД.ЛЕСТНИЦА_ДО - СкладЖД.ЛЕСТНИЦА_ОТ, xс = (СкладЖД.ЛЕСТНИЦА_ДО + СкладЖД.ЛЕСТНИЦА_ОТ) / 2;
        float подъём = СкладЖД.ПОЛ / (СкладЖД.СТУПЕНЕЙ + 1), вынос = СкладЖД.ЛЕСТНИЦА_Г / СкладЖД.СТУПЕНЕЙ;
        for (int i = 0; i < СкладЖД.СТУПЕНЕЙ; i++)
        {
            float y = СкладЖД.ПОЛ - подъём * (i + 1), z = СкладЖД.РАМПА + вынос * (i + 0.5f);
            Меш(бетон, new Vector3(ш, y, вынос), О(xс, y / 2, z));
            Меш(снег, new Vector3(ш * 0.94f, 0.03f, вынос * 0.8f), О(xс, y + 0.012f, z - 0.02f));
        }
        // твёрдое — пандусом по кромкам ступеней
        float уклон = Mathf.Atan2(СкладЖД.ПОЛ, СкладЖД.ЛЕСТНИЦА_Г), длина = СкладЖД.ПОЛ / Mathf.Sin(уклон);
        var скат = Незримо(new Vector3(ш, 0.2f, длина + 0.1f), О(xс, СкладЖД.ПОЛ / 2 - 0.1f / Mathf.Cos(уклон), СкладЖД.РАМПА + СкладЖД.ЛЕСТНИЦА_Г / 2));
        скат.Rotation = new Vector3(уклон, 0, 0);
        foreach (float x in new[] { СкладЖД.ЛЕСТНИЦА_ОТ + 0.05f, СкладЖД.ЛЕСТНИЦА_ДО - 0.05f })      // поручни
        {
            Меш(ржа, new Vector3(0.045f, 1.0f, 0.045f), О(x, СкладЖД.ПОЛ + 0.5f, СкладЖД.РАМПА - 0.1f));
            Меш(ржа, new Vector3(0.045f, 1.1f, 0.045f), О(x, 0.55f, СкладЖД.РАМПА + СкладЖД.ЛЕСТНИЦА_Г - 0.1f));
            var п = Меш(ржа, new Vector3(0.05f, 0.05f, длина), О(x, СкладЖД.ПОЛ / 2 + 1.02f, СкладЖД.РАМПА + СкладЖД.ЛЕСТНИЦА_Г / 2 - 0.1f));
            п.Rotation = new Vector3(уклон, 0, 0);
        }
        Меш(ржа, new Vector3(2 * СкладЖД.ПОЛ_Д, 0.12f, 0.06f), О(0, СкладЖД.ПОЛ - 0.06f, СкладЖД.РАМПА + 0.03f));      // уголок по кромке рампы
    }

    /// <summary>Скаты кусками: листы, снег поверх, прогоны под ними; у дыры — рваные листы.</summary>
    private void Склад_кровля(Vector3 Б, StandardMaterial3D железо, StandardMaterial3D снег, StandardMaterial3D ржа)
    {
        var листы = new List<(Vector3, Transform3D)>();
        var снега = new List<(Vector3, Transform3D)>();
        var прогоны = new List<(Vector3, Transform3D)>();
        Transform3D На(float x, float d, bool задний, float над)
        {
            var (z, y) = СкладЖД.На_скате(d, задний);
            var б = new Basis(Vector3.Right, (задний ? -1 : 1) * СкладЖД.УГОЛ);
            return new Transform3D(б, Б + new Vector3(x, y, z) + б.Y * над);
        }
        foreach (var (x0, x1, от, до, задний) in СкладЖД.Кровля())
        {
            листы.Add((new Vector3(x1 - x0, 0.05f, до - от), На((x0 + x1) / 2, (от + до) / 2, задний, 0.03f)));
            снега.Add((new Vector3(x1 - x0, 0.17f, до - от - 0.06f), На((x0 + x1) / 2, (от + до) / 2, задний, 0.14f)));
        }
        foreach (float d in new[] { 0.35f, 1.75f, 3.1f, 4.4f, 5.7f })
        {
            прогоны.Add((new Vector3(2 * СкладЖД.ПОЛ_Д, 0.1f, 0.07f), На(0, d, false, -0.05f)));
            if (d > СкладЖД.ДЫРА_ОТ && d < СкладЖД.ДЫРА_ДО)         // над провалом сломаны
            {
                float a = СкладЖД.ДЫРА_X0 - 0.35f, b = СкладЖД.ДЫРА_X1 + 0.2f;
                прогоны.Add((new Vector3(a + СкладЖД.ПОЛ_Д, 0.1f, 0.07f), На((a - СкладЖД.ПОЛ_Д) / 2, d, true, -0.05f)));
                прогоны.Add((new Vector3(СкладЖД.ПОЛ_Д - b, 0.1f, 0.07f), На((b + СкладЖД.ПОЛ_Д) / 2, d, true, -0.05f)));
            }
            else
                прогоны.Add((new Vector3(2 * СкладЖД.ПОЛ_Д, 0.1f, 0.07f), На(0, d, true, -0.05f)));
        }
        // что сорвалось: лист повис внутрь, другой лежит на снегу, прогон упёрся в пол
        foreach (var (x, y, z, ш, д_, накл, крен) in new[]
                 {
                     (1.5f, 5.6f, -8.1f, 0.9f, 1.3f, -70f, 8f), (4.6f, 5.2f, -9.4f, 0.7f, 1.0f, -62f, -14f), (3.9f, 2.0f, -8.2f, 1.1f, 1.8f, -16f, 12f),
                 })
            листы.Add((new Vector3(ш, 0.03f, д_), new Transform3D(Basis.FromEuler(new Vector3(Mathf.DegToRad(накл), 0.4f, Mathf.DegToRad(крен))), Б + new Vector3(x, y, z))));
        прогоны.Add((new Vector3(0.07f, 0.1f, 4.4f), new Transform3D(Basis.FromEuler(new Vector3(Mathf.DegToRad(-58), 0.35f, 0)), Б + new Vector3(2.0f, 3.2f, -8.6f))));
        Слить(железо, листы);
        Слить(снег, снега);
        Слить(ржа, прогоны);
    }

    private void Склад_окна(Func<float, float, float, Vector3> О)
    {
        var тьма = Материал(new Color("#191b1d"), 0.5f);
        var рама = Материал(new Color("#74776f"), 0.85f);
        var фанера = Материал(new Color("#5f5140"), 0.95f);
        var светлое = new StandardMaterial3D
        {
            AlbedoColor = new Color("#aebac4"), Roughness = 0.5f, EmissionEnabled = true, Emission = new Color("#8797a6"), EmissionEnergyMultiplier = 0.6f,
        };
        List<(Vector3, Vector3)> рамы = new(), дыры = new(), стёкла = new(), листы = new();
        const float ш = СкладЖД.ОКНО_Ш, в = СкладЖД.ОКНО_В, y = СкладЖД.ОКНО_Y;
        foreach (var (x, лицо, глухо) in СкладЖД.ОКНА)
        {
            float наружу = лицо ? СкладЖД.СТЕНА : -СкладЖД.ГЛУБИНА - СкладЖД.СТЕНА, внутрь = лицо ? 0 : -СкладЖД.ГЛУБИНА, k = лицо ? 1 : -1;
            рамы.Add((new Vector3(ш + 0.12f, в + 0.12f, 0.03f), О(x, y, наружу + k * 0.012f)));
            (глухо ? листы : дыры).Add((new Vector3(ш, в, 0.03f), О(x, y, наружу + k * 0.024f)));
            рамы.Add((new Vector3(ш + 0.12f, в + 0.12f, 0.03f), О(x, y, внутрь - k * 0.012f)));
            (глухо ? листы : стёкла).Add((new Vector3(ш, в, 0.03f), О(x, y, внутрь - k * 0.024f)));
            if (!глухо)
                foreach (float s in new[] { -1f, 1f })
                {
                    рамы.Add((new Vector3(0.035f, в, 0.03f), О(x + s * ш / 6, y, внутрь - k * 0.035f)));
                    рамы.Add((new Vector3(0.035f, в, 0.03f), О(x + s * ш / 6, y, наружу + k * 0.035f)));
                }
        }
        Слить(рама, рамы);
        Слить(тьма, дыры);
        Слить(светлое, стёкла);
        Слить(фанера, листы);
    }

    // ------------------------------------------------------------ сетка и решётка

    /// <summary>Кусок сетки от (x0, y0) до (x1, y1); картинка — от нуля пролёта, чтобы куски сходились.</summary>
    private static ArrayMesh Кусок_сетки(float x0, float x1, float y0, float y1, float ось = 0)
    {
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (x, y) in new[] { (x0, y0), (x0, y1), (x1, y1), (x0, y0), (x1, y1), (x1, y0) })
        {
            ст.SetNormal(Vector3.Back);
            ст.SetUV(new Vector2(x / ПЛИТКА_СЕТКИ, -y / ПЛИТКА_СЕТКИ));
            ст.AddVertex(new Vector3(x - ось, y, 0));
        }
        return ст.Commit();
    }

    private void Склад_ограда(Func<float, float, float, Vector3> О, Vector3 Б, StandardMaterial3D ржа)
    {
        var картинка = GD.Load<Texture2D>(СКЛАД_GLB + "net.png")?.GetImage();
        картинка?.GenerateMipmaps();
        var рабица = new StandardMaterial3D
        {
            AlbedoTexture = картинка is null ? null : ImageTexture.CreateFromImage(картинка),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic, Roughness = 0.8f,
        };
        static Transform3D Т(float рыск, Vector3 где) => new(new Basis(Vector3.Up, Mathf.DegToRad(рыск)), где);
        const float П = СкладЖД.ПРОЛЁТ / 2, В = СкладЖД.СЕТКА_В;
        var пролёты = СкладЖД.Пролёты();
        bool Лаз((float x, float z, float рыск) п) => п.рыск == 0 && Math.Abs(п.x - СкладЖД.ЛАЗ_СЕТКИ_X) < 0.1f;
        var места = пролёты.Where(п => !Лаз(п)).Select(п => Т(п.рыск, О(п.x, 0, п.z))).ToList();
        Пачкой("сетка", Кусок_сетки(-П, П, 0.02f, В), рабица, места);
        Пачкой("FenceWire", места);
        Пачкой("FencePost", СкладЖД.Столбы().Select(с => Т(с.рыск, О(с.x, 0, с.z))).ToList());

        // пролёт с лазом: целый — и прорезанный, полотна отогнуты внутрь, натяжка перекушена
        var лаз = new[] { Т(0, О(СкладЖД.ЛАЗ_СЕТКИ_X, 0, СкладЖД.ЗАБОР_Z)) };
        _сетка_целая.Add(Пачкой("лаз_целый", Кусок_сетки(-П, П, 0.02f, В), рабица, лаз));
        if (Пачкой("FenceWire", лаз) is { } натяжка)
            _сетка_целая.Add(натяжка);
        _сетка_целая.Add(Твердь("склад_сетка", СкладЖД.Сетка(false), Б));

        const float пол = СкладЖД.ЛАЗ_СЕТКИ_Ш / 2, h = СкладЖД.ЛАЗ_СЕТКИ_В;
        var дыра = new Node3D { Name = "склад_лаз", Position = О(СкладЖД.ЛАЗ_СЕТКИ_X, 0, СкладЖД.ЗАБОР_Z) };
        AddChild(дыра);
        void Полотно(float x0, float x1, float y0, float y1, float ось = 0, float рыск = 0, float крен = 0)
            => дыра.AddChild(new MeshInstance3D
            {
                Mesh = Кусок_сетки(x0, x1, y0, y1, ось), MaterialOverride = рабица,
                Position = new Vector3(ось, 0, 0), RotationDegrees = new Vector3(0, рыск, крен),
            });
        Полотно(-П, -пол, 0.02f, В);
        Полотно(пол, П, 0.02f, В);
        Полотно(-пол, пол, h, В);
        Полотно(-пол, 0, 0.02f, h, ось: -пол, рыск: 66, крен: -3);
        Полотно(0, пол, 0.02f, h, ось: пол, рыск: -78, крен: 4);
        void Нить(float x0, float x1, float y, float z = 0)
            => дыра.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(x1 - x0, 0.011f, 0.011f) }, MaterialOverride = ржа, Position = new Vector3((x0 + x1) / 2, y, z) });
        Нить(-П, П, 2.08f);
        foreach (float y in new[] { 0.12f, 1.15f })
        {
            Нить(-П, -пол, y);
            Нить(пол, П, y);
        }
        foreach (var (y, z) in new[] { (2.30f, 0.08f), (2.42f, 0.2f), (2.54f, 0.32f) })
            Нить(-П, П, y, z);
        _сетка_дыра.Add(дыра);
        _сетка_дыра.Add(Твердь("склад_сетка_лаз", СкладЖД.Сетка(true), Б));

        Сетка_склада = Предмет.Вокруг(this, new Aabb(О(СкладЖД.ЛАЗ_СЕТКИ_X - 1.1f, 0, СкладЖД.ЗАБОР_Z - 0.35f), new Vector3(2.2f, 2.2f, 0.7f)), 0.02f, "сетка_склада");
        // пятачок у дороги: по сторонам сугробы, дальше — домой по [E]
        float глубина = СкладЖД.ДОРОГА_Z + 0.2f - СкладЖД.ЗАБОР_Z, z_с = СкладЖД.ЗАБОР_Z + глубина / 2;
        Незримо(new Vector3(0.2f, 3, глубина), О(СкладЖД.ПЯТАЧОК_ОТ - 0.1f, 1.5f, z_с));
        Незримо(new Vector3(0.2f, 3, глубина), О(СкладЖД.ПЯТАЧОК_ДО + 0.1f, 1.5f, z_с));
        Незримо(new Vector3(СкладЖД.ПЯТАЧОК_ДО - СкладЖД.ПЯТАЧОК_ОТ, 3, 0.2f), О((СкладЖД.ПЯТАЧОК_ОТ + СкладЖД.ПЯТАЧОК_ДО) / 2, 1.5f, СкладЖД.ДОРОГА_Z + 0.1f));
    }

    private void Склад_решётка(Func<float, float, float, Vector3> О, Vector3 Б, StandardMaterial3D ржа)
    {
        const float П = СкладЖД.ПОЛ, В = СкладЖД.ПЕРЕГОРОДКА, z = -СкладЖД.ПРОХОД;
        var прут = new CylinderMesh { TopRadius = 0.012f, BottomRadius = 0.012f, Height = В - 0.06f, RadialSegments = 7, Rings = 1 };
        var прутья = СкладЖД.Прутья().ToList();
        float взятый = прутья.MinBy(x => Math.Abs(x - СкладЖД.ЛАЗ_X));
        Пачкой("прутья", прут, ржа, прутья.Where(x => x != взятый).Select(x => new Transform3D(Basis.Identity, О(x, П + В / 2, z))).ToList());
        float x0 = прутья[0], x1 = прутья[^1];
        foreach (float y in new[] { 0.05f, 2.12f, В - 0.05f })          // полосы, к которым прутья приварены
            Меш(ржа, new Vector3(x1 - x0 + 0.06f, 0.05f, 0.03f), О((x0 + x1) / 2, П + y, z));
        // дверца сбоку: рама и лист с замком, заваренные по кругу
        foreach (float x in new[] { x0 + 0.35f, x0 + 1.2f })
            Меш(ржа, new Vector3(0.05f, 2.06f, 0.05f), О(x, П + 1.08f, z + 0.03f));
        Меш(ржа, new Vector3(0.24f, 0.3f, 0.02f), О(x0 + 1.06f, П + 1.05f, z + 0.045f));

        MeshInstance3D Кусок(float h, Vector3 где)
        {
            var м = Меш(ржа, Vector3.One, где);
            м.Mesh = new CylinderMesh { TopRadius = 0.012f, BottomRadius = 0.012f, Height = h, RadialSegments = 7, Rings = 1 };
            return м;
        }
        _решётка_целая.Add(Кусок(В - 0.06f, О(взятый, П + В / 2, z)));
        _решётка_целая.Add(Твердь("склад_решётка", СкладЖД.Решётка(false), Б));
        _решётка_дыра.Add(Кусок(0.95f, О(взятый, П + В - 0.5f, z)));
        _решётка_дыра.Add(Кусок(0.14f, О(взятый, П + 0.09f, z)));
        var лежит = Кусок(1.86f, О(взятый + 0.5f, П + 0.014f, z + 0.6f));
        лежит.RotationDegrees = new Vector3(0, 24, 90);
        _решётка_дыра.Add(лежит);
        _решётка_дыра.Add(Твердь("склад_решётка_лаз", СкладЖД.Решётка(true), Б));
        Решётка_склада = Предмет.Вокруг(this, new Aabb(О(x0, П, z - 0.2f), new Vector3(x1 - x0, 2.4f, 0.4f)), 0.02f, "решётка_склада");
    }

    // ------------------------------------------------------------ следы, свет из дыры

    /// <summary>Натоптано от дороги к сетке — и дальше, за сеткой, к лестнице: кто-то лазил.</summary>
    private void Склад_следы(Func<float, float, float, Vector3> О)
    {
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        const float x = СкладЖД.ЛАЗ_СЕТКИ_X;
        Полоса(ст, 0.42f, 0.7f, false, О(x - 0.9f, 0, 27f), О(x - 0.4f, 0, 23.4f), О(x + 0.2f, 0, 19.6f), О(x, 0, 16.4f));
        Полоса(ст, 0.34f, 0.5f, false, О(x, 0, 15.6f), О(x + 0.3f, 0, 11.5f), О(x - 0.5f, 0, 8.2f), О(x - 0.3f, 0, 5.4f));
        AddChild(new MeshInstance3D
        {
            Name = "следы_склада", Mesh = ст.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color("#6d7680"), AlbedoTexture = Натоптано(), TextureFilter = BaseMaterial3D.TextureFilterEnum.NearestWithMipmaps,
                Roughness = 1f, VertexColorUseAsAlbedo = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            },
        });
    }

    /// <summary>Под дырой светло и сыплет: столб света и редкий снег в нём.</summary>
    private void Склад_провал(Func<float, float, float, Vector3> О)
    {
        float x = (СкладЖД.ДЫРА_X0 + СкладЖД.ДЫРА_X1) / 2;
        var (z, верх) = СкладЖД.На_скате((СкладЖД.ДЫРА_ОТ + СкладЖД.ДЫРА_ДО) / 2, true);
        var луч = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("#c8d6e4"), VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        // столб — по форме дыры: сверху и снизу сходит на нет, иначе виден его край
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        var (z0, y0) = СкладЖД.На_скате(СкладЖД.ДЫРА_ОТ, true);
        var (z1, y1) = СкладЖД.На_скате(СкладЖД.ДЫРА_ДО, true);
        foreach (float доля in new[] { 0.96f, 0.72f, 0.45f })
        {
            Vector3 Угол(int i, float t)
            {
                bool право = i is 1 or 2, зад = i is 2 or 3;
                float шире = доля * (1 + 0.16f * t);
                float ux = x + (право ? 1 : -1) * (СкладЖД.ДЫРА_X1 - СкладЖД.ДЫРА_X0) / 2 * шире, uz = Mathf.Lerp(z, зад ? z1 : z0, шире);
                return О(ux, Mathf.Lerp(Mathf.Lerp((y0 + y1) / 2, зад ? y1 : y0, доля), СкладЖД.ПОЛ, t), uz);
            }
            var ходы = new[] { (0f, 0f), (0.22f, 0.075f), (0.55f, 0.05f), (1f, 0f) };
            for (int j = 0; j + 1 < ходы.Length; j++)
                for (int i = 0; i < 4; i++)
                    foreach (var (угол, ход) in new[] { (i, j), (i + 1, j), (i + 1, j + 1), (i, j), (i + 1, j + 1), (i, j + 1) })
                    {
                        ст.SetColor(new Color(1, 1, 1, ходы[ход].Item2));
                        ст.AddVertex(Угол(угол % 4, ходы[ход].Item1));
                    }
        }
        AddChild(new MeshInstance3D { Name = "свет_из_дыры", Mesh = ст.Commit(), MaterialOverride = луч, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _сквозняк_склада = Звуки.Точка(this, "сквозняк", О(x, верх - 0.6f, z), громкость: -7f, размер: 6f, дальше_не: 30f, петля: true);
        AddChild(new CpuParticles3D
        {
            Name = "снег_в_дыру", Amount = 46, Lifetime = 7, Preprocess = 7, Position = О(x, верх - 0.2f, z),
            Mesh = new SphereMesh
            {
                Radius = 0.012f, Height = 0.024f, RadialSegments = 5, Rings = 2,
                // прозрачное в глубину не пишет — иначе тушь обведёт снежинку чёрной точкой
                Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("#e9eef2"), Transparency = BaseMaterial3D.TransparencyEnum.Alpha },
            },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(1.5f, 0.05f, 1.3f),
            Direction = new Vector3(0.12f, -1, 0.05f).Normalized(), Spread = 10, Gravity = Vector3.Zero,
            InitialVelocityMin = 0.5f, InitialVelocityMax = 0.85f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    // ------------------------------------------------------------ обстановка клетей

    /// <summary>Вещи клети; что разбирают на доски — своими частями.</summary>
    private void Клеть_обставить(string вид, Vector3 центр, List<Node3D> части)
    {
        foreach (var в in СкладЖД.Обстановка(вид))
            if (Вещь_склада(в, центр) is { } узел && вид == "ящики")
                части.Add(узел);
        if (вид == "весовая")                // накладные на гвозде у стола
            for (int i = 0; i < 4; i++)
            {
                var лист = Меш(Материал(new Color(i % 2 == 0 ? "#cfc7ae" : "#bdb59d"), 0.95f), new Vector3(0.2f, 0.28f, 0.004f), центр + new Vector3(2.1f, 1.55f - i * 0.012f, -2.985f + i * 0.007f));
                лист.Rotation = new Vector3(0, 0, 0.09f * (i - 1.5f));
            }
        if (вид == "инструменталка")         // за решёткой — и газ для сварки (`Мир.Газ.cs`)
            Баллон_поставить(СкладЖД.ID, this, центр + new Vector3(0.05f, 0.02f, -2.55f), 25f);
        if (вид == "катушки" && Вещь_здания("Knife", центр + new Vector3(0.9f, 0.02f, 0.1f), 40, "res://модели/в_руках/") is { } нож)
            нож.RotationDegrees = new Vector3(0, 40, 90);
    }
}
