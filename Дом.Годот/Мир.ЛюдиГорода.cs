// Люди в чужих домах (план вылазок, Э6): кого герой застал в квартире на
// Садовой. Кто это и чем кончится — `Дом.Ядро.ВстречаВГороде`; здесь — фигуры
// в комнате, фонарик и свет в окне, который видно со двора.
//
// Фигуры — дети нутра квартиры: видны, пока оно видно. Свет в окне — снаружи
// дома, под корнем квартала: его видно со двора до того, как вошёл.

using Godot;
using Дом.Ядро;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private readonly List<Node3D> _встречные = new();
    private OmniLight3D? _фонарик_чужой;
    private StandardMaterial3D? _окно_чужих;
    private float _фонарик_час;

    /// <summary>Где они стоят — для звука, взгляда и пробы.</summary>
    public Vector3? Встречные_где => _встречные.OfType<Сосед3D>().FirstOrDefault() is { } ф && IsInstanceValid(ф) ? ф.GlobalPosition : null;

    public IEnumerable<Сосед3D> Встречные_фигуры => _встречные.OfType<Сосед3D>().Where(ф => IsInstanceValid(ф));

    /// <summary>У дверей подъезда этого дома, спиной к ним, — куда выходят.</summary>
    public Vector3 У_подъезда_города(int дом)
        => _дома_города.TryGetValue(дом, out var где) ? где * new Vector3(0, 0.1f, 1.6f + (дом == 1 ? Г_КРЫЛО : 0)) : Вход_города;

    /// <summary>Поставить тех, кто в квартире: в комнату с вещами, спиной ко входу.</summary>
    public void Встречных_поставить(Застал в, Планировка п, КвартираГорода кв, Func<NPC, Руки> в_руках)
    {
        Встречных_убрать();
        if (!_дома_города.TryGetValue(в.дом, out var дом) || !_нутро_города.TryGetValue((в.дом, в.номер), out var нутро))
            return;
        var окна = ПланКвартиры.Окна(п);
        // комната с окном в сторону двора — свет увидят заранее
        var о = окна.Where(о => !о.зад).Concat(окна).First();
        var к = п.комнаты.First(к => к.id == о.комната);
        float y = (кв.этаж - 1) * Г_ЭТАЖ;
        Vector3 Г(float x, float ур, float z) => дом * new Vector3(кв.сторона * (Г_ОСЬ + x), y + ур, -z);
        float cx = (float)(к.x0 + к.x1) / 2, cz = (float)(к.z0 + к.z1) / 2;
        for (int i = 0; i < в.кто.Count; i++)
        {
            var кто = в.кто[i];
            var ф = Сосед3D.Собрать(кто.id, "", в.чужие ? Пальто_чужого(кто.id) : Пальто(кто.id), new Color("#8a7060"));
            AddChild(ф);                                             // места — в координатах мира, а у двора свой ноль
            if (в.чужие)
                ф.Облик(кто.sex, кто.age);                           // жильцов знает список, а этого — никто
            var руки = в_руках(кто);
            ф.Держать(в.чужие && руки.пусты ? ПАКЕТ : руки, new Движение(Анимация.Loot));
            var где = Г(cx + (i == 0 ? -0.35f : 0.45f), 0, cz + (i == 0 ? 0.2f : -0.35f));
            var от = где - Г(0, 0, 1.0f);                       // от двери: стоят к ней спиной
            ф.Встать(где, Mathf.RadToDeg(Mathf.Atan2(-от.X, -от.Z)), $"чужой_{кто.id}", твёрдый: true);
            _встречные.Add(ф);
        }
        _фонарик_чужой = new OmniLight3D { LightColor = new Color("#ffe2a8"), LightEnergy = 1.1f, OmniRange = 3.6f, Name = "фонарик_чужой" };
        нутро.AddChild(_фонарик_чужой);
        _фонарик_чужой.GlobalPosition = Г(cx, 1.4f, cz);
        _встречные.Add(_фонарик_чужой);
        // со двора: в окне ходит свет
        _окно_чужих = new StandardMaterial3D { AlbedoColor = new Color("#3a3020"), EmissionEnabled = true, Emission = new Color("#d8a860") };
        var пятно = new MeshInstance3D
        {
            Name = "свет_в_окне_чужих", MaterialOverride = _окно_чужих,
            Mesh = new BoxMesh { Size = new Vector3(ПланКвартиры.ОКНО * 0.96f, ПланКвартиры.ОКНО_ВЫСОТА * 0.96f, 0.01f) },
        };
        _город!.AddChild(пятно);
        пятно.GlobalTransform = new Transform3D(дом.Basis, Г(о.x, ПланКвартиры.ОКНО_НИЗ + ПланКвартиры.ОКНО_ВЫСОТА / 2,
            о.зад ? (float)ДанныеГорода.ШИРИНА + 0.02f : -0.02f));
        _встречные.Add(пятно);
        _фонарик_час = 0;
    }

    /// <summary>Что у чужого в руке, если не оружие: сам выживает — носит, что нашёл.</summary>
    private static readonly Руки ПАКЕТ = new("пакет", "Bag", false);

    /// <summary>Одежда чужих — не та, что у жильцов: выгоревшее, рабочее, с чужого плеча. По ней
    /// издали видно, что он не из подъезда.</summary>
    private static readonly Color[] ПАЛЬТО_ЧУЖИХ =
    {
        new("#7d7a68"), new("#8a5a2c"), new("#3a5f63"), new("#6f2f2a"), new("#8d8f94"), new("#4d5a2c"), new("#2c2f3d"), new("#85683f"),
    };

    private static Color Пальто_чужого(string id) => ПАЛЬТО_ЧУЖИХ[(int)(Причёска.Отпечаток("пальто", id) % (uint)ПАЛЬТО_ЧУЖИХ.Length)];

    /// <summary>Разошлись — в квартире никого.</summary>
    public void Встречных_убрать()
    {
        foreach (var у in _встречные)
            if (IsInstanceValid(у))
                у.QueueFree();
        _встречные.Clear();
        _фонарик_чужой = null;
        _окно_чужих = null;
    }

    /// <summary>Фонарик ходит по комнате — и в окне то светлее, то темнее.</summary>
    public void Встречные_кадр(float dt)
    {
        if (_фонарик_чужой is not { } л || !IsInstanceValid(л))
            return;
        _фонарик_час += dt;
        float с = 0.55f + 0.3f * Mathf.Sin(_фонарик_час * 0.9f) + 0.15f * Mathf.Sin(_фонарик_час * 2.7f);
        л.LightEnergy = 0.5f + 1.1f * с;
        if (_окно_чужих is { } м)
            м.EmissionEnergyMultiplier = 0.25f + 1.1f * с;
    }

    /// <summary>
    /// Вышел на шаги героя: встаёт там, где героя видно, на свободном полу той же
    /// квартиры, в полутора-трёх метрах — и не на глазах, а сбоку или за спиной.
    /// Некуда — null.
    /// </summary>
    public Сосед3D? Встречный_вышел(Vector3 глаза, Vector3 взгляд, Vector3 герой, Func<Vector3, bool> тут)
    {
        if (Встречные_фигуры.FirstOrDefault() is not { } ф)
            return null;
        var мир = GetWorld3D().DirectSpaceState;
        var тело = new CapsuleShape3D { Radius = 0.27f, Height = 1.6f };
        var место = Enumerable.Range(0, 24 * 4)
            .Select(i => герой + new Vector3(0, 0, -(1.5f + 0.5f * (i / 24))).Rotated(Vector3.Up, Mathf.Tau * (i % 24) / 24))
            .Where(p => тут(p)
                        && new Vector3(взгляд.X, 0, взгляд.Z).AngleTo(p - герой) > 1.0f
                        && Лицо_видно(глаза, p + Vector3.Up * 1.6f)
                        && мир.IntersectShape(new PhysicsShapeQueryParameters3D
                        {
                            Shape = тело, Transform = new Transform3D(Basis.Identity, p + Vector3.Up * 1.0f), CollisionMask = 1u | Хранилище.СЛОЙ_МЕБЕЛИ | СЛОЙ_ДВЕРЕЙ,
                        }, 1).Count == 0)
            .Select(p => (Vector3?)p).MinBy(p => p!.Value.DistanceTo(ф.GlobalPosition));
        if (место is not { } где)
            return null;
        var к = герой - где;
        ф.Встать(где, Mathf.RadToDeg(Mathf.Atan2(-к.X, -к.Z)), $"чужой_{ф.id}", твёрдый: true);
        return ф;
    }

    /// <summary>В этой ли квартире герой: за её порогом и на её этаже.</summary>
    public bool В_квартире_города(int дом, КвартираГорода кв, Vector3 герой)
    {
        if (!_дома_города.TryGetValue(дом, out var где))
            return false;
        var с = где.AffineInverse() * герой;
        float y = (кв.этаж - 1) * Г_ЭТАЖ, x = с.X * кв.сторона - Г_ОСЬ;
        return с.Y > y - 0.6f && с.Y < y + 1.6f && x > 0.5f && x < ДанныеГорода.ГЛУБИНА && с.Z < 0.1f && с.Z > -ДанныеГорода.ШИРИНА - 0.1f;
    }
}
