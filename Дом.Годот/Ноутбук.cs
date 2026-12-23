// Ноутбук героя на столе своей квартиры (критика пролога автором 03.12.2026:
// «когда я сел работать за ПК в первый день, я делал это стоя… я хотел бы,
// чтобы ПК открывался и проигрывалась анимация, что я работаю»).
//
// Модель кодом: корпус, клавиатура, тачпад, крышка на петле, экран. Закрыт —
// крышка лежит, экран тёмный. За работой (`Открыть(true)`) крышка поднимается,
// экран светится, а на нём идёт работа: таблица заполняется ячейка за ячейкой,
// письмо пишется слово за словом, курсор мигает. Картинка маленькая, 96 × 60,
// — под пиксельный фильтр мира. Броска нет: что печатается, решает счётчик
// (`Хэш`), а не генератор — смотреть на экран не исход, а вид.
//
// Компьютер автора (03.12.2026, «добавил 3 новые модели»): системный блок,
// монитор и мышь — `модели/мебель/pc.glb`, `monitor.glb`, `mouse.glb`
// (конвейер мебели: размер в метрах, пластик кодом, экран развёрнут 0..1).
// Есть файлы — на столе компьютер: монитор у дальнего края, перед ним
// клавиатура (кодом — её автор не прислал), справа мышь и башня блока;
// «открыть» — экран загорается через полсекунды, на блоке огонёк. Работа
// на экране та же, картинка — на экране монитора. Нет файлов — ноутбук.
// Имя класса осталось от ноутбука: снаружи у рабочего места всё то же.

using Godot;

namespace Дом.Годот;

public partial class Ноутбук : Node3D
{
    public const float ШИРИНА = 0.34f, ГЛУБИНА = 0.24f, ТОЛЩИНА = 0.02f;

    private const string ПК = "res://модели/мебель/";

    /// <summary>Компьютер автора лежит в игре — на столе он, а не ноутбук.</summary>
    public static bool Компьютер
        => ResourceLoader.Exists(ПК + "monitor.glb") && ResourceLoader.Exists(ПК + "pc.glb")
           && ResourceLoader.Exists(ПК + "mouse.glb");

    /// <summary>Что занимает на столе (вдоль края к стулу × вглубь стола).</summary>
    public static float Ширина => Компьютер ? 0.80f : ШИРИНА;
    public static float Глубина => Компьютер ? 0.50f : ГЛУБИНА;

    // компьютер: где что стоит (+Z — к стулу, +X — правая рука сидящего);
    // блок отодвинут вглубь — сидящему он стоял у самого лица
    private static readonly Vector3 МОНИТОР = new(-0.12f, 0, -0.16f), КЛАВИАТУРА = new(-0.12f, 0, 0.14f),
                                    МЫШЬ = new(0.14f, 0, 0.15f), БЛОК = new(0.29f, 0, -0.07f);
    private static readonly Vector3 КЛАВИАТУРА_РАЗМЕР = new(0.44f, 0.022f, 0.15f);
    private static readonly Color ОГОНЁК = new("#5cff6a");

    private bool _пк;
    private MeshInstance3D? _экран_сетка;     // монитор: сетка с экраном
    private Vector3 _экран_центр;             // середина экрана в осях этой сетки
    private StandardMaterial3D? _огонёк;

    /// <summary>Крышка открыта: 105° от закрытой (вокруг петли, назад).</summary>
    private const float ОТКРЫТ = -1.83f;

    private const int Ш = 96, В = 60;

    private Node3D _петля = null!;
    private StandardMaterial3D _экран = null!;
    private Image _рис = null!;
    private ImageTexture _текстура = null!;
    private OmniLight3D _свет = null!;
    private Tween? _твин;

    // что печатается: страница — список мест под строку (x, y, знаков)
    private readonly List<(int x, int y, int знаков)> _места = new();
    private Color _фон, _знак;
    private int _страница, _место, _в_месте;
    private double _след, _мигать;
    private bool _курсор;
    private Rect2I? _курсор_где;

    /// <summary>Экран не белее комнаты (24.12, автор: «открывается excel таблица,
    /// у экрана жуткий пересвет»): белый лист таблицы во весь монитор без света
    /// и теней выжигал полкадра. Лист — серый, ролик и игра — ярче: они темнее сами.</summary>
    private static readonly Color ЯРКОСТЬ_ТАБЛИЦЫ = new(0.50f, 0.52f, 0.55f), ЯРКОСТЬ_КИНО = new(0.72f, 0.73f, 0.76f);
    private const float СВЕТ_ЭКРАНА = 0.16f;

    /// <summary>Крышка поднята (или поднимается).</summary>
    public bool Открыт { get; private set; }

    /// <summary>Середина экрана открытой крышки (у компьютера — монитора) —
    /// куда смотрит работающий.</summary>
    public Vector3 Экран_где
        => _пк && _экран_сетка is { } с && IsInstanceValid(с) ? с.GlobalTransform * _экран_центр
         : ToGlobal(new Vector3(0, ТОЛЩИНА + 0.11f, -ГЛУБИНА / 2 - 0.03f));

    public override void _Ready()
    {
        _рис = Image.CreateEmpty(Ш, В, false, Image.Format.Rgb8);
        _рис.Fill(new Color("#0b0c0e"));
        _текстура = ImageTexture.CreateFromImage(_рис);
        _экран = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoTexture = _текстура,
            AlbedoColor = new Color(0.04f, 0.04f, 0.045f),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
        };
        if (Компьютер && Собрать_компьютер())
            return;
        var корпус = Мат(new Color("#2a2c30"), 0.45f);
        Коробка(this, корпус, new Vector3(ШИРИНА, ТОЛЩИНА, ГЛУБИНА), new Vector3(0, ТОЛЩИНА / 2, 0));
        // клавиатура и тачпад — внутри объёма закрытой крышки: видны, только когда открыт
        Коробка(this, Мат(new Color("#121316"), 0.75f), new Vector3(ШИРИНА - 0.04f, 0.001f, 0.11f),
                new Vector3(0, ТОЛЩИНА + 0.0005f, -0.03f));
        for (int ряд = 0; ряд < 4; ряд++)          // ряды клавиш — светлее зазоров
            Коробка(this, Мат(new Color("#26282d"), 0.6f), new Vector3(ШИРИНА - 0.05f, 0.0012f, 0.018f),
                    new Vector3(0, ТОЛЩИНА + 0.0006f, -0.074f + ряд * 0.026f));
        Коробка(this, Мат(new Color("#33353a"), 0.3f), new Vector3(0.09f, 0.0008f, 0.055f),
                new Vector3(0, ТОЛЩИНА + 0.0004f, 0.075f));

        _петля = new Node3D { Name = "петля", Position = new Vector3(0, ТОЛЩИНА, -ГЛУБИНА / 2) };
        AddChild(_петля);
        float д = ГЛУБИНА - 0.01f;
        Коробка(_петля, корпус, new Vector3(ШИРИНА, 0.012f, д), new Vector3(0, 0.006f, д / 2));
        // знак на спинке крышки
        Коробка(_петля, Мат(new Color("#7a7d85"), 0.25f), new Vector3(0.035f, 0.0008f, 0.035f),
                new Vector3(0, 0.0124f, д / 2));

        // экран — на внутренней стороне крышки: у закрытой смотрит вниз, в корпус
        _петля.AddChild(new MeshInstance3D
        {
            Name = "экран",
            Mesh = new QuadMesh { Size = new Vector2(ШИРИНА - 0.03f, д - 0.04f) },
            MaterialOverride = _экран,
            Position = new Vector3(0, -0.0008f, д / 2),
            Rotation = new Vector3(Mathf.Pi / 2, 0, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _свет = new OmniLight3D
        {
            Position = new Vector3(0, -0.12f, д / 2),
            LightColor = new Color("#d6e2ff"),
            LightEnergy = 0f,
            OmniRange = 1.4f,
            ShadowEnabled = false,
        };
        _петля.AddChild(_свет);
    }

    /// <summary>Открыть (поднять крышку, включить экран) или закрыть.</summary>
    public void Открыть(bool да)
    {
        if (Открыт == да || (_петля is null && !_пк))
            return;
        Открыт = да;
        _твин?.Kill();
        _твин = null;
        if (_пк)
        {
            // монитор загорается не сразу; пустой твин Godot ругает — без него
            if (!да)
            {
                Экран(false);
                return;
            }
            _твин = CreateTween();
            _твин.TweenInterval(0.45);
            _твин.TweenCallback(Callable.From(() => Экран(true)));
            return;
        }
        _твин = CreateTween();
        _твин.TweenProperty(_петля, "rotation:x", да ? ОТКРЫТ : 0f, да ? 0.8 : 0.55)
             .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        if (да)
            _твин.TweenCallback(Callable.From(() => Экран(true)));
        else
            Экран(false);
    }

    private void Экран(bool вкл)
    {
        _экран.AlbedoColor = вкл ? (_кино.Length == 0 ? ЯРКОСТЬ_ТАБЛИЦЫ : ЯРКОСТЬ_КИНО) : new Color(0.04f, 0.04f, 0.045f);
        _свет.LightEnergy = вкл ? СВЕТ_ЭКРАНА : 0f;
        if (_огонёк is not null)
            _огонёк.Emission = вкл ? ОГОНЁК : Colors.Black;   // флаг не трогать — шейдер пересобрался бы
        if (вкл && _кино.Length == 0)
            Страница(_страница);
        else if (вкл)
        {
            Рабочий_стол();
            _текстура.Update(_рис);
        }
    }

    public override void _Process(double delta)
    {
        if (!Открыт || _свет.LightEnergy <= 0f)
            return;
        if (_кино.Length > 0)
        {
            Кино_кадр(delta);                   // видео или игра (`Ноутбук.Кино.cs`)
            return;
        }
        _мигать += delta;
        bool мигнул = false;
        if (_мигать >= 0.45)
        {
            _мигать = 0;
            _курсор = !_курсор;
            мигнул = true;
        }
        _след -= delta;
        bool печатать = _след <= 0;
        if (!мигнул && !печатать)
            return;
        Стереть_курсор();           // сперва — иначе он съест край нового знака
        if (печатать)
            Знак();
        Курсор();
        _текстура.Update(_рис);
    }

    /// <summary>Детерминированный «бросок» вида: смотреть — не исход.</summary>
    private static uint Хэш(int а, int б, int в)
    {
        uint x = 2166136261;
        foreach (int ч in new[] { а, б, в })
        {
            x ^= (uint)ч;
            x *= 16777619;
            x ^= x >> 13;
        }
        return x;
    }

    /// <summary>Нарисовать страницу и разметить, где на ней пишется:
    /// чётная — таблица, нечётная — письмо.</summary>
    private void Страница(int номер)
    {
        _места.Clear();
        _место = 0;
        _в_месте = 0;
        _курсор_где = null;
        if (номер % 2 == 0)
        {
            _фон = new Color("#f1f3f5");
            _знак = new Color("#39414a");
            _рис.Fill(_фон);
            _рис.FillRect(new Rect2I(0, 0, Ш, 5), new Color("#2f6f4f"));          // полоса таблицы
            _рис.FillRect(new Rect2I(0, 6, Ш, 5), new Color("#dde3e8"));          // буквы столбцов
            _рис.FillRect(new Rect2I(0, 6, 10, В - 6), new Color("#dde3e8"));     // номера строк
            int[] столбцы = { 10, 34, 58, 78, Ш };
            for (int y = 11; y < В; y += 6)
                _рис.FillRect(new Rect2I(0, y, Ш, 1), new Color("#c9d1d8"));
            foreach (int x in столбцы)
                _рис.FillRect(new Rect2I(x, 6, 1, В - 6), new Color("#c9d1d8"));
            for (int y = 13, ряд = 0; y + 3 < В; y += 6, ряд++)
                for (int с = 0; с < столбцы.Length - 1; с++)
                {
                    int ширина = столбцы[с + 1] - столбцы[с] - 3;
                    int знаков = 2 + (int)(Хэш(номер, ряд, с) % (uint)Mathf.Max(1, ширина / 2 - 2));
                    _места.Add((столбцы[с] + 2, y, знаков));
                }
        }
        else
        {
            _фон = new Color("#fbfbfb");
            _знак = new Color("#30343a");
            _рис.Fill(_фон);
            _рис.FillRect(new Rect2I(0, 0, Ш, 5), new Color("#3b5ea8"));          // полоса почты
            _рис.FillRect(new Rect2I(4, 8, 30, 2), new Color("#9aa3ad"));         // кому
            _рис.FillRect(new Rect2I(4, 12, 44, 2), new Color("#9aa3ad"));        // тема
            _рис.FillRect(new Rect2I(4, 16, Ш - 8, 1), new Color("#d5dae0"));
            for (int y = 20, ряд = 0; y + 2 < В - 4; y += 4, ряд++)
            {
                bool абзац = Хэш(номер, ряд, 7) % 5 == 0;
                if (абзац)
                    continue;
                int знаков = 30 + (int)(Хэш(номер, ряд, 3) % 14);
                _места.Add((4, y, знаков));
            }
        }
        _текстура.Update(_рис);
    }

    /// <summary>Следующий знак: в месте — кусочек строки (пробел — пусто),
    /// место кончилось — к следующему, страница кончилась — новая.</summary>
    private void Знак()
    {
        if (_место >= _места.Count)
        {
            _страница++;
            Страница(_страница);
            _след = 0.8;
            return;
        }
        var (x, y, знаков) = _места[_место];
        int i = _в_месте++;
        bool пробел = i > 0 && Хэш(_страница, _место, i) % 6 == 0;
        if (!пробел)
            _рис.FillRect(new Rect2I(x + i * 2, y, 2, 2), _знак);
        _след = 0.06 + Хэш(_место, i, _страница) % 9 * 0.012;
        if (_в_месте >= знаков)
        {
            _место++;
            _в_месте = 0;
            _след += 0.18;       // переход к следующей ячейке или строке
        }
    }

    /// <summary>Курсор — палочка после последнего знака, мигает.</summary>
    private void Стереть_курсор()
    {
        if (_курсор_где is { } было)
            _рис.FillRect(было, _фон);
        _курсор_где = null;
    }

    private void Курсор()
    {
        if (!_курсор || _место >= _места.Count)
            return;
        var (x, y, _) = _места[_место];
        var где = new Rect2I(Mathf.Min(x + _в_месте * 2, Ш - 1), y - 1, 1, 4);
        _рис.FillRect(где, new Color("#1c1f24"));
        _курсор_где = где;
    }

    /// <summary>
    /// Компьютер автора на столе. Модели — низом и серединой в начале своих
    /// осей (конвейер), лицом в +X (мышь — носом в −X); здесь лицом к стулу
    /// (+Z) — поворот на −90°. Экран монитора — поверхность с материалом
    /// «screen_dark»: на неё ложится картинка работы. Чего-то нет — false,
    /// и на столе будет ноутбук.
    /// </summary>
    private bool Собрать_компьютер()
    {
        var монитор = Модель("monitor");
        var блок = Модель("pc");
        var мышь = Модель("mouse");
        if (монитор is null || блок is null || мышь is null)
        {
            монитор?.Free();
            блок?.Free();
            мышь?.Free();
            return false;
        }
        foreach (var (что, где) in new[] { (монитор, МОНИТОР), (блок, БЛОК), (мышь, МЫШЬ) })
        {
            что.Position = где;
            что.RotationDegrees = new Vector3(0, -90, 0);
            AddChild(что);
        }
        // экран: поверхность «screen_dark» — наш материал; середина — для взгляда
        foreach (var н in монитор.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)н;
            if (mi.Mesh is not { } меш)
                continue;
            for (int i = 0; i < меш.GetSurfaceCount(); i++)
            {
                if (меш.SurfaceGetMaterial(i)?.ResourceName != "screen_dark")
                    continue;
                mi.SetSurfaceOverrideMaterial(i, _экран);
                var точки = меш.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                if (точки.Length == 0)
                    continue;
                var р = new Aabb(точки[0], Vector3.Zero);
                foreach (var т in точки)
                    р = р.Expand(т);
                _экран_сетка = mi;
                _экран_центр = р.GetCenter();
            }
        }
        if (_экран_сетка is null)
        {
            GD.PrintErr("[компьютер] у монитора нет экрана (материал «screen_dark») — на столе ноутбук");
            foreach (var что in new Node[] { монитор, блок, мышь })
            {
                RemoveChild(что);
                что.Free();
            }
            return false;
        }
        _пк = true;

        // клавиатура кодом: корпус и ряды клавиш
        Коробка(this, Мат(new Color("#1b1c1f"), 0.6f), КЛАВИАТУРА_РАЗМЕР,
                КЛАВИАТУРА + new Vector3(0, КЛАВИАТУРА_РАЗМЕР.Y / 2, 0));
        for (int ряд = 0; ряд < 5; ряд++)
            Коробка(this, Мат(new Color("#2c2e33"), 0.55f), new Vector3(КЛАВИАТУРА_РАЗМЕР.X - 0.03f, 0.004f, 0.02f),
                    КЛАВИАТУРА + new Vector3(0, КЛАВИАТУРА_РАЗМЕР.Y + 0.002f, -0.05f + ряд * 0.025f));

        // огонёк питания на лице блока (лицо блока — к стулу, +Z)
        _огонёк = new StandardMaterial3D
        {
            AlbedoColor = new Color("#1d2a1d"),
            Emission = Colors.Black,
            EmissionEnergyMultiplier = 2.5f,
            EmissionEnabled = true,
        };
        Коробка(this, _огонёк, new Vector3(0.008f, 0.008f, 0.004f), БЛОК + new Vector3(0.05f, 0.33f, 0.214f));

        // свет экрана — перед экраном, в осях стола
        var к_себе = GlobalTransform.AffineInverse() * _экран_сетка.GlobalTransform;
        _свет = new OmniLight3D
        {
            Position = к_себе * (_экран_центр + Vector3.Right * 0.12f),
            LightColor = new Color("#d6e2ff"),
            LightEnergy = 0f,
            OmniRange = 1.4f,
            ShadowEnabled = false,
        };
        AddChild(_свет);
        return true;
    }

    private static Node3D? Модель(string имя)
    {
        string путь = ПК + имя + ".glb";
        return ResourceLoader.Exists(путь) && GD.Load<PackedScene>(путь)?.Instantiate() is Node3D н ? н : null;
    }

    private static StandardMaterial3D Мат(Color цвет, float шершавость)
        => new() { AlbedoColor = цвет, Roughness = шершавость };

    private static void Коробка(Node3D куда, StandardMaterial3D м, Vector3 размер, Vector3 где)
        => куда.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, MaterialOverride = м, Position = где });
}
