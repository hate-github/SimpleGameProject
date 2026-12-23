// Вещи-баги на острове и гигантская дверь (23.12.2026, замысел автора) — виды;
// правила — `Дом.Экран.ВещиОстрова`.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Зал3D
{
    private Node3D? _створка_л, _створка_п;
    private StandardMaterial3D? _за_вратами;
    private OmniLight3D? _свет_врат;
    private float _врата = -1f;

    /// <summary>Найденное висит над островом, каждая вещь — на своём месте.</summary>
    public void Вещи(IEnumerable<(string ключ, int место)> найдены)
    {
        foreach (var (ключ, место) in найдены)
        {
            var (x, z) = ВещиОстрова.МЕСТА[место];
            var узел = new Node3D { Name = "вещь_острова_" + ключ };
            // лицом туда, откуда на неё смотрят: к началу дороги от края к двери
            var лицом = new Node3D { Rotation = new Vector3(0, Mathf.Atan2(-x, 2.2f - z), 0) };
            узел.AddChild(лицом);
            лицом.AddChild(Вещь(ключ));
            // своя, холодная подсветка: огонь этой вещи не касается
            лицом.AddChild(new OmniLight3D { LightColor = new Color("#cfe0ff"), LightEnergy = 2.2f, OmniRange = 3.4f, Position = new Vector3(0, 0.4f, 1.1f) });
            Висит(узел, new Vector3(x, 1.45f, z), 0.07f, 0f);
        }
    }

    private static Node3D Вещь(string ключ) => ключ switch
    {
        "ключ" => Крупно(Коридор3D.Ключ_с_биркой(), 9f, new Vector3(0, 0.75f, 0)),
        _ => throw new System.ArgumentOutOfRangeException(nameof(ключ), ключ, "у вещи нет вида"),
    };

    private static Node3D Крупно(Node3D что, float во_сколько, Vector3 где)
    {
        что.Scale = Vector3.One * во_сколько;
        что.Position = где;
        return что;
    }

    // ------------------------------------------------------------------ врата

    /// <summary>Гигантская дверь вместо двенадцатой: двустворчатая, в раме из камня,
    /// железо в клёпках. Глаза над ней нет, огни не греют, бездна молчит.</summary>
    public void Врата_поставить()
    {
        Глаз_открыт(false, сразу: true);
        Тихо();
        Не_греет(true, сразу: true);
        const float Ш = ВещиОстрова.ВРАТА_ШИРИНА, В = ВещиОстрова.ВРАТА_ВЫСОТА;
        var узел = new Node3D { Name = "врата", Position = new Vector3(0, 0, ВещиОстрова.ВРАТА_Z) };
        AddChild(узел);
        var камень = Камень();
        var железо = Железо();
        var кованое = Текстура("res://модели/мебель/stove_stove_iron.jpg", 0.9f, new Color("#7d6f66"), 0.55f);
        MeshInstance3D Б(Node3D куда, Vector3 размер, Vector3 где, Material м)
        {
            var б = new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где, MaterialOverride = м };
            куда.AddChild(б);
            return б;
        }
        // рама: столбы блоками, перемычка, ступени
        var жребий = new System.Random(12);
        float Раз(float а, float б) => а + (float)жребий.NextDouble() * (б - а);
        foreach (int с in new[] { -1, 1 })
            for (float y = 0; y < В + 0.6f; y += 1.05f)
                Б(узел, new Vector3(1.5f + Раз(-0.12f, 0.12f), 1.0f, 1.7f + Раз(-0.15f, 0.15f)), new Vector3(с * (Ш / 2 + 0.75f), y + 0.5f, -0.1f), камень);
        for (float x = -Ш / 2 - 1.2f; x <= Ш / 2 + 1.2f; x += 1.27f)
            Б(узел, new Vector3(1.22f, 1.5f + Раз(-0.1f, 0.2f), 1.8f + Раз(-0.1f, 0.15f)), new Vector3(x, В + 0.75f, -0.1f), камень);
        Б(узел, new Vector3(Ш + 3.4f, 0.10f, 2.6f), new Vector3(0, 0.0f, 0.2f), камень);
        // за дверью — свет: виден в щель, пока закрыта
        _за_вратами = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("#fff6e2"), DisableFog = true };
        узел.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(Ш, В) }, Position = new Vector3(0, В / 2, -0.75f), MaterialOverride = _за_вратами });
        Node3D Створка(int с)
        {
            // ось петель — у столба; полотно к середине, между створками щель в два пальца
            var п = new Node3D { Position = new Vector3(с * Ш / 2, 0, -0.1f) };
            узел.AddChild(п);
            float ш = Ш / 2 - 0.02f;
            Б(п, new Vector3(ш, В - 0.06f, 0.55f), new Vector3(-с * ш / 2, В / 2 + 0.03f, 0), кованое);
            foreach (float y in new[] { 0.5f, 3.2f, 6.0f, 8.8f, В - 0.5f })
            {
                Б(п, new Vector3(ш - 0.05f, 0.42f, 0.70f), new Vector3(-с * ш / 2, y, 0), железо);
                for (float x = 0.25f; x < ш; x += 0.45f)
                    п.AddChild(new MeshInstance3D
                    {
                        Mesh = new SphereMesh { Radius = 0.075f, Height = 0.15f, RadialSegments = 8, Rings = 4 }, MaterialOverride = железо,
                        Position = new Vector3(-с * x, y, 0.36f),
                    });
            }
            foreach (float x in new[] { 0.22f, ш - 0.2f })
                Б(п, new Vector3(0.34f, В - 0.1f, 0.64f), new Vector3(-с * x, В / 2, 0), железо);
            // кольцо — человеку до него не дотянуться
            п.AddChild(new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = 0.32f, OuterRadius = 0.42f, Rings = 20, RingSegments = 8 }, MaterialOverride = железо,
                Position = new Vector3(-с * (ш - 0.75f), 2.35f, 0.45f), RotationDegrees = new Vector3(90, 0, 0),
            });
            return п;
        }
        _створка_л = Створка(-1);
        _створка_п = Створка(1);
        узел.AddChild(_свет_врат = new OmniLight3D { Position = new Vector3(0, 2.2f, 1.6f), LightColor = new Color("#fff0cf"), LightEnergy = 0.5f, OmniRange = 9f });
        // чтобы видно было, как высоко уходит
        узел.AddChild(new SpotLight3D
        {
            Position = new Vector3(0, 1.2f, 7.5f), RotationDegrees = new Vector3(34, 0, 0),
            LightColor = new Color("#e8cfa0"), LightEnergy = 9f, SpotRange = 24f, SpotAngle = 44f, SpotAttenuation = 0.5f,
        });
        var тв = new StaticBody3D { Position = new Vector3(0, 2, 0) };
        тв.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Ш + 3f, 4f, 0.9f) } });
        узел.AddChild(тв);
    }

    public Vector3 Врата_где => GlobalPosition + new Vector3(0, 3.6f, ВещиОстрова.ВРАТА_Z);
    public bool Врата_идут => _врата >= 0f;
    public bool Врата_открылись => _врата >= 0.7f;       // свет догоняет створки

    /// <summary>Створки пошли — от себя, внутрь света.</summary>
    public void Врата_открыть()
    {
        if (_врата >= 0f)
            return;
        _врата = 0f;
        var где = new Vector3(0, 2.5f, ВещиОстрова.ВРАТА_Z);
        var гром = Звуки.Точка(this, "скрежет", где, 2f, 14f, 60f);
        гром.PitchScale = 0.45f;
        гром.Play();
    }

    private void Врата_кадр(float dt)
    {
        if (_врата < 0f || _створка_л is null || _створка_п is null)
            return;
        _врата = Mathf.Min(1f, _врата + dt / (float)ВещиОстрова.ВРАТА_ХОД);
        float а = Mathf.DegToRad(78) * _врата * _врата * (3f - 2f * _врата);
        _створка_л.Rotation = new Vector3(0, а, 0);
        _створка_п.Rotation = new Vector3(0, -а, 0);
        if (_свет_врат is not null)
            _свет_врат.LightEnergy = 0.5f + 6f * _врата;
    }
}
