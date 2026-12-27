// Укреплённая дверь видна (план ночи 30.11.2026, блок 17; ГДД 15: уровень 2 —
// «укреплённая дверь», уровень 3 — «стальные листы на дверь»). Дом давно
// считает, сколько раз жилец укреплял дверь (`shelter["дверь"]`) и прибил ли
// на неё стальные листы (`shelter["листы"]`), а подъезд показывал все двери
// одинаковыми. Теперь с площадки видно: укреплённая — две доски, набитые
// поперёк; с листами — железо на саморезах (доски под ним не видны), у героя ещё и обварено.
// Что видно — решает экран (`ДверьСнаружи.укреплена`), здесь только доски
// и лист. Сторона площадки у створки — по `в_дом` (туда же смотрит табличка).

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly Dictionary<int, (Node3D доски, Node3D лист)> _укрепления = new();
    private StandardMaterial3D? _доски_двери, _железо_двери;

    /// <summary>Доски на укреплённой створке, лист — на обитой железом.</summary>
    private void Укрепление(ДверьКвартиры д, int уровень, bool листы)
    {
        if (!GodotObject.IsInstanceValid(д.узел))
            return;
        if (!_укрепления.TryGetValue(д.квартира, out var у) || !GodotObject.IsInstanceValid(у.доски))
        {
            _доски_двери ??= Материал(new Color("#6e5638"), 0.9f);
            _железо_двери ??= Железо_листом(false);
            // лицо створки со стороны площадки: полтолщины у двери своя
            // (доска — 0.07, своя дверь автора — 0.047), наружу — по в_дом
            float лицо = д.в_дом * д.лицо;
            var доски = new Node3D { Name = "доски", Visible = false };
            // к полотну, а не к косяку, и ниже глазка: он на 0.47 (25.12, автор: «глазок не перекрывать»)
            foreach (float высота in new[] { 0.33f, -0.4f })
                доски.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.025f, 0.13f, 0.84f) },
                    MaterialOverride = _доски_двери,
                    Position = new Vector3(лицо + д.в_дом * 0.0125f, высота, 0),
                    RotationDegrees = new Vector3(высота > 0 ? 4 : -3, 0, 0),
                });
            var лист = new Node3D { Name = "лист", Visible = false };
            Обшить(лист, лицо, д.в_дом, 0.008f, К_ручке(д));
            if (д.квартира == _своя)                // свою обшивали изнутри — там железо и видно; тоньше: трещины налёта поверх
                Обшить(лист, -лицо, -д.в_дом, 0.003f, К_ручке(д));
            // лист закрыл табличку — номер по нему белилами
            Табличка(лист, д.квартира, д.в_дом, д.лицо + 0.008f, Дом.Экран.НомерДвери.КРАСКА);
            д.узел.AddChild(доски);
            д.узел.AddChild(лист);
            у = (доски, лист);
            _укрепления[д.квартира] = у;
        }
        у.доски.Visible = уровень >= 1 && !листы;
        у.лист.Visible = листы;
        if (д.квартира == _своя && _щепа is not null)
            _щепа.AlbedoColor = листы ? РВАНОЕ_ЖЕЛЕЗО : ЩЕПА;       // ломятся — рвётся железо, а не доска
    }

    /// <summary>В какую сторону по Z от середины створки ручка: против петли.</summary>
    private float К_ручке(ДверьКвартиры д) => д.квартира == _своя ? -_своя_знак : -Сторона_петли(д);

    /// <summary>Обшивка створки с одной стороны — как в сценке (`Дом.Экран.ЛистЖелеза.НА_ДВЕРИ`, автор 27.12): нижний
    /// лист, такой же верхний с прорезью под глазок и малый между ними, до ручки: ручка открыта.</summary>
    private void Обшить(Node3D куда, float лицо, float наружу, float толщина, float к_ручке)
    {
        const float НИЗ = -0.995f, ВЕРХ = 0.955f, Z = 0.43f, ЩЕЛЬ = 0.003f, ДО_РУЧКИ = 0.23f, ОТ_КРАЯ = 0.03f;
        void Лист(float низ, float верх, float z0, float z1, bool по_одному = false)
        {
            куда.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(толщина, верх - низ, Mathf.Abs(z1 - z0)) },
                MaterialOverride = _железо_двери,
                Position = new Vector3(лицо + наружу * толщина / 2, (низ + верх) / 2, (z0 + z1) / 2),
            });
            float внутрь = Mathf.Sign(z1 - z0) * ОТ_КРАЯ;
            foreach (float zz in new[] { z0 + внутрь, z1 - внутрь })
                foreach (float yy in по_одному ? new[] { (низ + верх) / 2 } : new[] { низ + ОТ_КРАЯ, верх - ОТ_КРАЯ })
                    куда.AddChild(new MeshInstance3D
                    {
                        Mesh = _шляпка ??= new SphereMesh { Radius = 0.011f, Height = 0.022f, RadialSegments = 10, Rings = 5 },
                        MaterialOverride = _сталь ??= new StandardMaterial3D { AlbedoColor = new Color("#a3a6a8"), Roughness = 0.4f, Metallic = 0.6f },
                        Position = new Vector3(лицо + наружу * толщина, yy, zz),
                        Scale = new Vector3(0.55f, 1f, 1f),
                    });
        }
        Лист(НИЗ, РУЧКА_НИЗ, -Z, Z);
        Лист(РУЧКА_ВЕРХ, ВЕРХ, -Z, Z);
        Лист(РУЧКА_НИЗ + ЩЕЛЬ, РУЧКА_ВЕРХ - ЩЕЛЬ, -к_ручке * Z, к_ручке * ДО_РУЧКИ, по_одному: true);
        // глазок: прорезь в верхнем листе
        куда.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.034f, BottomRadius = 0.034f, Height = 0.002f, RadialSegments = 16, Rings = 0 },
            MaterialOverride = _прорезь ??= new StandardMaterial3D { AlbedoColor = new Color("#0d0f12"), Roughness = 0.15f },
            Position = new Vector3(лицо + наружу * (толщина + 0.0005f), ГЛАЗОК_ВЫСОТА, 0),
            RotationDegrees = new Vector3(0, 0, 90),
        });
        куда.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.032f, OuterRadius = 0.040f, Rings = 18, RingSegments = 6 },
            MaterialOverride = _сталь,
            Position = new Vector3(лицо + наружу * толщина, ГЛАЗОК_ВЫСОТА, 0),
            RotationDegrees = new Vector3(0, 0, 90),
        });
    }

    /// <summary>Просвет у ручки между большими листами (накладки ручек соседей — от −0.16 до +0.06) и высота глазка.</summary>
    private const float РУЧКА_НИЗ = -0.175f, РУЧКА_ВЕРХ = 0.075f, ГЛАЗОК_ВЫСОТА = 0.47f;
    private static readonly Color ЩЕПА = new("#d9b27c"), РВАНОЕ_ЖЕЛЕЗО = new("#aeb3b8");
    private StandardMaterial3D? _прорезь, _щепа;

    /// <summary>Створка со сломанными досками: своим узлом, потому что `доски` значат «дверь забита» —
    /// через такую говорят, не открывая, а сломанная доска двери не держит.</summary>
    private readonly Dictionary<int, Node3D> _надломлены = new();

    /// <summary>Доски, которые переломили — молотком или ломясь в дверь (F2 26.12, № 11): вместо целой
    /// висят две половины на своих гвоздях. Сперва верхняя — её видно с роста, — потом обе.</summary>
    private void Надломлено(ДверьКвартиры д, int сколько, bool листы)
    {
        if (!_укрепления.TryGetValue(д.квартира, out var у) || !GodotObject.IsInstanceValid(у.доски))
            return;
        bool есть = _надломлены.TryGetValue(д.квартира, out var узел) && GodotObject.IsInstanceValid(узел);
        for (int i = 0; i < 2; i++)
            у.доски.GetChild<Node3D>(i).Visible = i >= сколько;
        if (!есть && (сколько == 0 || листы))
            return;
        if (!есть)
        {
            узел = new Node3D { Name = "доски_сломаны" };
            for (int i = 0; i < 2; i++)
            {
                var целая = у.доски.GetChild<MeshInstance3D>(i);
                узел.AddChild(new MeshInstance3D { Mesh = целая.Mesh, MaterialOverride = целая.MaterialOverride, Transform = целая.Transform });
                узел.AddChild(Половины(целая.Position, д.в_дом, i));
            }
            д.узел.AddChild(узел);
            _надломлены[д.квартира] = узел;
        }
        узел!.Visible = сколько > 0 && !листы;
        for (int i = 0; i < 2; i++)
        {
            bool сломана = i < сколько;
            узел.GetChild<Node3D>(2 * i).Visible = !сломана && !у.доски.Visible;   // целая — только если её нет среди досок
            узел.GetChild<Node3D>(2 * i + 1).Visible = сломана;
        }
    }

    /// <summary>Две половины доски (`PlankSnap*.glb`: длина 1 по X, излом у нуля), отвисшие вокруг гвоздей у краёв.</summary>
    private static Node3D Половины(Vector3 где, float в_дом, int i)
    {
        const float ДЛИНА = 0.84f;
        // X модели — вдоль двери, лицо — на площадку
        var узел = new Node3D
        {
            Transform = new Transform3D(new Basis(new Vector3(0, 0, -Mathf.Sign(в_дом)), Vector3.Up, new Vector3(Mathf.Sign(в_дом), 0, 0)), где),
        };
        string файл = "res://" + Дом.Экран.ВещиНаДоске.ДОСКИ_ПОПОЛАМ[i];
        if (!ResourceLoader.Exists(файл) || GD.Load<PackedScene>(файл)?.Instantiate() is not Node3D сцена)
            return узел;
        foreach (var (часть, бок) in new[] { ("Left", -1f), ("Right", 1f) })
        {
            if (сцена.FindChild(часть, true, false) is not MeshInstance3D образец)
                continue;
            // вокруг гвоздя у края: сломанный конец отвис, у второй половины — чуть меньше
            var гвоздь = new Vector3(бок * 0.4f * ДЛИНА, 0, 0);
            var петля = new Node3D { Position = гвоздь, RotationDegrees = new Vector3(0, 0, бок < 0 ? -9f - 3f * i : 6f + 4f * i) };
            петля.AddChild(new MeshInstance3D
            {
                Mesh = образец.Mesh,
                Position = -гвоздь - new Vector3(0, 0, 0.0125f),
                Scale = new Vector3(ДЛИНА, 0.13f / 0.12f, 1f),
            });
            узел.AddChild(петля);
        }
        сцена.QueueFree();
        return узел;
    }

    private SphereMesh? _шляпка;
    private StandardMaterial3D? _сталь, _шов;

    /// <summary>Лист железа картинкой (`конвейер/железо_кодом.py`): прокат с ржавчиной, метр на метр.
    /// <paramref name="в_мире"/> — у того, что не ходит на петлях.</summary>
    private static StandardMaterial3D Железо_листом(bool в_мире)
    {
        var м = Триплан("res://модели/сценки/IronSheet_iron_sheet.jpg", 0.95f, 0.55f);
        м.Uv1WorldTriplanar = в_мире;
        м.Metallic = 0.35f;
        return м;
    }

    /// <summary>Сварной шов: чешуя валиком от точки до точки (в осях родителя) — одной сеткой.</summary>
    private void Шов(Node3D куда, Vector3 от, Vector3 до, float r)
    {
        const float ШАГ = 0.016f;
        float длина = от.DistanceTo(до);
        int n = Mathf.Max(2, (int)(длина / ШАГ));
        var мм = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new SphereMesh { Radius = r, Height = 2 * r, RadialSegments = 6, Rings = 3 },
            InstanceCount = n,
        };
        for (int i = 0; i < n; i++)
            мм.SetInstanceTransform(i, new Transform3D(Basis.FromScale(Vector3.One * (1f + 0.18f * Mathf.Sin(i * 2.4f))), от.Lerp(до, i / (n - 1f))));
        куда.AddChild(new MultiMeshInstance3D
        {
            Multimesh = мм,
            MaterialOverride = _шов ??= new StandardMaterial3D { AlbedoColor = new Color("#5c606c"), Roughness = 0.45f, Metallic = 0.5f },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private readonly Dictionary<int, Node3D> _обварены = new();

    /// <summary>Обваренная дверь (25.12, `Укрепления.Обварена`): уголок по бокам и верху листа и шов вдоль него.</summary>
    private void Обварена(ДверьКвартиры д, bool да)
    {
        if (!GodotObject.IsInstanceValid(д.узел))
            return;
        if (!_обварены.TryGetValue(д.квартира, out var рама) || !GodotObject.IsInstanceValid(рама))
        {
            if (!да)
                return;                     // не строить, пока не обварили
            рама = new Node3D { Name = "уголок" };
            Обварить(рама, д.в_дом * (д.лицо + 0.008f), д.в_дом, К_ручке(д));
            if (д.квартира == _своя)
                Обварить(рама, -д.в_дом * (д.лицо + 0.003f), -д.в_дом, К_ручке(д));
            д.узел.AddChild(рама);
            _обварены[д.квартира] = рама;
        }
        рама.Visible = да;
    }

    /// <summary>Уголок со швом с одной стороны створки: у петли — сплошь, у ручки — до неё и после.</summary>
    private void Обварить(Node3D рама, float лицо, float наружу, float ручка)
    {
        const float Z = 0.43f, ВЕРХ = 0.955f, НИЗ = -0.99f;
        void Брус(Vector3 размер, Vector3 где) => рама.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = размер },
            MaterialOverride = Мат_железа(),
            Position = где,
        });
        void Бок(float с, float низ, float верх)
        {
            Брус(new Vector3(0.006f, верх - низ, 0.04f), new Vector3(лицо, (верх + низ) / 2, с * (Z + 0.008f)));
            Брус(new Vector3(0.028f, верх - низ, 0.006f), new Vector3(лицо + наружу * 0.012f, (верх + низ) / 2, с * (Z + 0.027f)));
            Шов(рама, new Vector3(лицо + наружу * 0.002f, низ, с * (Z - 0.013f)), new Vector3(лицо + наружу * 0.002f, верх, с * (Z - 0.013f)), 0.0085f);
        }
        Бок(-ручка, НИЗ, ВЕРХ);
        Бок(ручка, НИЗ, РУЧКА_НИЗ);
        Бок(ручка, РУЧКА_ВЕРХ, ВЕРХ);
        Брус(new Vector3(0.006f, 0.04f, 2 * Z + 0.05f), new Vector3(лицо, ВЕРХ + 0.008f, 0));
        Брус(new Vector3(0.028f, 0.006f, 2 * Z + 0.06f), new Vector3(лицо + наружу * 0.012f, ВЕРХ + 0.027f, 0));
        Шов(рама, new Vector3(лицо + наружу * 0.002f, ВЕРХ - 0.013f, -Z + 0.013f), new Vector3(лицо + наружу * 0.002f, ВЕРХ - 0.013f, Z - 0.013f), 0.0085f);
    }

    private readonly Dictionary<int, Node3D> _заколочены = new();

    /// <summary>Заколоченная снаружи дверь (блок 7а, `Карантин.Заколотить`):
    /// две доски крест-накрест поверх створки со стороны площадки — поверх
    /// поперечных досок укрепления и листа, на свою толщину дальше.</summary>
    private void Заколочена(ДверьКвартиры д, bool да)
    {
        if (!GodotObject.IsInstanceValid(д.узел))
            return;
        if (!_заколочены.TryGetValue(д.квартира, out var крест) || !GodotObject.IsInstanceValid(крест))
        {
            if (!да)
                return;                     // не строить, пока не заколотили
            _доски_двери ??= Материал(new Color("#6e5638"), 0.9f);
            float лицо = д.в_дом * д.лицо;
            крест = new Node3D { Name = "крест" };
            // створка 0.86 × 1.95: диагональ — 66° к полу, доска короче диагонали,
            // чтобы концы легли на косяк, а не повисли в воздухе
            foreach (float наклон in new[] { 64f, -64f })
                крест.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.025f, 0.12f, 2.0f) },
                    MaterialOverride = _доски_двери,
                    Position = new Vector3(лицо + д.в_дом * (наклон > 0 ? 0.04f : 0.066f), -0.02f, 0),
                    RotationDegrees = new Vector3(наклон, 0, 0),
                });
            д.узел.AddChild(крест);
            _заколочены[д.квартира] = крест;
        }
        крест.Visible = да;
    }
}
