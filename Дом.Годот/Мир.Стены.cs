// Своя квартира обжита (план ночи 02.12.2026, блок 1). Мебель и печь в ней
// были, а стены голые — хрущёвку выдаёт не мебель, а то, что висит:
//
//   ковёр — над кроватью или напротив окна (`конвейер/квартира_стены.py`);
//   ходики — над столом, стрелки по часам героя, маятник качается (`Ходики`);
//   отрывной календарь — рядом, листок по дню героя (`Дом.Экран.Календарь`).
//
// Места — по заготовке квартиры (ближняя однушка и дальняя двушка), в её
// местной системе (`Точка`): ближняя — ковёр над кроватью на стене санузла,
// часы и календарь на торцевой стене у стола; дальняя (своя кв.12 с 09.12) —
// ковёр в спальне над кроватью на стене кладовки, часы и календарь в первой
// комнате над столом. Своя квартира пересобирается с миром — и вещи с ней.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Где что висит: точка (lx, y, z) в местной системе
    /// заготовки и куда смотрит лицом — рыск в её осях (0 — в +z, 180 — в −z,
    /// 90 — в +lx, −90 — в −lx); левая сторона дома его зеркалит.</summary>
    private readonly record struct НаСтене(float lx, float y, float z, float рыск);

    // ближняя: ковёр — на стене санузла (лицо −1.837, lx 2.14–4.54) над кроватью,
    // левее середины: фото справа от ковра (до lx 4.51) не заходит за угол; часы
    // и календарь — на торцевой стене (лицо 6.527) у стола
    private static readonly (НаСтене ковёр, НаСтене часы, НаСтене календарь) БЛИЖНЯЯ_СТЕНЫ = (
        new НаСтене(3.1f, 1.45f, -1.84f + 0.015f, 0f),
        new НаСтене(6.527f - Ходики.ОТ_СТЕНЫ, 1.85f, -0.45f, -90f),
        new НаСтене(6.527f - 0.012f, 1.5f, 0.1f, -90f));

    // дальняя: ковёр — в спальне на стене кладовки (лицо 5.2) над кроватью,
    // часы и календарь — в первой комнате на стене к спальне (лицо 3.037)
    // между дверьми; ближе к кладовке нельзя — там к стене прижата её распахнутая дверь
    private static readonly (НаСтене ковёр, НаСтене часы, НаСтене календарь) ДАЛЬНЯЯ_СТЕНЫ = (
        new НаСтене(5.2f - 0.012f, 1.45f, 4.1f, -90f),
        new НаСтене(4.12f, 1.85f, 3.037f - Ходики.ОТ_СТЕНЫ, 180f),
        new НаСтене(4.55f, 1.5f, 3.037f - 0.012f, 180f));

    /// <summary>Календарь и ходики под прицелом — подсказку ставит узел.</summary>
    public Предмет? Календарь_предмет { get; private set; }
    public Предмет? Ходики_предмет { get; private set; }

    private Ходики? _ходики;
    private Node3D? _ковёр;

    /// <summary>Ковёр под прицелом — подсказку ставит узел.</summary>
    public Предмет? Ковёр_предмет { get; private set; }

    /// <summary>Старое сохранение, где ковёр ушёл на материалы: его нет вовсе (`Мир.Ковёр.cs`).</summary>
    public void Ковёр_снят(bool снят)
    {
        _ковра_нет = снят;
        Ковёр_показать();
    }
    private Label3D? _лист_число;
    private Label3D? _лист_месяц;
    private Label3D? _лист_неделя;
    private int _лист_день = int.MinValue;

    /// <summary>
    /// Ковёр автора (`модели/мебель/rug.glb`), повешенный на стену: узел ковра
    /// в тех же осях, что картинка, — X вдоль стены, Y вверх, лицо в +Z (в комнату),
    /// изнанка у самого узла. Модель лежит: длинная сторона — её Z, короткая — X,
    /// узор смотрит в +Y; длинная встаёт вдоль стены, короткая — вверх. Ширина —
    /// длинной стороной, <paramref name="в"/> — сколько вышло в высоту. Нет файла — null.
    /// </summary>
    private Node3D? Ковёр_автора(float ширина, out float в)
    {
        в = 0;
        const string путь = МЕБЕЛЬ + "rug.glb";
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь)?.Instantiate() is not Node3D модель)
            return null;
        var р = Рамка_сцены(модель);
        float k = ширина / Mathf.Max(р.Size.Z, 0.01f);
        в = р.Size.X * k;
        var узел = new Node3D { Name = "ковёр" };
        // столбцы — куда уходят оси модели: X — вверх, Y (узор) — в комнату, Z — вдоль стены
        var держатель = new Node3D { Basis = new Basis(Vector3.Up * k, Vector3.Back * k, Vector3.Right * k) };
        узел.AddChild(держатель);
        держатель.AddChild(модель);
        модель.Position = new Vector3(-(р.Position.X + р.Size.X / 2), -р.Position.Y, -(р.Position.Z + р.Size.Z / 2));
        foreach (var н in модель.FindChildren("*", "MeshInstance3D", true, false))
            ((MeshInstance3D)н).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return узел;
    }

    /// <summary>Повесить на стены своей квартиры ковёр, часы и календарь.</summary>
    private void Стены_квартиры(float с, float y, bool дальняя)
    {
        var (ковёр, часы, календарь) = дальняя ? ДАЛЬНЯЯ_СТЕНЫ : БЛИЖНЯЯ_СТЕНЫ;
        float Рыск(НаСтене н) => с > 0 ? н.рыск : -н.рыск;
        _ковёр = null;

        // ковёр: модель автора (`rug.glb`, 03.12) — красный, с его узором;
        // нет её — картинка 10 × 7. Шириной — по стене над кроватью
        float ширина = дальняя ? 1.6f : 1.8f;
        if (Ковёр_автора(ширина, out float в) is { } модель)
        {
            _ковёр = модель;
            _ковёр.Position = Точка(с, ковёр.lx, y + ковёр.y, ковёр.z);
            _ковёр.RotationDegrees = new Vector3(0, Рыск(ковёр), 0);
        }
        else if (ResourceLoader.Exists("res://модели/квартира/ковёр.jpg"))
        {
            var т = GD.Load<Texture2D>("res://модели/квартира/ковёр.jpg");
            в = ширина * т.GetHeight() / т.GetWidth();
            _ковёр = new MeshInstance3D
            {
                Name = "ковёр",
                Mesh = new QuadMesh { Size = new Vector2(ширина, в) },
                Position = Точка(с, ковёр.lx, y + ковёр.y, ковёр.z),
                RotationDegrees = new Vector3(0, Рыск(ковёр), 0),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoTexture = т,
                    Roughness = 1.0f,
                    TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
                },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
        }
        if (_ковёр is not null)
        {
            AddChild(_ковёр);
            _ковёр_гвозди = Гвозди_по_краю(_ковёр, ширина, в);
            _ковёр_гвозди.Visible = false;
            // под прицелом: его прибивают — к стене или на выбитое окно (`Петля/Ковёр.cs`)
            Ковёр_предмет = Предмет.Вокруг(_ковёр, new Aabb(new Vector3(-ширина / 2, -в / 2, -0.02f), new Vector3(ширина, в, 0.06f)),
                                           0.05f, "ковёр");
            // фотография в рамке — справа от ковра, на той же стене (блок 74);
            // своя вещь, не на ковре: сняли ковёр — фото висит
            if (ResourceLoader.Exists("res://модели/квартира/фото.jpg"))
            {
                var фт = GD.Load<Texture2D>("res://модели/квартира/фото.jpg");
                var б = _ковёр.Basis;
                var фото = new MeshInstance3D
                {
                    Name = "фото",
                    Mesh = new QuadMesh { Size = new Vector2(0.22f, 0.22f * фт.GetHeight() / фт.GetWidth()) },
                    // сторона дома зеркалит и «справа»: в осях заготовки фото там же
                    Position = _ковёр.Position + б.X * с * (ширина / 2 + 0.38f) + б.Y * 0.1f + б.Z * 0.012f,
                    RotationDegrees = _ковёр.RotationDegrees,
                    MaterialOverride = new StandardMaterial3D { AlbedoTexture = фт, Roughness = 0.6f },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                AddChild(фото);
                // рамка — тёмное дерево чуть больше снимка, за ним
                AddChild(new MeshInstance3D
                {
                    Mesh = new QuadMesh { Size = new Vector2(0.26f, 0.26f * фт.GetHeight() / фт.GetWidth() + 0.01f) },
                    Position = фото.Position - б.Z * 0.004f,
                    RotationDegrees = _ковёр.RotationDegrees,
                    MaterialOverride = Материал(new Color("#3a2618"), 0.7f),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
                Фото_предмет = Предмет.Вокруг(фото, new Aabb(new Vector3(-0.13f, -0.16f, -0.02f), new Vector3(0.26f, 0.32f, 0.06f)),
                                              0.06f, "фото");
            }
        }

        _ходики = new Ходики
        {
            Name = "ходики",
            Position = Точка(с, часы.lx, y + часы.y, часы.z),
            RotationDegrees = new Vector3(0, Рыск(часы), 0),
        };
        AddChild(_ходики);

        // календарь: картонка, на ней стопка листков; верхний — сегодняшний
        var лист = new Node3D
        {
            Name = "календарь",
            Position = Точка(с, календарь.lx, y + календарь.y, календарь.z),
            RotationDegrees = new Vector3(0, Рыск(календарь), 0),
        };
        AddChild(лист);
        лист.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.26f, 0.4f, 0.006f) },
            Position = new Vector3(0, 0.02f, -0.006f),
            MaterialOverride = Материал(new Color("#7a2e26"), 0.9f),
        });
        лист.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.21f, 0.24f, 0.012f) },
            Position = new Vector3(0, -0.035f, 0),
            MaterialOverride = Материал(new Color("#ece6d6"), 0.95f),
        });
        // под прицелом — что на листке и на циферблате (слова ставит узел)
        Календарь_предмет = Предмет.Вокруг(лист, new Aabb(new Vector3(-0.13f, -0.18f, -0.01f), new Vector3(0.26f, 0.4f, 0.03f)), 0.08f, "календарь");
        Ходики_предмет = Предмет.Вокруг(_ходики, new Aabb(new Vector3(-0.15f, -0.17f, -0.07f), new Vector3(0.3f, 0.4f, 0.08f)), 0.08f, "ходики");
        _лист_месяц = Строка_листка(лист, 0.14f, "#f2e6c8", 32, 0.0018f);      // по картонке над стопкой
        _лист_число = Строка_листка(лист, -0.02f, "#1e1a18", 96, 0.0016f);
        _лист_неделя = Строка_листка(лист, -0.125f, "#7a2e26", 28, 0.0011f);
        _лист_день = int.MinValue;
    }

    private static Label3D Строка_листка(Node3D лист, float y, string цвет, int шрифт, float пиксель)
    {
        var л = new Label3D
        {
            Position = new Vector3(0, y, 0.0075f),
            Modulate = new Color(цвет),
            FontSize = шрифт,
            PixelSize = пиксель,
            OutlineSize = 0,
            Shaded = true,
            DoubleSided = false,
            AlphaCut = Label3D.AlphaCutMode.Discard,
        };
        лист.AddChild(л);
        return л;
    }

    private Vector3? _окно_комнаты;
    private AudioStreamPlayer3D? _ветер_в_окне;

    /// <summary>Свист в раме окна своей комнаты (`Дом.Экран.Фон.Сквозняк`):
    /// громкость в дБ или null — тихо. Плеер заводится, когда впервые свистит.</summary>
    public void Сквозняк(float? громкость)
    {
        if (_окно_комнаты is not Vector3 где)
            return;
        if (_ветер_в_окне is not null && !IsInstanceValid(_ветер_в_окне))
            _ветер_в_окне = null;
        if (громкость is not float г)
        {
            _ветер_в_окне?.Stop();
            return;
        }
        _ветер_в_окне ??= Звуки.Точка(this, "ветер_в_окне", где, громкость: г, размер: 1.5f, дальше_не: 10f, петля: true);
        _ветер_в_окне.VolumeDb = г;
        if (!_ветер_в_окне.Playing)
            _ветер_в_окне.Play();
    }

    private StandardMaterial3D? _лампа_мат;

    /// <summary>Абажур под потолком (ночь 02.12, блок 10): провод от потолка,
    /// тканевый конус, лампочка — горит, когда есть свет.</summary>
    private void Абажур(Vector3 лампа)
    {
        var ткань = Материал(new Color("#b8763a"), 0.95f);
        ткань.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        float потолок = лампа.Y + 0.25f;
        Меш(Материал(new Color("#1c1a18"), 0.6f), new Vector3(0.008f, 0.2f, 0.008f), new Vector3(лампа.X, потолок - 0.1f, лампа.Z));
        AddChild(new MeshInstance3D
        {
            Name = "абажур",
            Mesh = new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.24f, Height = 0.17f, CapTop = true, CapBottom = false, RadialSegments = 16 },
            Position = new Vector3(лампа.X, потолок - 0.27f, лампа.Z),
            MaterialOverride = ткань,
        });
        _лампа_мат = new StandardMaterial3D
        {
            AlbedoColor = new Color("#f4ead0"),
            EmissionEnabled = true,
            Emission = new Color("#ffd9a0"),
            EmissionEnergyMultiplier = 0f,
        };
        AddChild(new MeshInstance3D
        {
            Name = "лампочка",
            Mesh = new SphereMesh { Radius = 0.04f, Height = 0.09f },
            Position = new Vector3(лампа.X, потолок - 0.36f, лампа.Z),
            MaterialOverride = _лампа_мат,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        // свет — из-под абажура: вниз, а не в потолок
        _лампочка!.Position = new Vector3(лампа.X, потолок - 0.4f, лампа.Z);
        // шнурок от патрона (ночь 02.12, блок 52): дёрнуть — погасить или зажечь
        float низ_шнурка = потолок - 2.6f + 1.6f;
        var шнурок_где = new Vector3(лампа.X + 0.17f, (потолок - 0.3f + низ_шнурка) / 2, лампа.Z);
        Меш(Материал(new Color("#d8d2c0"), 0.9f), new Vector3(0.006f, потолок - 0.3f - низ_шнурка, 0.006f), шнурок_где);
        var грузик = Меш(Материал(new Color("#7a5a2a"), 0.6f), new Vector3(0.025f, 0.05f, 0.025f),
                         new Vector3(лампа.X + 0.17f, низ_шнурка - 0.02f, лампа.Z));
        Шнурок = Предмет.Вокруг(грузик, new Aabb(new Vector3(-0.02f, -0.05f, -0.02f), new Vector3(0.04f, 0.4f, 0.04f)), 0.2f, "шнурок");
    }

    /// <summary>Шнурок лампы своей комнаты (блок 52): подсказку и дело ставит узел.</summary>
    public Предмет? Шнурок { get; private set; }

    /// <summary>Свет в комнате погашен шнурком: тогда и при токе темно (блок 52).</summary>
    public bool Свет_погашен { get; private set; }
    private bool _ток_в_комнате;

    /// <summary>Дёрнуть шнурок: погасить или зажечь; тока нет — щёлкает впустую.</summary>
    public bool Дёрнуть_шнурок()
    {
        Свет_погашен = !Свет_погашен;
        Абажур_свет(_ток_в_комнате);
        return _ток_в_комнате;
    }

    private void Абажур_свет(bool свет)
    {
        _ток_в_комнате = свет;
        bool горит = свет && !Свет_погашен;
        if (_лампа_мат is not null)
            _лампа_мат.EmissionEnergyMultiplier = горит ? 3.0f : 0f;
        if (_лампочка is not null && IsInstanceValid(_лампочка))
            _лампочка.LightEnergy = горит ? 2.4f : 0.0f;
        Патроны_свет(горит);                   // кухня и прихожая (`Мир.Отделка.cs`)
    }

    /// <summary>Стена с окном своей квартиры: середина проёма (в осях заготовки)
    /// и куда стена идёт. Счёт у окна — от неё: сколько внутрь комнаты и сколько
    /// вбок вдоль стены; фасадная или торцевая — всё равно (22.12: прежде занавески,
    /// тряпки и снег умели только торец, а он глухой).</summary>
    private readonly record struct У_окна(float с, float lx, float z, bool вдоль_z)
    {
        public Vector3 Точка(float внутрь, float y, float вбок)
            => вдоль_z ? Мир.Точка(с, lx - внутрь, y, z + вбок) : Мир.Точка(с, lx + вбок, y, z - Mathf.Sign(z) * внутрь);

        /// <summary>Коробка: толщина от стены, высота, длина вдоль стены.</summary>
        public Vector3 Размер(float толщина, float высота, float длина)
            => вдоль_z ? new Vector3(толщина, высота, длина) : new Vector3(длина, высота, толщина);
    }

    /// <summary>Сколько у окна места вбок до поперечных стен — вдоль стены от середины
    /// проёма: перегородка заготовки, что стоит у самой стены с комнатной стороны.</summary>
    private static (float от, float до) Простенки(Заготовка з, У_окна о)
    {
        const float ВНУТРЬ = 0.2f;                  // где висят полотнища
        float от = -10f, до = 10f;
        foreach (var (имя, _, размер, где) in з.коробки)
        {
            if (размер.Y < 1.5f || !(имя.StartsWith("стена", StringComparison.Ordinal) || имя.StartsWith("обои", StringComparison.Ordinal)))
                continue;
            var ц = где.Origin;
            float по = о.вдоль_z ? (о.lx - ц.X) : (о.z - ц.Z) * Mathf.Sign(о.z);
            float вбок = о.вдоль_z ? ц.Z - о.z : ц.X - о.lx;
            var (толщина, длина) = о.вдоль_z ? (размер.X, размер.Z) : (размер.Z, размер.X);
            if (Mathf.Abs(по - ВНУТРЬ) > толщина / 2)
                continue;                           // не доходит до полотнищ
            if (вбок > 0)
                до = Mathf.Min(до, вбок - длина / 2);
            else
                от = Mathf.Max(от, вбок + длина / 2);
        }
        return (от, до);
    }

    private const float ПОЛОТНО_ПОЛОВИНА = 0.235f;      // три складки по 0.17 через 0.15: от середины до края

    /// <summary>Середина раздвинутого полотнища вдоль стены, от середины окна:
    /// сбоку проёма, а где простенок мешает — ближе (спальня двушки).</summary>
    private static float Край_полотна(int знак, float ширина, (float от, float до) место)
    {
        float слева = Mathf.Max(-ширина / 2 - 0.55f, место.от), справа = Mathf.Min(ширина / 2 + 0.55f, место.до);
        return Mathf.Clamp(знак * (ширина / 2 + 0.22f), слева + 0.24f, справа - 0.24f);
    }

    /// <summary>Занавески на окне комнаты (ночь 02.12, блок 10): карниз и два
    /// полотнища по бокам проёма, от карниза почти до пола, на палец в комнату
    /// от стены. <paramref name="место"/> — от и до чего вдоль стены им можно:
    /// у спальни двушки проём упирается в перегородку кладовки, и правое
    /// полотнище без этого висело бы сквозь неё.</summary>
    private void Занавески(У_окна стена, float y, float ширина, (float от, float до) место)
    {
        var ткань = Материал(new Color("#6f7a5c"), 1.0f);
        const float ОТ_СТЕНЫ = 0.11f + 0.07f;       // от середины стены — в комнату
        float низ = 0.35f, верх = ПЕРЕМЫЧКА + 0.25f;
        float слева = Mathf.Max(-ширина / 2 - 0.55f, место.от), справа = Mathf.Min(ширина / 2 + 0.55f, место.до);
        Меш(Материал(new Color("#3b2a1c"), 0.7f), стена.Размер(0.03f, 0.03f, справа - слева),
            стена.Точка(ОТ_СТЕНЫ - 0.02f, y + верх + 0.03f, (слева + справа) / 2));
        _занавески_вдоль_z = стена.вдоль_z;
        _занавески.Clear();
        Шторы_задёрнуты = false;                    // новая жизнь — открыты
        _занавески_было = -1;
        foreach (int знак in new[] { -1, 1 })
        {
            float край = Край_полотна(знак, ширина, место);
            // задёрнутая половина — от края проёма к середине окна (блок 82)
            float к_середине = знак * (ширина / 4);
            // складки: три полосы чуть вперёд-назад
            for (int i = 0; i < 3; i++)
            {
                var открыто = стена.Точка(ОТ_СТЕНЫ + (i % 2) * 0.03f, y + (верх + низ) / 2, край + (i - 1) * 0.15f);
                var закрыто = стена.Точка(ОТ_СТЕНЫ + (i % 2) * 0.03f, y + (верх + низ) / 2, к_середине + (i - 1) * ширина / 6);
                var полотно = Меш(ткань, стена.Размер(0.015f, верх - низ, 0.17f), открыто);
                _занавески.Add((полотно, открыто, закрыто, (ширина / 6 + 0.04f) / 0.17f));
            }
        }
    }

    // Занавески задёргивает сам герой — в колесе у окна (вечер 09.12, автор:
    // «убери шторы, не понимаю зачем для них анимация автоматическая, только
    // если игрок сам захочет их закрыть»). Прежде (ночь 02.12, блок 82) они
    // съезжали сами на ночь и разъезжались утром. Полотна съезжают к середине
    // окна и шире расправляются; раздвинул — назад.
    private readonly List<(MeshInstance3D полотно, Vector3 открыто, Vector3 закрыто, float шире)> _занавески = new();
    private float _занавески_было = -1;

    /// <summary>Задёрнул ли герой шторы своей комнаты (колесо у окна).</summary>
    public bool Шторы_задёрнуты { get; set; }

    /// <summary>Есть ли шторы на этом окне: они только в комнате, на кухне их нет (№ 3 27.12).</summary>
    public bool Шторы_у(Vector3 окно)
        => _занавески.Count > 0 && _окно_комнаты is { } о
           && new Vector2(о.X - окно.X, о.Z - окно.Z).Length() < Дом.Экран.СвоёОкно.ТО_ЖЕ;

    /// <summary>Не заслонено ли это окно шторами (`СвоёОкно.Открыто`).</summary>
    public bool Окно_открыто(Vector3 окно) => Дом.Экран.СвоёОкно.Открыто(Шторы_у(окно), Шторы_задёрнуты);

    /// <summary>Шторы едут к своему месту; зовёт кадр дома, а пока снится — сон.</summary>
    public void Занавески_кадр(double delta)
    {
        float цель = Шторы_задёрнуты ? 1f : 0f;
        if (_занавески_было < 0)
            _занавески_было = цель;
        if (Math.Abs(_занавески_было - цель) < 1e-4 && _занавески_задано)
            return;
        _занавески_было = Mathf.MoveToward(_занавески_было, цель, (float)delta * 0.5f);
        _занавески_задано = true;
        foreach (var (п, открыто, закрыто, шире) in _занавески)
        {
            if (!IsInstanceValid(п))
                continue;
            п.Position = открыто.Lerp(закрыто, _занавески_было);
            float вширь = Mathf.Lerp(1f, шире, _занавески_было);
            п.Scale = _занавески_вдоль_z ? new Vector3(1, 1, вширь) : new Vector3(вширь, 1, 1);
        }
    }
    private bool _занавески_задано, _занавески_вдоль_z;

    /// <summary>Шторы — сразу, без езды (сон: пока глаза закрыты).</summary>
    public void Шторы_сразу(bool задёрнуты)
    {
        Шторы_задёрнуты = задёрнуты;
        _занавески_было = задёрнуты ? 1f : 0f;
        _занавески_задано = false;
        Занавески_кадр(0);
    }

    private readonly List<Node3D> _во_сне_спрятал = new();
    private bool _до_сна_ток;

    /// <summary>Во сне окно чистое: плёнка, одеяло, доски и тряпки у <paramref name="окно"/>
    /// прячутся (`ДомУзел.СонНаяву.cs`), и само стекло — на нём лежали бы отблеск
    /// и иней; лампа не горит. Проснулся — на месте всё, что было видно.</summary>
    public void Окно_во_сне(bool да, Vector3 окно)
    {
        if (!да)
        {
            foreach (var что in _во_сне_спрятал)
                if (IsInstanceValid(что))
                    что.Visible = true;
            _во_сне_спрятал.Clear();
            Абажур_свет(_до_сна_ток);
            return;
        }
        _до_сна_ток = _ток_в_комнате;
        Абажур_свет(false);
        foreach (var что in _построено.Select(п => п.что).Concat(_тряпки.Select(т => (Node3D)т.кусок))
                     .Concat(FindChildren("*glass*", "MeshInstance3D", true, false).OfType<Node3D>()))
            if (IsInstanceValid(что) && что.Visible && В_окне(что, окно))
            {
                что.Visible = false;
                _во_сне_спрятал.Add(что);
            }
    }

    /// <summary>Вещь стоит в окне: её рамка (или сама точка) — у его середины.</summary>
    private static bool В_окне(Node3D что, Vector3 окно)
        => (что is VisualInstance3D в ? new[] { в } : что.FindChildren("*", "VisualInstance3D", true, false).OfType<VisualInstance3D>())
            .Any(в => (в.GlobalTransform * в.GetAabb()).Grow(0.25f).HasPoint(окно));

    /// <summary>Проба: откуда смотреть на окно с занавесками — середина окна
    /// и точка в комнате в двух метрах от него (к лампе).</summary>
    public (Vector3 окно, Vector3 откуда)? Занавески_вид()
    {
        if (_занавески.Count == 0 || _лампочка is null)
            return null;
        var ц = Vector3.Zero;
        foreach (var з in _занавески)
            ц += з.закрыто;
        ц /= _занавески.Count;
        var к = (_лампочка.Position - ц) with { Y = 0 };
        return (ц, ц + к.Normalized() * 2.2f);
    }

    /// <summary>Куда смотрит окно со шторами — поперёк их карниза, на улицу.</summary>
    public Vector3 Занавески_наружу()
        => Занавески_вид() is not var (окно, откуда) ? Vector3.Forward
         : _занавески_вдоль_z ? new Vector3(Mathf.Sign(окно.X - откуда.X), 0, 0) : new Vector3(0, 0, Mathf.Sign(окно.Z - откуда.Z));

    /// <summary>Задёрнуты ли занавески, доля (проба).</summary>
    public float Занавески_доля => _занавески_было;

    /// <summary>Фотография на стене (блок 74): подсказку ставит узел.</summary>
    public Предмет? Фото_предмет { get; private set; }

    private MeshInstance3D? _снег_на_отливе;
    private float _отлив_низ;

    /// <summary>Снег на наружном отливе окна комнаты (ночь 02.12, блок 42):
    /// видно изнутри сквозь стекло, растёт по дням метели (`Фон.Намело`).</summary>
    private void Снег_на_отливе(У_окна стена, float y, float ширина)
    {
        _отлив_низ = y + ПОДОКОННИК;
        _снег_на_отливе = new MeshInstance3D
        {
            Name = "снег_на_отливе",
            Mesh = new BoxMesh { Size = стена.Размер(0.22f, 1f, ширина + 0.1f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#dfe6ec"), Roughness = 1f },
            Position = стена.Точка(-0.2f, y + ПОДОКОННИК, 0f),
            Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_снег_на_отливе);
    }

    private readonly List<(MeshInstance3D кусок, int сторона)> _тряпки = new();

    /// <summary>Середина окна своей комнаты на высоте глаз — пробе: встать и смотреть.</summary>
    public Vector3? Окно_комнаты => _окно_комнаты;

    /// <summary>Куда от окна своей комнаты — в комнату (по полу) — пробе.</summary>
    public Vector3 Окно_комнаты_внутрь { get; private set; } = Vector3.Back;

    /// <summary>
    /// Тряпки в раме окна своей комнаты (ночь 11.12): «заткнуть щели» играется сценкой,
    /// а в окне потом не было видно, чем заткнули. Теперь — жгуты старых простыней
    /// у рамы с комнатной стороны: по низу и бокам, на втором уровне утепления —
    /// и поверху. Комками разной толщины и трёх оттенков, не ровным брусом.
    /// Строятся скрытыми; видно — по `Тряпки_в_раме(сторон)`.
    /// </summary>
    private void Тряпки_построить(У_окна стена, float y, float ширина)
    {
        _тряпки.Clear();
        Окно_комнаты_внутрь = (стена.Точка(1f, y, 0f) - стена.Точка(0f, y, 0f)).Normalized();
        var цвета = new[] { Материал(new Color("#cfc8b8"), 1f), Материал(new Color("#b3ac9c"), 1f), Материал(new Color("#ddd6c8"), 1f) };
        // у стены изнутри: комнатная сторона стены — на 0.11 от её середины, глубже
        // тряпок не видно (первая проба ставила их на 0.07 — в стене); торчат на 3–4 см
        const float ВНУТРЬ = 0.125f;
        float низ = y + ПОДОКОННИК + 0.025f, верх = y + ПЕРЕМЫЧКА - 0.025f;
        float длина = ширина - 0.06f;
        int n = Math.Max(4, (int)(длина / 0.16f));
        for (int i = 0; i < n; i++)
        {
            float вбок = -длина / 2 + (i + 0.5f) * длина / n;
            float толще = 1f + 0.22f * (i * 7 % 3 - 1);          // комками: толще, тоньше
            var размер = стена.Размер(0.045f * толще, 0.045f * толще, длина / n + 0.02f);
            _тряпки.Add((Меш(цвета[i % 3], размер, стена.Точка(ВНУТРЬ, низ, вбок)), 0));
            _тряпки.Add((Меш(цвета[(i + 1) % 3], размер, стена.Точка(ВНУТРЬ, верх, вбок)), 3));
        }
        int m = Math.Max(5, (int)((верх - низ) / 0.18f));
        foreach (int знак in new[] { -1, 1 })
            for (int i = 0; i < m; i++)
            {
                float yy = низ + (i + 0.5f) * (верх - низ) / m;
                float толще = 1f + 0.22f * ((i * 5 + (знак > 0 ? 1 : 0)) % 3 - 1);
                var размер = new Vector3(0.045f * толще, (верх - низ) / m + 0.02f, 0.045f * толще);
                _тряпки.Add((Меш(цвета[(i + 2) % 3], размер, стена.Точка(ВНУТРЬ, yy, знак * (ширина / 2 - 0.03f))), знак < 0 ? 1 : 2));
            }
        foreach (var (кусок, _) in _тряпки)
        {
            кусок.Visible = false;
            кусок.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }

    /// <summary>Пробе: сколько кусков тряпок видно и где первый.</summary>
    public string Тряпки_пробе()
    {
        int видно = 0, всего = 0;
        Vector3? первый = null;
        foreach (var (кусок, _) in _тряпки)
            if (IsInstanceValid(кусок))
            {
                всего++;
                if (кусок.IsVisibleInTree())
                {
                    видно++;
                    первый ??= кусок.GlobalPosition;
                }
            }
        return $"видно {видно} из {всего}, первый {первый}, окно {_окно_комнаты}, внутрь {Окно_комнаты_внутрь}";
    }

    /// <summary>Сколько сторон рамы своей комнаты набито (`Фон.Тряпки_в_раме`): 0 — нет,
    /// 3 — низ и бока, 4 — и верх.</summary>
    public void Тряпки_в_раме(int сторон)
    {
        foreach (var (кусок, сторона) in _тряпки)
            if (IsInstanceValid(кусок))
                кусок.Visible = сторон >= 3 && (сторона != 3 || сторон >= 4);
    }

    /// <summary>Сколько снега на отливе, метров (0 — нет).</summary>
    public void Снег_на_отливе(double высота)
    {
        if (_снег_на_отливе is null || !IsInstanceValid(_снег_на_отливе))
            return;
        _снег_на_отливе.Visible = высота > 0.005;
        _снег_на_отливе.Scale = new Vector3(1, (float)Math.Max(высота, 0.01), 1);
        _снег_на_отливе.Position = _снег_на_отливе.Position with { Y = _отлив_низ + (float)высота / 2 };
    }

    /// <summary>Что на листке календаря (проба).</summary>
    public string Календарь_словами()
        => _лист_число is null ? "нет" : $"{_лист_число.Text} {_лист_месяц?.Text}, {_лист_неделя?.Text}";

    /// <summary>Часы героя (от полуночи) и его день — стрелкам и календарю.</summary>
    public void Час_квартиры(double час, int день, bool ходики_идут = true)
    {
        if (_ходики is null || !IsInstanceValid(_ходики))
            return;
        _ходики.Идти(ходики_идут);
        _ходики.Час(час);
        Занавески_кадр(GetProcessDeltaTime());   // задёргивает и раздвигает герой (вечер 09.12)
        if (день == _лист_день || _лист_число is null)
            return;
        _лист_день = день;
        var л = Дом.Экран.Календарь.На_день(день);
        _лист_число!.Text = л.число.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _лист_месяц!.Text = л.месяц;
        _лист_неделя!.Text = л.день_недели;
    }
}
