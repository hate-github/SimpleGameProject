// Подъезд обжит (план ночи 30.11.2026, блок 2). Был пуст: стены, лестница,
// двери. Хрущёвка — это ещё почтовые ящики у входа, щиток на каждом этаже,
// батарея под окном площадки и лампочка на голом проводе.
//
// Ящики и щиток сделаны в Blender кодом (`конвейер/подъезд_модели.py`),
// батарея — автора; ставятся по гнёздам `локация.tscn` (группа `шахта`):
// `почта`, `щиток<i>`, `батарея_подъезда<i>` — двигаются мышью. Лампочка —
// при каждой лампе подъезда, светится, пока в доме есть свет.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly List<StandardMaterial3D> _нити = new();

    /// <summary>Ящики, щитки, батареи подъезда — по гнёздам.</summary>
    private void Подъезд_обжить()
    {
        foreach (var (имя, где) in Гнёзда("почта"))
        {
            Мебель_в_мир("mailboxes", null, где.Origin, Mathf.RadToDeg(где.Basis.GetEuler().Y));
            Почта_завести(_последняя_мебель);
        }
        foreach (var (_, где) in Гнёзда("щиток"))
            Мебель_в_мир("panel", null, где.Origin, Mathf.RadToDeg(где.Basis.GetEuler().Y));
        foreach (var (_, где) in Гнёзда("батарея_подъезда"))
        {
            Мебель_в_мир("radiator", "5 section", где.Origin, Mathf.RadToDeg(где.Basis.GetEuler().Y));
            // стояк — от щитка подальше, с другой стороны окна (`Мир.Трубы.cs`)
            const float ОТ_СТЕНЫ = 0.15f, ОТ_ПОЛА = 0.12f, ОКНО_ЛЕСТНИЦЫ = 1.3f;
            var оси = где.Translated(-где.Basis.Z.Normalized() * ОТ_СТЕНЫ + Vector3.Down * ОТ_ПОЛА);
            Трубы_батареи(оси, ОКНО_ЛЕСТНИЦЫ / 2 + Дом.Экран.Стояк.ОТ_ПРОЁМА, ОТ_ПОЛА, ОТ_СТЕНЫ, ПОТОЛОК);
        }
    }

    // Газеты в ящиках (ночь 02.12.2026, блок 17). До метели почту носят:
    // из щелей трёх ящиков торчат газеты; в метель — пусто. Ящики — модель
    // `подъезд_модели.py` (8 дверок 2 × 4), щели — по её размерам: дверка
    // 0.175 шириной с шагом 0.195, ряды через 0.29, щель на 0.19 от низа дверки.
    private readonly List<MeshInstance3D> _газеты = new();

    /// <summary>Ящики под прицелом — подсказку ставит узел.</summary>
    public Предмет? Почта { get; private set; }

    private void Почта_завести(Node3D? ящики)
    {
        if (ящики is null || !IsInstanceValid(ящики))
            return;
        var бумага = Материал(new Color("#d8d2bf"), 0.95f);
        foreach (int i in new[] { 1, 4, 6 })
        {
            int к = i % 4, ряд = i / 4;
            float x = -0.4f + 0.02f + к * 0.195f + 0.0875f;
            float y = 0.03f + ряд * 0.29f + 0.198f;
            var г = new MeshInstance3D
            {
                Name = "газета",
                Mesh = new BoxMesh { Size = new Vector3(0.1f, 0.012f, 0.07f) },
                Position = new Vector3(x, y, 0.106f + 0.02f),
                RotationDegrees = new Vector3(-12, 0, 0),
                MaterialOverride = бумага,
            };
            ящики.AddChild(г);
            _газеты.Add(г);
        }
        Почта = Предмет.Вокруг(ящики, new Aabb(new Vector3(-0.4f, 0, -0.1f), new Vector3(0.8f, 0.6f, 0.22f)), 0.1f, "почта");
    }

    /// <summary>Есть ли газеты: до метели — да, в метель почту не носят.</summary>
    public void Газеты(bool есть)
    {
        foreach (var г in _газеты.Where(IsInstanceValid))
            г.Visible = есть;
    }

    // Намело у входа (ночь 02.12.2026, блок 35): в метель дверь подъезда
    // открывают — и с каждым разом заносит. Внутри у порога сугробик, с каждым
    // днём выше (`Фон.Намело`); только вид — ходить не мешает.
    private Node3D? _намело;

    public void Намело(double высота)
    {
        if (_намело is null || !IsInstanceValid(_намело))
        {
            _намело = new Node3D { Name = "намело", Position = new Vector3(0.1f, 0, ЗАД + 0.22f) };
            AddChild(_намело);
            var снег = new StandardMaterial3D { AlbedoColor = new Color("#c9d1d9"), Roughness = 1f };
            // два бугра: у самой двери — выше, сбоку — ниже и шире, неровно
            foreach (var (где, размер) in new[] { (new Vector3(0.1f, 0, 0), new Vector3(0.95f, 1f, 0.55f)),
                                                  (new Vector3(-0.38f, 0, 0.12f), new Vector3(0.6f, 0.6f, 0.45f)) })
                _намело.AddChild(new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = 0.5f, Height = 1.0f, RadialSegments = 10, Rings = 5 },
                    MaterialOverride = снег,
                    Position = где,
                    Scale = размер,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
        }
        _намело.Visible = высота > 0.005;
        _намело.Scale = new Vector3(1f, (float)высота * 2f, 1f);
    }

    /// <summary>Лампочка на проводе: патрон, колба и шнур до потолка.</summary>
    private void Лампочка(Vector3 где, bool подвал)
    {
        var чёрное = new StandardMaterial3D { AlbedoColor = new Color("#151515"), Roughness = 0.7f };
        var колба = new StandardMaterial3D
        {
            AlbedoColor = new Color("#fff2d8"),
            EmissionEnabled = true,
            Emission = new Color("#ffd9a0"),
            EmissionEnergyMultiplier = 2.5f,
        };
        if (!подвал)
            _нити.Add(колба);           // в подвале свет свой, от сети не гаснет
        // всё висит на шарнире у потолка — сквозняк чуть качает (ночь 30.11)
        var шарнир = new Node3D { Name = "лампочка_на_проводе", Position = где + new Vector3(0, 0.5f, 0) };
        AddChild(шарнир);
        шарнир.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.045f, Height = 0.1f, RadialSegments = 10, Rings = 6 },
            MaterialOverride = колба,
            Position = new Vector3(0, -0.5f, 0),
        });
        шарнир.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.022f, BottomRadius = 0.025f, Height = 0.06f, RadialSegments = 8 },
            MaterialOverride = чёрное,
            Position = new Vector3(0, -0.43f, 0),
        });
        шарнир.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.004f, BottomRadius = 0.004f, Height = 0.4f, RadialSegments = 4 },
            MaterialOverride = чёрное,
            Position = new Vector3(0, -0.2f, 0),
        });
        _провода.Add(шарнир);
    }

    private readonly List<Node3D> _провода = new();
    private double _сквозняк;

    /// <summary>Сквозняк чуть качает лампочки на проводе — каждую в свою сторону.</summary>
    private void Провода_кадр(double delta)
    {
        _сквозняк += delta;
        for (int i = 0; i < _провода.Count; i++)
        {
            var ш = _провода[i];
            if (!IsInstanceValid(ш))
                continue;
            double t = _сквозняк * 0.9 + i * 1.37;
            ш.Rotation = new Vector3((float)(Math.Sin(t) * 0.035), 0, (float)(Math.Sin(t * 0.7 + 0.5) * 0.03));
        }
    }

    /// <summary>Колбы горят вместе с лампами подъезда.</summary>
    private void Нити(double сколько)
    {
        Фонари_ток(сколько);
        for (int i = 0; i < _нити.Count; i++)
            _нити[i].EmissionEnergyMultiplier = сколько >= 0.2 && !_перегорели.Contains(i) ? (float)(0.6 + 2.4 * сколько) : 0f;
    }
}
