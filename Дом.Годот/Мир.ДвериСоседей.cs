// Двери соседей: у каждой квартиры своя (23.12.2026). Прежде все двадцать были
// одной дверью автора с номером во всю створку. Какая у кого — правило
// `Дом.Экран.ДвериСоседей`, сетки и картинки — `конвейер/двери_соседей.py`.
//
// Краска двери (`ДверьКвартиры.краска`) остаётся одна на створку: копоть, пыль
// и голое дерево ложатся на неё оттенком, как и прежде (`Мир.Обновить`).
// Твёрдость — прежняя коробка: петли, доски, лист и записки считаются от неё.
// Нет файла — остаётся дверь автора.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private const string ДВЕРИ_СОСЕДЕЙ = "res://модели/подъезд/";
    private Dictionary<string, Mesh>? _сетки_дверей;

    private Dictionary<string, Mesh> Сетки_дверей()
    {
        if (_сетки_дверей is not null)
            return _сетки_дверей;
        _сетки_дверей = new();
        if (ResourceLoader.Exists(ДВЕРИ_СОСЕДЕЙ + "doors.glb")
            && GD.Load<PackedScene>(ДВЕРИ_СОСЕДЕЙ + "doors.glb")?.Instantiate() is Node3D сцена)
        {
            foreach (var н in сцена.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                if (н.Mesh is { } м)
                    _сетки_дверей[н.Name.ToString()] = м;
            сцена.Free();
        }
        return _сетки_дверей;
    }

    /// <summary>Одеть створки соседей — когда все двери уже стоят: ручка у края
    /// против петли, а сторона петли — от соседней двери (`Сторона_петли`).</summary>
    private void Двери_соседей_одеть()
    {
        foreach (var д in _двери)
        {
            if (д.квартира == _своя)
                continue;                   // своя — моделью автора, на своей петле
            var вид = ДвериСоседей.ВИДЫ[ДвериСоседей.Вид(д.квартира)];
            if (вид.сетка.Length == 0 || д.узел.GetChildOrNull<MeshInstance3D>(0) is not { } створка)
                continue;
            // лицо сетки — +X; у дверей, что смотрят в −X, она развёрнута, и край ручки — тоже
            float ручка = -Сторона_петли(д) * д.в_дом;
            if (!Сетки_дверей().TryGetValue(вид.сетка + (ручка < 0 ? "_a" : "_b"), out var сетка)
                || !ResourceLoader.Exists(ДВЕРИ_СОСЕДЕЙ + вид.картинка + ".jpg"))
                continue;
            створка.Mesh = сетка;
            створка.Transform = new Transform3D(new Basis(Vector3.Up, д.в_дом > 0 ? 0 : Mathf.Pi), Vector3.Zero);
            д.краска.AlbedoTexture = GD.Load<Texture2D>(ДВЕРИ_СОСЕДЕЙ + вид.картинка + ".jpg");
        }
    }

    private static readonly Color ЭМАЛЬ = new("#24427c"), ЛАТУНЬ = new("#a8843c");

    /// <summary>Номер квартиры: эмалевая табличка, латунная или белилами
    /// по трафарету — чем было у хозяев.</summary>
    private static void Табличка(Node3D дверь, int кв, float в_дом, float лицо, НомерДвери чем)
    {
        float под = в_дом * лицо;
        if (чем != НомерДвери.КРАСКА)
        {
            var размер = new Vector3(ДвериСоседей.ТАБЛИЧКА_Т, ДвериСоседей.ТАБЛИЧКА_В, ДвериСоседей.ТАБЛИЧКА_Ш);
            if (чем == НомерДвери.ЭМАЛЬ)
                дверь.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = размер },
                    MaterialOverride = Материал(new Color("#e4dfd0"), 0.35f),
                    Position = new Vector3(под + в_дом * ДвериСоседей.ТАБЛИЧКА_Т / 2, ДвериСоседей.НОМЕР_Y, 0),
                });
            // у эмали белая кайма — поле меньше листа и чуть впереди него
            var поле = чем == НомерДвери.ЭМАЛЬ ? размер - new Vector3(0, 0.024f, 0.024f) : размер;
            дверь.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = поле },
                MaterialOverride = Материал(чем == НомерДвери.ЭМАЛЬ ? ЭМАЛЬ : ЛАТУНЬ, 0.35f),
                Position = new Vector3(под + в_дом * (ДвериСоседей.ТАБЛИЧКА_Т / 2 + 0.002f), ДвериСоседей.НОМЕР_Y, 0),
            });
        }
        const int КЕГЛЬ = 96;
        дверь.AddChild(new Label3D
        {
            Text = кв.ToString(System.Globalization.CultureInfo.InvariantCulture),
            FontSize = КЕГЛЬ,
            // рост цифры — около семи десятых кегля
            PixelSize = ДвериСоседей.ЦИФРЫ / (КЕГЛЬ * 0.72f),
            Modulate = чем == НомерДвери.ЛАТУНЬ ? new Color("#1d1712") : new Color("#efe9d8"),
            OutlineSize = 0,
            Position = new Vector3(под + в_дом * (ДвериСоседей.ТАБЛИЧКА_Т + 0.006f), ДвериСоседей.НОМЕР_Y, 0),
            RotationDegrees = new Vector3(0, в_дом * 90, 0),
            DoubleSided = false,
            Shaded = false,
        });
    }

    /// <summary>Проба (только песочница): где зарубка этой двери.</summary>
    public Vector3? Проба_зарубка(int кв)
        => Пути.Песочница && _двери.FirstOrDefault(д => д.квартира == кв) is { } д ? д.зарубка.GlobalPosition : null;

    /// <summary>Проба (только песочница): какая дверь у квартиры и с какого края ручка.</summary>
    public string Проба_дверь_вид(int кв)
        => !Пути.Песочница ? "не песочница"
         : _двери.FirstOrDefault(д => д.квартира == кв) is not { } д ? "нет такой двери"
         : $"кв.{кв}: {ДвериСоседей.ВИДЫ[ДвериСоседей.Вид(кв)].имя}, петля z{(Сторона_петли(д) > 0 ? "+" : "−")}, лицом {(д.в_дом > 0 ? "+x" : "−x")}";
}
