// Полка с припасами (24.12.2026; автор: «изначально полка для вещей была заглушкой…
// её функционал надо пересмотреть, как и дизайн тоже»). Был ряд досок с цветными
// кубиками. Теперь — стеллаж (`модели/кухня/Pantry.glb`), и на нём то, что в самом
// деле есть: внизу вязанки дров, над ними ящики с железками и инструменты, банки
// с водой, на уровне глаз еда — своими моделями (`Еда_на_полке`), сверху аптечки
// и жестянка с деньгами. Скоропортящееся — в холодильнике (`Мир.Холодильник.cs`).
// Одна вещь на доске — одна штука ресурса, до восьми; больше — видно на экране полки.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Верх досок стеллажа — `ДОСКИ` конвейера (`кладовая_кодом.py`).</summary>
    public static readonly float[] ДОСКИ_КЛАДОВОЙ = { 0.12f, 0.50f, 0.88f, 1.26f, 1.64f };

    /// <summary>Что чем лежит: ресурс, модель, доска, от какого места вдоль полки (−1.1…1.1)
    /// и с каким шагом, сколько штук поместится, повёрнуто ли торцом к герою.</summary>
    private static readonly (string ресурс, string файл, int доска, float от, float шаг, int мест, float рыск)[] ЗАПАСЫ =
    {
        ("топливо", "Firewood", 0, -0.94f, 0.268f, 8, 90),
        ("материалы", "ScrapBox", 1, -0.9f, 0.3f, 4, 0),
        ("вода", "WaterJar", 2, -0.94f, 0.268f, 8, 0),
        ("лекарства", "MedBox", 4, -0.92f, 0.26f, 5, 0),
        ("деньги", "TeaTin", 4, 0.5f, 0.14f, 4, 0),
    };

    /// <summary>Модель запаса — для мира и для иконки на экране полки; нет такой — null.</summary>
    public static string? Модель_запаса(string ресурс)
        => ЗАПАСЫ.FirstOrDefault(з => з.ресурс == ресурс).файл is { } ф && ResourceLoader.Exists(КУХНЯ + ф + ".glb") ? КУХНЯ + ф + ".glb" : null;

    private void Полка(StandardMaterial3D доска, float с, float lx, float z, float y)
    {
        // стеллаж спиной к наружной стороне квартиры (`lx` больше), лицом в комнату
        float рыск = с > 0 ? -90f : 90f;
        bool есть = Мебель_в_мир("Pantry", null, Точка(с, lx, y, z), рыск, папка: КУХНЯ) is not null;
        // место на доске: вдоль полки — по Z мира, вглубь — по X
        Vector3 На_доске(int д, float вдоль, float вглубь = 0f) => Точка(с, lx + вглубь, y + ДОСКИ_КЛАДОВОЙ[д], z + вдоль);
        if (!есть)
            for (int д = 0; д < ДОСКИ_КЛАДОВОЙ.Length; д++)
                Меш(доска, new Vector3(0.4f, 0.05f, 2.2f), На_доске(д, 0) - new Vector3(0, 0.025f, 0));
        // инструменты — на доске железок, справа от ящиков
        _под_полкой = На_доске(1, 0.68f) + new Vector3(0, 0.03f, 0);
        for (int ряд = 0; ряд < РЕСУРСЫ.Length; ряд++)
        {
            var полка = new List<Node3D>();
            if (РЕСУРСЫ[ряд] == "еда")
                for (int i = 0; i < 8; i++)
                {
                    _места_еды.Add(На_доске(3, -0.94f + i * 0.268f));
                    var еда = Еда_на_место(i, На_доске(3, -0.94f + i * 0.268f));
                    еда.Visible = false;
                    полка.Add(еда);
                }
            else if (ЗАПАСЫ.FirstOrDefault(з => з.ресурс == РЕСУРСЫ[ряд]) is { файл: not null } что)
                for (int i = 0; i < что.мест; i++)
                {
                    // стоят не по линейке: чуть вглубь, чуть повёрнуты — свои у каждой
                    float качка = ((i * 37 + ряд * 11) % 7 - 3) / 3f;
                    var где = На_доске(что.доска, что.от + i * что.шаг, 0.02f * качка);
                    Node3D вещь = Модель_вещи_запаса(что.файл)
                                  ?? new MeshInstance3D
                                  {
                                      Mesh = new BoxMesh { Size = new Vector3(0.12f, 0.16f, 0.12f) },
                                      MaterialOverride = Материал(РЕСУРС[ряд], 0.6f),
                                  };
                    вещь.Position = где;
                    вещь.RotationDegrees = new Vector3(0, рыск + что.рыск + 9f * качка, 0);
                    вещь.Visible = false;
                    AddChild(вещь);
                    полка.Add(вещь);
                }
            _полки.Add(полка);
        }
        // карта города — сложенная, прислонена к стене за жестянками, на уровне глаз (`ДомУзел.КартаГорода.cs`)
        if (ResourceLoader.Exists("res://карта/лист.png"))
        {
            var карта = new MeshInstance3D
            {
                Name = "карта_в_нише",
                Mesh = new QuadMesh { Size = new Vector2(0.27f, 0.32f) },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoTexture = GD.Load<Texture2D>("res://карта/лист.png"), Roughness = 0.95f,
                    Uv1Scale = new Vector3(0.29f, 0.5f, 1), Uv1Offset = new Vector3(0.36f, 0.3f, 0),
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                },
                Position = На_доске(4, 0.72f, 0.14f) + new Vector3(0, 0.155f, 0),
                RotationDegrees = new Vector3(-13, рыск, 0),
            };
            AddChild(карта);
        }
        // свёрнутое одеяло на верхней доске — чтобы не пустовала
        if (Модель_вещи_запаса("Blanket") is { } одеяло)
        {
            одеяло.Position = На_доске(4, 0.24f);
            одеяло.RotationDegrees = new Vector3(0, рыск + 4f, 0);
            AddChild(одеяло);
        }
    }

    private static Node3D? Модель_вещи_запаса(string файл)
        => ResourceLoader.Exists(КУХНЯ + файл + ".glb") ? GD.Load<PackedScene>(КУХНЯ + файл + ".glb")?.Instantiate() as Node3D : null;
}
