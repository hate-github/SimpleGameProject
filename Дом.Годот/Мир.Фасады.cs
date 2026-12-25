// Фасады школы, больницы и соседнего подъезда (23.12.2026): что где стоит —
// правило `Дом.Экран.Фасады`, модели и картинки — `модели/здания/`
// (`конвейер/здания_кодом.py`, `конвейер/здания_картинки.py`).
//
// Окон на фасаде три десятка, у каждого рама, переплёт и стёкла: коробки одного
// материала сливаются в одну сетку (`Слить`), иначе это триста узлов на здание.
// Нет файла — здание стоит без этой вещи.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private const string ЗДАНИЯ_GLB = "res://модели/здания/";

    /// <summary>Много коробок одного материала — одной сеткой, без твёрдости.</summary>
    private void Слить(Material материал, List<(Vector3 размер, Vector3 где)> коробки)
    {
        if (коробки.Count == 0)
            return;
        var нить = new SurfaceTool();
        нить.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (размер, где) in коробки)
            нить.AppendFrom(new BoxMesh { Size = размер }, 0, new Transform3D(Basis.Identity, где));
        AddChild(new MeshInstance3D { Mesh = нить.Commit(), MaterialOverride = материал });
    }

    /// <summary>Поставить модель нулём файла в точку, лицом (+Z файла) по рыску.</summary>
    private Node3D? Вещь_здания(string файл, Vector3 где, float рыск, string папка = ЗДАНИЯ_GLB)
    {
        string путь = папка + файл + ".glb";
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь)?.Instantiate() is not Node3D сцена)
        {
            GD.PrintErr($"нет модели {путь}");
            return null;
        }
        var опора = new Node3D { Name = "здание_вещь_" + файл, Position = где, RotationDegrees = new Vector3(0, рыск, 0) };
        опора.AddChild(сцена);
        AddChild(опора);
        return опора;
    }

    /// <summary>
    /// Лицо здания: окна с переплётом, панно, крыльцо с буквами, балконы, копоть,
    /// вещи во дворе. <paramref name="Ф"/> — точка по осям фасада (x, y, от стены).
    /// </summary>
    private void Фасад_построить(Дом.Ядро.ДанныеСтроения д, Func<float, float, float, Vector3> Ф, float ш,
                                 StandardMaterial3D бетон, StandardMaterial3D рама, StandardMaterial3D тьма)
    {
        var ф = Фасады.У(д.id);

        // ---- окна ----
        var стекло = new StandardMaterial3D { AlbedoColor = new Color("#41525e"), Roughness = 0.2f, Metallic = 0.2f };
        var фанера = Материал(new Color(д.пепелище ? "#2c241c" : "#8a7350"), 0.9f);
        var рамы = new List<(Vector3, Vector3)>();
        var дыры = new List<(Vector3, Vector3)>();
        var стёкла = new List<(Vector3, Vector3)>();
        var листы = new List<(Vector3, Vector3)>();
        var пояса = new List<(Vector3, Vector3)>();
        const float ш0 = Фасады.ОКНО_Ш - 0.2f, в0 = Фасады.ОКНО_В - 0.2f;
        var окна = Фасады.Окна(д.id, ш, СТР_ЭТАЖЕЙ, д.пепелище);
        foreach (var о in окна)
        {
            float y = Фасады.ОКНО_Y + о.этаж * Фасады.ЭТАЖ;
            рамы.Add((new(Фасады.ОКНО_Ш, Фасады.ОКНО_В, 0.03f), Ф(о.x, y, 0.02f)));
            дыры.Add((new(ш0, в0, 0.03f), Ф(о.x, y, 0.035f)));
            пояса.Add((new(Фасады.ОКНО_Ш + 0.2f, 0.06f, 0.16f), Ф(о.x, y - Фасады.ОКНО_В / 2 - 0.03f, 0.08f)));   // отлив
            if (о.вид != ВидОкнаФасада.ВЫГОРЕЛО)
            {
                рамы.Add((new(0.06f, в0, 0.03f), Ф(о.x + 0.14f, y, 0.055f)));
                рамы.Add((new(ш0, 0.06f, 0.03f), Ф(о.x, y + 0.32f, 0.055f)));
            }
            switch (о.вид)
            {
                case ВидОкнаФасада.СТЕКЛО:
                    стёкла.Add((new(ш0, в0, 0.01f), Ф(о.x, y, 0.053f)));
                    break;
                case ВидОкнаФасада.РАЗБИТО:          // уцелела одна створка
                    стёкла.Add((о.этаж % 2 == 0 ? new(0.43f, 0.98f, 0.01f) : new(ш0, 0.36f, 0.01f),
                                о.этаж % 2 == 0 ? Ф(о.x + 0.385f, y - 0.2f, 0.053f) : Ф(о.x, y + 0.52f, 0.053f)));
                    break;
                case ВидОкнаФасада.ФАНЕРА:
                    листы.Add((new(ш0 + 0.12f, в0 * 0.62f, 0.02f), Ф(о.x - 0.02f, y - 0.2f, 0.08f)));
                    листы.Add((new(ш0 + 0.2f, 0.16f, 0.02f), Ф(о.x + 0.03f, y + 0.5f, 0.085f)));
                    break;
            }
        }
        for (int э = 1; э < СТР_ЭТАЖЕЙ; э++)       // пояса между этажами — где нет панно
        {
            float y = э * Фасады.ЭТАЖ + 0.1f, от = -ш - 0.2f;
            if (ф.панно is { } пп && y > пп.низ)
            {
                пояса.Add((new(пп.x - пп.ширина / 2 - от, 0.12f, 0.06f), Ф((пп.x - пп.ширина / 2 + от) / 2, y, 0.03f)));
                от = пп.x + пп.ширина / 2;
            }
            пояса.Add((new(ш + 0.2f - от, 0.12f, 0.06f), Ф((ш + 0.2f + от) / 2, y, 0.03f)));
        }

        // ---- панно в бетонной раме ----
        if (ф.панно is { } п && ResourceLoader.Exists(ЗДАНИЯ_GLB + п.картинка + ".jpg"))
        {
            float yс = п.низ + п.высота / 2;
            AddChild(new MeshInstance3D
            {
                Name = "панно_" + д.id,
                Mesh = new QuadMesh { Size = new Vector2(п.ширина, п.высота) },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoTexture = GD.Load<Texture2D>(ЗДАНИЯ_GLB + п.картинка + ".jpg"),
                    Roughness = 0.7f,
                },
                Position = Ф(п.x, yс, 0.04f),
            });
            foreach (float к in new[] { -1f, 1f })
            {
                пояса.Add((new(п.ширина + 0.24f, 0.12f, 0.1f), Ф(п.x, yс + к * (п.высота + 0.12f) / 2, 0.05f)));
                пояса.Add((new(0.12f, п.высота, 0.1f), Ф(п.x + к * (п.ширина + 0.12f) / 2, yс, 0.05f)));
            }
        }

        // ---- балконы: плита, крашеный лист на раме, лыжи и доски за ним ----
        var лист = Материал(new Color(д.пепелище ? "#3a4038" : "#6f8f86"), 0.85f);
        var ограды = new List<(Vector3, Vector3)>();
        foreach (var (x, этаж) in ф.балконы)
        {
            float y = этаж * Фасады.ЭТАЖ + 0.05f;
            const float бш = Фасады.БАЛКОН_Ш, бг = Фасады.БАЛКОН_Г;
            пояса.Add((new(бш, 0.14f, бг), Ф(x, y, бг / 2)));
            ограды.Add((new(бш - 0.08f, 0.72f, 0.03f), Ф(x, y + 0.6f, бг - 0.05f)));
            foreach (float к in new[] { -1f, 1f })
                ограды.Add((new(0.03f, 0.72f, бг - 0.1f), Ф(x + к * (бш / 2 - 0.05f), y + 0.6f, бг / 2)));
            рамы.Add((new(бш, 0.05f, 0.06f), Ф(x, y + 1.02f, бг - 0.05f)));
            foreach (float к in new[] { -1f, 0f, 1f })
                рамы.Add((new(0.04f, 0.98f, 0.04f), Ф(x + к * (бш / 2 - 0.05f), y + 0.55f, бг - 0.05f)));
            листы.Add((new(0.09f, 1.7f, 0.03f), Ф(x + бш / 2 - 0.35f, y + 0.92f, 0.3f)));
        }

        Слить(рама, рамы);
        Слить(тьма, дыры);
        Слить(стекло, стёкла);
        Слить(фанера, листы);
        Слить(бетон, пояса);
        Слить(лист, ограды);

        // ---- копоть языками над выгоревшими окнами ----
        if (д.пепелище && ResourceLoader.Exists(ЗДАНИЯ_GLB + "soot.png"))
        {
            var копоть = new StandardMaterial3D
            {
                AlbedoTexture = GD.Load<Texture2D>(ЗДАНИЯ_GLB + "soot.png"),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                Roughness = 1.0f,
            };
            foreach (var о in окна.Where(о => о.вид == ВидОкнаФасада.ВЫГОРЕЛО))
                AddChild(new MeshInstance3D
                {
                    Mesh = new QuadMesh { Size = new Vector2(2.1f, 2.3f) },
                    MaterialOverride = копоть,
                    Position = Ф(о.x, Фасады.ОКНО_Y + о.этаж * Фасады.ЭТАЖ + Фасады.ОКНО_В / 2 + 1.1f, 0.065f),
                });
        }

        // ---- крыльцо и вывеска: буквы стоят на козырьке; у подъезда — табличка под ним ----
        bool на_козырьке = ф.крыльцо && Вещь_здания("Porch", Ф(0, 0, Фасады.КРЫЛЬЦО_Г / 2 + 0.02f), 0) is not null;
        if (на_козырьке)
            foreach (float к in new[] { -1f, 1f })
            {
                var столб = new StaticBody3D { Position = Ф(к * (Фасады.КРЫЛЬЦО_Ш / 2 - 0.3f), 1.35f, Фасады.КРЫЛЬЦО_Г - 0.23f) };
                столб.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.4f, 2.7f, 0.4f) } });
                AddChild(столб);
            }
        else
        {
            Меш(бетон, new Vector3(СТР_ВХОД + 1.0f, 0.15f, 1.3f), Ф(0, 2.85f, 0.65f));
            Меш(Материал(new Color("#24427c"), 0.5f), new Vector3(1.7f, 0.3f, 0.03f), Ф(0, 2.54f, 0.02f));
        }
        const int КЕГЛЬ = 72;
        float строка = Стиль.Буквы.GetStringSize(д.вывеска, HorizontalAlignment.Left, -1, КЕГЛЬ).X;
        float рост = на_козырьке ? Фасады.БУКВЫ_ВЕРХ - Фасады.БУКВЫ_НИЗ - 0.08f : 0.18f;
        float ширина = на_козырьке ? Фасады.КРЫЛЬЦО_Ш - 0.4f : 1.5f;
        AddChild(new Label3D
        {
            Name = "вывеска_" + д.id,
            Text = д.вывеска,
            Font = Стиль.Буквы,
            FontSize = КЕГЛЬ,
            OutlineSize = 0,
            PixelSize = Math.Min(рост / (КЕГЛЬ * 0.72f), ширина / строка),
            Modulate = на_козырьке ? new Color("#c9c1ae") : new Color("#e4dfd0"),
            Position = на_козырьке ? Ф(0, (Фасады.БУКВЫ_НИЗ + Фасады.БУКВЫ_ВЕРХ) / 2, Фасады.КРЫЛЬЦО_Г - 0.05f) : Ф(0, 2.54f, 0.045f),
            Shaded = true,                  // в темноте буквы не светятся сами
        });

        // ---- вещи во дворе ----
        foreach (var в in ф.вещи)
            if (Вещь_здания(в.файл, Ф(в.x, 0, в.z), в.рыск) is { } опора)
                Твёрдость_вещи(опора, в.твёрдо.Select(т => (new Vector3(т.x, т.y, т.z), new Vector3(т.ш, т.в, т.г))).ToArray(), в.файл);
    }
}
