// Ходики на стене своей квартиры (план ночи 02.12.2026, блок 1): деревянный
// домик, циферблат (`конвейер/квартира_стены.py`), стрелки — по часам героя,
// маятник качается, гири на цепочках. Часы идут сами по себе: дом их не знает,
// и они не знают дома — только час, который им сказал мир.
//
// Узел смотрит в +Z (циферблат), задняя стенка — на 7 см позади середины:
// вешать его надо на 7.5 см от стены.

using Godot;

namespace Дом.Годот;

public partial class Ходики : Node3D
{
    /// <summary>Отступ середины циферблата от стены.</summary>
    public const float ОТ_СТЕНЫ = 0.075f;

    private const float ПЕРИОД = 0.86f;        // полный ход маятника туда-обратно, с
    private const float РАЗМАХ = 0.16f;        // радиан в каждую сторону

    private Node3D _часовая = null!;
    private Node3D _минутная = null!;
    private Node3D _маятник = null!;
    private AudioStreamPlayer3D? _тик;
    private double _t;
    private float _размах = РАЗМАХ;

    /// <summary>Идут ли (ночь 02.12, блок 16): гири опустились — встали,
    /// маятник замирает, тиканье стихает, стрелки стоят на своём.</summary>
    public bool Идут { get; private set; } = true;

    /// <summary>Встать или пойти. Пошли — стрелки ставит следующий `Час`.</summary>
    public void Идти(bool идут)
    {
        if (идут == Идут)
            return;
        Идут = идут;
        if (_тик is not null && IsInstanceValid(_тик))
        {
            if (идут)
                _тик.Play();
            else
                _тик.Stop();
        }
    }

    public override void _Ready()
    {
        var дерево = new StandardMaterial3D { AlbedoColor = new Color("#5b3a24"), Roughness = 0.8f };
        var тёмное = new StandardMaterial3D { AlbedoColor = new Color("#3a2416"), Roughness = 0.8f };
        var латунь = new StandardMaterial3D { AlbedoColor = new Color("#a8843c"), Roughness = 0.45f, Metallic = 0.6f };
        var чёрный = new StandardMaterial3D { AlbedoColor = new Color("#1c1814"), Roughness = 0.6f };

        Ящик(дерево, new Vector3(0.30f, 0.34f, 0.07f), new Vector3(0, 0, -0.035f));
        // крыша домиком: две скошенные доски
        foreach (int s in new[] { -1, 1 })
            Ящик(тёмное, new Vector3(0.19f, 0.025f, 0.08f), new Vector3(s * 0.08f, 0.2f, -0.035f))
                .RotationDegrees = new Vector3(0, 0, -s * 24);
        Ящик(тёмное, new Vector3(0.32f, 0.02f, 0.08f), new Vector3(0, -0.17f, -0.035f));

        var т = ResourceLoader.Exists("res://модели/квартира/циферблат.png")
                ? GD.Load<Texture2D>("res://модели/квартира/циферблат.png") : null;
        AddChild(new MeshInstance3D
        {
            Name = "циферблат",
            Mesh = new QuadMesh { Size = new Vector2(0.24f, 0.24f) },
            Position = new Vector3(0, 0.01f, 0.002f),
            MaterialOverride = т is null
                ? new StandardMaterial3D { AlbedoColor = new Color("#e8dcbe") }
                : new StandardMaterial3D
                {
                    AlbedoTexture = т,
                    Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor,
                    Roughness = 0.9f,
                },
        });

        _часовая = Стрелка(чёрный, 0.065f, 0.012f, 0.006f);
        _минутная = Стрелка(чёрный, 0.098f, 0.008f, 0.008f);

        // маятник: тяга и латунный диск, качается от оси под домиком
        _маятник = new Node3D { Name = "маятник", Position = new Vector3(0, -0.16f, 0.006f) };
        AddChild(_маятник);
        var тяга = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.006f, 0.34f, 0.003f) },
            Position = new Vector3(0, -0.17f, 0),
            MaterialOverride = латунь,
        };
        _маятник.AddChild(тяга);
        _маятник.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.034f, BottomRadius = 0.034f, Height = 0.006f },
            Position = new Vector3(0, -0.34f, 0),
            RotationDegrees = new Vector3(90, 0, 0),
            MaterialOverride = латунь,
        });

        // гири на цепочках — шишками, за маятником
        foreach (var (x, низ) in new[] { (-0.055f, -0.62f), (0.055f, -0.5f) })
        {
            float длина = -0.17f - низ;
            Ящик(чёрный, new Vector3(0.004f, длина, 0.004f), new Vector3(x, -0.17f - длина / 2, -0.03f));
            AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.016f, BottomRadius = 0.024f, Height = 0.1f },
                Position = new Vector3(x, низ - 0.05f, -0.03f),
                MaterialOverride = тёмное,
            });
        }
        Час(10.1);
        // тик-так — тихо, слышно только в комнате; запись под ход маятника
        _тик = Звуки.Точка(this, "тиканье", Vector3.Zero, громкость: -22f, размер: 0.6f, дальше_не: 5f, петля: true);
        _тик.Play();
    }

    /// <summary>Поставить стрелки: <paramref name="час"/> — от полуночи,
    /// с долями (13.5 — половина второго).</summary>
    public void Час(double час)
    {
        if (_часовая is null || !Идут)
            return;
        double ч = ((час % 12) + 12) % 12;
        double м = (час - System.Math.Floor(час)) * 60.0;
        _часовая.Rotation = new Vector3(0, 0, -(float)(ч / 12.0 * Mathf.Tau));
        _минутная.Rotation = new Vector3(0, 0, -(float)(м / 60.0 * Mathf.Tau));
    }

    public override void _Process(double delta)
    {
        _t += delta;
        // встали — маятник затухает за несколько качаний, пошли — раскачивается снова
        _размах = Mathf.MoveToward(_размах, Идут ? РАЗМАХ : 0f, (float)delta * 0.05f);
        _маятник.Rotation = new Vector3(0, 0, _размах * Mathf.Sin((float)(_t / ПЕРИОД * Mathf.Tau)));
    }

    private MeshInstance3D Ящик(StandardMaterial3D м, Vector3 размер, Vector3 где)
    {
        var я = new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где, MaterialOverride = м };
        AddChild(я);
        return я;
    }

    private Node3D Стрелка(StandardMaterial3D м, float длина, float ширина, float над)
    {
        var ось = new Node3D { Position = new Vector3(0, 0.01f, над) };
        AddChild(ось);
        ось.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(ширина, длина, 0.002f) },
            Position = new Vector3(0, длина / 2 - 0.012f, 0),
            MaterialOverride = м,
        });
        return ось;
    }
}
