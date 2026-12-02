// Ячейка с номером квартиры героя (заметки автора 03.12.2026) — в задней
// стене подвала, по гнезду `ячейка_героя` сцены: стальная дверца в раме,
// номер краской, навесной замок, потёк ржавчины. Своего погреба у героя
// нет — это не клетушка, а дверца в стене, и открыть её нечем. Что она
// делает, решает узел (`ДомУзел.Ячейка.cs`); здесь — только как выглядит.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Ячейка под прицелом; ключ вещи — «ячейка» (`Сценарий.Ключ_предмета`).</summary>
    public Предмет? Ячейка_предмет { get; private set; }

    private void Ячейка(int своя)
    {
        Ячейка_предмет = null;
        if (_дом?.Гнездо("ячейка_героя") is not Transform3D где)
        {
            GD.PrintErr("локация.tscn: нет гнезда «ячейка_героя» — ячейки в подвале не будет");
            return;
        }
        // лицом в +z гнезда — в подвал; начало — на поверхности стены
        var узел = new Node3D
        {
            Name = "ячейка",
            Transform = new Transform3D(new Basis(Vector3.Up, где.Basis.Orthonormalized().GetEuler().Y), где.Origin),
        };
        AddChild(узел);
        var рама = Материал(new Color("#3b3e3c"), 0.6f);
        var сталь = Материал(new Color("#5d625e"), 0.5f);
        var ржа = Материал(new Color("#6b4a33"), 0.9f);
        var латунь = Материал(new Color("#7a6a3e"), 0.4f);
        void Часть(StandardMaterial3D м, Vector3 размер, Vector3 место)
            => узел.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, MaterialOverride = м, Position = место });
        // рама вмурована: наполовину в стене
        Часть(рама, new Vector3(0.60f, 0.05f, 0.06f), new Vector3(0, 0.325f, 0));
        Часть(рама, new Vector3(0.60f, 0.05f, 0.06f), new Vector3(0, -0.325f, 0));
        Часть(рама, new Vector3(0.05f, 0.60f, 0.06f), new Vector3(-0.275f, 0, 0));
        Часть(рама, new Vector3(0.05f, 0.60f, 0.06f), new Vector3(0.275f, 0, 0));
        // дверца и потёк ржавчины из-под неё — по стене вниз
        Часть(сталь, new Vector3(0.50f, 0.60f, 0.02f), new Vector3(0, 0, 0.01f));
        Часть(ржа, new Vector3(0.06f, 0.22f, 0.004f), new Vector3(0.12f, -0.46f, 0.002f));
        // петли слева; справа проушина и навесной замок с дужкой
        Часть(рама, new Vector3(0.03f, 0.07f, 0.03f), new Vector3(-0.245f, 0.18f, 0.03f));
        Часть(рама, new Vector3(0.03f, 0.07f, 0.03f), new Vector3(-0.245f, -0.18f, 0.03f));
        Часть(рама, new Vector3(0.04f, 0.03f, 0.03f), new Vector3(0.225f, 0, 0.035f));
        Часть(латунь, new Vector3(0.06f, 0.07f, 0.03f), new Vector3(0.225f, -0.07f, 0.045f));
        Часть(рама, new Vector3(0.04f, 0.04f, 0.008f), new Vector3(0.225f, -0.02f, 0.045f));
        узел.AddChild(new Label3D
        {
            Text = своя.ToString(System.Globalization.CultureInfo.InvariantCulture),
            FontSize = 128,
            PixelSize = 0.0016f,
            Modulate = new Color("#cfc6b0"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
            Position = new Vector3(-0.04f, 0.1f, 0.022f),
            Shaded = true,
        });
        Ячейка_предмет = Предмет.Вокруг(узел, new Aabb(new Vector3(-0.3f, -0.35f, 0), new Vector3(0.6f, 0.7f, 0.08f)),
                                        0.15f, "ячейка_героя");
    }
}
