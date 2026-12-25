// Пустырь за котельной (правка автора 23.12.2026: бункер ищут сами). Что где
// стоит, сколько снега и где в этой жизни вход — `Дом.Экран.Пустырь`; модели —
// `модели/пустырь/` (`конвейер/пустырь_кодом.py`), прочее — со двора и завода.
// Под открытым небом, как двор: снег и ветер здесь те же.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private static readonly Vector3 ПУСТЫРЬ = new(-300, 0, -300);

    /// <summary>Дверь убежища, будки над ним, дорога домой.</summary>
    public Предмет? ВходУбежища { get; private set; }
    public IReadOnlyList<Предмет> БудкиУбежища => _будки_убежища;
    public Предмет? ДомойСПустыря { get; private set; }
    /// <summary>Что похоже издали, а не то: колодцы и трансформаторная.</summary>
    public IReadOnlyList<(string что, Предмет где)> НеТо => _не_то;

    private readonly List<Предмет> _будки_убежища = new();
    private readonly List<(string, Предмет)> _не_то = new();
    private readonly List<(Node3D что, float y)> _тонет = new();
    private Node3D? _убежище;
    private AudioStreamPlayer3D? _гул_убежища;

    public Vector3 ВходПустыря => ПУСТЫРЬ + new Vector3(0, 0.1f, Пустырь.ПРИШЁЛ_Z);

    public bool НаПустыре(Vector3 где)
        => Math.Abs(где.X - ПУСТЫРЬ.X) < Пустырь.ШИРИНА / 2 + 2 && Math.Abs(где.Z - ПУСТЫРЬ.Z) < Пустырь.ГЛУБИНА / 2 + 4 && где.Y > -2 && где.Y < 20;

    private void Пустырь_построить()
    {
        _будки_убежища.Clear();
        _не_то.Clear();
        _тонет.Clear();
        var снег = Триплан("res://модели/двор/car_snow_snow.jpg", 1.5f, 1.0f);
        var ржа = Триплан("res://модели/мебель/generator_engine_dark.jpg", 0.8f, 0.6f);
        var бетон = Триплан("res://модели/двор/lamp_post_concrete.jpg", 1.5f);
        Vector3 О(float x, float y, float z) => ПУСТЫРЬ + new Vector3(x, y, z);
        float ш = Пустырь.ШИРИНА / 2, г = Пустырь.ГЛУБИНА / 2;

        Коробка(снег, new Vector3(ш * 2 + 40, 0.4f, г * 2 + 24), О(0, -0.2f, 0));
        foreach (var (папка, тонет, в) in Пустырь.ВЕЩИ)
            if (Вещь_здания(в.файл, О(в.x, 0, в.z), в.рыск, папка) is { } опора)
            {
                Твёрдость_вещи(опора, в.твёрдо.Select(т => (new Vector3(т.x, т.y, т.z), new Vector3(т.ш, т.в, т.г))).ToArray(), в.файл);
                if (тонет)
                    _тонет.Add((опора, 0));
                if (в.файл is "Manhole" or "Substation")
                    _не_то.Add((в.файл, Предмет.Вокруг(this, new Aabb(О(в.x - 1.0f, 0, в.z - 1.0f), new Vector3(2.0f, в.файл == "Manhole" ? 0.7f : 2.2f, 2.0f)),
                                                       в.файл == "Manhole" ? 0.05f : 0.9f, "не_то")));
            }
        foreach (var (x, z, высота) in Пустырь.ДЕРЕВЬЯ)
            Модель("res://модели/деревья_мёртвые.fbx", О(x, 0, z), поворот: x * 17 % 360, высота: высота, какое: (int)Math.Abs(x) % 3);
        foreach (var с in Пустырь.Сугробы())
            AddChild(new MeshInstance3D
            {
                Mesh = Сугроб_сетка(new Vector3(с.rx * 2.4f, с.h, с.rz * 2.4f), false, О(с.x, 0, с.z)),
                MaterialOverride = снег, Position = О(с.x, с.h / 2, с.z),
            });
        // снег не столом: заструги по ветру — только вид, ходят по ровному
        AddChild(new MeshInstance3D
        {
            Name = "пустырь_снег", MaterialOverride = снег, Position = ПУСТЫРЬ,
            Mesh = Снег_сеткой(140, 107, new Vector2(Пустырь.ШИРИНА, Пустырь.ГЛУБИНА), Пустырь.Рельеф, 0),
        });
        // за краем: котельная с трубой, уголь, состав на насыпи
        foreach (var (папка, файл, x, y, z, рыск) in Пустырь.ДАЛЬ)
            Вещь_здания(файл, О(x, y, z), рыск, папка);
        // сухостой — пачкой каждого вида; тонет в снегу вместе с мелочью
        foreach (var вид in Пустырь.Сухостой().GroupBy(р => р.какой))
        {
            string имя = Пустырь.СУХОСТОЙ[вид.Key];
            if (Пачкой(имя, вид.Select(р => new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(р.рыск)).Scaled(Vector3.One * р.рост), О(р.x, 0, р.z))).ToList(),
                       "res://модели/пустырь/") is { } пачка)
                _тонет.Add((пачка, 0));
        }

        // насыпь железной дороги на севере: откос, рельсы, столбы забора из гаражей не нужны
        var откос = new MeshInstance3D { Mesh = new PrismMesh { Size = new Vector3(9, 2.6f, ш * 2 + 40) }, MaterialOverride = снег,
                                         Position = О(0, 1.2f, -г - Пустырь.НАСЫПЬ), Rotation = new Vector3(0, Mathf.Pi / 2, 0) };
        AddChild(откос);
        foreach (float z in new[] { -0.75f, 0.75f })
            Меш(ржа, new Vector3(ш * 2 + 40, 0.14f, 0.08f), О(0, Пустырь.РЕЛЬС - 0.07f, -г - Пустырь.НАСЫПЬ + z));
        Меш(снег, new Vector3(ш * 2 + 40, 0.3f, 2.6f), О(0, 2.18f, -г - Пустырь.НАСЫПЬ));
        for (int i = -5; i <= 5; i++)
            Меш(бетон, new Vector3(0.22f, 6.5f, 0.22f), О(i * 11 + 3, 3.2f, -г - 7.6f));

        // куда нельзя: край поля держит, и проход домой — тоже
        foreach (float s in new[] { -1f, 1f })
            Незримо(new Vector3(0.4f, 5, г * 2 + 8), О(s * (ш + 0.3f), 2.5f, 0));
        Незримо(new Vector3(ш * 2 + 2, 5, 0.4f), О(0, 2.5f, -г - 1.4f));
        Незримо(new Vector3(ш * 2 + 2, 5, 0.4f), О(0, 2.5f, г + 0.4f));
        Улица_напротив("пустырь", О, г, земля: 10f, снег);
        ДомойСПустыря = Предмет.Вокруг(this, new Aabb(О(-3.4f, 0, г - 1.2f), new Vector3(6.8f, 2.4f, 0.9f)), 0.05f, "дорога_с_пустыря");

        // убежище: вход и две будки — одним узлом, место ставит `Пустырь_на_день`
        // с постройки — уже на пустыре: в нуле мира стоит подъезд, и твёрдость входа
        // вставала между первым и вторым этажом (проба 23.12: «пути к «домой» нет»)
        _убежище = new Node3D { Name = "убежище", Position = ПУСТЫРЬ };
        AddChild(_убежище);
        Предмет? Своё(string файл, float x, float z, Aabb тело, string имя, Aabb? дело = null)
        {
            if (Вещь_здания(файл, Vector3.Zero, 0, "res://модели/пустырь/") is not { } опора)
                return null;
            RemoveChild(опора);
            _убежище!.AddChild(опора);
            опора.Position = new Vector3(x, 0, z);
            Твёрдость_вещи(опора, new[] { (тело.GetCenter(), тело.Size) }, файл);
            return Предмет.Вокруг(опора, дело ?? тело, 0.25f, имя);
        }
        // разгребают дверь, а не бетон сзади: дело — только спереди
        ВходУбежища = Своё("BunkerHatch", 0, 0, new Aabb(new Vector3(-0.93f, 0, -1.7f), new Vector3(1.86f, 1.8f, 2.7f)), "вход_убежища",
                           дело: new Aabb(new Vector3(-0.7f, 0, 0.85f), new Vector3(1.4f, 1.7f, 0.2f)));
        foreach (var (x, z) in Пустырь.БУДКИ)
            if (Своё("BunkerVent", x, z, new Aabb(new Vector3(-0.6f, 0, -0.6f), new Vector3(1.2f, 1.35f, 1.2f)), "будка_убежища") is { } б)
                _будки_убежища.Add(б);
        // из решётки тянет: у будки слышно, если подойти
        _гул_убежища = Звуки.Точка(this, "воздух_подвал", ПУСТЫРЬ, громкость: 2f, размер: 2.2f, дальше_не: 14f, петля: true);
    }

    /// <summary>Пустырь на сегодня: где вход (<paramref name="который"/>), сколько снега,
    /// замело ли. Замело — ни входа, ни будок: снег лёг выше.</summary>
    public void Пустырь_на_день(int который, int день, bool замело)
    {
        if (_убежище is null)
            return;
        var в = Пустырь.ВХОДЫ[который];
        float снег = Пустырь.Снег(день);
        _убежище.Position = ПУСТЫРЬ + new Vector3(в.x, -снег, в.z);
        _убежище.RotationDegrees = new Vector3(0, в.рыск, 0);
        _убежище.Visible = !замело;
        foreach (var тело in _убежище.FindChildren("*", "StaticBody3D", true, false))
            ((StaticBody3D)тело).CollisionLayer = замело ? 0u : 1u;
        foreach (var п in _будки_убежища.Append(ВходУбежища))
            if (п is not null)
                п.Активен = !замело;
        foreach (var (что, y) in _тонет)
            if (IsInstanceValid(что))
                что.Position = что.Position with { Y = y - снег * 0.8f };
        if (_гул_убежища is { } гул && IsInstanceValid(гул))
        {
            var (x, z) = Пустырь.От_входа(в, Пустырь.БУДКИ[0].x, Пустырь.БУДКИ[0].z);
            гул.GlobalPosition = ПУСТЫРЬ + new Vector3(x, 0.6f, z);
            гул.Stop();
            if (!замело)
                гул.Play();
        }
    }
}
