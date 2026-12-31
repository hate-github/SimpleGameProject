// Что в руках — видно (задание автора, пп. 22–23). Один узел на героя
// и на соседа: у героя он висит у камеры справа внизу, у фигуры на лестнице —
// у правой руки. Что держать, говорит запись `Дом.Экран.Руки`; кто её
// посчитал — герой сам или хроника соседа, — узлу всё равно.
//
// Предмет — модель автора, если она есть: `модели/в_руках/<ассет>.tscn`
// (или .glb, .gltf, .fbx), где ассет — имя из `data/инструменты.json`
// (Hammer, Crowbar, Axe…). Нет модели — заглушка из коробок и цилиндров:
// ручка и голова молотка, лезвие топора, ствол винтовки. Уговор для модели
// тот же, что у заглушки: хват — в начале координат, предмет растёт вверх
// по +Y (ствол — вперёд по −Z). Положил модель — заглушка ушла сама,
// кода менять не надо.
//
// У героя (ночь 05.12, автор: «правильно отобразил их в руке») вещь держит
// голая кисть (`Кисть3D`, 25.12 — одной сеткой на скелете; перчатку автор снял),
// поза у камеры своя у каждой вещи (`Дом.Экран.Хват`): пистолет — вперёд
// к середине кадра, двустволка и карабин — у пояса двумя руками, нож —
// клинком вперёд; рукав от запястья уходит за край кадра. У соседа вещь
// лежит в кулаке, а под неё поворачивается кисть (`Дом.Экран.КистьСоседа`, 25.12);
// куда её несут — `Хват.СОСЕДА`.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Руки3D : Node3D
{
    public const string ПАПКА = "res://модели/в_руках/";

    private Руки _руки = Руки.ПУСТЫ;
    private Node3D? _вещь;
    /// <summary>Всё, что держит вещь у героя: поза, перчатки, рукава — уходит
    /// вместе с вещью.</summary>
    private Node3D? _обвязка;
    private Node3D? _поза;
    private Кисть3D? _кисть, _левая;
    private Node3D? _рукав, _рукав_левой;

    /// <summary>Рука героя у камеры: перчатка, поза по вещи, рукав
    /// (`Хват.Героя`). У соседа — нет.</summary>
    public bool героя { get; init; }

    /// <summary>У соседа: тело (куда смотрит фигура — её −Z) и аниматор
    /// (в деле ли вещь): вещь ставится по ним (`Хват.СОСЕДА`).</summary>
    public Node3D? тело { get; set; }
    public Аниматор? аниматор { get; set; }

    /// <summary>Что сейчас в руках.</summary>
    public Руки руки => _руки;

    /// <summary>Левая ладонь соседа (вечер 10.12): что висит в левой (`В_ЛЕВОЙ` —
    /// корзинка), висит там, а правая свободна — брать с полки. Нет — в правой.</summary>
    public Node3D? Левая { get; set; }

    /// <summary>Что висит в левой руке, а не в правой: корзинку держат левой,
    /// правой берут товар (автор: «корзинка проваливается сквозь землю» —
    /// она была в той же руке, что тянулась к полу).</summary>
    public static readonly IReadOnlySet<string> В_ЛЕВОЙ = new HashSet<string>(System.StringComparer.Ordinal) { "Basket" };

    /// <summary>Модель предмета — если автор её положил, иначе null.
    /// Нужна аниматору: в модели могут быть свои клипы.</summary>
    public Node3D? вещь => _вещь;
    /// <summary>Имя модели того, что в руке; пусто — null.</summary>
    public string? ассет => _руки.ассет;

    /// <summary>Взять в руки (или опустеть). То же самое — ничего не делает.</summary>
    public void Держать(Руки р)
    {
        if (р == _руки)
            return;
        _руки = р;
        _вещь?.QueueFree();
        _вещь = null;
        _обвязка?.QueueFree();
        _обвязка = _поза = _рукав = _рукав_левой = null;
        _кисть = _левая = null;
        if (р.пусты || р.ассет is not string ассет)
            return;
        _вещь = Модель(ассет) ?? Заглушка(ассет);
        _вещь.Name = ассет;
        if (героя && Хват.В_кулаке(ассет))
            Обвязать(ассет, _вещь);
        else if (героя && Хват.НЕСУТ_ПРАВОЙ.TryGetValue(ассет, out var несёт))
            Нести(ассет, _вещь, несёт);
        else
            AddChild(_вещь);
    }

    /// <summary>Проба: что в руке, есть ли перчатки и рукава, где они в осях камеры.</summary>
    public string Проба()
    {
        if (_вещь is null)
            return "руки пусты";
        string Где(Node3D? у) => у is null ? "нет"
            : FormattableString.Invariant($"{(Transform * у.Transform).Origin.X:0.00} {(Transform * у.Transform).Origin.Y:0.00} {(Transform * у.Transform).Origin.Z:0.00}");
        var вещь_у_камеры = _поза is null ? Transform * _вещь.Transform : Transform * _поза.Transform * _вещь.Transform;
        var дуло = -вещь_у_камеры.Basis.Z;
        return FormattableString.Invariant(
                   $"{_руки.ассет}: вещь {вещь_у_камеры.Origin.X:0.00} {вещь_у_камеры.Origin.Y:0.00} {вещь_у_камеры.Origin.Z:0.00}, −Z {дуло.X:0.00} {дуло.Y:0.00} {дуло.Z:0.00}; ")
             + $"перчатка {(_кисть is null ? "нет" : "да")}, левая {(_левая is null ? "нет" : "да")}, рукав {Где(_рукав)}, левый {Где(_рукав_левой)}";
    }

    // ------------------------------------------------------------ рука героя

    /// <summary>Поза у камеры — в осях этого узла: он сам стоит в покое
    /// `Хват.ПОКОЙ` (и качается аниматором вокруг него).</summary>
    public static Transform3D В_осях_руки(Поза п)
        => В_камере(Хват.ПОКОЙ).AffineInverse() * В_камере(п);

    /// <summary>Поза в осях камеры: место и углы YXZ, как `RotationDegrees`.</summary>
    public static Transform3D В_камере(Поза п)
        => new(Basis.FromEuler(new Vector3(п.тангаж, п.рыск, п.крен) * (Mathf.Pi / 180f)), new Vector3(п.x, п.y, п.z));

    /// <summary>Кисть на шейке ствола: ось кулака (+Y перчатки) — вперёд по оси
    /// вещи (−Z) и вверх на <paramref name="угол"/>; тыльная сторона (+X) —
    /// вправо, пальцы — под шейку.</summary>
    public static Basis Кисть_вдоль(float угол)
    {
        float а = угол * (Mathf.Pi / 180f);
        var x = Vector3.Right;
        var y = new Vector3(0, Mathf.Sin(а), -Mathf.Cos(а));
        return new Basis(x, y, x.Cross(y));
    }

    /// <summary>Левая кисть на цевье: ось кулака — вперёд по стволу, тыльная
    /// сторона — вниз, пальцы — по правому боку цевья.</summary>
    public static readonly Basis КИСТЬ_НА_ЦЕВЬЕ = new(Vector3.Up, Vector3.Forward, Vector3.Up.Cross(Vector3.Forward));

    /// <summary>Проба (только песочница, `ДомУзел.Проба_хват`): поза вместо
    /// `Хват.ГЕРОЯ` — подбирать хват без пересборки.</summary>
    public static readonly Dictionary<string, Поза> ПРОБА_ПОЗЫ = new(StringComparer.Ordinal);

    /// <summary>Проба: взять то же самое заново — после `ПРОБА_ПОЗЫ`.</summary>
    public void Взять_заново()
    {
        var р = _руки;
        Держать(new Руки(null, null, false));
        Держать(р);
    }

    private void Обвязать(string ассет, Node3D вещь)
    {
        var х = Хват.Героя(ассет);
        if (Пути.Песочница && ПРОБА_ПОЗЫ.TryGetValue(ассет, out var проба))
            х = х with { поза = проба };
        _обвязка = new Node3D { Name = "обвязка" };
        AddChild(_обвязка);
        _поза = new Node3D { Name = "поза", Transform = В_осях_руки(х.поза) };
        _обвязка.AddChild(_поза);
        _поза.AddChild(вещь);
        вещь.Transform = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(х.оборот)), Vector3.Zero) * вещь.Transform;
        if (Кисть3D.Создать(левая: false, Кисть.ПОКОЙ) is not { } кисть)
            return;     // модели руки нет — вещь без руки, как было
        кисть.Name = "кисть";
        кисть.Transform = new Transform3D(х.правая_угол is float у ? Кисть_вдоль(у) : new Basis(Vector3.Up, Mathf.DegToRad(х.кисть_рыск)),
                                          new Vector3(х.правая_x, х.правая_y, х.правая_z));
        _поза.AddChild(кисть);
        _кисть = кисть;
        _хват = Хват.Пальцы(ассет);
        _взял = 0f;
        _рукав = Рукав(_обвязка, "рукав");
        if (х.левая_z is float лz && Кисть3D.Создать(левая: true, Кисть.ПОКОЙ) is { } левая)
        {
            левая.Name = "кисть_левая";
            левая.Transform = new Transform3D(КИСТЬ_НА_ЦЕВЬЕ, new Vector3(0, х.левая_y ?? 0f, лz));
            _поза.AddChild(левая);
            _левая = левая;
            _рукав_левой = Рукав(_обвязка, "рукав_левой");
        }
        Пальцы(0f);
        Рукава();
    }

    /// <summary>Тяжёлое за ручку сверху, в правой: вещь боком к нам, ручка поперёк взгляда, на ней кулак.</summary>
    private void Нести(string ассет, Node3D вещь, ХватТары х)
    {
        _обвязка = new Node3D { Name = "обвязка" };
        AddChild(_обвязка);
        var поза = Пути.Песочница && ПРОБА_ПОЗЫ.TryGetValue(ассет, out var проба) ? проба : х.поза;
        var где = В_осях_руки(поза);
        _обвязка.AddChild(вещь);
        вещь.Transform = где * new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), Vector3.Zero) * вещь.Transform;
        var р = Хват.РУКАВ_ТАРЫ;
        Кисть_с_рукавом(_обвязка, левая: false, где * new Transform3D(Кисть_на_ручке(левая: false), Vector3.Zero),
                        В_камере(Хват.ПОКОЙ).AffineInverse() * new Vector3(-р.x, р.y, р.z), Хват.Пальцы(ассет));
    }

    private ПозаКисти _хват;
    private float _взял;                 // секунд, как взял: пальцы смыкаются, а не щёлкают
    private float _живёт;
    private const float СОМКНУТЬ = 0.22f;

    /// <summary>Пальцы на вещи: смыкаются, когда взял, крепче сжимают в удар и чуть
    /// перебирают сами (`Кисть.Живая`).</summary>
    private void Пальцы(float dt)
    {
        _взял += dt;
        _живёт += dt;
        float д = Mathf.Clamp(_взял / СОМКНУТЬ, 0f, 1f);
        д = д * д * (3f - 2f * д);
        if (_кисть is not null)
            _кисть.Поставить(ПозаКисти.Между(Кисть.ПОКОЙ with { x = _хват.x, y = _хват.y, z = _хват.z, ось_x = _хват.ось_x, ось_y = _хват.ось_y, ось_z = _хват.ось_z },
                                             Кисть.Живая(_хват, _живёт), д));
        if (_левая is not null && _левая.Visible)
            _левая.Поставить(Кисть.Живая(Хват.ЦЕВЬЁ, _живёт + 3.1f));
    }

    /// <summary>Кисть на ручке того, что висит: рукоять поперёк взгляда, тыльной
    /// стороной вверх, запястье — к герою. Левая; у правой пальцы в другую сторону.</summary>
    public static Basis Кисть_на_ручке(bool левая)
    {
        float с = левая ? 1f : -1f;
        var x = Vector3.Down * с;
        var y = Vector3.Right * с;
        return new Basis(x, y, x.Cross(y));
    }

    /// <summary>Кисть с рукавом у камеры героя: перчатка — где сказано, рукав от
    /// запястья до <paramref name="край"/> за кадром (оси узла <paramref name="где"/>).
    /// Не качается — ставится один раз. Перчатки нет — ничего, как было.</summary>
    internal static Node3D? Кисть_с_рукавом(Node3D где, bool левая, Transform3D кисть, Vector3 край, ПозаКисти поза)
    {
        if (Кисть3D.Создать(левая, поза) is not { } м)
            return null;
        м.Name = левая ? "кисть_левая" : "кисть";
        м.Transform = кисть;
        где.AddChild(м);
        Натянуть(Рукав(где, "рукав"), м.Запястье, край);
        м.Локоть(край - м.Запястье);
        return м;
    }

    /// <summary>Ладонь горстью вверх, пальцы от героя к середине кадра: снежок, то, что
    /// показывают в зале. Лежащее — в начале координат.</summary>
    public static readonly Basis ГОРСТЬЮ = new Basis(Vector3.Up, Mathf.DegToRad(24f))
                                           * new Basis(Vector3.Right, Mathf.DegToRad(14f)) * new Basis(Vector3.Down, Vector3.Right, Vector3.Back);

    internal static readonly StandardMaterial3D СУКНО = new() { AlbedoColor = new Color("#5c5947"), Roughness = 0.96f };

    internal static readonly StandardMaterial3D ВЯЗКА = new() { AlbedoColor = new Color("#a1a294"), Roughness = 1f };

    private static readonly StringName РУКАВА = "sleeves";
    private static bool _в_куртке = true;

    /// <summary>Чем обтянута рука героя: курткой или свитером (01.01.2027). Меняется разом у всех рук, что в кадре.</summary>
    internal static void В_куртке(Node где, bool да)
    {
        if (_в_куртке == да)
            return;
        _в_куртке = да;
        foreach (var р in где.GetTree().GetNodesInGroup(РУКАВА))
            Рукав_одеть(р);
    }

    private static void Рукав_одеть(Node рукав)
    {
        ((Node3D)рукав.GetChild(0)).Visible = _в_куртке;
        ((Node3D)рукав.GetChild(1)).Visible = !_в_куртке;
    }

    /// <summary>Плечо за рукавом (`РукаГероя`): того же сукна или той же вязки.</summary>
    internal static StandardMaterial3D Ткань => _в_куртке ? СУКНО : ВЯЗКА;

    /// <summary>Рукав: ось +Y, ноль — у запястья. Внутри два — куртки (`Sleeve.glb`) и свитера (`SleeveKnit.glb`), виден
    /// один; нет файла — труба, как было.</summary>
    internal static Node3D Рукав(Node3D куда, string имя)
    {
        var рукав = new Node3D { Name = имя };
        рукав.AddChild(Рукав_из("Sleeve.glb", СУКНО));
        рукав.AddChild(Рукав_из("SleeveKnit.glb", ВЯЗКА));
        Рукав_одеть(рукав);
        Кисть3D.Без_тени(рукав);
        рукав.AddToGroup(РУКАВА);
        куда.AddChild(рукав);
        return рукав;
    }

    private static Node3D Рукав_из(string файл, StandardMaterial3D ткань)
    {
        string путь = Кисть3D.ПАПКА + файл;
        var рукав = ResourceLoader.Exists(путь) && GD.Load<PackedScene>(путь)?.Instantiate() is Node3D м ? м : null;
        if (рукав is null)
        {
            рукав = new Node3D();
            рукав.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = Хват.РУКАВ_У_КРАЯ, BottomRadius = Хват.ОБШЛАГ, Height = Хват.РУКАВ_ДЛИНА, RadialSegments = 14, Rings = 1 },
                Position = new Vector3(0, Хват.РУКАВ_ДЛИНА / 2, 0),
                MaterialOverride = ткань,
            });
        }
        return рукав;
    }

    /// <summary>Левая рука героя занята тарой: у ружья её нет — держит одной
    /// правой. Иначе с пакетом и двустволкой рук выходило три (проба 22.12).</summary>
    public bool Левая_с_тарой { get; set; }

    /// <summary>Рукава — от запястья перчатки до точки за краем кадра; узел
    /// руки качается, край кадра — нет, поэтому каждый кадр.</summary>
    private void Рукава()
    {
        var к_камере = Transform.AffineInverse();      // родитель узла — камера героя
        if (_рукав is not null && _кисть is not null && _поза is not null)
        {
            var л = Хват.Локоть(_руки.ассет);
            Рукавом(_рукав, _кисть, к_камере * new Vector3(л.x, л.y, л.z));
        }
        if (_рукав_левой is not null && _левая is not null && _поза is not null)
        {
            _левая.Visible = _рукав_левой.Visible = !Левая_с_тарой;
            Рукавом(_рукав_левой, _левая, к_камере * new Vector3(Хват.РУКАВ_ЛЕВОЙ.x, Хват.РУКАВ_ЛЕВОЙ.y, Хват.РУКАВ_ЛЕВОЙ.z));
        }
    }

    /// <summary>Рукав от кисти на вещи к локтю (оси этого узла), манжета — за ним.</summary>
    private void Рукавом(Node3D рукав, Кисть3D кисть, Vector3 локоть)
    {
        var от = _поза!.Transform * кисть.Запястье;
        Натянуть(рукав, от, локоть);
        кисть.Локоть(_поза.Transform.Basis.Inverse() * (локоть - от));
    }

    /// <summary>Рукав от запястья <paramref name="от"/> к локтю <paramref name="до"/> — у вещи
    /// в руке и у руки героя (`РукаГероя`); <paramref name="вдоль"/> — во сколько раз короче или длиннее.</summary>
    internal static void Натянуть(Node3D рукав, Vector3 от, Vector3 до, float вдоль = 1f)
    {
        var ось = до - от;
        float длина = ось.Length();
        if (длина < 1e-3f)
            return;
        var y = ось / длина;
        var x = (Mathf.Abs(y.Dot(Vector3.Up)) > 0.95f ? Vector3.Right : Vector3.Up).Cross(y).Normalized();
        var z = x.Cross(y);
        рукав.Transform = new Transform3D(new Basis(x, y * вдоль, z), от - y * 0.004f);
    }

    /// <summary>Что висит в руке по отвесу, а не лежит в кисти: пакет (ночь 02.12,
    /// блок 14). Хват — в кисти, сама вещь — вниз, развёрнута лицом, как тело.</summary>
    public static readonly IReadOnlySet<string> ВИСЯТ = new HashSet<string>(System.StringComparer.Ordinal) { "Bag", "Water", "Basket", "Welder", "GasBottle" };

    /// <summary>Висит ли в этой руке то, что носят на опущенной (`ВИСЯТ`).</summary>
    public bool Висит_в(bool левой)
        => _вещь is not null && _руки.ассет is string а && ВИСЯТ.Contains(а)
           && левой == (В_ЛЕВОЙ.Contains(а) && Левая is { } л && IsInstanceValid(л));

    /// <summary>Говорит с вещью в правой — рука с ней опущена (`КистьСоседа.Опущена`).</summary>
    public bool Опущена => _вещь is not null && _руки.ассет is string а && !ВИСЯТ.Contains(а)
                           && КистьСоседа.Опущена(а, аниматор?.сейчас.что ?? Анимация.Idle);

    public override void _Process(double delta)
    {
        if (_обвязка is not null)
        {
            Пальцы((float)delta);
            Рукава();
        }
        if (тело is not null)
            Вещь_у_соседа((float)delta);
        if (_вещь is null || _руки.ассет is not string а || !ВИСЯТ.Contains(а) || !IsInstanceValid(_вещь) || тело is not null || _обвязка is not null)
            return;
        // вперёд — по проекции своей оси на пол: кисть крутится, а пакет — нет;
        // корзинка — у левой ладони (`В_ЛЕВОЙ`), если она есть
        var вперёд = GlobalBasis.Z with { Y = 0 };
        float рыск = вперёд.LengthSquared() > 1e-4f ? Mathf.Atan2(вперёд.X, вперёд.Z) : 0f;
        var где = В_ЛЕВОЙ.Contains(а) && Левая is { } л && IsInstanceValid(л) ? л.GlobalPosition : GlobalPosition;
        _вещь.GlobalTransform = new Transform3D(new Basis(Vector3.Up, рыск), где);
    }

    /// <summary>Как стоять кистям соседа — запястье и поворот в мире: у ружья, которое
    /// держат двумя (`Суставы3D.Правая_кисть`, `Левая_кисть`); null — рука, как в клипе.</summary>
    public Transform3D? Правая_кисть { get; private set; }
    public Transform3D? Левая_кисть { get; private set; }

    /// <summary>Как повернуть правую и левую кисть, чтобы вещь в них смотрела, куда её
    /// несут; место — от клипа. Null — и поворот клипа: удар, жест.</summary>
    public Basis? Правая_ладонь { get; private set; }
    public Basis? Левая_ладонь { get; private set; }
    /// <summary>Насколько при этом гнётся запястье, градусы (`КистьСоседа.ГНЁТСЯ`).</summary>
    public float Гнётся { get; private set; } = КистьСоседа.ГНЁТСЯ;
    /// <summary>Пальцы на вещи: сгиб трёх суставов, градусы; null — рука пуста.</summary>
    public (float а, float б, float в)? Правая_сжата { get; private set; }
    public (float а, float б, float в)? Левая_сжата { get; private set; }
    /// <summary>На сколько отвести от бедра руку с вещью, м (`ХватСоседа.наружу`).</summary>
    public float Наружу { get; private set; }

    /// <summary>Середина между плечами — в мире; ставит `Сосед3D` (кости).</summary>
    public System.Func<Vector3?>? Плечи { get; set; }

    private float _двумя;                // 0 — в одной руке, 1 — двумя у груди
    private float _в_деле;               // 0 — несёт, 1 — вещь в деле: переход за десятую долю секунды

    /// <summary>
    /// Вещь у соседа лежит в кулаке (`КистьСоседа.В_кисти`), а поворачивается
    /// кисть — так, чтобы вещь смотрела, куда её несут (25.12): прежде вещь стояла
    /// по телу сама, а рука махала рядом с ней. Удар — кисть клипа, вещь в ней.
    /// Ствол наводят по телу. Длинный ствол у груди стоит по плечам, и обе руки
    /// идут к нему; висящее — по отвесу под кулаком.
    /// </summary>
    private void Вещь_у_соседа(float dt)
    {
        Правая_кисть = Левая_кисть = null;
        Правая_ладонь = Левая_ладонь = null;
        Правая_сжата = Левая_сжата = null;
        Наружу = 0f;
        if (_вещь is null || !IsInstanceValid(_вещь) || _руки.ассет is not string а || тело is null
            || Хват.Соседа(а) is not { } х || GetParent() is not Node3D кость)
            return;
        bool бьёт = аниматор?.сейчас.что is Анимация.Attack or Анимация.UseTool or Анимация.BreakLock;
        _в_деле = Mathf.MoveToward(_в_деле, бьёт ? 1f : 0f, dt * 9f);
        var вперёд = -тело.GlobalBasis.Z with { Y = 0 };
        if (вперёд.LengthSquared() < 1e-4f)
            return;
        вперёд = вперёд.Normalized();
        var право = вперёд.Cross(Vector3.Up).Normalized();
        Наружу = бьёт ? 0f : х.наружу;
        Гнётся = Хват.СТВОЛЫ.Contains(а) && бьёт ? КистьСоседа.ГНЁТСЯ_ЦЕЛЯСЬ : КистьСоседа.ГНЁТСЯ;

        if (ВИСЯТ.Contains(а))
        {
            // по отвесу, широкой стороной вдоль ноги: поперёк оно резало бедро
            bool левой = В_ЛЕВОЙ.Contains(а) && Левая is { } л && IsInstanceValid(л);
            var рука = левой ? Левая!.GetParentNode3D() : кость;
            // узел рук — за правой кистью: корзинка из левой ехала бы за ней к полке
            if (левой && _вещь.GetParent() != Левая)
                _вещь.Reparent(Левая!);
            var ладонь = Оси(КистьСоседа.Висит(левой, Ч(вперёд), Ч(Vector3.Up), Ч(право)));
            if (левой)
                (Левая_ладонь, Левая_сжата) = (ладонь, КистьСоседа.Пальцы(а));
            else
                (Правая_ладонь, Правая_сжата) = (ладонь, КистьСоседа.Пальцы(а));
            var кулак = рука.GlobalPosition + рука.GlobalBasis.Orthonormalized()
                        * new Vector3(0, КистьСоседа.ДАЛЬШЕ, КистьСоседа.ЛАДОНЬ + КистьСоседа.РАДИУС[а]);
            _вещь.GlobalTransform = new Transform3D(new Basis(вперёд, Vector3.Up, право), кулак);
            return;
        }

        Правая_сжата = КистьСоседа.Пальцы(а);
        var лежит = КистьСоседа.В_кисти(а, _в_деле);
        var в_кисти = new Transform3D(new Basis(Г(лежит.X), Г(лежит.Y), Г(лежит.Z)), Г(лежит.где));
        if (Хват.Вниз_у_соседа(а, бьёт) is float вниз)
            Правая_ладонь = Оси(КистьСоседа.Несёт(а, вниз, Ч(вперёд), Ч(Vector3.Up), Ч(право)));
        // длинный ствол без дела — двумя руками у груди (`Хват.Двумя`): вещь стоит
        // по плечам, руки идут к ней, а не она за рукой
        var что = аниматор?.сейчас.что ?? Анимация.Idle;
        var плечи = Хват.Двумя(а, что) && _в_деле <= 0f ? Плечи?.Invoke() : null;
        _двумя = Mathf.MoveToward(_двумя, плечи is null ? 0f : 1f, dt * 6f);
        var мир = new Transform3D(кость.GlobalBasis.Orthonormalized(), кость.GlobalPosition) * в_кисти;
        // за костью кисти она едет вместе с рукой, а у груди — сама
        _вещь.TopLevel = _двумя > 0f && _в_деле <= 0f;
        if (_вещь.TopLevel && (плечи ?? Плечи?.Invoke()) is { } п)
        {
            Vector3 В((float вправо, float вперёд, float вниз) в) => право * в.вправо + вперёд * в.вперёд + Vector3.Down * в.вниз;
            var ось = В(Хват.У_ГРУДИ_СТВОЛ).Normalized();
            var вбок = ось.Cross(Vector3.Up).Normalized();
            var у_груди = new Transform3D(new Basis(вбок, вбок.Cross(ось), -ось).Orthonormalized(), п + В(Хват.У_ГРУДИ));
            мир = _двумя >= 1f ? у_груди : мир.InterpolateWith(у_груди, _двумя);
            _вещь.GlobalTransform = мир;
            Наружу = 0f;
            if (плечи is not null && (аниматор?.Разовое_идёт != true || что is Анимация.Kick))
                Правая_кисть = мир * КистьСоседа_на_шейке(а);
        }
        else
        {
            // место в кисти постоянно: рука ушла — вещь с ней в тот же кадр
            float мера = 1f / Mathf.Max(кость.GlobalBasis.Scale.X, 1e-4f);
            _вещь.Transform = Transform.AffineInverse() * new Transform3D(в_кисти.Basis.Scaled(Vector3.One * мера), в_кисти.Origin * мера);
        }
        if ((бьёт || плечи is not null) && Хват.Цевьё_соседа(а) is { } ц)
        {
            var (оси, запястье) = КистьСоседа.Цевьё(а, new(0, ц.y, ц.z), !бьёт);
            Левая_кисть = мир * new Transform3D(Оси(оси), Г(запястье));
            Левая_сжата = КистьСоседа.КУЛАК;
        }
    }

    /// <summary>Правая на шейке ружья у груди: кисть там, откуда вещь легла бы в кулак.</summary>
    private static Transform3D КистьСоседа_на_шейке(string а)
    {
        var л = КистьСоседа.В_кисти(а, 1f);
        return new Transform3D(new Basis(Г(л.X), Г(л.Y), Г(л.Z)), Г(л.где)).AffineInverse();
    }

    /// <summary>Насколько кисти не там, где ружьё их ждёт, см — пробе.</summary>
    internal string Мимо_словами()
    {
        string Мимо(string чья, Transform3D? где, Node3D? кость)
            => где is { } г && кость is not null
                ? System.FormattableString.Invariant($", {чья} мимо на {г.Origin.DistanceTo(кость.GlobalPosition) * 100:0.0} см") : "";
        return Мимо("правая", Правая_кисть, GetParent() as Node3D) + Мимо("левая", Левая_кисть, Левая?.GetParentNode3D());
    }

    private static Basis Оси(ОсиКисти о) => new(Г(о.X), Г(о.Y), Г(о.Z));
    private static System.Numerics.Vector3 Ч(Vector3 в) => new(в.X, в.Y, в.Z);
    private static Vector3 Г(System.Numerics.Vector3 в) => new(в.X, в.Y, в.Z);

    /// <summary>Модели, сделанные кодом (`конвейер/в_руках_кодом.py`), — ниже
    /// моделей автора: положит автор свою — возьмётся его.</summary>
    public const string КОДОМ = ПАПКА + "код/";

    /// <summary>Модель автора по имени ассета — первая из найденных; нет —
    /// сделанная кодом; нет и её — null (заглушка).</summary>
    public static Node3D? Модель(string ассет)
    {
        foreach (string путь in new[] { ".tscn", ".glb", ".gltf", ".fbx" }.Select(как => ПАПКА + ассет + как)
                                     .Append(КОДОМ + ассет + ".glb"))
        {
            if (!ResourceLoader.Exists(путь))
                continue;
            if (GD.Load(путь) is PackedScene сцена && сцена.Instantiate() is Node3D узел)
                return узел;
        }
        return null;
    }

    // ------------------------------------------------------------ заглушки

    private static readonly Color ДЕРЕВО = new("#5a4128");
    private static readonly Color МЕТАЛЛ = new("#72777b");
    private static readonly Color ТЁМНОЕ = new("#2a2a2a");
    private static readonly Color КРАСНОЕ = new("#7a2a22");

    /// <summary>Заглушка предмета: грубо, но узнаваемо — по силуэту видно,
    /// молоток это или монтировка.</summary>
    public static Node3D Заглушка(string ассет)
    {
        var у = new Node3D();
        switch (ассет)
        {
            case "Hammer":
                Цилиндр(у, ДЕРЕВО, 0.016f, 0.32f, new Vector3(0, 0.16f, 0));
                Коробка(у, МЕТАЛЛ, new Vector3(0.12f, 0.045f, 0.045f), new Vector3(0, 0.32f, 0));
                break;
            case "BoltCutter":
                Цилиндр(у, КРАСНОЕ, 0.012f, 0.42f, new Vector3(-0.02f, 0.21f, 0));
                Цилиндр(у, КРАСНОЕ, 0.012f, 0.42f, new Vector3(0.02f, 0.21f, 0));
                Коробка(у, МЕТАЛЛ, new Vector3(0.05f, 0.11f, 0.03f), new Vector3(0, 0.47f, 0));
                break;
            case "Crowbar":
                Цилиндр(у, ТЁМНОЕ, 0.012f, 0.72f, new Vector3(0, 0.36f, 0));
                Коробка(у, ТЁМНОЕ, new Vector3(0.07f, 0.02f, 0.02f), new Vector3(0.03f, 0.71f, 0));
                break;
            case "Axe":
                Цилиндр(у, ДЕРЕВО, 0.018f, 0.6f, new Vector3(0, 0.3f, 0));
                Коробка(у, МЕТАЛЛ, new Vector3(0.16f, 0.1f, 0.02f), new Vector3(0.06f, 0.55f, 0));
                break;
            case "Saw":
                Коробка(у, ДЕРЕВО, new Vector3(0.025f, 0.12f, 0.1f), new Vector3(0, 0, -0.04f));
                Коробка(у, МЕТАЛЛ, new Vector3(0.002f, 0.08f, 0.42f), new Vector3(0, 0, -0.3f));
                break;
            case "Drill":
                Коробка(у, ТЁМНОЕ, new Vector3(0.036f, 0.15f, 0.045f), new Vector3(0, 0, 0));
                Коробка(у, МЕТАЛЛ, new Vector3(0.06f, 0.07f, 0.24f), new Vector3(0, 0.092f, -0.05f));
                break;
            case "Welder":
                Цилиндр(у, ТЁМНОЕ, 0.011f, 0.03f, new Vector3(0, -0.01f, 0));
                Коробка(у, КРАСНОЕ, new Vector3(0.15f, 0.2f, 0.3f), new Vector3(0, -0.16f, 0));
                break;
            case "GasBottle":
                Цилиндр(у, КРАСНОЕ, 0.092f, 0.31f, new Vector3(0, -0.245f, 0));
                break;
            case "Lockpick":
                Коробка(у, МЕТАЛЛ, new Vector3(0.006f, 0.1f, 0.003f), new Vector3(0, 0.05f, 0));
                break;
            case "Knife":
                Цилиндр(у, ТЁМНОЕ, 0.012f, 0.1f, new Vector3(0, 0.05f, 0));
                Коробка(у, МЕТАЛЛ, new Vector3(0.022f, 0.14f, 0.003f), new Vector3(0, 0.17f, 0));
                break;
            case "Club":
                у.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.018f, Height = 0.55f },
                    MaterialOverride = Краска(ДЕРЕВО),
                    Position = new Vector3(0, 0.275f, 0),
                });
                break;
            case "Pistol":
                Коробка(у, ТЁМНОЕ, new Vector3(0.03f, 0.1f, 0.05f), new Vector3(0, 0.05f, 0));
                Коробка(у, ТЁМНОЕ, new Vector3(0.03f, 0.04f, 0.17f), new Vector3(0, 0.11f, -0.05f));
                break;
            case "Shotgun":
            case "Rifle":
                float длина = ассет == "Rifle" ? 0.95f : 0.75f;
                Коробка(у, ТЁМНОЕ, new Vector3(0.04f, 0.06f, длина), new Vector3(0, 0.06f, -длина / 2 + 0.1f));
                Коробка(у, ДЕРЕВО, new Vector3(0.04f, 0.1f, 0.28f), new Vector3(0, 0.02f, 0.22f));
                break;
            default:
                Коробка(у, МЕТАЛЛ, new Vector3(0.05f, 0.3f, 0.05f), new Vector3(0, 0.15f, 0));
                break;
        }
        return у;
    }

    private static StandardMaterial3D Краска(Color c) => new() { AlbedoColor = c, Roughness = 0.8f };

    private static void Цилиндр(Node3D куда, Color c, float r, float h, Vector3 где)
        => куда.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = h },
            MaterialOverride = Краска(c),
            Position = где,
        });

    private static void Коробка(Node3D куда, Color c, Vector3 размер, Vector3 где)
        => куда.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = размер },
            MaterialOverride = Краска(c),
            Position = где,
        });
}
