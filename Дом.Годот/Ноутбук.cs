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

using Godot;

namespace Дом.Годот;

public partial class Ноутбук : Node3D
{
    public const float ШИРИНА = 0.34f, ГЛУБИНА = 0.24f, ТОЛЩИНА = 0.02f;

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

    /// <summary>Крышка поднята (или поднимается).</summary>
    public bool Открыт { get; private set; }

    /// <summary>Середина экрана открытой крышки — куда смотрит работающий.</summary>
    public Vector3 Экран_где => ToGlobal(new Vector3(0, ТОЛЩИНА + 0.11f, -ГЛУБИНА / 2 - 0.03f));

    public override void _Ready()
    {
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
        if (Открыт == да || _петля is null)
            return;
        Открыт = да;
        _твин?.Kill();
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
        _экран.AlbedoColor = вкл ? Colors.White : new Color(0.04f, 0.04f, 0.045f);
        _свет.LightEnergy = вкл ? 0.35f : 0f;
        if (вкл)
            Страница(_страница);
    }

    public override void _Process(double delta)
    {
        if (!Открыт || _свет.LightEnergy <= 0f)
            return;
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

    private static StandardMaterial3D Мат(Color цвет, float шершавость)
        => new() { AlbedoColor = цвет, Roughness = шершавость };

    private static void Коробка(Node3D куда, StandardMaterial3D м, Vector3 размер, Vector3 где)
        => куда.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, MaterialOverride = м, Position = где });
}
