// Доска объявлений у входа в подъезд (импровизация 17.11.2026, автор: «чтобы
// игра ощущалась живее»). Что на ней висит, считает `Дом.Экран.Беседы.Объявления`
// — объявления о мене, о краже, о смерти, совет медика, бумажка с осени, — а мир
// только вешает доску: на задней стене, справа от проёма (створка входной двери
// открывается наружу, и стена изнутри свободна), с областью для прицела.
// Через пиксельный фильтр мелкие буквы не прочесть — текст целиком в подсказке
// и в окне доски (узел, `ДомУзел.Доска.cs`).
//
// Ночь 30.11 (блок 25; список моделей автора, п. 13): доска пробковая
// (`модели/дом/отделка/cork.jpg`, текстура кодом) в деревянной рамке,
// объявления — бумажками на кнопках, по листку на объявление, тёмными
// буквами; не помещается — обрезано многоточием (целиком — в подсказке).

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Доска объявлений — подсказку и действие ставит узел.</summary>
    public Предмет? Доска { get; private set; }

    private readonly List<(MeshInstance3D лист, Label3D текст)> _листки = new();
    private string _текст_доски = "";

    /// <summary>Что сейчас написано на доске (проба).</summary>
    public string Текст_доски => _текст_доски;

    // листки 2 × 2: середины по доске и наклон — чтобы не висели по линейке
    private static readonly (float x, float y, float наклон)[] ЛИСТКИ =
        { (-0.165f, 0.11f, -2f), (0.16f, 0.115f, 3f), (-0.155f, -0.115f, 2f), (0.17f, -0.11f, -1.5f) };
    private const int БУКВ_НА_ЛИСТКЕ = 90;

    private void Доска_объявлений()
    {
        // в тамбуре на стене, по гнезду `доска`: рядом с дверью места нет
        var где = _дом?.Гнездо("доска") ?? new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), new Vector3(-ШИРИНА + 0.012f, 1.45f, ЗАД + 0.6f));
        var корень = new Node3D { Name = "доска_объявлений", Transform = где };
        AddChild(корень);
        _листки.Clear();
        // пробка в рамке
        корень.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.7f, 0.5f, 0.02f) },
            MaterialOverride = Триплан("res://модели/дом/отделка/cork.jpg", 0.35f, 1f),
        });
        var рамка = Материал(new Color("#4a3522"), 0.8f);
        foreach (var (размер, место) in new (Vector3, Vector3)[]
                 {
                     (new Vector3(0.76f, 0.03f, 0.035f), new Vector3(0, 0.265f, 0.005f)),
                     (new Vector3(0.76f, 0.03f, 0.035f), new Vector3(0, -0.265f, 0.005f)),
                     (new Vector3(0.03f, 0.5f, 0.035f), new Vector3(-0.365f, 0, 0.005f)),
                     (new Vector3(0.03f, 0.5f, 0.035f), new Vector3(0.365f, 0, 0.005f)),
                 })
            корень.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, MaterialOverride = рамка, Position = место });
        var бумага = Материал(new Color("#e9e4d6"), 0.95f);
        var кнопка = Материал(new Color("#a3241c"), 0.4f);
        foreach (var (x, y, наклон) in ЛИСТКИ)
        {
            var лист = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.29f, 0.2f, 0.002f) },
                MaterialOverride = бумага,
                Position = new Vector3(x, y, 0.012f),
                RotationDegrees = new Vector3(0, 0, наклон),
                Visible = false,
            };
            лист.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.008f, Height = 0.012f, RadialSegments = 6, Rings = 3 },
                MaterialOverride = кнопка,
                Position = new Vector3(0, 0.085f, 0.004f),
            });
            var текст = new Label3D
            {
                Font = Стиль.Почерк(жирно: true),
                FontSize = 25,
                PixelSize = 0.001f,
                Position = new Vector3(0, -0.005f, 0.0015f),
                Width = 250,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Modulate = new Color("#2a2622"),
                OutlineSize = 0,
                Shaded = false,
                DoubleSided = false,
            };
            лист.AddChild(текст);
            корень.AddChild(лист);
            _листки.Add((лист, текст));
        }
        Доска = Предмет.Вокруг(корень, new Aabb(new Vector3(-0.35f, -0.25f, -0.01f), new Vector3(0.7f, 0.5f, 0.03f)),
                               0.15f, "доска");
    }

    /// <summary>Что висит на доске — буквами, по листку на объявление.</summary>
    public void Объявления(IReadOnlyList<string> что)
    {
        _текст_доски = string.Join("\n\n", что.Take(ЛИСТКИ.Length));
        for (int i = 0; i < _листки.Count; i++)
        {
            var (лист, текст) = _листки[i];
            if (!GodotObject.IsInstanceValid(лист))
                continue;
            лист.Visible = i < что.Count;
            if (i < что.Count)
                текст.Text = что[i].Length > БУКВ_НА_ЛИСТКЕ ? что[i][..БУКВ_НА_ЛИСТКЕ].TrimEnd() + "…" : что[i];
        }
    }
}
