// Поле сценки мини-игры в объёме (план ночи 05.12, п. 4; автор: «сделай мини
// игры не 2д а 3д»). Логика сценок прежняя — `Дом.Экран.Кухня`, `Руками`,
// `Замки`, поле 1.6 × 1, проверяется ботами в консоли; здесь поле лежит
// в своём маленьком мире (`SubViewport` со своим World3D): столом — камера
// сверху наискось (готовка, волок) — или стеной — камера спереди (рама,
// доска на козлах, дверь, замок, решётка, гермодверь).
//
// Рисуется «сразу»: каждый кадр сценка заново ставит фигуры — шар (эллипсоид),
// цилиндр, брус, палку, шестигранник — из пула, лишние прячутся. Свет — лампа
// сверху сбоку с тенью, мягкий заполняющий; подсветка того, куда действовать, —
// фигуры со свечением (`свет`).
//
// Оси доски: x — по полю вправо (середина поля — ноль), y — вверх по экрану
// (поле y вниз), z — к зрителю (над столом — вверх). `П(x, y, h)` переводит
// точку поля на высоте h. Мышь — луч камеры в плоскость доски на высоте
// руки (`Поле_под`): у стола предмет выше плоскости сдвинулся бы под рукой.
//
// Вечер 10.12 (автор: «мини-игры кажутся колхозными»; план вечера О2): поле —
// на весь экран и рисуется в разрешении зерна мира (`StretchShrink` — тот же
// пиксельный вид, что у мира, и в разы дешевле); под полем — стол или стена
// с текстурой (`Основа`), а не плоский цвет; на события сценки — частицы
// и толчок камеры (`Дом.Экран.Сок`, `Отдать`); подсветка «сюда» тише,
// когда сценка знакома (`Подсветка`). Камера чуть дышит — рука держит,
// а не штатив. Мышь и подписи переводятся с учётом зерна (`Поле_под`, `На_окне`).

using Godot;
using System.Collections.Generic;
using Дом.Экран;

namespace Дом.Годот;

public partial class Стол3D : SubViewportContainer
{
    public enum Вид { СТОЛ, СТЕНА, ВЕРСТАК }

    /// <summary>Камера стола: высота и отступ к зрителю, угол обзора — поле 1.6 × 1
    /// целиком при соотношении окна 1.6 (с запасом на то, что торчит над столом).</summary>
    public static readonly Vector3 КАМЕРА_СТОЛА = new(Дом.Экран.ВещиНаДоске.ГЛАЗ_СТОЛА.X, Дом.Экран.ВещиНаДоске.ГЛАЗ_СТОЛА.Z, -Дом.Экран.ВещиНаДоске.ГЛАЗ_СТОЛА.Y);
    public const float FOV_СТОЛА = 36f;      // во весь экран (вечер 10.12): вокруг поля виден стол
    public static readonly Vector3 КАМЕРА_СТЕНЫ = new(Дом.Экран.ВещиНаДоске.ГЛАЗ_СТЕНЫ.X, Дом.Экран.ВещиНаДоске.ГЛАЗ_СТЕНЫ.Y, Дом.Экран.ВещиНаДоске.ГЛАЗ_СТЕНЫ.Z);
    public const float FOV_СТЕНЫ = 35f;

    private SubViewport _вид = null!;
    private Camera3D _камера = null!;
    private Node3D _доска = null!;
    private Вид _как = Вид.СТОЛ;
    private bool _готов;

    private const int ШАР = 0, ЦИЛИНДР = 1, БРУС = 2, ШЕСТЬ = 3, КЛУБ = 4;
    private static readonly Mesh[] МЕШИ =
    {
        new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 24, Rings = 12 },
        new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1f, RadialSegments = 20, Rings = 1 },
        new BoxMesh { Size = Vector3.One },
        new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1f, RadialSegments = 6, Rings = 1 },
        new QuadMesh { Size = Vector2.One },
    };
    private readonly List<MeshInstance3D>[] _пул = { new(), new(), new(), new(), new() };
    private readonly int[] _занято = new int[5];
    private readonly Dictionary<long, StandardMaterial3D> _краски = new();

    // ---- сок (вечер 10.12) ----
    /// <summary>Подсветка «сюда»: 1 — полная; знакомая сценка — тише (`Сок.Подсветка`).</summary>
    public float Подсветка { get; set; } = 1f;
    private Transform3D _камера_база = Transform3D.Identity;
    private float _толчок;
    private Godot.Environment _среда = null!;
    private DirectionalLight3D _лампа = null!;
    private OmniLight3D _сбоку = null!;
    private double _часы;
    private readonly RandomNumberGenerator _сл = new();
    private struct Частица
    {
        public Vector3 где, скорость, ось;
        public float жить, всего, размер, угол;
        public Color цвет;
        public ВидЧастицы вид;
        public bool лежит;
    }
    private readonly List<Частица> _частицы = new();
    private MeshInstance3D? _основа;
    private bool _основа_в_кадре;
    private StandardMaterial3D? _дерево, _штукатурка;
    private static NoiseTexture2D? _зерно_материала;

    /// <summary>Модели вещей (нож, доска, молоток…) — пул копий по пути файла
    /// и рамка модели в её осях; файла нет — `есть` ложно, и сценка рисует
    /// вещь фигурами, как прежде.</summary>
    private sealed class Модели
    {
        public PackedScene? сцена;
        public Aabb рамка;
        public string часть = "";
        public System.Numerics.Vector3[]? края;
        public readonly List<Node3D> пул = new();
        public int занято;
    }
    private readonly Dictionary<string, Модели> _модели = new(System.StringComparer.Ordinal);

    /// <summary>Фигур в кадре — сколько поставлено (проба).</summary>
    public int Фигур => _занято[0] + _занято[1] + _занято[2] + _занято[3] + _занято[4] + _тел + _ломоть + _клубней + _брусков + _стволов;

    /// <summary>Моделей в кадре — по файлу (проба).</summary>
    public string Моделей()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var (путь, м) in _модели)
            if (м.занято > 0)
                sb.Append(sb.Length > 0 ? ", " : "").Append(путь[(путь.LastIndexOf('/') + 1)..]).Append(м.занято > 1 ? $"×{м.занято}" : "");
        return sb.Length == 0 ? "моделей нет" : sb.ToString();
    }
    public Вид Как => _как;

    public override void _Ready()
    {
        Stretch = true;
        MouseFilter = MouseFilterEnum.Ignore;
        _вид = new SubViewport
        {
            OwnWorld3D = true,
            Msaa3D = Viewport.Msaa.Disabled,      // зерно мира — без сглаживания, как мир
            RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible,
            HandleInputLocally = false,
            // всё рядом с глазами: упрощённых сеток (LOD) не брать — у гнутой двери они теряли сами складки
            MeshLodThreshold = 0f,
        };
        AddChild(_вид);
        var среда = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.05f, 0.045f, 0.04f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.62f, 0.6f, 0.56f),
            AmbientLightEnergy = 0.5f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        _вид.AddChild(new WorldEnvironment { Environment = среда });
        _среда = среда;
        var лампа = _лампа = new DirectionalLight3D
        {
            ShadowEnabled = true,
            DirectionalShadowMaxDistance = 6f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            LightEnergy = 1.15f,
            LightColor = new Color(1f, 0.95f, 0.86f),
            RotationDegrees = new Vector3(-58, -32, 0),
        };
        _вид.AddChild(лампа);
        _вид.AddChild(_сбоку = new OmniLight3D
        {
            OmniRange = 5f,
            LightEnergy = 0.45f,
            LightColor = new Color(1f, 0.86f, 0.68f),
            Position = new Vector3(0.9f, 1.3f, 1.2f),
        });
        TextureFilter = TextureFilterEnum.Nearest;     // зерно — квадратами, не мылом
        _сл.Seed = 1012;
        _камера = new Camera3D { Current = true };
        _вид.AddChild(_камера);
        _доска = new Node3D();
        _вид.AddChild(_доска);
        _готов = true;
        Поставить(Вид.СТОЛ);
    }

    /// <summary>Повернуть доску и камеру: столом (доска лежит, z — вверх) или стеной.</summary>
    private void Поставить(Вид как)
    {
        _как = как;
        if (как == Вид.СТОЛ)
        {
            _доска.Rotation = new Vector3(-Mathf.Pi / 2, 0, 0);
            _камера.Fov = FOV_СТОЛА;
            _камера.LookAtFromPosition(КАМЕРА_СТОЛА, new Vector3(0, 0, 0.06f), Vector3.Up);
        }
        else if (как == Вид.ВЕРСТАК)
        {
            // оси — как у стены, а глаз над табуретом: видно и верх бруса, и пол под ним
            _доска.Rotation = Vector3.Zero;
            _камера.Fov = FOV_СТЕНЫ;
            var (глаз, куда) = (Пила.ГЛАЗ, Пила.ВЗГЛЯД);
            _камера.LookAtFromPosition(new Vector3(глаз.X, глаз.Y, глаз.Z), new Vector3(куда.X, куда.Y, куда.Z), Vector3.Up);
        }
        else
        {
            _доска.Rotation = Vector3.Zero;
            _камера.Fov = FOV_СТЕНЫ;
            if (_подход is { } п)
                _камера.LookAtFromPosition(new Vector3(п.глаз.X, п.глаз.Y, п.глаз.Z), new Vector3(п.куда.X, п.куда.Y, п.куда.Z), Vector3.Up);
            else
                _камера.LookAtFromPosition(КАМЕРА_СТЕНЫ, new Vector3(0, 0.02f, 0), Vector3.Up);
        }
        _камера_база = _камера.Transform;
    }

    private Дом.Экран.ВещиНаДоске.Подход? _подход;

    /// <summary>Стена ближе или как обычно (null): у мелкой вещи камера подходит к ней. Звать до <see cref="Начать"/>.</summary>
    public void Подойти(Дом.Экран.ВещиНаДоске.Подход? куда)
    {
        if (куда == _подход)
            return;
        _подход = куда;
        if (_готов)
            Поставить(_как);
    }

    /// <summary>Кадр сдвинут на столько поля (минус — вверх): вещь выше кадра делают по частям (`Дом.Экран.Переезд`).
    /// Едет доска, а не глаз: свет и всё, что на ней, остаются на своих местах, и мышь ищет поле там же.</summary>
    public void Сдвинуть(float y)
    {
        if (_готов)
            _доска.Position = new Vector3(0, y, 0);
    }

    /// <summary>Начать кадр: все фигуры — снова в пул.</summary>
    public void Начать(Вид как)
    {
        if (!_готов)
            return;
        _доска.Position = Vector3.Zero;
        if (как != _как)
            Поставить(как);
        Камера_кадр();
        _основа_в_кадре = false;
        System.Array.Clear(_занято);
        _тел = 0;
        _ломоть = 0;
        _белок_виден = false;
        _клубней = 0;
        _брусков = 0;
        _стволов = 0;
        if (_масло is not null)
            _масло.Visible = false;
        if (_жар is not null)
            _жар.Visible = false;
        foreach (var м in _модели.Values)
            м.занято = 0;
        _правых = _левых = 0;
        _пол = null;
        Шов_начать();
        Верёвки_начать();
        Окно_сначала();
    }

    /// <summary>Кончить кадр: что не поставлено в этом кадре — спрятать.</summary>
    public void Кончить()
    {
        Частицы_кадр();
        Окно_кончить();
        if (_основа is not null)
            _основа.Visible = _основа_в_кадре;
        for (int ф = 0; ф < _пул.Length; ф++)
            for (int i = _занято[ф]; i < _пул[ф].Count; i++)
                _пул[ф][i].Visible = false;
        foreach (var м in _модели.Values)
            for (int i = м.занято; i < м.пул.Count; i++)
                м.пул[i].Visible = false;
        for (int i = _тел; i < _телом.Count; i++)
            _телом[i].Visible = false;
        if (_белок is not null)
            _белок.Visible = _белок_виден;
        for (int i = _ломоть; i < _ломти.Count; i++)
            _ломти[i].узел.Visible = false;
        for (int i = _клубней; i < _клубни.Count; i++)
            _клубни[i].узел.Visible = false;
        for (int i = _брусков; i < _бруски.Count; i++)
            _бруски[i].узел.Visible = false;
        Стволы_кончить();
        Шов_кончить();
        Следы_кончить();
        Верёвки_кончить();
        for (int i = _правых; i < _правые.Count; i++)
            _правые[i].узел.Visible = false;
        for (int i = _левых; i < _левые.Count; i++)
            _левые[i].узел.Visible = false;
    }

    // ---- руки ----

    private sealed class Рука3D
    {
        public Кисть3D узел = null!;
        public ПозаКисти поза;
    }

    private readonly List<Рука3D> _правые = new(), _левые = new();
    private int _правых, _левых;
    /// <summary>За сколько секунд пальцы переходят из хвата в хват.</summary>
    private const float ПАЛЬЦЫ_С = 0.07f;

    /// <summary>Кисть героя на доске (`РукаСценки`): появилась — сразу в позе, меняет хват —
    /// пальцы переходят, а не скачут; держит — чуть живёт. Рукава за ней нет.</summary>
    public void Рукой(Transform3D т, in ПозаКисти поза, bool левая, Vector3 к_локтю)
    {
        if (!_готов)
            return;
        var пул = левая ? _левые : _правые;
        int i = левая ? _левых++ : _правых++;
        if (i == пул.Count)
        {
            if (Кисть3D.Создать(левая, поза) is not { } новая)
                return;
            новая.Visible = false;
            новая.По_кисть();
            _доска.AddChild(новая);
            пул.Add(new Рука3D { узел = новая, поза = поза });
        }
        else if (i > пул.Count)
            return;
        var р = пул[i];
        р.поза = р.узел.Visible ? ПозаКисти.Между(р.поза, поза, 1f - Mathf.Exp(-(float)GetProcessDeltaTime() / ПАЛЬЦЫ_С)) : поза;
        р.узел.Visible = true;
        р.узел.Transform = т;
        р.узел.Поставить(Кисть.Живая(р.поза, Time.GetTicksMsec() * 0.001f));
        р.узел.Локоть(к_локтю);
    }

    // ---- модели ----

    private Модели Файл(string путь)
    {
        if (_модели.TryGetValue(путь, out var м))
            return м;
        м = new Модели();
        // «файл#часть» — из файла берётся одна часть (в луке автора их девять)
        int решётка = путь.IndexOf('#');
        м.часть = решётка < 0 ? "" : путь[(решётка + 1)..];
        string файл = решётка < 0 ? путь : путь[..решётка];
        if (ResourceLoader.Exists(файл) && GD.Load<PackedScene>(файл) is { } сцена)
        {
            м.сцена = сцена;
            var корень = сцена.Instantiate<Node3D>();
            bool первая = true;
            var меши = new List<(MeshInstance3D, Transform3D)>();
            if (корень is MeshInstance3D сам && сам.Mesh is not null)
                меши.Add((сам, Transform3D.Identity));
            меши.AddRange(Меши(корень, Transform3D.Identity));
            foreach (var (меш, т) in меши)
            {
                if (!Часть(меш, м.часть))
                    continue;
                var р = т * меш.GetAabb();
                м.рамка = первая ? р : м.рамка.Merge(р);
                первая = false;
            }
            корень.Free();
            if (первая)
                м.сцена = null;     // в файле нет ни одного меша — рисовать фигурами
        }
        _модели[путь] = м;
        return м;
    }

    private static bool Часть(MeshInstance3D меш, string часть)
        => часть.Length == 0 || ((string)меш.Name).Contains(часть, System.StringComparison.Ordinal);

    private static IEnumerable<(MeshInstance3D, Transform3D)> Меши(Node узел, Transform3D выше)
    {
        foreach (var ребёнок in узел.GetChildren())
        {
            var т = ребёнок is Node3D н ? выше * н.Transform : выше;
            if (ребёнок is MeshInstance3D меш && меш.Mesh is not null)
                yield return (меш, т);
            foreach (var x in Меши(ребёнок, т))
                yield return x;
        }
    }

    /// <summary>Рамка модели в её осях (null — файла нет).</summary>
    public Aabb? Рамка(string путь)
        => _готов && Файл(путь) is { сцена: not null } м ? м.рамка : null;

    /// <summary>Крайние точки модели в её осях (`НадПолом.Края`): по ним видно, не ушла ли вещь в пол.
    /// Считаются один раз — вершины у файла не меняются.</summary>
    public System.Numerics.Vector3[] Края(string путь)
    {
        if (!_готов || Файл(путь) is not { сцена: { } сцена } м)
            return System.Array.Empty<System.Numerics.Vector3>();
        if (м.края is null)
        {
            var точки = new List<System.Numerics.Vector3>();
            var корень = сцена.Instantiate<Node3D>();
            foreach (var (меш, т) in Меши(корень, Transform3D.Identity))
                if (Часть(меш, м.часть))
                    foreach (var в in меш.Mesh.GetFaces())
                    {
                        var г = т * в;
                        точки.Add(new System.Numerics.Vector3(г.X, г.Y, г.Z));
                    }
            корень.Free();
            м.края = Дом.Экран.НадПолом.Края(точки);
        }
        return м.края;
    }

    /// <summary>Поставить модель в осях доски; false — файла нет (рисуй фигурами).</summary>
    public bool Модель(string путь, Transform3D т, Color? налёт = null)
    {
        if (!_готов || Файл(путь) is not { сцена: { } сцена } м)
            return false;
        if (м.занято == м.пул.Count)
        {
            var н = сцена.Instantiate<Node3D>();
            if (м.часть.Length > 0)
                foreach (var (меш, _) in Меши(н, Transform3D.Identity))
                    меш.Visible = Часть(меш, м.часть);
            _доска.AddChild(н);
            м.пул.Add(н);
        }
        var копия = м.пул[м.занято++];
        копия.Visible = true;
        копия.Transform = т;
        // налёт — краска поверх своей (лом красным: чёрный на тёмной двери пропадал)
        var поверх = налёт is { } ц ? Налёт(ц) : null;
        if (копия.GetMeta("nalyot", "").AsString() != (поверх is null ? "" : ц_ключ(налёт!.Value)))
        {
            копия.SetMeta("nalyot", поверх is null ? "" : ц_ключ(налёт!.Value));
            foreach (var (меш, _) in Меши(копия, Transform3D.Identity))
                меш.MaterialOverlay = поверх;
        }
        return true;
    }

    private readonly Dictionary<Node3D, MeshInstance3D> _гнутые = new();

    /// <summary>Согнуть последнюю поставленную копию модели: вес формы (BlendShape) от нуля до единицы.</summary>
    public void Гнуть(string путь, StringName форма, float вес)
    {
        if (!_готов || Файл(путь) is not { сцена: not null } м || м.занято == 0)
            return;
        var копия = м.пул[м.занято - 1];
        if (!_гнутые.TryGetValue(копия, out var меш))
        {
            foreach (var (свой, _) in Меши(копия, Transform3D.Identity))
                меш = свой;
            if (меш is null)
                return;
            _гнутые[копия] = меш;
        }
        int какая = меш.FindBlendShapeByName(форма);
        if (какая >= 0)
            меш.SetBlendShapeValue(какая, вес);
    }

    private static string ц_ключ(Color ц) => ц.ToHtml();

    // ---- срезанное (пересмотр мини-игр 24.12) ----

    private readonly Dictionary<string, ArrayMesh> _тела = new(System.StringComparer.Ordinal);
    private readonly List<MeshInstance3D> _телом = new();
    private int _тел;
    private readonly Dictionary<string, StandardMaterial3D> _срезы = new(System.StringComparer.Ordinal);

    /// <summary>Чем обтянут и каков внутри продукт, что режут: шкурка развёрткой (вдоль × кругом)
    /// и лист срезов `клеток` × `клеток` — по месту вдоль; <paramref name="от"/> и
    /// <paramref name="длина"/> — где целый продукт. Нет картинок — цветом.</summary>
    public readonly record struct Облик(string? шкуркой, string? срезы, int клеток, float от, float длина);

    /// <summary>
    /// Продукт или ломтик — телом вращения вокруг своей X: от <paramref name="x0"/>
    /// до <paramref name="x1"/> толщиной <paramref name="R"/>, концы срезаны наискось
    /// на <paramref name="к0"/> и <paramref name="к1"/> (сдвиг по X на всю толщину).
    /// <paramref name="концы"/> — рисовать ли левый и правый срез; срез — картинкой,
    /// а нет её — цветом мякоти. <paramref name="ключ"/> — что это за продукт: сетка
    /// одинаковых кусков строится раз. <paramref name="облик"/> — картинки продукта по месту:
    /// каждый ломтик со своим срезом; <paramref name="бок"/> — каков бок в этом месте и с этой
    /// стороны (`ФормаПродукта.Бок`): нет — ровный, круглый; <paramref name="грани"/> — сколько на нём плоских полос.
    /// </summary>
    public void Тело(string ключ, Transform3D т, float x0, float x1, System.Func<float, float> R, float к0, float к1,
                     (bool от, bool до) концы, Color шкурка, string? картинка, Color мякоть, Облик облик = default,
                     System.Func<float, float, float>? бок = null, int грани = 0)
    {
        if (!_готов || x1 - x0 < 1e-4f)
            return;
        string имя = System.FormattableString.Invariant($"{ключ}|{x0:0.000}|{x1:0.000}|{к0:0.000}|{к1:0.000}|{концы.от}|{концы.до}");
        if (!_тела.TryGetValue(имя, out var сетка))
        {
            if (_тела.Count > 200)
                _тела.Clear();
            _тела[имя] = сетка = Тело_сеткой(x0, x1, R, к0, к1, концы, облик, бок, грани);
        }
        if (_тел == _телом.Count)
        {
            var н = new MeshInstance3D();
            _доска.AddChild(н);
            _телом.Add(н);
        }
        var м = _телом[_тел++];
        м.Visible = true;
        м.Mesh = сетка;
        м.Transform = т;
        м.SetSurfaceOverrideMaterial(0, Шкура(шкурка, облик.шкуркой));
        if (сетка.GetSurfaceCount() > 1)
            м.SetSurfaceOverrideMaterial(1, Срезом(облик.срезы ?? картинка, мякоть));
    }

    private const int ТЕЛО_КРУГОМ = 40, ТЕЛО_ВДОЛЬ = 32;

    private static ArrayMesh Тело_сеткой(float x0, float x1, System.Func<float, float> R, float к0, float к1, (bool от, bool до) концы, Облик облик,
                                        System.Func<float, float, float>? бок, int грани)
    {
        // место вдоль целого продукта, 0..1: по нему и шкурка, и какой срез
        float Место(float x) => облик.длина > 0 ? Mathf.Clamp((x - облик.от) / облик.длина, 0f, 1f) : (x - x0) / (x1 - x0);
        // точка тела: доля вдоль u, угол а; у концов сечение наискось
        Vector3 Точка(float u, float а)
        {
            float x = Mathf.Lerp(x0, x1, u), r = R(x) * (бок?.Invoke(x, а) ?? 1f), c = Mathf.Cos(а);
            return new Vector3(x + c * Mathf.Lerp(к0, к1, u) / 2, c * r, Mathf.Sin(а) * r);
        }
        // у чищеного полосы от ножа сходятся ребром: каждая — своей гранью
        int граней = бок is null ? 0 : грани, кругом = граней > 0 ? 64 : ТЕЛО_КРУГОМ;
        var сетка = new ArrayMesh();
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < ТЕЛО_ВДОЛЬ; i++)
            for (int k = 0; k < кругом; k++)
            {
                ст.SetSmoothGroup(граней > 0 ? (uint)Дом.Экран.ФормаПродукта.Полоса(Mathf.Tau * (k + 0.5f) / кругом) : 0u);
                // к концам — чаще: там тело скругляется
                float u0 = 0.5f - 0.5f * Mathf.Cos(Mathf.Pi * i / ТЕЛО_ВДОЛЬ), u1 = 0.5f - 0.5f * Mathf.Cos(Mathf.Pi * (i + 1f) / ТЕЛО_ВДОЛЬ);
                float а0 = Mathf.Tau * k / кругом, а1 = Mathf.Tau * ((k + 1) % кругом) / кругом;
                // у шва угол снова нулевой, а картинка доходит до своего края
                float v0 = k / (float)кругом, v1 = (k + 1f) / кругом;
                foreach (var (u, а, v) in new[] { (u0, а0, v0), (u1, а1, v1), (u1, а0, v0), (u0, а0, v0), (u0, а1, v1), (u1, а1, v1) })
                {
                    ст.SetUV(new Vector2(Место(Mathf.Lerp(x0, x1, u)), v));
                    ст.AddVertex(Точка(u, а));
                }
            }
        ст.GenerateNormals();
        ст.Commit(сетка);
        if (концы.от || концы.до)
        {
            var кр = new SurfaceTool();
            кр.Begin(Mesh.PrimitiveType.Triangles);
            foreach (var (есть, u, наружу) in new[] { (концы.от, 0f, -1f), (концы.до, 1f, 1f) })
            {
                if (!есть)
                    continue;
                var ц = new Vector3(Mathf.Lerp(x0, x1, u) + наружу * 0.0005f, 0, 0);
                кр.SetNormal(new Vector3(наружу, 0, 0));
                int n = Mathf.Max(1, облик.клеток), клетка = Mathf.Clamp((int)(Место(Mathf.Lerp(x0, x1, u)) * n * n), 0, n * n - 1);
                Vector2 Клеткой(float a, float b) => new((клетка % n + a) / n, (клетка / n + b) / n);
                for (int k = 0; k < кругом; k++)
                {
                    float а0 = Mathf.Tau * k / кругом, а1 = Mathf.Tau * (k + 1) / кругом;
                    foreach (float? а in new float?[] { null, а0, а1 })
                    {
                        кр.SetUV(а is { } у ? Клеткой(0.5f + 0.48f * Mathf.Cos(у), 0.5f + 0.48f * Mathf.Sin(у)) : Клеткой(0.5f, 0.5f));
                        кр.AddVertex(а is { } в ? Точка(u, в) + new Vector3(наружу * 0.0005f, 0, 0) : ц);
                    }
                }
            }
            кр.Commit(сетка);
        }
        return сетка;
    }

    /// <summary>Шкурка: чуть блестит, видна с обеих сторон.</summary>
    private StandardMaterial3D Шкура(Color ц, string? картинка = null)
    {
        string к = картинка ?? "шкурка" + ц_ключ(ц);
        if (!_срезы.TryGetValue(к, out var м))
        {
            var т = картинка is not null && ResourceLoader.Exists(картинка) ? GD.Load<Texture2D>(картинка) : null;
            _срезы[к] = м = new StandardMaterial3D
            {
                AlbedoColor = т is null ? ц : Colors.White,
                AlbedoTexture = т,
                Roughness = 0.42f,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            };
        }
        return м;
    }

    private StandardMaterial3D Срезом(string? картинка, Color мякоть)
    {
        string к = картинка ?? "мякоть" + ц_ключ(мякоть);
        if (!_срезы.TryGetValue(к, out var м))
        {
            var т = картинка is not null && ResourceLoader.Exists(картинка) ? GD.Load<Texture2D>(картинка) : null;
            _срезы[к] = м = new StandardMaterial3D
            {
                AlbedoColor = т is null ? мякоть : Colors.White,
                AlbedoTexture = т,
                Roughness = 0.5f,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            };
        }
        return м;
    }

    // ---- клубень, который чистят (24.12, пересмотр мини-игр 2.1) ----

    /// <summary>Каков клубень сейчас: сколько снято с каждой полосы от её начала, где
    /// островки, гнилой ли и вырезано ли пятно; <paramref name="номер"/> — своя форма;
    /// <paramref name="глубоко"/> — насколько глубоко взял нож на каждой полосе: там клубень стёсан.</summary>
    public readonly record struct Клубень(int номер, Vector3 полуоси, float[] снято, float[] островки, float[] глубоко, bool гнилой, bool вырезан, Color кожура, Color мякоть);

    private readonly List<(MeshInstance3D узел, ShaderMaterial м)> _клубни = new();
    private readonly Dictionary<int, ArrayMesh> _клубнем = new();
    private Shader? _чищеный;
    private int _клубней;
    private static readonly StringName П_ПОЛОС = "cut", П_ОСТРОВ = "weak", П_ГЛУБОКО = "deep_cut", П_ГНИЛЬ = "rotten", П_ДЫРА = "hole", П_КОЖА = "skin_col", П_МЯКОТЬ = "flesh_col",
                                       П_ПОЛУОСИ = "half_size", П_НОМЕР = "seed";

    /// <summary>Клубень длинной осью вдоль Y места: кожура с глазками, снятые полосы —
    /// плоскими гранями, как после ножа, с рваным краем.</summary>
    public void Клубнем(Клубень к, Transform3D место)
    {
        if (!_готов)
            return;
        if (!_клубнем.TryGetValue(к.номер, out var сетка))
            _клубнем[к.номер] = сетка = Клубнем_сеткой(к.номер);
        if (_клубней == _клубни.Count)
        {
            _чищеный ??= new Shader { Code = ЧИЩЕНЫЙ };
            var н = new MeshInstance3D();
            var м_ = new ShaderMaterial { Shader = _чищеный };
            н.MaterialOverride = м_;
            _доска.AddChild(н);
            _клубни.Add((н, м_));
        }
        var (узел, м) = _клубни[_клубней++];
        узел.Visible = true;
        узел.Mesh = сетка;
        узел.Transform = место * new Transform3D(Basis.Identity.Scaled(к.полуоси), Vector3.Zero);
        м.SetShaderParameter(П_ПОЛОС, к.снято);
        м.SetShaderParameter(П_ОСТРОВ, к.островки);
        м.SetShaderParameter(П_ГЛУБОКО, к.глубоко);
        м.SetShaderParameter(П_ГНИЛЬ, к.гнилой ? 1f : 0f);
        м.SetShaderParameter(П_ДЫРА, к.вырезан ? 1f : 0f);
        м.SetShaderParameter(П_КОЖА, к.кожура);
        м.SetShaderParameter(П_МЯКОТЬ, к.мякоть);
        м.SetShaderParameter(П_ПОЛУОСИ, к.полуоси);
        м.SetShaderParameter(П_НОМЕР, (float)к.номер);
    }

    /// <summary>Шар радиусом 1 с буграми: у каждого номера свои.</summary>
    private static ArrayMesh Клубнем_сеткой(int номер)
    {
        const int КРУГОМ = 48, ВДОЛЬ = 32;
        Vector3 Точка(int i, int k)
        {
            float ш = Mathf.Pi * i / ВДОЛЬ, а = Mathf.Tau * (k % КРУГОМ) / КРУГОМ;
            var н = new Vector3(Mathf.Sin(ш) * Mathf.Sin(а), Mathf.Cos(ш), Mathf.Sin(ш) * Mathf.Cos(а));
            float тоньше = Дом.Экран.ФормаПродукта.Уже(номер, н.Y);              // один конец чуть уже
            return new Vector3(н.X * тоньше, н.Y, н.Z * тоньше) * (1f + Дом.Экран.ФормаПродукта.Бугор(номер, н.X, н.Y, н.Z));
        }
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        ст.SetSmoothGroup(0);
        for (int i = 0; i < ВДОЛЬ; i++)
            for (int k = 0; k < КРУГОМ; k++)
                foreach (var (ii, kk) in new[] { (i, k), (i, k + 1), (i + 1, k + 1), (i, k), (i + 1, k + 1), (i + 1, k) })
                    ст.AddVertex(Точка(ii, kk));
        ст.GenerateNormals();
        return ст.Commit();
    }

    // полоса k смотрит вверх, когда клубень повёрнут на k шестых вокруг длинной оси;
    // полосы 3…5 чистят с другого конца (клубень перевёрнут). Гниль — на полосе 3:
    // её чистят последней и держат к себе.
    private const string ЧИЩЕНЫЙ = @"
shader_type spatial;
render_mode cull_disabled;
uniform float cut[6];
uniform float weak[6];
uniform float deep_cut[6];
uniform float rotten = 0.0;
uniform float hole = 0.0;
uniform vec3 skin_col : source_color;
uniform vec3 flesh_col : source_color;
uniform vec3 half_size = vec3(0.19, 0.27, 0.17);
uniform float seed = 0.0;
varying vec3 at;
varying float carved;

float hash(vec3 p) { return fract(sin(dot(p, vec3(12.99, 78.23, 37.72)) + seed) * 43758.55); }
float noise(vec3 p) {
    vec3 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(mix(hash(i), hash(i + vec3(1,0,0)), f.x), mix(hash(i + vec3(0,1,0)), hash(i + vec3(1,1,0)), f.x), f.y),
               mix(mix(hash(i + vec3(0,0,1)), hash(i + vec3(1,0,1)), f.x), mix(hash(i + vec3(0,1,1)), hash(i + vec3(1,1,1)), f.x), f.y), f.z);
}
void vertex() {
    at = VERTEX;
    carved = 0.0;
    // a knife in a hurry: the strip is sliced flat, flesh and all
    float ring = sqrt(max(0.0, 1.0 - at.y * at.y));
    for (int k = 0; k < 6; k++) {
        float along = k > 2 ? 0.5 + 0.5 * at.y : 0.5 - 0.5 * at.y;
        if (deep_cut[k] < 0.03 || along > cut[k]) { continue; }
        float mid = -float(k) * 1.0472;
        vec2 side = vec2(sin(mid), cos(mid));
        float over = dot(VERTEX.xz, side) - mix(0.97, 0.62, deep_cut[k]) * ring;
        if (over > 0.0) {
            VERTEX.xz -= side * over;
            carved = max(carved, over);
        }
    }
}
void fragment() {
    vec3 p = floor(at * 46.0) / 46.0;
    float n = noise(p * 5.0), fine = noise(p * 17.0);
    float turn = atan(p.x, p.z) + (n - 0.5) * 0.16;
    float strip = mod(floor(-turn / 1.0472 + 0.5), 6.0);
    int k = int(strip);
    float along = 0.5 - 0.5 * p.y;
    if (k > 2) { along = 1.0 - along; }
    along += (fine - 0.5) * 0.05;
    float bare = cut[k] > 0.002 && along < cut[k] ? 1.0 : 0.0;
    if (weak[k] > 0.5 && noise(p * vec3(9.0, 5.0, 9.0) + 3.0) > 0.52) { bare = 1.0; }
    if (carved > 0.03) { bare = 1.0; }

    // peel: dusty, speckled, with eyes
    vec3 skin = skin_col * (0.72 + 0.5 * n) * (0.9 + 0.2 * fine);
    float speck = step(0.8, hash(floor(at * 30.0)));
    skin = mix(skin, skin_col * 0.55, speck * 0.6);
    float eye = smoothstep(0.80, 0.86, noise(at * vec3(3.1, 4.3, 3.1) + 11.0));
    skin = mix(skin, skin_col * 0.35, eye);
    // flesh: planed by the knife, faint streaks along the cut
    vec3 flesh = flesh_col * (0.93 + 0.09 * noise(p * vec3(14.0, 2.5, 14.0)));
    float edge = abs(fract(-turn / 1.0472 + 0.5) - 0.5) * 2.0;
    flesh *= 1.0 - 0.22 * smoothstep(0.80, 1.0, edge);
    flesh = mix(flesh, skin_col * 0.6, eye * 0.55);

    // rot: a soft brown patch on the strip peeled last, and grey bruises over the peel
    vec3 d = (at - vec3(0.0, -0.11, -0.97)) * vec3(1.0, 0.85, 0.5);
    float far = length(d) + (n - 0.5) * 0.16;
    float bad = rotten * (1.0 - smoothstep(0.30, 0.42, far));
    float deep = rotten * (1.0 - smoothstep(0.10, 0.30, far));
    float bruise = rotten * smoothstep(0.50, 0.66, noise(at * 2.6 + 5.0));
    skin = mix(skin, vec3(0.13, 0.11, 0.09), max(bad * 0.85, bruise * 0.6));
    flesh = mix(flesh, vec3(0.42, 0.29, 0.14), bruise * 0.25);
    vec3 rot = mix(vec3(0.36, 0.22, 0.10), vec3(0.07, 0.05, 0.04), deep);
    rot = mix(rot, vec3(0.42, 0.45, 0.38), deep * step(0.72, fine));
    if (hole > 0.5) {
        float rim = smoothstep(0.30, 0.34, far) * (1.0 - smoothstep(0.38, 0.44, far));
        rot = flesh_col * mix(0.62, 0.86, smoothstep(0.0, 0.36, far));
        flesh = mix(flesh, flesh_col * 1.04, rim);
    }
    flesh = mix(flesh, rot, bad);

    ALBEDO = mix(skin, flesh, bare);
    ROUGHNESS = mix(0.95, 0.5, bare);
    SPECULAR = mix(0.15, 0.45, bare);
    if (bare > 0.5) {
        // a planed facet: flat across the strip, bent along the tuber
        float mid = -strip * 1.0472;
        vec3 flat_n = vec3(sin(mid) * 0.95, p.y * 0.55, cos(mid) * 0.95);
        if (hole > 0.5 && bad > 0.4) { flat_n -= vec3(d.x, d.y, 0.0) * 2.4; }
        vec3 seen = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(flat_n / half_size, 0.0)).xyz);
        NORMAL = normalize(mix(NORMAL, seen, 0.9));
    }
}";

    // ---- картошка соломкой и масло под ней (24.12, пересмотр мини-игр 2.5) ----

    private readonly List<(MeshInstance3D узел, ShaderMaterial м)> _бруски = new();
    private readonly Dictionary<int, ArrayMesh> _бруском = new();
    private Shader? _соломкой;
    private int _брусков;
    private MeshInstance3D? _масло;
    private ShaderMaterial? _маслом;
    private static readonly StringName П_НИЗ = "heat_low", П_ВЕРХ = "heat_high", П_БРУСКИ = "bars", П_СКОЛЬКО = "count", П_РАДИУС = "radius",
                                       П_КИПИТ = "boil", П_ТЕМНО = "dark", П_ВРЕМЯ = "clock";

    /// <summary>Брусок картошки: длинной осью вдоль X места; у каждой стороны (−Z и +Z)
    /// свой прожар. По рёбрам и концам рыжеет раньше.</summary>
    public void Бруском(int какой, Transform3D место, float длина, float толщина, double низ, double верх, float гниль = 0f)
    {
        if (!_готов)
            return;
        if (!_бруском.TryGetValue(какой % 6, out var сетка))
            _бруском[какой % 6] = сетка = Бруском_сеткой(какой % 6);
        if (_брусков == _бруски.Count)
        {
            _соломкой ??= new Shader { Code = СОЛОМКА };
            var н = new MeshInstance3D();
            var м_ = new ShaderMaterial { Shader = _соломкой };
            н.MaterialOverride = м_;
            _доска.AddChild(н);
            _бруски.Add((н, м_));
        }
        var (узел, м) = _бруски[_брусков++];
        узел.Visible = true;
        узел.Mesh = сетка;
        узел.Transform = место * new Transform3D(Basis.FromScale(new Vector3(длина / 2, толщина / 2, толщина / 2)), Vector3.Zero);
        м.SetShaderParameter(П_НИЗ, (float)низ);
        м.SetShaderParameter(П_ВЕРХ, (float)верх);
        м.SetShaderParameter(П_ГНИЛЬ, гниль);
        м.SetShaderParameter(П_НОМЕР, (float)какой);
        м.SetShaderParameter(П_ПОЛУОСИ, new Vector3(длина / 2, толщина / 2, толщина / 2));
    }

    /// <summary>Брусок от −1 до 1 по каждой оси: квадрат со снятыми рёбрами, чуть гнутый,
    /// концы срезаны наискось — картошину резали поперёк круглого бока.</summary>
    private static ArrayMesh Бруском_сеткой(int какой)
    {
        const int ВДОЛЬ = 10;
        float гнут = 0.55f * Mathf.Sin(какой * 2.1f + 0.6f), конец_а = 0.75f + 0.2f * Mathf.Sin(какой * 3.7f), конец_б = 0.75f + 0.2f * Mathf.Cos(какой * 1.9f);
        var срез = new Vector2[] { new(1, -.72f), new(1, .72f), new(.72f, 1), new(-.72f, 1), new(-1, .72f), new(-1, -.72f), new(-.72f, -1), new(.72f, -1) };
        Vector3 Точка(int i, int k)
        {
            float x = 2f * i / ВДОЛЬ - 1f, с = срез[k % 8].X, т = срез[k % 8].Y;
            float уже = 1f - 0.25f * Mathf.Pow(Mathf.Abs(x), 6f) - 0.06f * Mathf.Sin(x * 3f + какой);
            float край = i == 0 ? (1 - конец_а) * 0.25f * (1 + с) : i == ВДОЛЬ ? -(1 - конец_б) * 0.25f * (1 + с) : 0f;
            return new Vector3(x + край, с * уже + гнут * (1f - x * x) - гнут * 0.5f, т * уже);
        }
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        void Грань(Vector3 а, Vector3 б, Vector3 в)
        {
            var н = (в - а).Cross(б - а).Normalized();
            foreach (var т in new[] { а, б, в })
            {
                ст.SetNormal(н);
                ст.AddVertex(т);
            }
        }
        for (int i = 0; i < ВДОЛЬ; i++)
            for (int k = 0; k < 8; k++)
            {
                Грань(Точка(i, k), Точка(i + 1, k + 1), Точка(i + 1, k));
                Грань(Точка(i, k), Точка(i, k + 1), Точка(i + 1, k + 1));
            }
        for (int k = 1; k < 7; k++)
        {
            Грань(Точка(0, 0), Точка(0, k + 1), Точка(0, k));
            Грань(Точка(ВДОЛЬ, 0), Точка(ВДОЛЬ, k), Точка(ВДОЛЬ, k + 1));
        }
        return ст.Commit();
    }

    private const string СОЛОМКА = @"
shader_type spatial;
render_mode cull_disabled;
uniform float heat_low = 0.0;
uniform float heat_high = 0.0;
uniform float rotten = 0.0;
uniform float seed = 0.0;
uniform vec3 half_size = vec3(0.1, 0.017, 0.017);
varying vec3 at;
float hash(vec3 p) { return fract(sin(dot(p, vec3(12.99, 78.23, 37.72)) + seed * 7.3) * 43758.55); }
float noise(vec3 p) {
    vec3 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(mix(hash(i), hash(i + vec3(1,0,0)), f.x), mix(hash(i + vec3(0,1,0)), hash(i + vec3(1,1,0)), f.x), f.y),
               mix(mix(hash(i + vec3(0,0,1)), hash(i + vec3(1,0,1)), f.x), mix(hash(i + vec3(0,1,1)), hash(i + vec3(1,1,1)), f.x), f.y), f.z);
}
void vertex() { at = VERTEX; }
void fragment() {
    vec3 metre = at * half_size;
    float n = noise(metre * 60.0), fine = noise(metre * 190.0);
    // the face on the pan fries; the sides follow it, the top lags behind
    float heat = mix(heat_low, heat_high, smoothstep(-0.9, 0.9, at.z));
    vec2 q = abs(at.yz);
    float rim = max(smoothstep(0.62, 0.95, min(q.x, q.y)), smoothstep(0.86, 1.0, abs(at.x)));
    vec3 raw = vec3(0.80, 0.66, 0.28) * (0.90 + 0.14 * fine);
    vec3 gold = mix(vec3(0.86, 0.52, 0.10), vec3(0.74, 0.36, 0.06), n) * (0.88 + 0.2 * fine);
    vec3 rust = vec3(0.42, 0.16, 0.035) * (0.8 + 0.4 * fine);
    vec3 coal = vec3(0.035, 0.022, 0.016) * (0.6 + 0.9 * fine);
    float fried = smoothstep(0.08, 0.80, heat + (n - 0.5) * 0.28);
    float brown = smoothstep(0.42, 0.98, heat + (n - 0.5) * 0.45 + rim * 0.62 - 0.22);
    float burnt = smoothstep(0.98, 1.45, heat + (n - 0.5) * 0.3 + rim * 0.12);
    vec3 c = mix(raw, gold, fried);
    c = mix(c, rust, brown * 0.88);
    // a rotten chip: dark wet blotches the crust does not hide
    float bad = smoothstep(0.38, 0.55, noise(metre * 34.0 + vec3(seed * 3.1)) + 0.12) * rotten;
    c = mix(c, vec3(0.085, 0.062, 0.028) * (0.7 + 0.7 * fine), bad * 0.9);
    ALBEDO = mix(c, coal, burnt);
    ROUGHNESS = mix(mix(0.42, 0.30, fried), 0.85, burnt);
    SPECULAR = 0.55;
}";

    /// <summary>Масло на дне сковороды: тёмное, блестит, вокруг картошки кипит пузырями —
    /// тем гуще, чем горячее. <paramref name="бруски"/> — концы каждого (доска, x и y).</summary>
    public void Маслом(Vector3 ц, float r, Vector4[] бруски, int сколько, float кипит, float темно, float время)
    {
        if (!_готов)
            return;
        if (_масло is null)
        {
            _маслом = new ShaderMaterial { Shader = new Shader { Code = МАСЛО } };
            _масло = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * 2f }, MaterialOverride = _маслом, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _доска.AddChild(_масло);
        }
        _масло.Visible = true;
        _масло.Transform = new Transform3D(Basis.FromScale(new Vector3(r, r, 1f)), ц);
        _маслом!.SetShaderParameter(П_БРУСКИ, бруски);
        _маслом.SetShaderParameter(П_СКОЛЬКО, сколько);
        _маслом.SetShaderParameter(П_РАДИУС, r);
        _маслом.SetShaderParameter(П_КИПИТ, кипит);
        _маслом.SetShaderParameter(П_ТЕМНО, темно);
        _маслом.SetShaderParameter(П_ВРЕМЯ, время);
    }

    private const string МАСЛО = @"
shader_type spatial;
render_mode blend_mix, depth_draw_never;
uniform vec4 bars[32];
uniform int count = 0;
uniform float radius = 0.3;
uniform float boil = 0.0;
uniform float dark = 0.0;
uniform float clock = 0.0;
varying vec2 at;
vec2 hash2(vec2 p) { return fract(sin(vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)))) * 43758.55); }
void vertex() { at = VERTEX.xy; }
// a layer of bubbles: one per cell, each grows, pops and starts again elsewhere
vec2 bubbles(vec2 p, float cell, float speed, float want) {
    vec2 i = floor(p / cell);
    float ring = 0.0, glint = 0.0;
    for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) {
        vec2 c = i + vec2(float(a), float(b));
        vec2 h = hash2(c);
        float t = clock * speed * (0.7 + 0.6 * h.x) + h.y * 9.0;
        vec2 k = hash2(c + floor(t) * 17.0);
        if (k.x > want) { continue; }
        float life = fract(t), r = cell * (0.20 + 0.30 * k.y) * smoothstep(0.0, 0.35, life);
        vec2 d = p - (c + 0.25 + 0.5 * k.yx) * cell;
        float l = length(d);
        ring = max(ring, smoothstep(r * 0.55, r * 0.92, l) * (1.0 - smoothstep(r * 0.92, r * 1.08, l)));
        glint = max(glint, 1.0 - smoothstep(r * 0.16, r * 0.30, length(d - vec2(-0.3, 0.38) * r)));
    }
    return vec2(ring, glint);
}
void fragment() {
    if (length(at) > 1.0) { discard; }
    vec2 p = at * radius;
    float near = 1.0;
    for (int i = 0; i < count; i++) {
        vec2 a = bars[i].xy, ab = bars[i].zw - a;
        near = min(near, length(p - a - ab * clamp(dot(p - a, ab) / max(dot(ab, ab), 1e-6), 0.0, 1.0)));
    }
    float foam = (1.0 - smoothstep(0.018, 0.062, near)) * boil;
    vec2 big = bubbles(p, 0.030, 1.3, 0.12 * boil + 0.85 * foam);
    vec2 small = bubbles(p + 0.37, 0.015, 2.1, 0.10 * boil + 0.95 * foam);
    float ripple = sin(p.x * 95.0 + 3.0 * sin(p.y * 60.0 + clock * 1.7)) * sin(p.y * 80.0 - clock * 2.3 + 2.0 * sin(p.x * 50.0));
    vec3 oil = mix(vec3(0.085, 0.048, 0.016), vec3(0.055, 0.03, 0.015), dark);
    vec3 c = oil * (1.0 + 0.35 * ripple * boil);
    c = mix(c, vec3(0.40, 0.23, 0.05) * (1.0 - 0.6 * dark), foam * 0.42);
    float ring = max(big.x, small.x * 0.8), glint = max(big.y, small.y * 0.7);
    c = mix(c, vec3(0.92, 0.70, 0.30) * (1.0 - 0.55 * dark), ring * 0.75);
    ALBEDO = mix(c, vec3(1.0, 0.95, 0.82), glint);
    EMISSION = vec3(1.0, 0.9, 0.7) * glint * 0.35;
    ALPHA = clamp(0.80 + 0.3 * foam + 0.3 * ring + glint, 0.0, 1.0);
    ROUGHNESS = 0.16;
    SPECULAR = 0.7;
    NORMAL = normalize(NORMAL + vec3(ripple * 0.10, ripple * 0.07, 0.0) * boil);
}";

    /// <summary>Лента кожуры кольцом: <paramref name="доля"/> длины полной полосы;
    /// начало — в нуле места, вьётся вокруг +X, уходя вдоль неё. Снаружи — кожура
    /// с крапинами, изнутри — мякоть. <paramref name="толще"/> (0..1) — срезано с мякотью.
    /// Сетки — по двенадцатым долям и третям толщины, строятся раз.</summary>
    public void Лентой(int какая, float доля, Transform3D место, Color снаружи, Color изнутри, float толще = 0f)
    {
        int n = Mathf.Clamp(Mathf.CeilToInt(доля * 12f), 0, 12);
        if (!_готов || n == 0)
            return;
        int т = Mathf.Clamp(Mathf.RoundToInt(толще * 3f), 0, 3);
        string имя = System.FormattableString.Invariant($"лента|{какая % 4}|{n}|{т}");
        if (!_тела.TryGetValue(имя, out var сетка))
            _тела[имя] = сетка = Лентой_сеткой(какая % 4, n / 12f, т / 3f);
        if (_тел == _телом.Count)
        {
            var н = new MeshInstance3D();
            _доска.AddChild(н);
            _телом.Add(н);
        }
        var м = _телом[_тел++];
        м.Visible = true;
        м.Mesh = сетка;
        м.Transform = место;
        м.SetSurfaceOverrideMaterial(0, Лентой_цвет(снаружи, true));
        м.SetSurfaceOverrideMaterial(1, Лентой_цвет(изнутри, false));
    }

    /// <summary>Кожура — с крапинами; изнанка чуть светится сама: внутри завитка
    /// темно, и жёлтое выходило болотным (проба).</summary>
    private StandardMaterial3D Лентой_цвет(Color ц, bool кожура)
    {
        string к = (кожура ? "лента" : "изнанка") + ц_ключ(ц);
        if (_срезы.TryGetValue(к, out var м))
            return м;
        м = new StandardMaterial3D { AlbedoColor = ц, Roughness = 0.85f, CullMode = BaseMaterial3D.CullModeEnum.Back };
        if (кожура)
        {
            var и = Image.CreateEmpty(48, 16, false, Image.Format.Rgb8);
            for (int x = 0; x < 48; x++)
                for (int y = 0; y < 16; y++)
                {
                    uint ш = unchecked((uint)(x * 73856093 ^ y * 19349663) * 2654435761u) >> 24;
                    и.SetPixel(x, y, Colors.White * (ш > 236 ? 0.45f : 0.82f + 0.18f * (ш % 7) / 6f));
                }
            м.AlbedoTexture = ImageTexture.CreateFromImage(и);
            м.TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest;
        }
        else
        {
            м.EmissionEnabled = true;
            м.Emission = ц;
            м.EmissionEnergyMultiplier = 0.35f;
        }
        return _срезы[к] = м;
    }

    private static ArrayMesh Лентой_сеткой(int какая, float доля, float толще)
    {
        const int ЗВЕНЬЕВ = 48;
        float ТОЛСТА = 0.004f + 0.022f * толще;
        (Vector3 где, Vector3 вбок, Vector3 нар) Звено(float s)
        {
            float а = s * Mathf.Tau * (1.05f + 0.13f * какая), r = 0.068f - 0.016f * s - 0.004f * какая;
            var где = new Vector3((0.05f + 0.02f * какая) * s, r * Mathf.Sin(а), r * (1f - Mathf.Cos(а)));
            var нар = new Vector3(0, Mathf.Sin(а), -Mathf.Cos(а));
            float шир = (0.030f + 0.005f * Mathf.Sin(s * 19f + какая * 2f)) * Mathf.Min(1f, 0.25f + 7f * Mathf.Min(s, доля - s));
            return (где, new Vector3(шир, 0, 0), нар);
        }
        var сетка = new ArrayMesh();
        foreach (float сторона in new[] { 1f, -1f })
        {
            var ст = new SurfaceTool();
            ст.Begin(Mesh.PrimitiveType.Triangles);
            for (int i = 0; i < ЗВЕНЬЕВ; i++)
            {
                float s0 = доля * i / ЗВЕНЬЕВ, s1 = доля * (i + 1) / ЗВЕНЬЕВ;
                var (а, ав, ан) = Звено(s0);
                var (б, бв, бн) = Звено(s1);
                var (ас, бс) = (а + ан * ТОЛСТА / 2 * сторона, б + бн * ТОЛСТА / 2 * сторона);
                var четыре = new[] { (ас - ав, ан, s0, 0f), (ас + ав, ан, s0, 1f), (бс + бв, бн, s1, 1f), (бс - бв, бн, s1, 0f) };
                // лицо — по часовой: снаружи в одну сторону, изнутри в другую
                foreach (int k in сторона > 0 ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 })
                {
                    var (т, н, u, v) = четыре[k];
                    ст.SetNormal(н * сторона);
                    ст.SetUV(new Vector2(u * 2f, v));
                    ст.AddVertex(т);
                }
                if (сторона > 0 || толще <= 0f)
                    continue;
                // толстая: видна мякоть с обоих боков
                foreach (float бок in new[] { 1f, -1f })
                {
                    var (а_н, а_в, б_н, б_в) = (а + ав * бок + ан * ТОЛСТА / 2, а + ав * бок - ан * ТОЛСТА / 2, б + бв * бок + бн * ТОЛСТА / 2, б + бв * бок - бн * ТОЛСТА / 2);
                    foreach (var т in бок > 0 ? new[] { а_н, а_в, б_в, а_н, б_в, б_н } : new[] { а_н, б_в, а_в, а_н, б_н, б_в })
                    {
                        ст.SetNormal(new Vector3(бок, 0, 0));
                        ст.SetUV(Vector2.Zero);
                        ст.AddVertex(т);
                    }
                }
            }
            ст.Commit(сетка);
        }
        return сетка;
    }

    // ---- ломтик на сковороде (24.12, пересмотр мини-игр 2.4; автор: «игра не должна
    // подсказывать, когда переворачивать»): корка видна на самом ломтике — берётся
    // пятнами и от края, темнеет, горит. Шейдеру — только латиница.

    private const string КОРКА = @"
shader_type spatial;
render_mode cull_disabled;
uniform sampler2D raw_tex : source_color, filter_nearest, hint_default_white;
uniform sampler2D fried_tex : source_color, filter_nearest, hint_default_white;
uniform sampler2D burnt_tex : source_color, filter_nearest, hint_default_white;
uniform sampler2D spots : filter_linear, hint_default_white;
uniform vec3 raw_col : source_color = vec3(1.0);
uniform vec3 fried_col : source_color = vec3(1.0);
uniform vec3 burnt_col : source_color = vec3(1.0);
uniform float heat = 0.0;
uniform float under = 0.0;
void fragment() {
    float m = texture(spots, UV).r;
    float gold = smoothstep(m * 0.75, m * 0.75 + 0.3, heat / 0.75);
    float coal = smoothstep(m * 0.6, m * 0.6 + 0.35, (heat - 0.9) / 0.4);
    float d = length(UV - vec2(0.5)) / 0.47 + (0.5 - m) * 0.16;
    gold = max(gold, smoothstep(1.02 - 0.34 * under, 1.06 - 0.2 * under, d) * smoothstep(0.25, 0.75, under));
    coal = max(coal, smoothstep(0.94, 1.02, d) * smoothstep(0.95, 1.25, under));
    vec3 c = texture(raw_tex, UV).rgb * raw_col * 0.82;
    c = mix(c, texture(fried_tex, UV).rgb * fried_col * (0.8 + 0.25 * m), gold);
    c = mix(c, texture(burnt_tex, UV).rgb * burnt_col, coal);
    ALBEDO = c;
    ROUGHNESS = mix(mix(0.6, 0.3, gold), 0.9, coal);
    SPECULAR = 0.5;
}";

    private static readonly StringName П_ЖАР = "heat", П_СНИЗУ = "under", П_СЫРОЙ = "raw_tex", П_РУМЯНЫЙ = "fried_tex", П_ГОРЕЛЫЙ = "burnt_tex",
                                       П_ПЯТНА = "spots", П_ЦВЕТ_С = "raw_col", П_ЦВЕТ_Р = "fried_col", П_ЦВЕТ_Г = "burnt_col";
    private Shader? _корка;
    private readonly List<(MeshInstance3D узел, ShaderMaterial верх, ShaderMaterial низ)> _ломти = new();
    private readonly Dictionary<string, ArrayMesh> _ломтём = new(System.StringComparer.Ordinal);
    private readonly Dictionary<MeshInstance3D, Жарится> _из = new();
    private int _ломоть;

    /// <summary>Из чего ломтик: картинки сырого, поджаренного и горелого (нет — цветом).</summary>
    public readonly record struct Жарится(string? сырой, string? румяный, string? горелый, Color цвет_сырой, Color цвет_румяный, Color цвет_горелый);

    private static Texture2D? Картинка(string? путь)
        => путь is not null && ResourceLoader.Exists(путь) ? GD.Load<Texture2D>(путь) : null;

    /// <summary>Ломтик толщиной <paramref name="т"/> вокруг Z своего места: у каждой
    /// стороны своя корка (<paramref name="верх"/>, <paramref name="низ"/> — прожар), бока —
    /// двумя полосами, верхняя и нижняя своим цветом. <paramref name="какой"/> — номер:
    /// чуть своя форма, <paramref name="ломтём"/> — хлеб, углами.</summary>
    public void Ломоть(int какой, Transform3D место, float r, float т, bool ломтём, Жарится из, double верх, double низ, Color бок_верх, Color бок_низ)
    {
        if (!_готов)
            return;
        string имя = System.FormattableString.Invariant($"{какой}|{r:0.000}|{т:0.000}|{ломтём}");
        if (!_ломтём.TryGetValue(имя, out var сетка))
            _ломтём[имя] = сетка = Ломтём_сеткой(какой, r, т, ломтём);
        if (_ломоть == _ломти.Count)
        {
            _корка ??= new Shader { Code = КОРКА };
            var н = new MeshInstance3D();
            _доска.AddChild(н);
            _ломти.Add((н, new ShaderMaterial { Shader = _корка }, new ShaderMaterial { Shader = _корка }));
        }
        var (узел, м_верх, м_низ) = _ломти[_ломоть++];
        узел.Visible = true;
        узел.Transform = место;
        // узел из пула помнит прежнюю сценку: форма та же, а продукт другой (проба
        // 24.12: среди картошки лежал кружок колбасы)
        узел.Mesh = сетка;
        if (!_из.TryGetValue(узел, out var был) || был != из)
        {
            _из[узел] = из;
            foreach (var м in new[] { м_верх, м_низ })
            {
                м.SetShaderParameter(П_СЫРОЙ, Картинка(из.сырой)!);
                м.SetShaderParameter(П_РУМЯНЫЙ, Картинка(из.румяный)!);
                м.SetShaderParameter(П_ГОРЕЛЫЙ, Картинка(из.горелый)!);
                м.SetShaderParameter(П_ПЯТНА, Картинка("res://" + ВещиНаДоске.ПЯТНА_ЖАРА)!);
                м.SetShaderParameter(П_ЦВЕТ_С, из.цвет_сырой);
                м.SetShaderParameter(П_ЦВЕТ_Р, из.цвет_румяный);
                м.SetShaderParameter(П_ЦВЕТ_Г, из.цвет_горелый);
            }
        }
        узел.SetSurfaceOverrideMaterial(0, м_верх);
        узел.SetSurfaceOverrideMaterial(1, м_низ);
        // край лица темнеет от той стороны, что на сковороде: жар идёт снизу вверх
        м_верх.SetShaderParameter(П_ЖАР, (float)верх);
        м_верх.SetShaderParameter(П_СНИЗУ, (float)низ);
        м_низ.SetShaderParameter(П_ЖАР, (float)низ);
        м_низ.SetShaderParameter(П_СНИЗУ, (float)верх);
        узел.SetSurfaceOverrideMaterial(2, Шкура(бок_верх));
        узел.SetSurfaceOverrideMaterial(3, Шкура(бок_низ));
    }

    private static ArrayMesh Ломтём_сеткой(int какой, float r, float т, bool ломтём)
    {
        const int КРУГОМ = 32;
        // край: у колбасы — чуть овал и не циркулем, у хлеба — квадрат со скруглением
        float Край(float а)
        {
            if (ломтём)
            {
                float c = Mathf.Abs(Mathf.Cos(а)), s = Mathf.Abs(Mathf.Sin(а));
                return 0.92f * r / Mathf.Pow(Mathf.Pow(c, 7f) + Mathf.Pow(s, 7f), 1f / 7f);
            }
            return r * (0.965f + 0.03f * Mathf.Sin(2 * а + какой * 1.7f) + 0.012f * Mathf.Sin(5 * а + какой * 2.9f));
        }
        Vector3 Точка(int k, float доля, float z)
        {
            float а = Mathf.Tau * k / КРУГОМ;
            return new Vector3(Mathf.Cos(а) * Край(а) * доля, Mathf.Sin(а) * Край(а) * доля, z);
        }
        var сетка = new ArrayMesh();
        foreach (float сторона in new[] { 1f, -1f })
        {
            var ст = new SurfaceTool();
            ст.Begin(Mesh.PrimitiveType.Triangles);
            ст.SetNormal(new Vector3(0, 0, сторона));
            for (int k = 0; k < КРУГОМ; k++)
                foreach (int? к in сторона > 0 ? new int?[] { null, k + 1, k } : new int?[] { null, k, k + 1 })     // по часовой — лицом наружу
                {
                    float а = к is { } у ? Mathf.Tau * у / КРУГОМ : 0f;
                    ст.SetUV(к is null ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f + 0.47f * Mathf.Cos(а), 0.5f + 0.47f * Mathf.Sin(а)));
                    ст.AddVertex(к is { } в ? Точка(в % КРУГОМ, 0.94f, сторона * т / 2) : new Vector3(0, 0, сторона * т / 2));
                }
            ст.Commit(сетка);
        }
        foreach (float сторона in new[] { 1f, -1f })
        {
            var ст = new SurfaceTool();
            ст.Begin(Mesh.PrimitiveType.Triangles);
            for (int k = 0; k < КРУГОМ; k++)
            {
                int с = (k + 1) % КРУГОМ;
                var (а, б, в, г) = (Точка(k, 1f, 0), Точка(с, 1f, 0), Точка(с, 0.94f, сторона * т / 2), Точка(k, 0.94f, сторона * т / 2));
                foreach (var т_ in сторона > 0 ? new[] { а, в, б, а, г, в } : new[] { а, б, в, а, в, г })
                {
                    ст.SetNormal(new Vector3(т_.X, т_.Y, т_.Z * 0.6f).Normalized());
                    ст.AddVertex(т_);
                }
            }
            ст.Commit(сетка);
        }
        return сетка;
    }

    private readonly Dictionary<string, StandardMaterial3D> _бульоны = new(System.StringComparer.Ordinal);

    /// <summary>Жидкость в посуде: цилиндр, что блестит, как бульон, а не как стол.</summary>
    public void Бульон(Vector3 низ, float r, float высота, Color цвет)
    {
        string к = ц_ключ(цвет);
        if (!_бульоны.TryGetValue(к, out var м))
            _бульоны[к] = м = new StandardMaterial3D { AlbedoColor = цвет, Roughness = 0.12f, MetallicSpecular = 0.7f };
        var н = Взять(ЦИЛИНДР, цвет, 0f, false);
        н.MaterialOverride = м;
        н.Transform = new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2) * Basis.FromScale(new Vector3(2 * r, высота, 2 * r)),
                                      низ + new Vector3(0, 0, высота / 2));
    }

    /// <summary>Лужица — плоский эллипсоид, повёрнутый по полю: белок вдоль борта.</summary>
    public void Лужа(Vector3 ц, Vector3 r, float поворот, Color цвет, float свет = 0f)
        => Взять(ШАР, цвет, свет, false).Transform = new Transform3D(new Basis(Vector3.Back, поворот) * Basis.FromScale(r * 2), ц);

    private readonly Dictionary<string, StandardMaterial3D> _налёты = new(System.StringComparer.Ordinal);

    private StandardMaterial3D Налёт(Color ц)
    {
        string к = ц_ключ(ц);
        if (!_налёты.TryGetValue(к, out var м))
            _налёты[к] = м = new StandardMaterial3D
            {
                AlbedoColor = ц,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                Roughness = 0.55f,
                Metallic = 0.2f,
            };
        return м;
    }

    /// <summary>Точка поля на высоте h — в оси доски.</summary>
    public static Vector3 П(float x, float y, float h = 0f) => new(x - Сценка.ШИРИНА / 2, 0.5f - y, h);

    /// <summary>Где на поле мышь: луч камеры в плоскость доски на высоте <paramref name="высота"/>.</summary>
    public Vector2? Поле_под(Vector2 мышь, float высота = 0f)
    {
        if (!_готов || !IsInsideTree())
            return null;
        мышь /= System.Math.Max(1, StretchShrink);      // окно вида — в зерне
        var о = _камера.ProjectRayOrigin(мышь);
        var н = _камера.ProjectRayNormal(мышь);
        var т = _доска.GlobalTransform;
        var нормаль = т.Basis.Z.Normalized();
        var точка = т * new Vector3(0, 0, высота);
        float д = н.Dot(нормаль);
        if (Mathf.Abs(д) < 1e-4f)
            return null;
        float t = (точка - о).Dot(нормаль) / д;
        if (t < 0)
            return null;
        var л = т.AffineInverse() * (о + н * t);
        return new Vector2(л.X + Сценка.ШИРИНА / 2, 0.5f - л.Y);
    }

    /// <summary>Где на окне точка поля на высоте h (подписи поверх объёма).</summary>
    public Vector2 На_окне(float x, float y, float h = 0f)
        => _готов ? _камера.UnprojectPosition(_доска.GlobalTransform * П(x, y, h)) * System.Math.Max(1, StretchShrink) : Vector2.Zero;

    // ---- фигуры ----

    private MeshInstance3D Взять(int ф, Color цвет, float свет, bool металл)
    {
        var пул = _пул[ф];
        if (_занято[ф] == пул.Count)
        {
            var н = new MeshInstance3D { Mesh = МЕШИ[ф] };
            _доска.AddChild(н);
            пул.Add(н);
        }
        var м = пул[_занято[ф]++];
        м.Visible = true;
        м.MaterialOverride = Краска(цвет, свет * Подсветка, металл);
        м.CastShadow = цвет.A < 0.99f || свет > 0
            ? GeometryInstance3D.ShadowCastingSetting.Off
            : GeometryInstance3D.ShadowCastingSetting.On;
        return м;
    }

    private StandardMaterial3D Краска(Color ц, float свет, bool металл)
    {
        long ключ = ((long)ц.ToRgba32() << 9) | ((long)Mathf.Clamp((int)(свет * 64), 0, 255) << 1) | (металл ? 1L : 0L);
        if (_краски.TryGetValue(ключ, out var к))
            return к;
        к = new StandardMaterial3D
        {
            AlbedoColor = ц,
            Roughness = металл ? 0.38f : 0.78f,
            Metallic = металл ? 0.55f : 0f,
        };
        // не пластик (вечер 10.12): у непрозрачного неметалла — едва заметное зерно
        // материала, по месту в мире (у бруска нет развёртки)
        if (!металл && ц.A >= 0.99f && свет <= 0)
        {
            к.AlbedoTexture = _зерно_материала ??= new NoiseTexture2D
            {
                Noise = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin, Frequency = 0.09f, FractalOctaves = 2, Seed = 5 },
                Width = 128, Height = 128, Seamless = true,
                ColorRamp = new Gradient { Colors = new[] { new Color(0.84f, 0.84f, 0.84f), Colors.White }, Offsets = new[] { 0f, 1f } },
            };
            к.Uv1Triplanar = true;
            к.Uv1WorldTriplanar = true;
            к.Uv1Scale = new Vector3(5f, 5f, 5f);
            к.TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest;
        }
        if (ц.A < 0.99f)
            к.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        if (свет > 0)
        {
            к.EmissionEnabled = true;
            к.Emission = new Color(ц.R, ц.G, ц.B);
            к.EmissionEnergyMultiplier = свет;
        }
        if (_краски.Count > 4000)
            _краски.Clear();          // прожар и пульс красят много оттенков — кэш не растёт без меры
        _краски[ключ] = к;
        return к;
    }

    /// <summary>Эллипсоид: середина и полуоси (x, y — по полю, z — высота).</summary>
    public void Шар(Vector3 ц, Vector3 r, Color цвет, float свет = 0f, bool металл = false)
        => Взять(ШАР, цвет, свет, металл).Transform = new Transform3D(Basis.FromScale(r * 2), ц);

    public void Шар(Vector3 ц, float r, Color цвет, float свет = 0f, bool металл = false)
        => Шар(ц, new Vector3(r, r, r), цвет, свет, металл);

    /// <summary>Цилиндр стоймя (ось — z доски): низ, радиус, высота.</summary>
    public void Цилиндр(Vector3 низ, float r, float высота, Color цвет, float свет = 0f, bool металл = false)
        => Взять(ЦИЛИНДР, цвет, свет, металл).Transform = new Transform3D(
            new Basis(Vector3.Right, Mathf.Pi / 2) * Basis.FromScale(new Vector3(2 * r, высота, 2 * r)),
            низ + new Vector3(0, 0, высота / 2));

    private MeshInstance3D? _жар;
    private StandardMaterial3D? _жаром;
    private float _жар_r, _жар_на;

    /// <summary>Калёное железо: свечение от круга радиусом <paramref name="r"/> наружу на <paramref name="на"/>,
    /// сходит на нет ровно. Одно на кадр.</summary>
    public void Жар(Vector3 где, float r, float на, Color цвет)
    {
        if (!_готов)
            return;
        if (_жар is null)
        {
            _жаром = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                VertexColorUseAsAlbedo = true,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
            _жар = new MeshInstance3D { MaterialOverride = _жаром, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _доска.AddChild(_жар);
        }
        if (Mathf.Abs(_жар_r - r) > 1e-4f || Mathf.Abs(_жар_на - на) > 1e-3f)
        {
            (_жар_r, _жар_на) = (r, на);
            var ст = new SurfaceTool();
            ст.Begin(Mesh.PrimitiveType.TriangleStrip);
            const int КРУГОМ = 64, РЯДОВ = 6;
            for (int i = 0; i < РЯДОВ; i++)
                for (int k = 0; k <= КРУГОМ; k++)
                    for (int d = 0; d < 2; d++)
                    {
                        float т = (i + d) / (float)РЯДОВ, а = Mathf.Tau * k / КРУГОМ;
                        ст.SetColor(new Color(1, 1, 1, (1f - т) * (1f - т)));
                        ст.AddVertex(new Vector3(Mathf.Cos(а), Mathf.Sin(а), 0) * (r + на * т));
                    }
            _жар.Mesh = ст.Commit();
        }
        _жар.Visible = true;
        _жар.Position = где;
        _жаром!.AlbedoColor = цвет;
    }

    /// <summary>Шестигранная призма стоймя (гайка), повёрнутая вокруг своей оси.</summary>
    public void Шестигранник(Vector3 низ, float r, float высота, float поворот, Color цвет, float свет = 0f, bool металл = true)
        => Взять(ШЕСТЬ, цвет, свет, металл).Transform = new Transform3D(
            new Basis(Vector3.Right, Mathf.Pi / 2) * new Basis(Vector3.Up, поворот) * Basis.FromScale(new Vector3(2 * r, высота, 2 * r)),
            низ + new Vector3(0, 0, высота / 2));

    /// <summary>Палка (цилиндр) от точки до точки.</summary>
    public void Палка(Vector3 а, Vector3 б, float r, Color цвет, float свет = 0f, bool металл = false)
    {
        var д = б - а;
        float l = д.Length();
        if (l < 1e-5f)
            return;
        var н = д / l;
        Basis пов = н.Y < -0.9999f ? new Basis(Vector3.Right, Mathf.Pi)
                  : н.Y > 0.9999f ? Basis.Identity
                  : new Basis(new Quaternion(Vector3.Up, н));
        Взять(ЦИЛИНДР, цвет, свет, металл).Transform = new Transform3D(
            пов * Basis.FromScale(new Vector3(2 * r, l, 2 * r)), (а + б) / 2);
    }

    /// <summary>Брус: середина, размер (по осям доски до поворота), поворот вокруг z доски
    /// (против часовой при y вверх — то есть по часовой на поле с y вниз).</summary>
    /// <summary>Брус, лежащий поперёк оси (толщина — Z размера — вдоль неё): ломоть на лету.</summary>
    public void Плоский(Vector3 ц, Vector3 ось, Vector3 размер, Color цвет)
    {
        var o = ось.Normalized();
        var a = (Mathf.Abs(o.X) < 0.9f ? Vector3.Right : Vector3.Up);
        a = (a - o * a.Dot(o)).Normalized();
        Взять(БРУС, цвет, 0f, false).Transform = new Transform3D(new Basis(a, o.Cross(a), o) * Basis.FromScale(размер), ц);
    }

    public void Брус(Vector3 ц, Vector3 размер, Color цвет, float поворот = 0f, float свет = 0f, bool металл = false)
        => Взять(БРУС, цвет, свет, металл).Transform = new Transform3D(
            new Basis(Vector3.Back, поворот) * Basis.FromScale(размер), ц);

    /// <summary>Брус, повёрнутый как угодно.</summary>
    public void Брус(Transform3D где, Vector3 размер, Color цвет)
        => Взять(БРУС, цвет, 0f, false).Transform = где * new Transform3D(Basis.FromScale(размер), Vector3.Zero);

    /// <summary>Брус по полю: прямоугольник поля (x, y — левый верх, ш, в) на высоте от h0 толщиной t.</summary>
    public void Плита(float x, float y, float ш, float в, float h0, float t, Color цвет, float свет = 0f, bool металл = false)
        => Брус(П(x + ш / 2, y + в / 2, h0 + t / 2), new Vector3(ш, в, t), цвет, 0f, свет, металл);

    /// <summary>Дуга окружности поля (углы — как у 2D: от оси x поля к оси y поля,
    /// то есть по часовой на экране) палками на высоте h.</summary>
    public void Дуга(float x, float y, float r, float а0, float а1, float h, float толщина, Color цвет, float свет = 0f, int n = 24, bool металл = false)
    {
        if (n < 1)
            return;
        var пред = П(x + r * Mathf.Cos(а0), y + r * Mathf.Sin(а0), h);
        for (int k = 1; k <= n; k++)
        {
            float а = а0 + (а1 - а0) * k / n;
            var т = П(x + r * Mathf.Cos(а), y + r * Mathf.Sin(а), h);
            Палка(пред, т, толщина / 2, цвет, свет, металл);
            пред = т;
        }
    }

    /// <summary>Стенка по кругу поля (борт кастрюли, сковороды): n брусков
    /// касательной от h0 до h1, середина стенки — на радиусе r.</summary>
    public void Стенка(float x, float y, float r, float h0, float h1, float толщина, Color цвет, int n = 28, bool металл = false)
    {
        float шаг = Mathf.Tau / n;
        float длина = 2 * (r + толщина / 2) * Mathf.Tan(шаг / 2) + 0.002f;
        for (int k = 0; k < n; k++)
        {
            float а = k * шаг;
            // касательная на поле (−sin, cos) при y вниз — в осях доски (−sin, −cos)
            Брус(П(x + r * Mathf.Cos(а), y + r * Mathf.Sin(а), (h0 + h1) / 2), new Vector3(длина, толщина, h1 - h0),
                 цвет, Mathf.Atan2(-Mathf.Cos(а), -Mathf.Sin(а)), 0f, металл);
        }
    }

    // ---- основа: стол или стена с текстурой (вечер 10.12) ----

    /// <summary>
    /// Под полем — стол (доски с волокном) или стена (штукатурка), окрашенные
    /// тоном сценки: прежде здесь был плоский брус одного цвета. Шире поля —
    /// поле на весь экран, и по краям видно, на чём лежит.
    /// </summary>
    public void Основа(Color тон, float h)
    {
        if (!_готов)
            return;
        if (_основа is null)
        {
            _основа = new MeshInstance3D
            {
                Mesh = new PlaneMesh { Size = new Vector2(7f, 5f), Orientation = PlaneMesh.OrientationEnum.Z },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            _доска.AddChild(_основа);
        }
        var м = _как == Вид.СТОЛ ? Дерево() : Штукатурка();
        м.AlbedoColor = тон.Lightened(0.08f);
        _основа.MaterialOverride = м;
        _основа.Position = new Vector3(0, 0, h);
        _основа_в_кадре = true;
    }

    private StandardMaterial3D Дерево() => _дерево ??= Текстура(
        new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin, Frequency = 0.012f, FractalOctaves = 4, Seed = 7 },
        new Vector3(0.7f, 5.5f, 1f), 0.66f, 1.0f, 0.82f);

    private StandardMaterial3D Штукатурка() => _штукатурка ??= Текстура(
        new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin, Frequency = 0.3f, FractalOctaves = 2, Seed = 11 },
        new Vector3(4f, 4f, 1f), 0.95f, 1.0f, 0.95f, 0.5f);      // мелкое зерно, не пятна: пятна под сеткой оттенков шли камуфляжем

    /// <summary>Шум — в светлоту (тон кладётся цветом материала), тот же шум —
    /// в рельеф: лампа сбоку показывает волокно и неровности.</summary>
    private static StandardMaterial3D Текстура(FastNoiseLite шум, Vector3 растяжка, float от, float до, float шершавость, float рельеф = 3f)
    {
        var цвет = new Gradient();
        цвет.SetColor(0, new Color(от, от, от));
        цвет.SetColor(1, new Color(до, до, до));
        return new StandardMaterial3D
        {
            AlbedoTexture = new NoiseTexture2D { Noise = шум, Width = 256, Height = 256, Seamless = true, ColorRamp = цвет },
            NormalEnabled = true,
            NormalTexture = new NoiseTexture2D { Noise = шум, Width = 256, Height = 256, Seamless = true, AsNormalMap = true, BumpStrength = рельеф },
            Uv1Scale = растяжка,
            Roughness = шершавость,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
        };
    }

    // ---- толчок и частицы (вечер 10.12, `Дом.Экран.Сок`) ----

    /// <summary>
    /// Событие сценки — телом: частицы у места (<paramref name="x"/>, <paramref name="y"/>
    /// поля на высоте <paramref name="h"/>) и толчок камеры. Правил сценки не трогает.
    /// </summary>
    public void Отдать(Отдача о, float x, float y, float h, Color? крошки = null)
    {
        if (!_готов)
            return;
        _толчок = Mathf.Max(_толчок, о.толчок);
        Брызнуть(о.что, о.сколько, П(x, y, h), крошки);
        Брызнуть(о.ещё, о.ещё_сколько, П(x, y, h), крошки);
    }

    private float? _пол;

    /// <summary>Пол в кадре стены (y доски): долетевшее ложится на него, а не гаснет в воздухе. Зовут каждый кадр.</summary>
    public void Пол(float y) => _пол = y;

    /// <summary>Чем летит и как выглядит — `Дом.Экран.Частички`; здесь — только случай.</summary>
    private void Брызнуть(Частицы что, int сколько, Vector3 где, Color? крошки)
    {
        if (сколько <= 0 || Частички.Для(что) is not { } в)
            return;
        var цвет = в.своим && крошки is { } к ? к : new Color(в.цвет.r, в.цвет.g, в.цвет.b, в.цвет.a);
        // у стола «вверх» — к зрителю (z доски), у стены — z тоже на зрителя,
        // а тяжесть тянет вниз по y доски
        for (int i = 0; i < сколько && _частицы.Count < 160; i++)
        {
            float угол = _сл.RandfRange(0, Mathf.Tau);
            float в_бок = _сл.RandfRange(0.3f, 1f) * в.скорость, жить = в.жить * _сл.RandfRange(0.7f, 1.2f);
            _частицы.Add(new Частица
            {
                где = где + new Vector3(_сл.RandfRange(-0.01f, 0.01f), _сл.RandfRange(-0.01f, 0.01f), 0),
                скорость = new Vector3(Mathf.Cos(угол) * в_бок, Mathf.Sin(угол) * в_бок, в.вверх * в.скорость * _сл.RandfRange(0.5f, 1.2f)),
                ось = new Vector3(_сл.RandfRange(-1f, 1f), _сл.RandfRange(-1f, 1f), _сл.RandfRange(-1f, 1f) + 0.01f).Normalized(),
                угол = _сл.RandfRange(0, Mathf.Tau),
                жить = жить,
                всего = жить,
                размер = в.размер * _сл.RandfRange(0.7f, 1.4f),
                цвет = цвет,
                вид = в,
            });
        }
    }

    /// <summary>Непрерывно: дым над подгорающим, пар над кастрюлей, масло стреляет —
    /// <paramref name="в_секунду"/> частиц в среднем, случайно по кадрам.</summary>
    public void Источник(Vector3 где, Частицы что, float в_секунду, Color? цвет = null)
    {
        if (!_готов || в_секунду <= 0)
            return;
        float dt = Mathf.Min((float)GetProcessDeltaTime(), 0.05f);
        if (_сл.Randf() < в_секунду * dt)
            Брызнуть(что, 1, где, цвет);
    }

    private const int ГРЕТЬ_КАДРОВ = 4;
    private int _грели;

    /// <summary>
    /// Первые кадры первой сценки: по одной фигуре каждого рода — под столом, где их не видно. Шейдер пара, искр,
    /// прозрачного и железа движок собирает, когда их рисуют впервые, и это десятки миллисекунд под рукой: пар над
    /// первым разбитым яйцом давал кадр в 45 мс (26.12, F2 № 15). Открытие сценки и так не мгновенное — пусть там.
    /// </summary>
    private void Греть()
    {
        if (_грели >= ГРЕТЬ_КАДРОВ || !_основа_в_кадре)
            return;
        _грели++;
        var где = new Vector3(0, 0, _основа!.Position.Z - 0.3f);
        var белое = new Color(1f, 1f, 1f, 0.5f);
        Клуб(где, 0.02f, белое);
        Клуб(где, 0.02f, белое, горит: true);
        Шар(где, Vector3.One * 0.01f, белое);
        Палка(где, где + new Vector3(0.02f, 0, 0), 0.004f, белое);
        Палка(где, где + new Vector3(0.02f, 0, 0), 0.004f, Colors.Orange, 2f);
        Брус(new Transform3D(Basis.Identity, где), Vector3.One * 0.01f, Colors.Gray);
        Завиток(new Transform3D(Basis.Identity, где), 0.55f, Colors.Gray);
    }

    /// <summary>Частицы за кадр: летят, падают (у стола — на стол, у стены — вниз по стене, а есть
    /// пол — на пол), гаснут; рисуются фигурами пула.</summary>
    private void Частицы_кадр()
    {
        Греть();
        float dt = Mathf.Min((float)GetProcessDeltaTime(), 0.05f);
        var вниз = _как == Вид.СТОЛ ? new Vector3(0, 0, -1) : new Vector3(0, -1, 0);
        for (int i = _частицы.Count - 1; i >= 0; i--)
        {
            var ч = _частицы[i];
            ч.жить -= dt;
            if (ч.жить <= 0)
            {
                _частицы.RemoveAt(i);
                continue;
            }
            bool тяжёлая = ч.вид.тяжесть > 1f;
            if (!ч.лежит)
            {
                ч.скорость += вниз * ч.вид.тяжесть * dt;
                ч.скорость *= 1f - 1.5f * dt;
                ч.где += ч.скорость * dt;
                ч.угол += ч.вид.вертится * dt;
            }
            if (_как == Вид.СТОЛ && ч.где.Z < 0.002f)
            {
                ч.где.Z = 0.002f;               // легла на стол
                ч.скорость = new Vector3(ч.скорость.X * 0.3f, ч.скорость.Y * 0.3f, 0);
            }
            else if (_пол is { } пол && тяжёлая && !ч.лежит && ч.где.Y < пол + ч.размер)
            {
                ч.где.Y = пол + ч.размер * 0.6f;
                if (ч.скорость.Y < -0.5f && !ч.вид.светится)
                    ч.скорость = new Vector3(ч.скорость.X * 0.5f, -ч.скорость.Y * 0.25f, ч.скорость.Z * 0.5f);   // подскочила
                else
                {
                    ч.лежит = true;
                    ч.всего = ч.жить = ч.вид.светится ? 0.12f : Частички.ЛЕЖИТ;
                }
            }
            else if (_пол is not null && тяжёлая && !ч.лежит && !ч.вид.светится)
                ч.жить = Mathf.Max(ч.жить, 0.1f);        // до пола — не гаснет
            _частицы[i] = ч;
            Частицу(ч);
        }
    }

    private void Частицу(in Частица ч)
    {
        var цвет = ч.цвет;
        float гаснет = Mathf.Clamp(ч.жить / (ч.всего * 0.4f), 0f, 1f), р = ч.размер;
        switch (ч.вид.форма)
        {
            case ФормаЧастицы.ЧЕРТА:                      // искра: чертой по лёту, чем быстрее — тем длиннее
            {
                var хвост = ч.скорость * ч.вид.вытянута * (0.5f + 0.5f * гаснет);
                цвет = цвет.Lerp(new Color(1f, 0.36f, 0.08f), 1f - гаснет);
                Палка(ч.где, ч.где - хвост, р * (0.5f + 0.5f * гаснет), цвет, 2.6f / Mathf.Max(0.2f, Подсветка));
                break;
            }
            case ФормаЧастицы.ОСКОЛОК:
                р *= гаснет;                               // мельчает, а не тает: непрозрачному таять нечем
                Брус(new Transform3D(new Basis(ч.ось, ч.угол), ч.где), new Vector3(р * 2f * ч.вид.вытянута, р * 1.3f, р * 0.55f), цвет);
                break;
            case ФормаЧастицы.ЗАВИТОК:
                Завиток(new Transform3D(new Basis(ч.ось, ч.угол).Scaled(Vector3.One * (р / 0.006f) * гаснет), ч.где), 0.55f, цвет);
                break;
            case ФормаЧастицы.КЛУБ:
            {
                float рос = 1f - ч.жить / ч.всего;
                цвет.A *= гаснет * Mathf.Min(1f, рос * 8f + 0.3f);
                Клуб(ч.где, р * Mathf.Lerp(1f, ч.вид.пухнет, рос), цвет);
                break;
            }
            default:
            {
                цвет.A *= гаснет;
                var v = ч.скорость;
                Шар(ч.где, new Vector3(р, р, р) * (1f + 0.15f * Mathf.Min(1f, v.Length())), цвет);
                break;
            }
        }
    }

    // ---- мягкое пятно и завиток железа ----

    private static GradientTexture2D? _мягкое;
    private readonly Dictionary<long, StandardMaterial3D> _клубы = new();

    /// <summary>Мягкое пятно лицом к глазу: дым, пар, пыль, снежинка; <paramref name="горит"/> — свет, складывается.</summary>
    public void Клуб(Vector3 ц, float r, Color цвет, bool горит = false)
    {
        // доли прозрачности — по шестнадцатым: материалов немного, а таяния не видно ступеньками
        цвет.A = Mathf.Round(Mathf.Clamp(цвет.A, 0f, 1f) * 32f) / 32f;
        if (!_готов || цвет.A <= 0f || r <= 0f)
            return;
        long ключ = ((long)цвет.ToRgba32() << 1) | (горит ? 1L : 0L);
        if (!_клубы.TryGetValue(ключ, out var м))
        {
            _мягкое ??= new GradientTexture2D
            {
                Width = 48, Height = 48,
                Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
                Gradient = new Gradient { Colors = new[] { Colors.White, new Color(1, 1, 1, 0.55f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 0.45f, 1f } },
            };
            _клубы[ключ] = м = new StandardMaterial3D
            {
                AlbedoColor = цвет, AlbedoTexture = _мягкое,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = горит ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
                ShadingMode = горит ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerVertex,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true,
                DisableReceiveShadows = true,
            };
        }
        var н = Взять(КЛУБ, Colors.White, 0f, false);
        н.MaterialOverride = м;
        н.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        н.Transform = new Transform3D(Basis.FromScale(Vector3.One * r * 2f), ц);
    }

    /// <summary>Стальная стружка завитком: начало — в нуле места, вьётся вдоль +Z; <paramref name="доля"/> — сколько уже вышло.</summary>
    public void Завиток(Transform3D место, float доля, Color цвет)
    {
        int n = Mathf.Clamp(Mathf.CeilToInt(доля * 10f), 0, 10);
        if (!_готов || n == 0)
            return;
        if (_завитки[n] is not { } сетка)
            _завитки[n] = сетка = Завитком(n / 10f);
        if (_тел == _телом.Count)
        {
            var н = new MeshInstance3D();
            _доска.AddChild(н);
            _телом.Add(н);
        }
        var м = _телом[_тел++];
        м.Visible = true;
        м.Mesh = сетка;
        м.Transform = место;
        м.SetSurfaceOverrideMaterial(0, Краска(цвет, 0f, true));
    }

    private readonly ArrayMesh?[] _завитки = new ArrayMesh?[11];

    /// <summary>Лента спиралью, с обеих сторон: виток 6 мм, шаг 7 мм, к концу — шире и рыхлее.</summary>
    private static ArrayMesh Завитком(float доля)
    {
        const int НА_ВИТОК = 9;
        const float ВИТКОВ = 4.2f;
        int звеньев = Mathf.CeilToInt(ВИТКОВ * доля * НА_ВИТОК);
        (Vector3 а, Vector3 б, Vector3 нар) Звено(int i)
        {
            float в = (float)i / НА_ВИТОК, а = в * Mathf.Tau, r = 0.0042f + 0.0009f * в + 0.0006f * Mathf.Sin(в * 5f), z = 0.0072f * в;
            float шир = 0.0021f * Mathf.Min(1f, 0.3f + i * 0.4f);
            var нар = new Vector3(Mathf.Cos(а), Mathf.Sin(а), 0);
            return (нар * r + new Vector3(0, 0, z - шир), нар * (r + 0.0006f) + new Vector3(0, 0, z + шир), нар);
        }
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < звеньев; i++)
        {
            var (а0, б0, н0) = Звено(i);
            var (а1, б1, н1) = Звено(i + 1);
            foreach (float с in new[] { 1f, -1f })
                foreach (var (т, н) in с > 0 ? new[] { (а0, н0), (б0, н0), (б1, н1), (а0, н0), (б1, н1), (а1, н1) }
                                             : new[] { (а0, н0), (б1, н1), (б0, н0), (а0, н0), (а1, н1), (б1, н1) })
                {
                    ст.SetNormal(н * с);
                    ст.AddVertex(т);
                }
        }
        return ст.Commit();
    }

    /// <summary>Камера: дышит едва (рука держит, а не штатив) и вздрагивает от толчка.</summary>
    private void Камера_кадр()
    {
        float dt = Mathf.Min((float)GetProcessDeltaTime(), 0.05f);
        _часы += dt;
        _толчок = Mathf.Max(0f, _толчок - dt * 3.5f);
        float t = (float)_часы;
        var дыхание = new Vector3(Mathf.Sin(t * 0.9f) * 0.003f, Mathf.Sin(t * 1.3f) * 0.002f, 0);
        float т2 = _толчок * _толчок;
        var дрожь = new Vector3(_сл.RandfRange(-1f, 1f), _сл.RandfRange(-1f, 1f), 0) * 0.018f * т2;
        _камера.Transform = _камера_база.Translated(дыхание + дрожь);
    }

    /// <summary>Мелкая дрожь, пока зовут каждый кадр (отмычка у штифта, что держит):
    /// не толчок события, а рука, которая чувствует сопротивление.</summary>
    public void Дрожать(float сила) => _толчок = Mathf.Max(_толчок, сила);

    /// <summary>Толчок сейчас (проба).</summary>
    public float Толчок_сейчас => _толчок;

    /// <summary>Частиц в воздухе (проба).</summary>
    public int Частиц => _частицы.Count;

    /// <summary>Пульс подсветки: 0.35…1 раз в секунду — «сюда».</summary>
    public static float Пульс(float фаза = 0f)
        => 0.675f + 0.325f * Mathf.Sin((float)(Time.GetTicksMsec() / 1000.0 * Mathf.Tau) + фаза);
}
