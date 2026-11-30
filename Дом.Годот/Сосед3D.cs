// Сосед в мире (ГДД 23; задание автора, пп. 23, 26): пальто, голова, имя,
// рука с тем, что в ней, — и ноги.
//
// Моделей людей у проекта нет, и рисовать их нечем. Но пустая площадка
// врёт сильнее грубой фигуры: она говорит «дома никого», когда дом
// посчитал обратное. Цвет пальто — от имени: соседи различаются
// с первого взгляда и не меняются между ходами.
//
// Фигура больше не появляется из воздуха. Хроника говорит, где человек
// в этот час; если это другое место, он туда **идёт** по навигационной
// сетке (`Навигация.Путь`) — от своей двери, от входа с улицы, от чужой
// двери к следующей. Уходит так же: к своей двери или к выходу,
// и только там пропадает. Пока идёт — сквозь него проходят (он на пути
// у всех, а площадка — два на три метра); встал — твёрдый, если героя
// на этом месте нет.
//
// Руки и движения — те же узлы, что у героя (`Руки3D`, `Аниматор`):
// идёт — Walk, спешит на стук — Run, стоит — по делу.
//
// С 28.09.2026 у соседа тело — модель автора со скелетом и клипами Mixamo
// (`Люди`), с 30.09 — в куртке: зоны тела и серое у куртки — цветами соседа
// (пальто — от имени, как было), то, что в руках, — в правой
// кисти (гнездо на кости), по лестнице вверх — свой шаг, и там медленнее:
// по ступеням хрущёвки не разбежишься. Ноги идут со скоростью фигуры
// (`Аниматор.Скорость`). Нет модели — капсула, как было.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Сосед3D : StaticBody3D
{
    public string id { get; private set; } = "";
    public Руки3D руки { get; private set; } = null!;
    public Аниматор аниматор { get; private set; } = null!;

    private CollisionShape3D _форма = null!;
    private Vector3[] _путь = System.Array.Empty<Vector3>();
    private int _точка;
    private bool _бегом;
    private System.Action? _дошёл;
    private Движение _на_месте = new(Анимация.Idle);

    /// <summary>Куда идёт или где стоит.</summary>
    public Vector3 цель { get; private set; }

    /// <summary>Идёт ли сейчас.</summary>
    public bool идёт => _точка < _путь.Length;

    // куда стоит лицом по делу (`Встать`), в радианах
    private float _лицом;

    // стоящий изредка оглядывается — на лестницу, на соседнюю дверь — и снова
    // к своему делу: истукан, глядящий в одну точку часами, выдаёт куклу
    private float _оглядка;
    private double _до_оглядки = GD.RandRange(3.0, 9.0);

    /// <summary>Куда смотреть, пока стоит: на героя, подошедшего близко, —
    /// или null, и тогда лицом по делу. Ставит `Мир.Взгляды` каждый кадр.</summary>
    public Vector3? Смотреть_на { get; set; }

    /// <summary>Холодно там, где стоит, — изо рта пар (ночь 30.11, блок 42):
    /// по тому же правилу, что у героя; ставит `Мир.Пар_соседей`.</summary>
    public bool Пар { get; set; }
    private CpuParticles3D? _пар;
    private BoneAttachment3D? _голова;
    private const string ГОЛОВА = "mixamorig_Head";
    private double _до_вдоха = GD.RandRange(0.5, 3.0);

    // шаги идущего (импровизация 17.11.2026): по полу и по снегу, тише своих —
    // соседа слышно на лестнице выше и ниже, пока он идёт, и не слышно, когда стоит
    private AudioStreamPlayer3D? _шаги;
    private float _до_шага;
    private int _нога;
    private int _снег_на_подошвах;
    private const float ДЛИНА_ШАГА = 0.7f;  // метров на шаг

    private const float ШАГ = 1.25f;       // м/с — по лестнице хрущёвки не разбежишься
    private const float БЕГОМ = 2.6f;
    private const float НА_ЛЕСТНИЦЕ = 0.6f; // доля скорости на ступенях
    private const float КРУТО = 0.35f;     // подъём к шагу по горизонтали — это уже лестница

    public static Сосед3D Собрать(string id, string имя, Color пальто, Color лицо)
    {
        var с = new Сосед3D { id = id, Name = $"сосед_{id}", CollisionLayer = 0, CollisionMask = 0 };
        // корпус — то, что качается на ходу и клонится от ран
        var корпус = new Node3D { Name = "корпус" };
        с.AddChild(корпус);
        // правая рука: тот же узел, что у героя у камеры; предмет в ней
        // повёрнут так же, как держала его капсула
        var рука = new Transform3D(Basis.FromEuler(new Vector3(-130, 0, 0) * (Mathf.Pi / 180f)),
                                   new Vector3(0.32f, 0.92f, -0.12f));
        с.руки = new Руки3D { Name = "руки" };
        if (Люди.Собрать(Люди.Цвета_соседа(id, пальто, лицо)) is { } модель)
        {
            корпус.AddChild(модель.корень);
            // в ладонь: чуть ниже запястья, в осях фигуры; дальше — за костью
            var кисть = Люди.Кисть_в_покое(модель);
            рука.Origin = кисть.Origin + new Vector3(0, -0.06f, 0);
            модель.кисть.AddChild(с.руки);
            с.руки.Transform = кисть.AffineInverse() * рука;
            с.аниматор = new Аниматор
            {
                Name = "аниматор", Рука = с.руки, Тело = корпус,
                Проигрыватель = модель.проигрыватель, Шаг_клипа = Люди.Шаг,
            };
        }
        else
        {
            корпус.AddChild(new MeshInstance3D
            {
                Mesh = new CapsuleMesh { Height = 1.55f, Radius = 0.26f },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = пальто, Roughness = 0.95f },
                Position = new Vector3(0, 0.78f, 0),
            });
            корпус.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Height = 0.24f, Radius = 0.12f },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = лицо, Roughness = 0.9f },
                Position = new Vector3(0, 1.66f, 0),
            });
            корпус.AddChild(с.руки);
            с.руки.Transform = рука;
            с.аниматор = new Аниматор { Name = "аниматор", Рука = с.руки, Тело = корпус };
        }
        с.AddChild(с.аниматор);
        с._шаги = new AudioStreamPlayer3D
        {
            Name = "шаги",
            UnitSize = 1.6f,
            MaxDistance = 16f,
            Bus = Шины.ШАГИ,
            Position = new Vector3(0, 0.1f, 0),
        };
        с.AddChild(с._шаги);
        // выдох у лица (ночь 30.11, блок 42): то же облачко, что у героя, крупнее —
        // соседа видят с нескольких шагов, а не из-под носа; лицо фигуры — к −Z
        с._пар = Герой.Пар_изо_рта();
        с._пар.Position = new Vector3(0, 1.58f, -0.17f);
        с._пар.ScaleAmountMin = 1.0f;
        с._пар.ScaleAmountMax = 1.3f;
        с.AddChild(с._пар);
        // рот — за костью головы: нагнулся к урне — и выдох там, где лицо
        if (с.аниматор.Проигрыватель is not null
            && с.FindChildren("*", "Skeleton3D", true, false).FirstOrDefault() is Skeleton3D скелет
            && скелет.FindBone(ГОЛОВА) >= 0)
        {
            с._голова = new BoneAttachment3D { Name = "голова", BoneName = ГОЛОВА };
            скелет.AddChild(с._голова);
        }
        с._форма = new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Height = 1.75f, Radius = 0.28f },
            Position = new Vector3(0, 0.88f, 0),
        };
        с.AddChild(с._форма);
        с.AddChild(new Label3D
        {
            Text = имя,
            FontSize = 96,
            // подпись ростом с ладонь: площадка тесная, и с полуметра
            // имя в четверть метра закрывало собой человека
            PixelSize = 0.0013f,
            Modulate = new Color("#e6dfcd"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Position = new Vector3(0, 1.90f, 0),
            DoubleSided = true,
            Shaded = false,
        });
        return с;
    }

    /// <summary>Что в руках и что делает, когда стоит на месте.</summary>
    public void Держать(Руки руки, Движение на_месте)
    {
        this.руки.Держать(руки);
        _на_месте = на_месте;
        if (!идёт)
            аниматор.Играть(на_месте);
    }

    /// <summary>
    /// Встать на месте: лицом туда-то, с именем двери (смотреть на человека
    /// у двери — то же, что смотреть на дверь), твёрдым — если герой
    /// не стоит здесь же.
    /// </summary>
    public void Встать(Vector3 где, float лицом, string зовут, bool твёрдый)
    {
        _путь = System.Array.Empty<Vector3>();
        _точка = 0;
        цель = где;
        Position = где;
        RotationDegrees = new Vector3(0, лицом, 0);
        _лицом = Mathf.DegToRad(лицом);
        Name = зовут;
        CollisionLayer = твёрдый ? Мир.СЛОЙ_ЛЮДЕЙ : 0;
        аниматор.Играть(_на_месте);
    }

    /// <summary>
    /// Пойти по пути; дошёл — <paramref name="дошёл"/>. Пока идёт, сквозь
    /// него проходят, и луч прицела его не видит: остановиться, чтобы
    /// поговорить, — это прийти туда, где он встанет.
    /// </summary>
    public void Идти(Vector3[] путь, bool бегом, System.Action? дошёл)
    {
        _путь = путь;
        _точка = 1;
        _бегом = бегом;
        _дошёл = дошёл;
        цель = путь[^1];
        CollisionLayer = 0;
        Name = $"сосед_{id}_идёт";
        аниматор.Играть(new Движение(бегом ? Анимация.Run : Анимация.Walk));
    }

    /// <summary>Стоящий поворачивается к подошедшему герою и обратно — плавно,
    /// за пару десятых секунды: люди замечают, кто к ним подошёл.</summary>
    public override void _Process(double delta)
    {
        // выдох: раз в три с лишним секунды, на бегу — чаще
        _до_вдоха -= delta;
        if (Пар && _до_вдоха <= 0 && _пар is not null)
        {
            if (_голова is not null && IsInstanceValid(_голова))
                _пар.GlobalPosition = _голова.GlobalPosition - GlobalBasis.Z * 0.13f + Vector3.Down * 0.06f;
            _пар.Restart();
            _до_вдоха = (идёт && _бегом ? 1.6 : 3.0) + GD.Randf() * 1.2;
        }
        if (идёт)
            return;
        _до_оглядки -= delta;
        if (_до_оглядки <= 0)
        {
            // чаще — снова лицом к делу, реже — глянуть в сторону
            _оглядка = GD.Randf() < 0.55f ? 0f : (GD.Randf() < 0.5f ? -1f : 1f) * (float)GD.RandRange(0.3, 0.6);
            _до_оглядки = _оглядка == 0f ? GD.RandRange(4.0, 10.0) : GD.RandRange(1.2, 2.5);
        }
        float куда = _лицом + _оглядка;
        if (Смотреть_на is Vector3 т)
        {
            var к = т - GlobalPosition;
            if (к.X * к.X + к.Z * к.Z > 0.01f)
                куда = Mathf.Atan2(-к.X, -к.Z);
        }
        Rotation = new Vector3(0, Mathf.LerpAngle(Rotation.Y, куда, 1f - Mathf.Exp(-6f * (float)delta)), 0);
    }

    /// <summary>Прошёл <paramref name="метров"/> — пора ли шагнуть: на полу дома —
    /// глухой шаг, во дворе — снег; бегом громче.</summary>
    private void Шаги_кадр(float метров)
    {
        if (_шаги is null)
            return;
        _до_шага -= метров;
        if (_до_шага > 0)
            return;
        _до_шага = ДЛИНА_ШАГА;
        _нога = 1 - _нога;
        bool снег = !Мир.В_секции(GlobalPosition);
        if (снег && Мир.Во_дворе(GlobalPosition))
        {
            Мир.Наступили?.Invoke(GlobalPosition, GlobalRotation.Y, _нога);   // след на снегу
            _снег_на_подошвах = Мир.МОКРЫХ_ШАГОВ;
        }
        else if (!снег && _снег_на_подошвах > 0)
        {
            _снег_на_подошвах--;
            Мир.Наследили?.Invoke(GlobalPosition, GlobalRotation.Y, _нога);   // мокрый шаг с улицы (блок 45)
        }
        var запись = Звуки.Взять(снег ? (_нога == 0 ? "шаги_снег_1" : "шаги_снег_2") : "шаги_пол");
        if (запись is null)
            return;
        _шаги.Stream = запись;
        _шаги.VolumeDb = (_бегом ? -6f : -11f) + (float)GD.RandRange(-1.5, 1.5);
        _шаги.PitchScale = 1f + (float)GD.RandRange(-0.03, 0.03);
        _шаги.Play(снег ? (_нога == 0 ? 0.40f : 0.20f) : 0.44f);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!идёт)
            return;
        // ступени: вверх — свой шаг, и вверх и вниз — медленнее
        var впереди = _путь[_точка] - Position;
        float по_земле = new Vector2(впереди.X, впереди.Z).Length();
        bool лестница = Mathf.Abs(впереди.Y) > КРУТО * Mathf.Max(по_земле, 0.05f);
        float скорость = (_бегом ? БЕГОМ : ШАГ) * (лестница ? НА_ЛЕСТНИЦЕ : 1f);
        аниматор.Играть(new Движение(_бегом ? Анимация.Run : Анимация.Walk,
                                      лестница && впереди.Y > 0 ? Анимации.ЛЕСТНИЦА : null));
        аниматор.Скорость(скорость);
        float шаг = скорость * (float)delta;
        Шаги_кадр(шаг);
        while (шаг > 0 && _точка < _путь.Length)
        {
            var к = _путь[_точка] - Position;
            float до = к.Length();
            if (до <= шаг)
            {
                Position = _путь[_точка];
                шаг -= до;
                _точка++;
                continue;
            }
            Position += к / до * шаг;
            // лицом по ходу — только по горизонтали
            var курс = new Vector3(к.X, 0, к.Z);
            if (курс.LengthSquared() > 1e-4f)
                Rotation = new Vector3(0, Mathf.Atan2(-курс.X, -курс.Z), 0);
            шаг = 0;
        }
        if (!идёт)
        {
            var дело = _дошёл;
            _дошёл = null;
            аниматор.Играть(_на_месте);
            дело?.Invoke();
        }
    }
}
