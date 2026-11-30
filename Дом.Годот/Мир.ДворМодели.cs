// Двор живее (план ночи 30.11.2026, блок 13). Был снегом, деревьями,
// урнами и гаражом — пусто, как макет. Теперь по гнёздам двора в
// `локация.tscn`: `фонарь…` — бетонный столб с плафоном у подъезда,
// `машина…` — легковушка под снегом, `качели…` — лодочка на стойках.
// Модели — кодом (`конвейер/двор_модели.py`), `модели/двор/*.glb`;
// гнёзда двигаются мышью, как урны и скамейка.
//
// Фонарь горит, когда в доме ток (та же сеть, что лампы подъезда, —
// город отключают целиком) и на улице темно (тот же час, что окна).
// Днём и после отключения — тёмный плафон.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string ДВОР_GLB = "res://модели/двор/";

    private readonly List<(StandardMaterial3D плафон, SpotLight3D свет)> _фонари = new();
    private double _фонари_сеть = 1;
    private float _фонари_ночь;

    /// <summary>Фонари, машины, качели — по гнёздам двора.</summary>
    private void Двор_модели()
    {
        foreach (var (_, где) in Гнёзда("фонарь"))
            Фонарь(где.Origin, Mathf.RadToDeg(где.Basis.Orthonormalized().GetEuler().Y));
        foreach (var (_, где) in Гнёзда("машина"))
            Мебель_в_мир("car_snow", null, где.Origin,
                         Mathf.RadToDeg(где.Basis.Orthonormalized().GetEuler().Y), папка: ДВОР_GLB);
        foreach (var (_, где) in Гнёзда("качели"))
            if (Мебель_в_мир("swing", null, где.Origin,
                             Mathf.RadToDeg(где.Basis.Orthonormalized().GetEuler().Y), папка: ДВОР_GLB) is not null)
                Качели_на_шарнир(_последняя_мебель!);
    }

    /// <summary>Столб с плафоном. Твёрдый только столб: рамка всей модели
    /// с кронштейном встала бы стеной в воздухе у двери.</summary>
    private void Фонарь(Vector3 где, float поворот)
    {
        if (Мебель_в_мир("lamp_post", null, где, поворот, твёрдо: false, папка: ДВОР_GLB) is not { } рамка)
            return;
        var опора = _последняя_мебель!;
        var столб = new StaticBody3D { Position = new Vector3(0, 2.15f, 0) };
        столб.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.11f, Height = 4.3f } });
        опора.AddChild(столб);
        var плафон = new StandardMaterial3D
        {
            AlbedoColor = new Color("#3a3833"),
            EmissionEnabled = true,
            Emission = new Color("#ffd8a0"),
            EmissionEnergyMultiplier = 0f,
        };
        foreach (var н in опора.FindChildren("lamp*", "MeshInstance3D", true, false))
            ((MeshInstance3D)н).MaterialOverride = плафон;
        // плафон — на кронштейне вперёд (+Z опоры), свет вниз
        var свет = new SpotLight3D
        {
            Position = new Vector3(0, рамка.End.Y - 0.45f, 0.87f),
            RotationDegrees = new Vector3(-90, 0, 0),
            LightColor = new Color("#ffcf90"),
            LightEnergy = 0f,
            SpotRange = 9f,
            SpotAngle = 55f,
            ShadowEnabled = false,
        };
        опора.AddChild(свет);
        _фонари.Add((плафон, свет));
        Фонари_обновить();
    }

    // Качели качает ветер (ночь 30.11, блок 38): доска с подвесами — своя
    // деталь модели (`seat`), висит на шарнире на высоте перекладины.
    private const float ПЕРЕКЛАДИНА = 2.17f;
    private readonly List<Node3D> _качели = new();
    private double _ветер;

    private void Качели_на_шарнир(Node3D опора)
    {
        if (опора.FindChildren("seat*", "MeshInstance3D", true, false).FirstOrDefault() is not MeshInstance3D доска)
            return;
        var шарнир = new Node3D { Name = "шарнир_качелей", Position = new Vector3(0, ПЕРЕКЛАДИНА, 0) };
        опора.AddChild(шарнир);
        var было = доска.GlobalTransform;
        доска.GetParent().RemoveChild(доска);
        шарнир.AddChild(доска);
        доска.GlobalTransform = было;
        _качели.Add(шарнир);
    }

    /// <summary>Ветер качает доску: неровно, то сильнее, то почти стоит.</summary>
    private void Качели_кадр(double delta)
    {
        _ветер += delta;
        for (int i = 0; i < _качели.Count; i++)
        {
            var ш = _качели[i];
            if (!IsInstanceValid(ш))
                continue;
            double t = _ветер + i * 2.1;
            float порыв = (float)(0.5 + 0.5 * Math.Sin(t * 0.23));
            ш.Rotation = ш.Rotation with { X = (float)(Math.Sin(t * 1.9) * (0.03 + 0.09 * порыв)) };
        }
    }

    /// <summary>Сеть дома: сколько горят лампы подъезда.</summary>
    private void Фонари_ток(double сколько)
    {
        _фонари_сеть = сколько;
        Фонари_обновить();
    }

    /// <summary>Темнота на улице, 0 — день, 1 — ночь.</summary>
    private void Фонари_ночью(float ночь)
    {
        if (Mathf.Abs(ночь - _фонари_ночь) < 0.02f)
            return;
        _фонари_ночь = ночь;
        Фонари_обновить();
    }

    private void Фонари_обновить()
    {
        bool горит = _фонари_сеть >= 0.2 && _фонари_ночь > 0.5f;
        foreach (var (плафон, свет) in _фонари)
        {
            плафон.EmissionEnergyMultiplier = горит ? 3.0f : 0f;
            плафон.AlbedoColor = горит ? new Color("#fff0d0") : new Color("#3a3833");
            свет.LightEnergy = горит ? 2.2f : 0f;
        }
    }
}
