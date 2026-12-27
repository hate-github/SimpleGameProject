// Стенд ситуаций — не игра (22.12.2026, автор: «собери стенды для ситуаций
// в игре: полка магазина, и человек берёт с полки вещи»).
//
// Настоящие соседи (`Сосед3D` со скелетом, клипами, взглядом и суставами)
// у настоящих вещей, без дома и без партии: смотреть, как рука берёт, стучит,
// звонит, кладёт, — и мерить это числом.
//
// Открыть: сцена `стенд.tscn`, в редакторе — F6. ← и → — ситуация, пробел —
// сначала, L — локти «как было» и «мимо тела», T — медленно, правая кнопка
// мыши — облететь, колесо — ближе.
//
// Из консоли: `-- --замер` — все клипы людей разом и ситуации, таблицей в журнал
// (насколько рука в теле, см; насколько ладонь мимо цели, см); `-- --снимки=папка`
// — кадр каждой ситуации; `--только=имя` — одна.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Стенд : Node3D
{
    private sealed record Ситуация(string имя, string что, System.Action<Стенд> построить, System.Action<Стенд, double>? кадр = null,
                                   Vector3? глаз = null, Vector3? смотреть = null, double снять = 2.0);

    private static readonly Движение ВЗЯТЬ = new(Анимация.Pick), ПОЛОЖИТЬ = new(Анимация.Place),
        ЗВОНИТЬ = new(Анимация.Ring), СТУЧАТЬ = new(Анимация.Interact), ТОЛКАТЬ = new(Анимация.Push);

    private static readonly IReadOnlyList<Ситуация> СИТУАЦИИ = new Ситуация[]
    {
        new("старик", "говорит с героем, стойка стариковская", с => с.Говорит("пётр", старый: true),
            (с, t) => с._люди[0].Слушает_героя(говорит: true), new Vector3(0.7f, 1.5f, -1.5f)),
        new("лицо_старика", "вблизи: черты, моргает, говорит", с => с.Говорит("пётр", старый: true),
            (с, t) => с._люди[0].Слушает_героя(говорит: true), new Vector3(0.10f, 1.58f, -0.75f), new Vector3(0, 1.58f, 0)),
        new("лицо_соседки", "вблизи: женское лицо", с => с.Говорит("оксана", старый: false), null,
            new Vector3(0.10f, 1.58f, -0.75f), new Vector3(0, 1.58f, 0)),
        new("лицо_злого", "вблизи: зол на героя", с => { с.Говорит("сергей", старый: false); Сосед3D.Злы_задать(new[] { "сергей" }); }, null,
            new Vector3(0.10f, 1.58f, -0.75f), new Vector3(0, 1.58f, 0)),
        new("старик_ждёт", "стоит, руки за спиной", с => с.Говорит("пётр", старый: true), null, new Vector3(1.3f, 1.4f, 1.0f)),
        new("сосед", "говорит с героем", с => с.Говорит("сергей", старый: false),
            (с, t) => с._люди[0].Слушает_героя(говорит: true), new Vector3(0.7f, 1.5f, -1.5f)),
        new("пара", "двое говорят между собой", с =>
            {
                с.Человек("оксана", new Vector3(-0.55f, 0, 0), -90);
                с.Человек("виктор", new Vector3(0.55f, 0, 0), 90);
                с._люди[0].Заговорил_с(с._люди[1]);
            }, (с, t) =>
            {
                if (с._раз(t, 3.0))
                    с._люди[(int)(t / 3.0) % 2].Заговорил_с(с._люди[1 - (int)(t / 3.0) % 2]);
            }, new Vector3(0.1f, 1.5f, -2.1f)),
        new("полка", "берёт с полки на уровне груди и кладёт в корзинку", с => с.Полка(1.18f),
            (с, t) => с.Берёт(t, 3.4), new Vector3(1.5f, 1.55f, 0.55f), new Vector3(0, 1.05f, -0.3f), 0.9),
        new("полка_низ", "берёт с нижней полки", с => с.Полка(0.62f),
            (с, t) => с.Берёт(t, 3.4), new Vector3(1.5f, 1.45f, 0.55f), new Vector3(0, 0.9f, -0.3f), 0.9),
        new("полка_верх", "берёт с верхней полки", с => с.Полка(1.62f),
            (с, t) => с.Берёт(t, 3.4), new Vector3(1.5f, 1.65f, 0.55f), new Vector3(0, 1.3f, -0.3f), 0.9),
        new("касса", "выкладывает на ленту", с => с.Касса(),
            (с, t) => с.Кладёт(t, 5.0), new Vector3(1.7f, 1.6f, 0.4f), new Vector3(0, 0.95f, -0.35f), 2.55),
        new("звонок", "звонит в дверь", с => с.Дверь(),
            (с, t) => с.У_двери(t, ЗВОНИТЬ, new Vector3(0.62f, 1.35f, -0.65f)), new Vector3(1.4f, 1.5f, 0.7f), new Vector3(0.1f, 1.2f, -0.4f), 1.0),
        new("стук", "стучит в дверь", с => с.Дверь(),
            (с, t) => с.У_двери(t, СТУЧАТЬ, new Vector3(0.12f, 1.45f, -0.62f)), new Vector3(1.4f, 1.5f, 0.7f), new Vector3(0.1f, 1.2f, -0.4f), 0.85),
        new("толкает", "толкает створку", с => с.Дверь(),
            (с, t) => с.У_двери(t, ТОЛКАТЬ, new Vector3(0.25f, 1.15f, -0.62f)), new Vector3(1.4f, 1.5f, 0.7f), new Vector3(0.1f, 1.2f, -0.4f), 1.45),
        new("скамейка", "сидит и говорит", с =>
            {
                с.Коробка("лавка", new Vector3(1.6f, 0.06f, 0.4f), new Vector3(0, 0.44f, 0.42f), "#6b4a30");
                с.Человек("раиса", Vector3.Zero, 0);
                с._люди[0].Держать(new Руки("", null, false), new Движение(Анимация.Sit));
            }, null, new Vector3(1.2f, 1.2f, -1.5f), new Vector3(0, 0.75f, 0.1f), 4.0),
        new("ящик", "шарит на корточках в ящике", с =>
            {
                с.Коробка("ящик", new Vector3(0.6f, 0.35f, 0.4f), new Vector3(0, 0.175f, -0.55f), "#7a5b38");
                с.Человек("толик", Vector3.Zero, 0);
                с._люди[0].Держать(new Руки("", null, false), new Движение(Анимация.Loot));
            }, null, new Vector3(1.3f, 1.1f, -0.9f), new Vector3(0, 0.6f, -0.2f), 5.0),
        new("замок", "ломает замок монтировкой", с =>
            {
                с.Дверь();
                с._люди[0].Держать(new Руки("монтировка", "Crowbar", true), new Движение(Анимация.BreakLock, "Crowbar"));
            }, null, new Vector3(1.6f, 1.5f, 0.6f), new Vector3(0, 1.0f, -0.4f), 1.2),
        new("отмычка", "у замка на колене с отмычкой", с =>
            {
                с.Дверь();
                с._люди[0].Держать(new Руки("отмычка", "Lockpick", false), new Движение(Анимация.BreakLock, "Lockpick"));
            }, null, new Vector3(1.6f, 1.3f, 0.6f), new Vector3(0, 0.8f, -0.4f), 3.0),
        new("разбор", "разбирает мебель на колене, рядом — топором", с =>
            {
                с.Человек("сергей", new Vector3(-0.6f, 0, 0), 0);
                с.Человек("виктор", new Vector3(0.7f, 0, 0), 0);
                с._люди[0].Держать(new Руки("", null, false), new Движение(Анимация.UseTool));
                с._люди[1].Держать(new Руки("топор", "Axe", false), new Движение(Анимация.UseTool, "Axe"));
            }, null, new Vector3(1.4f, 1.4f, -2.4f), new Vector3(0, 0.8f, 0), 3.0),
        new("кулаком", "бьёт кулаком и целится из пистолета", с =>
            {
                с.Человек("сергей", new Vector3(-0.6f, 0, 0), 0);
                с.Человек("виктор", new Vector3(0.7f, 0, 0), 0);
                с._люди[0].Держать(new Руки("", null, false), new Движение(Анимация.Attack));
                с._люди[1].Держать(new Руки("пистолет", "Pistol", false), new Движение(Анимация.Attack, "Pistol"));
            }, null, new Vector3(1.6f, 1.5f, -2.4f), new Vector3(0, 1.1f, 0), 1.2),
        new("снежок", "получил снежком, другой бросает", с =>
            {
                с.Человек("сергей", new Vector3(-0.6f, 0, 0), 0);
                с.Человек("виктор", new Vector3(0.7f, 0, 0), 0);
            }, (с, t) =>
            {
                if (!с._раз(t, 2.5))
                    return;
                с._люди[0].Сделать(new Движение(Анимация.Hit, (int)(t / 2.5) % 2 == 0 ? null : Анимации.ГОЛОВА));
                с._люди[1].Сделать(new Движение(Анимация.Throw));
            }, new Vector3(1.6f, 1.5f, -2.4f), new Vector3(0, 1.1f, 0), 0.7),
        new("оружие_стоят", "с вещью в руке стоят", с => с.С_вещами(Анимация.Idle), null, new Vector3(0.9f, 1.35f, -4.6f), new Vector3(0, 0.95f, 0), 1.6),
        new("оружие_сбоку", "стоят, сбоку", с => с.С_вещами(Анимация.Idle), null, new Vector3(4.4f, 1.35f, -2.2f), new Vector3(0.2f, 0.95f, 0), 1.6),
        new("оружие_идут", "с вещью в руке идут", с => с.С_вещами(Анимация.Walk), null, new Vector3(0.9f, 1.35f, -4.6f), new Vector3(0, 0.95f, 0), 1.9),
        new("оружие_идут_2", "идут, другая нога", с => с.С_вещами(Анимация.Walk), null, new Vector3(0.9f, 1.35f, -4.6f), new Vector3(0, 0.95f, 0), 2.35),
        new("оружие_бьют", "бьют и целятся", с => с.С_вещами(Анимация.Attack), null, new Vector3(0.9f, 1.35f, -4.6f), new Vector3(0, 0.95f, 0), 1.6),
        new("говорят_с_вещью", "говорят, а в руке бита, топор, лом, молоток", с => с.С_вещами(Анимация.Talk, "Club", "Axe", "Crowbar", "Hammer"), null, new Vector3(0.6f, 1.35f, -2.9f), new Vector3(0, 1.0f, 0), 1.4),
        new("спорят_с_вещью", "спорят, а в руке бита, топор, лом, молоток", с => с.С_вещами(Анимация.Argue, "Club", "Axe", "Crowbar", "Hammer"), null, new Vector3(0.6f, 1.35f, -2.9f), new Vector3(0, 1.0f, 0), 1.4),
        new("хват_топор", "топор, лом, молоток вблизи", с => с.С_вещами(Анимация.Idle, "Axe", "Crowbar", "Hammer"), null, new Vector3(-0.5f, 1.25f, -2.0f), new Vector3(0, 0.95f, 0), 1.6),
        new("хват_ружьё", "ружьё, карабин, пистолет вблизи", с => с.С_вещами(Анимация.Idle, "Shotgun", "Rifle", "Pistol"), null, new Vector3(-0.5f, 1.25f, -2.0f), new Vector3(0, 0.95f, 0), 1.6),
        new("хват_ружьё_идут", "идут: ружьё, карабин, пистолет", с => с.С_вещами(Анимация.Walk, "Shotgun", "Rifle", "Pistol"), null, new Vector3(-0.5f, 1.25f, -2.0f), new Vector3(0, 0.95f, 0), 1.9),
        new("хват_бьют", "бьют: пистолет, нож, лом", с => с.С_вещами(Анимация.Attack, "Pistol", "Knife", "Crowbar"), null, new Vector3(-0.5f, 1.25f, -2.0f), new Vector3(0, 0.95f, 0), 1.6),
        new("мёрзнет", "кашляет и греет руки", с => с.Человек("лида", Vector3.Zero, 0), (с, t) =>
            {
                if (с._раз(t, 4.0))
                    с._люди[0].Сделать(new Движение((int)(t / 4.0) % 2 == 0 ? Анимация.WarmHands : Анимация.Cough));
            }, new Vector3(0.6f, 1.5f, -1.5f), null, 1.8),
    };

    private readonly List<Сосед3D> _люди = new();
    private Node3D _сцена = null!;
    private Camera3D _глаза = null!;
    private Label _подпись = null!;
    private int _какая;
    private double _t, _был_t = -1;
    private Vector3 _цель_руки;
    private float _рыск, _тангаж, _даль = 2f;
    private Vector3 _центр;
    private bool _мимо_тела = true;
    private readonly List<(double t, float мимо)> _касания = new();
    private float _глубже;

    public override void _Ready()
    {
        Мир_вокруг();
        _глаза = new Camera3D { Fov = 55 };
        AddChild(_глаза);
        if (!OS.GetCmdlineUserArgs().Contains("--замер"))
        {
            // вид — как в игре: тушь, краска, люди (`ДомУзел.Вид.cs`)
            _глаза.AddChild(new Тушь3D());
            Люди.Рисованными(true);
            Сосед3D.Черты_задать(new[] { ("пётр", (string?)"м", 71), ("сергей", "м", 44), ("оксана", "ж", 34), ("виктор", "м", 38), ("валя", "ж", 63) });
            var под = new CanvasLayer { Layer = 1 };
            AddChild(под);
            под.AddChild(new ПиксельUI { Комиксом = true, Строк = Комикс.СТРОК, Мира = true });
            ПиксельUI.Цвет(Комикс.Цвет(МестоЦвета.Подъезд, ночь: false, буран: false));
        }
        var слой = new CanvasLayer { Layer = 10 };
        AddChild(слой);
        _подпись = new Label { Position = new Vector2(14, 10) };
        _подпись.AddThemeColorOverride("font_shadow_color", Colors.Black);
        слой.AddChild(_подпись);
        var чем = OS.GetCmdlineUserArgs();
        string? Чем(string имя) => чем.FirstOrDefault(а => а.StartsWith(имя + "="))?[(имя.Length + 1)..];
        _мимо_тела = !чем.Contains("--как_было");
        var какие = СИТУАЦИИ.Where(с => Чем("--только") is not { } т || т.Split(',').Contains(с.имя)).ToList();
        if (чем.Contains("--замер"))
            _ = Замер(какие);
        else if (Чем("--снимки") is { } папка)
            _ = Снимки(папка, какие);
        else
            Поставить(Чем("--только") is { } т ? СИТУАЦИИ.ToList().FindIndex(с => с.имя == т) : 0);
    }

    // ------------------------------------------------------------ что стоит

    private void Мир_вокруг()
    {
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color("#565b52"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color("#a9b0b8"),
                AmbientLightEnergy = 0.55f,
            },
        });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-48, 140, 0), ShadowEnabled = true, LightColor = new Color("#ffe9c8"), LightEnergy = 1.1f });
        Плита(this, "пол", new Vector3(8, 0.1f, 8), new Vector3(0, -0.05f, 0), "#77705f");
    }

    private static void Плита(Node где, string имя, Vector3 размер, Vector3 место, string цвет)
        => где.AddChild(new MeshInstance3D
        {
            Name = имя,
            Mesh = new BoxMesh { Size = размер },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(цвет), Roughness = 0.9f },
            Position = место,
        });

    private void Коробка(string имя, Vector3 размер, Vector3 место, string цвет) => Плита(_сцена, имя, размер, место, цвет);

    /// <summary>Сосед на месте, твёрдый и без сетки: лицом — градусы, 0 — в −Z.</summary>
    private Сосед3D Человек(string id, Vector3 где, float лицом)
    {
        var ф = Сосед3D.Собрать(id, "", Мир.Пальто(id), new Color("#8a6f56"));
        _сцена.AddChild(ф);
        ф.Position = где;
        ф.Встать(где, лицом, id, твёрдый: false);
        _люди.Add(ф);
        return ф;
    }

    private void Говорит(string id, bool старый)
    {
        Сосед3D.Старые_задать(старый ? new[] { id } : System.Array.Empty<string>());
        Человек(id, Vector3.Zero, 0);
        Сосед3D.Герой_где = new Vector3(0, 0, -1.3f);
    }

    /// <summary>Шестеро в ряд, каждый со своей вещью: как держат соседи (`Хват.СОСЕДА`).</summary>
    private void С_вещами(Анимация что, params string[] вещи)
    {
        if (вещи.Length == 0)
            вещи = new[] { "Axe", "Crowbar", "Hammer", "Shotgun", "Rifle", "Pistol", "Knife" };
        for (int i = 0; i < вещи.Length; i++)
        {
            var ф = Человек(i % 2 == 0 ? "сергей" : "виктор", new Vector3((i - (вещи.Length - 1) / 2f) * 0.95f, 0, 0), 0);
            ф.Держать(new Руки(вещи[i], вещи[i], false), new Движение(что, вещи[i]));
        }
    }

    private void Полка(float высота)
    {
        foreach (float y in new[] { 0.12f, 0.55f, 1.0f, 1.45f, 1.9f })
            Коробка("доска", new Vector3(1.6f, 0.03f, 0.4f), new Vector3(0, y, -0.68f), "#8b8f8a");
        Коробка("зад", new Vector3(1.6f, 1.95f, 0.03f), new Vector3(0, 0.98f, -0.89f), "#6d716c");
        foreach (float y in new[] { 0.565f, 1.015f, 1.465f })
            for (int i = 0; i < 9; i++)
            {
                var банка = Мир.Модель_товара(i % 2 == 0 ? "говядина" : "шпроты");
                банка.Position = new Vector3(-0.64f + 0.16f * i, y, -0.56f);
                _сцена.AddChild(банка);
            }
        var ф = Человек("валя", Vector3.Zero, 0);
        ф.Держать(new Руки("корзинка", "Basket", false), new Движение(Анимация.Idle));
        _цель_руки = new Vector3(0.16f, высота, -0.56f);
    }

    private void Берёт(double t, double каждые)
    {
        if (_раз(t, каждые))
            _люди[0].Сделать(ВЗЯТЬ, _цель_руки, Мир.Модель_товара("говядина"), Коснулся);
    }

    private void Касса()
    {
        Коробка("касса", new Vector3(1.8f, 0.82f, 0.6f), new Vector3(0, 0.41f, -0.68f), "#5d6a62");
        Коробка("лента", new Vector3(1.7f, 0.03f, 0.42f), new Vector3(0, 0.835f, -0.64f), "#1d1e20");
        var ф = Человек("валя", Vector3.Zero, 0);
        ф.Держать(new Руки("корзинка", "Basket", false), new Движение(Анимация.Idle));
        _цель_руки = new Vector3(0.12f, 0.92f, -0.55f);
    }

    private void Кладёт(double t, double каждые)
    {
        if (_раз(t, каждые))
            _люди[0].Сделать(ПОЛОЖИТЬ, _цель_руки, null, Коснулся);
    }

    private void Дверь()
    {
        Коробка("стена", new Vector3(2.4f, 2.6f, 0.1f), new Vector3(0, 1.3f, -0.73f), "#6f7f6d");
        Коробка("дверь", new Vector3(0.9f, 2.0f, 0.06f), new Vector3(0, 1.0f, -0.66f), "#5b3326");
        Коробка("звонок", new Vector3(0.05f, 0.07f, 0.03f), new Vector3(0.62f, 1.35f, -0.67f), "#d8d3c4");
        Человек("сергей", Vector3.Zero, 0);
    }

    private void У_двери(double t, Движение как, Vector3 цель)
    {
        _цель_руки = цель;
        // встаёт там же, где в игре: на расстоянии согнутой руки (`Достать.Шаг_к_двери`)
        if (Достать.Прямо(как.что) && Достать.Шаг_к_двери((_люди[0].Position.X, _люди[0].Position.Z), (цель.X, цель.Z), 0, -1) is { } ш)
            _люди[0].Встать(_люди[0].Position + new Vector3(ш.dx, 0, ш.dz), 0, "сергей", твёрдый: false);
        if (_раз(t, 4.0))
            _люди[0].Сделать(как, цель, null, Коснулся);
    }

    private void Коснулся() => _касания.Add((_t, float.NaN));     // мерится кадром позже, после суставов

    /// <summary>Раз в <paramref name="каждые"/> секунд, начиная с 0.3.</summary>
    private bool _раз(double t, double каждые)
        => _был_t < 0.3 && t >= 0.3 || t > 0.3 && (int)((t - 0.3) / каждые) != (int)((_был_t - 0.3) / каждые) && _был_t >= 0.3;

    private void Поставить(int какая)
    {
        _какая = (какая + СИТУАЦИИ.Count) % СИТУАЦИИ.Count;
        if (_сцена is not null)
        {
            RemoveChild(_сцена);
            _сцена.QueueFree();
        }
        _люди.Clear();
        _касания.Clear();
        _глубже = -1;
        Сосед3D.Герой_где = null;
        Сосед3D.Старые_задать(System.Array.Empty<string>());
        _сцена = new Node3D { Name = "сцена" };
        AddChild(_сцена);
        var с = СИТУАЦИИ[_какая];
        _t = 0;
        _был_t = -1;
        с.построить(this);
        foreach (var ф in _люди)
            if (ф.Суставы is { } су)
                су.Мимо_тела = _мимо_тела;
        _центр = с.смотреть ?? new Vector3(0, 1.15f, 0);
        var глаз = с.глаз ?? new Vector3(1.2f, 1.5f, -1.6f);
        var к = глаз - _центр;
        _даль = к.Length();
        _рыск = Mathf.Atan2(к.X, к.Z);
        _тангаж = Mathf.Asin(к.Y / _даль);
    }

    // ------------------------------------------------------------ кадр

    public override void _Process(double delta)
    {
        if (_сцена is null || _люди.Count == 0)      // меряются клипы: ситуации нет
            return;
        // касание прошлого кадра: суставы уже отработали — где ладонь на самом деле
        for (int i = 0; i < _касания.Count; i++)
            if (float.IsNaN(_касания[i].мимо) && _люди[0].Рука_где(Достать.Вылет(_люди[0].аниматор!.сейчас.что)) is { } л)
                _касания[i] = (_касания[i].t, л.DistanceTo(_цель_руки));
        _был_t = _t;
        _t += delta;
        var с = СИТУАЦИИ[_какая];
        с.кадр?.Invoke(this, _t);
        float сейчас = _люди.Max(ф => ф.Суставы?.Стало_в_теле ?? -1f);
        if (_t > 0.4)
            _глубже = Mathf.Max(_глубже, сейчас);
        _глаза.Position = _центр + new Vector3(Mathf.Sin(_рыск) * Mathf.Cos(_тангаж), Mathf.Sin(_тангаж), Mathf.Cos(_рыск) * Mathf.Cos(_тангаж)) * _даль;
        _глаза.LookAt(_центр);
        _подпись.Text = $"{_какая + 1}/{СИТУАЦИИ.Count}  {с.имя} — {с.что}\nклип {_люди[0].аниматор?.Клип_имя}  рука в теле {Mathf.Max(0, сейчас) * 100:0.0} см (хуже всего {Mathf.Max(0, _глубже) * 100:0.0})"
            + (_касания.Count > 0 ? $"\nладонь мимо цели {_касания[^1].мимо * 100:0.0} см" : "")
            + (_мимо_тела ? "" : "\nлокти — как было");
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            // клавиша: стенд, а не игра — своих настроек у него нет
            switch (k.PhysicalKeycode)
            {
                case Key.Right: Поставить(_какая + 1); break;   // клавиша: стенд, не игра
                case Key.Left: Поставить(_какая - 1); break;   // клавиша: стенд, не игра
                case Key.Space: Поставить(_какая); break;   // клавиша: стенд, не игра
                case Key.L: _мимо_тела = !_мимо_тела; Поставить(_какая); break;   // клавиша: стенд, не игра
                case Key.T: Engine.TimeScale = Engine.TimeScale < 1 ? 1 : 0.25; break;   // клавиша: стенд, не игра
            }
        }
        else if (e is InputEventMouseMotion м && м.ButtonMask.HasFlag(MouseButtonMask.Right))
        {
            _рыск -= м.Relative.X * 0.008f;
            _тангаж = Mathf.Clamp(_тангаж + м.Relative.Y * 0.008f, -1.2f, 1.4f);
        }
        else if (e is InputEventMouseButton { Pressed: true } б)
            _даль = Mathf.Clamp(_даль * (б.ButtonIndex == MouseButton.WheelUp ? 0.9f : б.ButtonIndex == MouseButton.WheelDown ? 1.1f : 1f), 0.6f, 6f);
    }

    // ------------------------------------------------------------ замер

    private async System.Threading.Tasks.Task Кадров(int n)
    {
        for (int i = 0; i < n; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async System.Threading.Tasks.Task Замер(IReadOnlyList<Ситуация> какие)
    {
        if (!OS.GetCmdlineUserArgs().Any(а => а.StartsWith("--только")))
            await Клипы_замер();
        else
        foreach (var с in какие)
        {
            Поставить(СИТУАЦИИ.ToList().IndexOf(с));
            while (_t < 5.6)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GD.Print($"[стенд] ситуация {с.имя}: рука в теле {Mathf.Max(0, _глубже) * 100:0.0} см"
                     + (_касания.Count > 0 ? $"; ладонь мимо цели {string.Join(", ", _касания.Select(к => $"{к.мимо * 100:0.0}"))} см" : ""));
        }
        GetTree().Quit();
    }

    /// <summary>Все клипы людей разом: по фигуре на клип, у каждой — свой
    /// проигрыватель; за девять секунд — самое глубокое, что было и что стало.</summary>
    private async System.Threading.Tasks.Task Клипы_замер()
    {
        _сцена = new Node3D();
        AddChild(_сцена);
        var ряд = new List<(string клип, Сосед3D ф, AnimationPlayer п)>();
        foreach (var к in Анимации.ЛЮДИ)
        {
            var ф = Сосед3D.Собрать("стенд", "", Colors.Gray, Colors.Tan);
            _сцена.AddChild(ф);
            ф.Position = new Vector3(ряд.Count % 10 * 1.5f, 0, -3 - ряд.Count / 10 * 1.5f);
            ф.SetProcess(false);
            ф.SetPhysicsProcess(false);
            ф.аниматор!.SetProcess(false);
            var п = ф.аниматор.Проигрыватель!;
            if (!п.HasAnimation(к.клип))
            {
                ф.QueueFree();
                continue;
            }
            п.Play(к.клип);
            if (к.режим != РежимКлипа.Петля)
                п.AnimationFinished += _ => { п.Play(к.клип); п.Seek(0, true); };
            ряд.Add((к.клип, ф, п));
        }
        await Кадров(3);
        GD.Print("[стенд] форма: " + Суставы3D.Форма_словами() + "; рукав, см: " + Суставы3D.Рукав_словами);
        var было = new float[ряд.Count];
        var стало = new float[ряд.Count];
        var доля = new int[ряд.Count];
        int кадров = 0;
        ulong конец = Time.GetTicksMsec() + 9000;
        while (Time.GetTicksMsec() < конец)
        {
            await Кадров(1);
            кадров++;
            for (int i = 0; i < ряд.Count; i++)
                if (ряд[i].ф.Суставы is { } с)
                {
                    было[i] = Mathf.Max(было[i], с.Было_в_теле);
                    стало[i] = Mathf.Max(стало[i], с.Стало_в_теле);
                    if (с.Было_в_теле > 0.01f)
                        доля[i]++;
                }
        }
        foreach (int i in Enumerable.Range(0, ряд.Count).OrderByDescending(i => было[i]))
            GD.Print($"[стенд] клип {ряд[i].клип}: было {было[i] * 100:0.0} см ({100 * доля[i] / Mathf.Max(1, кадров)}% времени), стало {стало[i] * 100:0.0} см");
        GD.Print($"[стенд] клипы: {ряд.Count}, кадров {кадров}, хуже всего было {было.Max() * 100:0.0}, стало {стало.Max() * 100:0.0} см");
        RemoveChild(_сцена);
        _сцена.QueueFree();
        _сцена = null!;
    }

    private async System.Threading.Tasks.Task Снимки(string папка, IReadOnlyList<Ситуация> какие)
    {
        DirAccess.MakeDirRecursiveAbsolute(папка);
        foreach (var с in какие)
        {
            Поставить(СИТУАЦИИ.ToList().IndexOf(с));
            while (_t < с.снять)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{папка}/{(_мимо_тела ? "" : "было_")}{с.имя}.png");
        }
        GetTree().Quit();
    }
}
