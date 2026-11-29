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
            Мебель_в_мир("mailboxes", null, где.Origin, Mathf.RadToDeg(где.Basis.GetEuler().Y));
        foreach (var (_, где) in Гнёзда("щиток"))
            Мебель_в_мир("panel", null, где.Origin, Mathf.RadToDeg(где.Basis.GetEuler().Y));
        foreach (var (_, где) in Гнёзда("батарея_подъезда"))
            Мебель_в_мир("radiator", "5 section", где.Origin, Mathf.RadToDeg(где.Basis.GetEuler().Y));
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
        AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.045f, Height = 0.1f, RadialSegments = 10, Rings = 6 },
            MaterialOverride = колба,
            Position = где,
        });
        AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.022f, BottomRadius = 0.025f, Height = 0.06f, RadialSegments = 8 },
            MaterialOverride = чёрное,
            Position = где + new Vector3(0, 0.07f, 0),
        });
        AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.004f, BottomRadius = 0.004f, Height = 0.4f, RadialSegments = 4 },
            MaterialOverride = чёрное,
            Position = где + new Vector3(0, 0.3f, 0),
        });
    }

    /// <summary>Колбы горят вместе с лампами подъезда.</summary>
    private void Нити(double сколько)
    {
        Фонари_ток(сколько);
        foreach (var к in _нити)
            к.EmissionEnergyMultiplier = сколько >= 0.2 ? (float)(0.6 + 2.4 * сколько) : 0f;
    }
}
