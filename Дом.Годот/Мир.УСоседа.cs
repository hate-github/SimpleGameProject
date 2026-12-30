// Квартира соседа, в которую герой вошёл (28.12.2026, автор: «начинай с Зоиной…»).
// Что где стоит — `data/квартиры_соседей.json`, правило — `Дом.Экран.КвартирыСоседей`.
//
// Квартира ставится **на своё место в доме** — та же сторона, тот же этаж: из окна
// виден настоящий двор и настоящая метель. Стены, двери комнат и санузел — той же
// заготовкой и теми же методами, что у своей (`Крыло`, `Двери_интерьера`,
// `Санузел_по_гнезду`), а обои и пол — как в прихожей за дверью.
//
// В мире не больше одной такой квартиры и только пока герой в ней: построена
// в темноте (`У_соседа_построить`), ушёл — убрана (`У_соседа_убрать`). На это время
// спрятано то, что стоит на её месте для вида снаружи: группа «квартираN» файла дома
// (`Мир.ДомФайлом.cs`), плоскости «комната в окне» (`Мир.Комнаты.cs`). И погашены
// лампы своей квартиры: без теней они светили бы сквозь перекрытие.
//
// Методы своей квартиры пишут в поля мира (`_комнаты_мат`, `_проёмы_комнат`,
// `Зеркало`…) — перед постройкой поля запомнены, после — возвращены: чужая дверь
// и чужое зеркало не становятся своими.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private const string ВЕЩИ_СОСЕДЕЙ = "res://модели/квартиры/вещи_соседей.glb";
    private const string МОДЕЛИ_ВСЕ = "res://модели/";

    private readonly List<Node> _у_соседа = new();
    private readonly List<(Node3D узел, bool видно, uint слой)> _у_соседа_спрятано = new();
    private readonly List<(OmniLight3D свет, float сила, float фаза)> _у_соседа_огни = new();
    private Dictionary<string, Mesh>? _вещи_соседей;
    private int _у_соседа_кв;
    private Сосед3D? _хозяин_у_себя;
    private int _хозяин_ход;
    private double _у_соседа_время;

    /// <summary>В чьей квартире герой; 0 — ни в чьей.</summary>
    public int У_соседа_кв => _у_соседа_кв;

    /// <summary>Стул для героя и входная дверь изнутри — на них указывают прицелом.</summary>
    public Предмет? Стул_гостя { get; private set; }
    public Предмет? Дверь_гостя { get; private set; }

    /// <summary>Точка квартиры соседа по осям заготовки; лицом к другой точке.</summary>
    public Vector3 У_соседа_точка(int кв, ТочкаСоседа т, float над = 0f)
        => Точка(Сторона(кв), т.lx, Пол(Этаж(кв)) + над, т.z);

    /// <summary>Герой в гостях: в той квартире, что сейчас построена.</summary>
    public bool УСоседа(Vector3 где)
    {
        if (_у_соседа_кв == 0)
            return false;
        return В_квартире(_у_соседа_кв, где);
    }

    /// <summary>Голо или по-казарменному — без ковровой дорожки в прихожей.</summary>
    private bool _без_дорожки;

    /// <summary>Поставить квартиру соседа и открыть её глазу. false — заготовки нет.</summary>
    public bool У_соседа_построить(КвартираСоседа к, ВидКвартиры вид)
    {
        У_соседа_убрать();
        var з = Прочитать("res://" + ПланДома.Заготовка(к.кв));
        if (з.Пуста || к.кв == _своя)
            return false;
        float с = Сторона(к.кв), y = Пол(Этаж(к.кв));
        // поля своей квартиры — запомнить: методы ниже пишут в них же
        var (комнаты, зеркало, мебель) = (_комнаты_мат, Зеркало, _последняя_мебель);
        int проёмов = _проёмы_комнат.Count;
        int от = GetChildCount();

        _без_дорожки = !к.дорожка;
        Крыло(з, с, y);
        _без_дорожки = false;
        Обои_соседа(к);
        Фартуки_соседа(к, вид, с, y);
        Двери_интерьера(з, с, y, к.створки);
        if (вид.разобрана > 0)
            Без_створок(от);
        Прикрыть_двери(КвартирыСоседей.Прикрыты(к, вид), з, с, y);
        foreach (var (имя, где) in з.гнёзда)
        {
            float lx = где.Origin.X, z = где.Origin.Z, угол = где.Basis.GetEuler().Y;
            if (имя.StartsWith("окно", StringComparison.Ordinal))
                Окно_соседа(с, lx, z, y, где.Basis.Scale.X, Mathf.Abs(Mathf.Sin(угол)) > 0.5f, вид, к.заклеены);
            else if (имя.StartsWith("балкон", StringComparison.Ordinal))
                Балконная_дверь(с, lx, z, y + где.Origin.Y, где.Basis.Scale.X, где.Basis.Scale.Y);
            else
                Санузел_по_гнезду(имя, с, lx, z, y, Mathf.RadToDeg(угол), дальняя: true);
        }
        foreach (var в in КвартирыСоседей.Стоит(к, вид))
            Вещь_соседа(в, с, y);
        if (КвартирыСоседей.Лежит(к, вид) is { } тело)
            Вещь_соседа(тело, с, y);
        foreach (var свет in к.свет)
            if (КвартирыСоседей.Горит(свет, вид))
                Огонь_соседа(свет.что, Точка(с, свет.lx, y + свет.y, свет.z));

        // стул и дверь — на них указывают; где никто не живёт, за стол не садятся
        Стул_гостя = вид.пусто ? null : Место_прицела(У_соседа_точка(к.кв, к.сел), new Vector3(0.5f, 0.75f, 0.5f), "стул_гостя");
        var оси = Оси_двери(к.кв);
        Дверь_гостя = Место_прицела((оси.проём + оси.Сдвиг(-0.03f)) with { Y = y },
                                    ПланДома.Прямо(к.кв) ? new Vector3(0.95f, 2.05f, 0.16f) : new Vector3(0.16f, 2.05f, 0.95f), "дверь_гостя");

        (_комнаты_мат, Зеркало, _последняя_мебель) = (комнаты, зеркало, мебель);
        Кладовка_соседа(з, с, y, проёмов);
        if (_проёмы_комнат.Count > проёмов)
            _проёмы_комнат.RemoveRange(проёмов, _проёмы_комнат.Count - проёмов);
        for (int i = от; i < GetChildCount(); i++)
            _у_соседа.Add(GetChild(i));
        foreach (var у in _у_соседа)
        {
            На_слой_квартиры(у);
            if (у is NavigationLink3D связка)          // сетка ходьбы дома — не про эту квартиру
                связка.Enabled = false;
        }
        Спрятать_вид_снаружи(к.кв);
        // рамы дома стоят в том же проёме, что и окно изнутри: разобрали — нет и их
        if (вид.разобрана > 0 && _рамы_квартир.TryGetValue(к.кв, out var рамы) && IsInstanceValid(рамы))
        {
            _у_соседа_спрятано.Add((рамы, рамы.Visible, 0u));
            рамы.Visible = false;
        }
        _у_соседа_кв = к.кв;
        GD.Print($"[у соседа] кв.{к.кв}: узлов {_у_соседа.Count}, спрятано {_у_соседа_спрятано.Count}, {вид}");
        return true;
    }

    /// <summary>Гость ушёл: квартира убрана, вид снаружи и свои лампы — как были.</summary>
    public void У_соседа_убрать()
    {
        foreach (var у in _у_соседа)
            if (IsInstanceValid(у))
            {
                RemoveChild(у);
                у.QueueFree();
            }
        _у_соседа.Clear();
        _у_соседа_огни.Clear();
        foreach (var (узел, видно, слой) in _у_соседа_спрятано)
            if (IsInstanceValid(узел))
            {
                узел.Visible = видно;
                if (узел is CollisionObject3D тело)
                    тело.CollisionLayer = слой;
            }
        _у_соседа_спрятано.Clear();
        _у_соседа_кв = 0;
        _хозяин_у_себя = null;
        Хозяин_сидит = false;
        _хозяин_ход++;
        Стул_гостя = Дверь_гостя = null;
        _стоит_у_соседа.Clear();
    }

    /// <summary>Новый мир — узлы прежнего ушли вместе с ним.</summary>
    private void У_соседа_забыть()
    {
        _у_соседа.Clear();
        _у_соседа_огни.Clear();
        _у_соседа_спрятано.Clear();
        _у_соседа_кв = 0;
        _хозяин_у_себя = null;
        Хозяин_сидит = false;
        _хозяин_ход++;
        Стул_гостя = Дверь_гостя = null;
        _стоит_у_соседа.Clear();
    }

    private void Спрятать_вид_снаружи(int кв)
    {
        string группа = $"квартира{кв}", окно = $"комната_в_окне{кв}_";
        void Спрятать(Node3D у)
        {
            _у_соседа_спрятано.Add((у, у.Visible, у is CollisionObject3D т ? т.CollisionLayer : 0u));
            у.Visible = false;
            if (у is CollisionObject3D тело)
                тело.CollisionLayer = 0;
        }
        foreach (var н in GetChildren())
        {
            string имя = н.Name.ToString();
            if (н is Node3D у && !_у_соседа.Contains(н)
                && (имя.StartsWith(группа, StringComparison.Ordinal) && имя.Length > группа.Length && !char.IsDigit(имя[группа.Length])
                    || имя.StartsWith(окно, StringComparison.Ordinal)))
                Спрятать(у);
        }
        if (_лампочка is { } л && IsInstanceValid(л))
            Спрятать(л);
        foreach (var п in _патроны)
            if (IsInstanceValid(п))
                Спрятать(п);
    }

    /// <summary>Кафельный фартук — над плитой и мойкой, где бы они у хозяина ни стояли.</summary>
    private void Фартуки_соседа(КвартираСоседа к, ВидКвартиры вид, float с, float y)
    {
        var от = new Vector3[Отделка.ФАРТУКОВ];
        var до = new Vector3[Отделка.ФАРТУКОВ];
        int n = 0;
        foreach (var в in КвартирыСоседей.Стоит(к, вид).Where(в => в.что is "кухня/GasStove" or "сантехника/KitchenSink").Take(от.Length))
        {
            var ц = Точка(с, в.lx, y, в.z);
            (от[n], до[n]) = (ц + new Vector3(-0.42f, 0.85f, -0.42f), ц + new Vector3(0.42f, 1.48f, 0.42f));
            n++;
        }
        _комнаты_мат?.SetShaderParameter("apron_count", n);
        _комнаты_мат?.SetShaderParameter("apron_from", от);
        _комнаты_мат?.SetShaderParameter("apron_to", до);
    }

    /// <summary>Обои по комнатам — из данных, а не названные — те же, что в прихожей
    /// за этой дверью; пол — её же. Кухня остаётся крашеной.</summary>
    private void Обои_соседа(КвартираСоседа к)
    {
        if (_комнаты_мат is not { } м)
            return;
        var п = _прихожие.TryGetValue(к.кв, out var есть)
            ? есть : Прихожие.Какая(Прихожие.ПУСТО, к.кв, свет: false, горело: false);
        void Стены(int вид, string какие, out float метров)
        {
            (string файл, метров) = КвартирыСоседей.ОБОИ[какие];
            if (Картинка_отделки(файл) is { } т)
                м.SetShaderParameter($"wall{вид}", т);
        }
        string Какие(string комната, string иначе) => к.обои.GetValueOrDefault(комната, иначе);
        Стены(0, Какие("зал", п.обои), out float зал);
        Стены(1, Какие("спальня", п.обои), out float спальня);
        Стены(2, Какие("прихожая", п.обои), out float прихожая);
        Стены(3, Какие("кухня", "краска_кухни"), out _);
        Стены(4, Какие("кладовка", "старые"), out float кладовка);
        м.SetShaderParameter("wall_tile", new Vector4(зал, спальня, прихожая, кладовка));
        var (доски, шаг_досок) = КвартирыСоседей.ПОЛЫ[п.пол is "линолеум" ? "доски" : п.пол];
        var (линолеум, шаг_линолеума) = КвартирыСоседей.ПОЛЫ["линолеум"];
        if (Картинка_отделки(доски) is { } д)
            м.SetShaderParameter("planks", д);
        if (Картинка_отделки(линолеум) is { } л)
            м.SetShaderParameter("lino", л);
        м.SetShaderParameter("floor_tile", new Vector2(шаг_линолеума, шаг_досок));
        м.SetShaderParameter("hall_planks", п.пол is "линолеум" ? 0 : 1);
    }

    private static Texture2D? Картинка_отделки(string файл)
    {
        string путь = МОДЕЛИ_ВСЕ + файл + ".jpg";
        if (ResourceLoader.Exists(путь))
            return GD.Load<Texture2D>(путь);
        GD.PrintErr($"нет обоев {путь}");
        return null;
    }

    private void Окно_соседа(float с, float lx, float z, float y, float ширина, bool вдоль_z, ВидКвартиры вид, bool заклеены)
    {
        var где = Точка(с, lx, y + ПОДОКОННИК, z);
        // квартиру разбирают с рам (ГДД 15): проём пуст, под ним намело
        if (вид.разобрана == 0)
            Мебель_в_мир("window", null, где, вдоль_z ? 90 : 0,
                         вписать: new Vector3(ширина, ПЕРЕМЫЧКА - ПОДОКОННИК, 0.09f), твёрдо: false);
        // то, что у окна изнутри: лицом в комнату
        void Изнутри(string что, float от_стены, float низ, Vector3 размах)
        {
            if (Сетка_соседей(что) is not { } меш)
                return;
            var куда = вдоль_z ? new Vector2(lx > 3f ? -1 : 1, 0) : new Vector2(0, -Mathf.Sign(z));
            AddChild(new MeshInstance3D
            {
                Name = "у_соседа_" + что,
                Mesh = меш,
                Position = Точка(с, lx + куда.X * от_стены, y + низ, z + куда.Y * от_стены),
                Rotation = new Vector3(0, Mathf.Atan2(с * куда.X, куда.Y), 0),
                Scale = размах,
            });
        }
        if (вид.разобрана > 0)
            Изнутри("намело", 0.09f, 0.004f, new Vector3((ширина + 0.3f) / 1.5f, 1f, 1f));
        else if (заклеены)
            Изнутри("окно_заклеено", 0.052f, ПОДОКОННИК, new Vector3(ширина, ПЕРЕМЫЧКА - ПОДОКОННИК, 1f));
        if (вид.разобрана == 0 && вид.холодно)
            Изнутри("одеяло_на_окне", 0.09f, ПОДОКОННИК + 0.004f,
                    new Vector3(ширина + 0.16f, ПЕРЕМЫЧКА - ПОДОКОННИК + 0.08f, 1f));
        // окно держит: за ним метель и второй этаж
        var тело = new StaticBody3D { Position = где + Vector3.Up * ((ПЕРЕМЫЧКА - ПОДОКОННИК) / 2) };
        тело.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D
            {
                Size = вдоль_z ? new Vector3(0.1f, ПЕРЕМЫЧКА - ПОДОКОННИК, ширина)
                               : new Vector3(ширина, ПЕРЕМЫЧКА - ПОДОКОННИК, 0.1f),
            },
        });
        AddChild(тело);
        float внутрь = -Mathf.Sign(z);
        if (!вдоль_z)
        {
            // подоконник и батарея под ним
            Меш(Материал(new Color("#d9d4c6"), 0.5f), new Vector3(ширина + 0.16f, 0.035f, 0.2f),
                где + new Vector3(0, -0.018f, внутрь * 0.17f));
            Мебель_в_мир("radiator", "5 section", Точка(с, lx, y + 0.12f, z + внутрь * 0.2f), 0, твёрдо: false);
        }
    }

    /// <summary>Двери комнат сожгли первыми: коробки остались, створок нет. Узлы — от номера
    /// <paramref name="от"/>: своих дверей это не трогает.</summary>
    private void Без_створок(int от)
    {
        for (int i = GetChildCount() - 1; i >= от; i--)
            if (GetChild(i) is Node3D створка && створка.Name.ToString().StartsWith("дверь_комнаты", StringComparison.Ordinal))
            {
                RemoveChild(створка);
                створка.QueueFree();
            }
    }

    /// <summary>Прикрытые двери: створка, что стояла открытой, — в проёме.</summary>
    private void Прикрыть_двери(IReadOnlyList<string> закрыты, Заготовка з, float с, float y)
    {
        foreach (string какая in закрыты)
        {
            var гнездо = з.гнёзда.FirstOrDefault(г => г.имя == "створка_" + какая);
            if (гнездо.имя is null)
                continue;
            var г = Точка(с, гнездо.где.Origin.X, y, гнездо.где.Origin.Z);
            // открытая створка этой двери — та, чья петля ближе всех к гнезду
            var створка = GetChildren().OfType<Node3D>()
                .Where(н => н.Name.ToString().StartsWith("дверь_комнаты", StringComparison.Ordinal)
                            && Mathf.Abs(н.Position.Y - y) < 0.5f && Mathf.Sign(н.Position.X) == Mathf.Sign(с))
                .Reverse().Take(_проёмы_комнат.Count)
                .MinBy(н => (н.Position + н.Basis.X * 0.35f).DistanceSquaredTo(г));
            var проём = _проёмы_комнат.MinBy(п => (п.Item1 - г).LengthSquared());
            if (створка is null)
                continue;
            var вдоль = проём.Item2 ? Vector3.Right : Vector3.Back;
            float куда = Mathf.Sign((проём.Item1 - створка.Position).Dot(вдоль));
            var ось = вдоль * (куда == 0 ? 1 : куда);
            створка.Basis = new Basis(ось, Vector3.Up, ось.Cross(Vector3.Up));
            Твёрдо(створка, new Vector3(проём.Item3, 2f, 0.05f), new Vector3(проём.Item3 / 2, 1f, 0));
        }
    }

    /// <summary>Поставить вещь: из набора — её собственным нулём (настенная — спиной
    /// к стене), прочую модель — серединой рамки, как мебель своей квартиры.</summary>
    private void Вещь_соседа(ВещьСоседа в, float с, float y)
    {
        var где = Точка(с, в.lx, y + в.y, в.z);
        if (!в.Набор)
        {
            int черта = в.Файл.LastIndexOf('/');
            string папка = МОДЕЛИ_ВСЕ + в.Файл[..(черта + 1)], файл = в.Файл[(черта + 1)..];
            if (Мебель_в_мир(файл, в.Часть.Length > 0 ? в.Часть : null, где, КвартирыСоседей.Рыск_в_мире(в, с), твёрдо: false, папка: папка) is not { } р)
                return;
            _последняя_мебель!.Scale = Vector3.One * в.масштаб;
            if (в.лежит)
                На_спину(_последняя_мебель, р.Size * в.масштаб);
            else if (в.Держит(р.Size.Y * в.масштаб))
                Твёрдо(_последняя_мебель, р.Size, new Vector3(0, р.Size.Y / 2, 0));
            _стоит_у_соседа.Add((в, _последняя_мебель, new Aabb(new Vector3(-р.Size.X / 2, 0, -р.Size.Z / 2), р.Size)));
            return;
        }
        if (Сетка_соседей(в.Часть) is not { } меш)
        {
            GD.PrintErr($"нет вещи «{в.Часть}» в {ВЕЩИ_СОСЕДЕЙ}");
            return;
        }
        var вещь = new Node3D
        {
            Name = "у_соседа_" + в.Часть,
            Position = где,
            RotationDegrees = new Vector3(0, КвартирыСоседей.Рыск_в_мире(в, с), 0),
            Scale = Vector3.One * в.масштаб,
        };
        AddChild(вещь);
        вещь.AddChild(new MeshInstance3D { Mesh = меш });
        var рамка = меш.GetAabb();
        _стоит_у_соседа.Add((в, вещь, рамка));
        if (в.лежит)
            На_спину(вещь, рамка.Size * в.масштаб);
        else if (в.Держит(рамка.Size.Y * в.масштаб))
            Твёрдо(вещь, рамка.Size, рамка.GetCenter());
    }

    /// <summary>Стул на спине: ноль модели — середина низа, поэтому приподнять на полглубины
    /// и сдвинуть на полроста — ляжет туда же, где стоял.</summary>
    private static void На_спину(Node3D у, Vector3 размер)
    {
        var стоя = у.Basis;
        у.Position += Vector3.Up * (размер.Z / 2) + стоя.Orthonormalized() * new Vector3(0, 0, размер.Y / 2);
        у.Basis = стоя * new Basis(Vector3.Right, -Mathf.Pi / 2);
    }

    /// <summary>Сетка части набора: файл читается один раз.</summary>
    private Mesh? Сетка_соседей(string часть)
    {
        if (_вещи_соседей is null)
        {
            _вещи_соседей = new Dictionary<string, Mesh>(StringComparer.Ordinal);
            if (ResourceLoader.Exists(ВЕЩИ_СОСЕДЕЙ) && GD.Load<PackedScene>(ВЕЩИ_СОСЕДЕЙ)?.Instantiate() is { } сцена)
            {
                foreach (var н in сцена.FindChildren("*", "MeshInstance3D", true, false))
                    if (((MeshInstance3D)н).Mesh is { } меш)
                        _вещи_соседей[н.Name.ToString()] = меш;
                сцена.QueueFree();
            }
            else
                GD.PrintErr($"нет набора вещей {ВЕЩИ_СОСЕДЕЙ}");
        }
        return _вещи_соседей.GetValueOrDefault(часть);
    }

    private const float ЛАМПА_СОСЕДА = 0.85f, СВЕЧА_СОСЕДА = 0.85f, ПЕЧЬ_СОСЕДА = 0.7f;

    /// <summary>Огонь: лампочка на проводе, свеча (пламя над огарком), жар печи.</summary>
    private void Огонь_соседа(string что, Vector3 где)
    {
        float сила = что == "лампа" ? ЛАМПА_СОСЕДА : что == "свеча" ? СВЕЧА_СОСЕДА : ПЕЧЬ_СОСЕДА;
        if (что == "лампа")
        {
            var чёрный = Материал(new Color("#1c1a18"), 0.6f);
            Меш(чёрный, new Vector3(0.008f, 0.3f, 0.008f), где + new Vector3(0, 0.2f, 0));
            AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.04f, Height = 0.1f, RadialSegments = 10, Rings = 6 },
                Position = где,
                MaterialOverride = Светится(new Color("#ffe6b8"), 2.2f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        else if (что == "свеча")
            AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.008f, Height = 0.036f, RadialSegments = 8, Rings = 5 },
                Position = где,
                MaterialOverride = Светится(new Color("#ffc870"), 3.0f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        var свет = new OmniLight3D
        {
            Position = где + new Vector3(0, что == "лампа" ? -0.35f : что == "свеча" ? 0.12f : 0f, 0),
            LightColor = что == "лампа" ? new Color("#ffe0b0") : что == "свеча" ? new Color("#ffb060") : new Color("#ff7a30"),
            LightEnergy = сила,
            OmniRange = что == "лампа" ? 5.5f : что == "свеча" ? 4.5f : 2.6f,
        };
        AddChild(свет);
        if (что != "лампа")                       // лампа не мигает: в списке — только живой огонь
            _у_соседа_огни.Add((свет, сила, где.X * 3f + где.Z));
    }

    private static StandardMaterial3D Светится(Color цвет, float сила) => new()
    {
        AlbedoColor = цвет, EmissionEnabled = true, Emission = цвет, EmissionEnergyMultiplier = сила,
    };

    private Предмет Место_прицела(Vector3 где, Vector3 размер, string имя)
    {
        var куда = new Node3D { Name = имя, Position = где };
        AddChild(куда);
        return Предмет.Вокруг(куда, new Aabb(new Vector3(-размер.X / 2, 0, -размер.Z / 2), размер), 0.02f, имя + "_предмет");
    }

    // ---- хозяин ----

    /// <summary>Хозяин у себя: стоит, где встречает, лицом к вошедшему. Фигура — сцены,
    /// без шапки; той, что стояла в подъезде, на это время не видно.</summary>
    public void Хозяин_встречает(КвартираСоседа к, string имя, Vector3 герой)
    {
        if (_у_соседа_кв != к.кв)
            return;
        if (Сосед_по_id(к.хозяин) is { } был)
            _у_соседа_спрятано.Add((был, был.Visible, был.CollisionLayer));
        if (Сосед_по_id(к.хозяин) is { } прежний)
        {
            прежний.Visible = false;
            прежний.CollisionLayer = 0;
        }
        var ф = Сосед3D.Собрать(к.хозяин, имя, Пальто(к.хозяин), new Color("#c49a78"));
        ф.Без_шапки();
        AddChild(ф);
        _у_соседа.Add(ф);
        На_слой_квартиры(ф);
        _хозяин_у_себя = ф;
        ф.Держать(Руки.ПУСТЫ, new Движение(Анимация.Idle));
        Хозяин_встал(ф, У_соседа_точка(к.кв, к.встречает), герой);
    }

    private static void Хозяин_встал(Сосед3D ф, Vector3 где, Vector3 к_чему)
    {
        ф.Position = где;
        ф.Встать(где, Лицом_к(где, к_чему), $"сосед_{ф.id}", твёрдый: false);
    }

    /// <summary>Хозяин на своём стуле.</summary>
    public bool Хозяин_сидит { get; private set; }

    /// <summary>Где стоит садящийся: сиденье — за спиной на столько, на сколько бёдра уходят назад.</summary>
    private (Vector3 где, Vector3 вперёд) Перед_стулом(КвартираСоседа к)
    {
        var сиденье = У_соседа_точка(к.кв, к.хозяин_сел);
        var вперёд = (У_соседа_точка(к.кв, к.хозяин_лицом) - сиденье) with { Y = 0 };
        вперёд = вперёд.LengthSquared() > 1e-4f ? вперёд.Normalized() : Vector3.Back;
        return (сиденье + вперёд * Сидя_назад, вперёд);
    }

    /// <summary>Хозяин идёт к своему стулу и садится.</summary>
    public void Хозяин_садится(КвартираСоседа к)
    {
        // уже идёт — не заново: от первой точки пути он пошёл бы назад
        if (_хозяин_у_себя is not { } ф || !IsInstanceValid(ф) || Хозяин_сидит || _к_столу == _хозяин_ход)
            return;
        // «садится сквоз стол» (автор, F2 28.12): последняя точка пути — сбоку от стула.
        // Там он поворачивается, куда сидеть, и на сиденье уходит, уже садясь
        var (перед, вперёд) = Перед_стулом(к);
        var сбоку = У_соседа_точка(к.кв, к.путь[^1]);
        Хозяин_идёт(ф, к.путь.Select(т => У_соседа_точка(к.кв, т)), () =>
        {
            ф.Держать(Руки.ПУСТЫ, new Движение(Анимация.Idle));
            ф.Встать_точно(сбоку, Лицом_к(перед, перед + вперёд), $"сосед_{ф.id}", твёрдый: false);
            Хозяин_боком(ф, сбоку, перед, повернётся: 0.7f, СИДИТ_НА_СКАМЕЙКЕ, () => Хозяин_сидит = true);
        });
        _к_столу = _хозяин_ход;
    }

    private int _к_столу = -1;               // который из ходов хозяина — к столу

    private const float САДИТСЯ_СЕК = 1.1f;  // столько бёдра идут к сиденью в клипе «сесть» и от него — в «встать»

    /// <summary>Боком на стул или со стула: место едет, пока клип сажает или поднимает.</summary>
    private void Хозяин_боком(Сосед3D ф, Vector3 от, Vector3 до, float повернётся, Движение поза, System.Action потом)
    {
        int ход = _хозяин_ход;
        bool Он() => ход == _хозяин_ход && IsInstanceValid(ф);
        var т = ф.CreateTween();
        if (повернётся > 0f)
            т.TweenInterval(повернётся);
        т.TweenCallback(Callable.From(() =>
        {
            if (Он())
                ф.Держать(Руки.ПУСТЫ, поза);
        }));
        т.TweenMethod(Callable.From<Vector3>(где =>
        {
            if (Он())
                ф.Место_сидя(где);
        }), от, до, САДИТСЯ_СЕК).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        т.TweenCallback(Callable.From(() =>
        {
            if (Он())
                потом();
        }));
    }

    /// <summary>Герой встал из-за стола — хозяин встаёт тоже и отходит туда, где встречал.</summary>
    public void Хозяин_провожает(КвартираСоседа к, Vector3 герой)
    {
        if (_хозяин_у_себя is not { } ф || !IsInstanceValid(ф))
            return;
        bool сидел = Хозяин_сидит;
        Хозяин_сидит = false;
        _хозяин_ход++;                       // садился — уже не садится
        var где = У_соседа_точка(к.кв, к.встречает);
        void Отойти() => Хозяин_идёт(ф, к.путь.Reverse().Select(т => У_соседа_точка(к.кв, т)).Append(где),
                                     () => ф.Встать(где, Лицом_к(где, герой), $"сосед_{ф.id}", твёрдый: false));
        var стоит = new Движение(Анимация.Idle);
        if (сидел)                           // и встаёт из-за стола тоже боком
            Хозяин_боком(ф, Перед_стулом(к).где, У_соседа_точка(к.кв, к.путь[^1]), 0f, стоит, Отойти);
        else
        {
            ф.Держать(Руки.ПУСТЫ, стоит);
            Отойти();
        }
    }

    /// <summary>Идёт по точкам; не дошёл в срок — встаёт на место сам: сцена не должна встать.</summary>
    private void Хозяин_идёт(Сосед3D ф, IEnumerable<Vector3> точки, System.Action дошёл)
    {
        int ход = ++_хозяин_ход;
        var путь = new List<Vector3> { ф.GlobalPosition };
        путь.AddRange(точки);
        путь[0] = путь[0] with { Y = путь[^1].Y };
        float длина = 0f;
        for (int i = 1; i < путь.Count; i++)
            длина += путь[i - 1].DistanceTo(путь[i]);
        bool готово = false;
        void Пришёл()
        {
            if (готово || ход != _хозяин_ход || !IsInstanceValid(ф))
                return;
            готово = true;
            дошёл();
        }
        ф.Идти(путь.ToArray(), бегом: false, Пришёл);
        GetTree().CreateTimer(длина / 0.7f + 2.5).Timeout += Пришёл;
    }

    /// <summary>Кадр в гостях: свеча и печь дышат.</summary>
    public void У_соседа_кадр(double delta)
    {
        if (_у_соседа_кв == 0)
            return;
        _у_соседа_время += delta;
        foreach (var (свет, сила, фаза) in _у_соседа_огни)
            свет.LightEnergy = сила * (0.94f + 0.04f * Mathf.Sin((float)_у_соседа_время * 7.3f + фаза)
                                             + 0.03f * Mathf.Sin((float)_у_соседа_время * 13.1f + фаза * 2f));
    }
}
