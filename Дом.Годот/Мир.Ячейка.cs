// Ячейка с номером квартиры героя (заметки автора 03.12.2026) — в задней
// стене подвала, по гнезду `ячейка_героя` сцены: стальная дверца в раме,
// номер краской, навесной замок, потёк ржавчины. Своего погреба у героя
// нет — это не клетушка, а дверца в стене, и ключ от неё — не в этом мире
// (`Коридор3D`). Что она делает, решает узел (`ДомУзел.Ячейка.cs`); здесь —
// только как выглядит: дверца на петлях, замок, за ней — `Ниша`.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Ячейка под прицелом; ключ вещи — «ячейка» (`Сценарий.Ключ_предмета`).</summary>
    public Предмет? Ячейка_предмет { get; private set; }
    public Ниша? Ячейка_ниша { get; private set; }
    public bool Ячейка_открыта { get; private set; }
    private Node3D? _ячейка_дверца, _ячейка_замок;
    private Tween? _ячейка_ход;

    /// <summary>Отпереть и распахнуть — или притворить и повесить замок обратно.</summary>
    public void Ячейка_открыть(bool да)
    {
        if (_ячейка_дверца is not { } дверца || _ячейка_замок is not { } замок)
            return;
        Ячейка_открыта = да;
        замок.Visible = !да;
        if (да)
            Ячейка_ниша!.Visible = true;
        _ячейка_ход?.Kill();                // передумал на полпути: прежний ход дверцу не тянет
        var т = _ячейка_ход = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        т.TweenProperty(дверца, "rotation:y", да ? -Mathf.DegToRad(118) : 0.0, да ? 1.3 : 0.7);
        if (!да)
            т.TweenCallback(Callable.From(() => { if (Ячейка_ниша is { } н) н.Visible = false; }));
    }

    /// <summary>Стена в файле дома стоит на столько впереди гнезда: сетка здания
    /// стянута с допуском (`конвейер/дом.py`). Меряно лучом 23.12: прежде потёк
    /// ржавчины был в стене, а ниша, что рисуется в плоскости дверцы, — за ней.</summary>
    private const float ЛИЦО_СТЕНЫ = 0.019f;
    private static readonly Vector3 ПЕТЛЯ_ЯЧЕЙКИ = new(-0.25f, 0, 0.03f);

    private void Ячейка(int своя)
    {
        Ячейка_предмет = null;
        Ячейка_ниша = null;
        Ячейка_открыта = false;
        _ячейка_ход?.Kill();
        _ячейка_дверца = _ячейка_замок = null;
        if (_дом?.Гнездо("ячейка_героя") is not Transform3D где)
        {
            GD.PrintErr("локация.tscn: нет гнезда «ячейка_героя» — ячейки в подвале не будет");
            return;
        }
        // лицом в +z гнезда — в подвал; начало — на поверхности стены
        var узел = new Node3D
        {
            Name = "ячейка",
            Transform = new Transform3D(new Basis(Vector3.Up, где.Basis.Orthonormalized().GetEuler().Y), где.Origin)
                .TranslatedLocal(Vector3.Back * ЛИЦО_СТЕНЫ),
        };
        AddChild(узел);
        var рама = Материал(new Color("#3b3e3c"), 0.6f);
        var сталь = Материал(new Color("#5d625e"), 0.5f);
        var ржа = Материал(new Color("#6b4a33"), 0.9f);
        var латунь = Материал(new Color("#7a6a3e"), 0.4f);
        узел.AddChild(Ячейка_ниша = new Ниша { Name = "ниша" });
        узел.AddChild(_ячейка_дверца = new Node3D { Name = "дверца", Position = ПЕТЛЯ_ЯЧЕЙКИ });
        узел.AddChild(_ячейка_замок = new Node3D { Name = "замок" });
        void На_дверце(StandardMaterial3D м, Vector3 размер, Vector3 место)
            => _ячейка_дверца.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, MaterialOverride = м, Position = место - ПЕТЛЯ_ЯЧЕЙКИ });
        void Замок(StandardMaterial3D м, Vector3 размер, Vector3 место)
            => _ячейка_замок.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, MaterialOverride = м, Position = место });
        void Часть(StandardMaterial3D м, Vector3 размер, Vector3 место)
            => узел.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, MaterialOverride = м, Position = место });
        // рама вмурована: наполовину в стене
        Часть(рама, new Vector3(0.60f, 0.05f, 0.06f), new Vector3(0, 0.325f, 0));
        Часть(рама, new Vector3(0.60f, 0.05f, 0.06f), new Vector3(0, -0.325f, 0));
        Часть(рама, new Vector3(0.05f, 0.60f, 0.06f), new Vector3(-0.275f, 0, 0));
        Часть(рама, new Vector3(0.05f, 0.60f, 0.06f), new Vector3(0.275f, 0, 0));
        // дверца и потёк ржавчины из-под неё — по стене вниз
        На_дверце(сталь, new Vector3(0.50f, 0.60f, 0.02f), new Vector3(0, 0, 0.03f));
        Часть(ржа, new Vector3(0.06f, 0.22f, 0.004f), new Vector3(0.12f, -0.46f, 0.002f));
        // петли слева; справа проушина и навесной замок с дужкой
        Часть(рама, new Vector3(0.03f, 0.07f, 0.03f), new Vector3(-0.245f, 0.18f, 0.03f));
        Часть(рама, new Vector3(0.03f, 0.07f, 0.03f), new Vector3(-0.245f, -0.18f, 0.03f));
        На_дверце(рама, new Vector3(0.04f, 0.03f, 0.03f), new Vector3(0.225f, 0, 0.045f));
        Замок(латунь, new Vector3(0.06f, 0.07f, 0.03f), new Vector3(0.225f, -0.07f, 0.055f));
        Замок(рама, new Vector3(0.04f, 0.04f, 0.008f), new Vector3(0.225f, -0.02f, 0.055f));
        _ячейка_дверца.AddChild(new Label3D
        {
            Text = своя.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Font = Стиль.Буквы,
            FontSize = 128,
            PixelSize = 0.0016f,
            Modulate = new Color("#cfc6b0"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
            Position = new Vector3(-0.04f, 0.1f, 0.042f) - ПЕТЛЯ_ЯЧЕЙКИ,
            Shaded = true,
        });
        Ячейка_предмет = Предмет.Вокруг(узел, new Aabb(new Vector3(-0.3f, -0.35f, 0), new Vector3(0.6f, 0.7f, 0.08f)),
                                        0.15f, "ячейка_героя");
    }
}
