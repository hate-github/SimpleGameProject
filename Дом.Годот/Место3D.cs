// Место, где дома нет, а герой ходит сам (23.12.2026): белое поле и коридор
// за миром (`Поле3D`, `Коридор3D`), колония (`Колония3D`). Стоит далеко от дома,
// воздух — свой, на камеру героя. Ведёт его `ДомУзел.ЗаМиром.cs`.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public abstract partial class Место3D : Node3D
{
    protected const string ОБОИ = "res://модели/квартиры/прихожая_hall_", ДОМ = "res://модели/дом/дом_",
                           МЕБЕЛЬ = "res://модели/мебель/";

    /// <summary>Воздух места — на камеру героя, пока он здесь.</summary>
    public Godot.Environment Воздух { get; protected set; } = null!;
    public abstract МестоЦвета Цвет { get; }
    /// <summary>Где герой встаёт и куда смотрит (рыск, рад).</summary>
    public virtual (Vector3 где, float рыск) Начало => (GlobalPosition + new Vector3(0, 0.05f, 0), 0f);

    protected readonly List<Предмет> _предметы = new();
    /// <summary>Здешняя ли это вещь — и есть ли с ней дело сейчас.</summary>
    public bool Моё(Предмет п) => _предметы.Contains(п) && п.Активен;

    public abstract void Построить();
    public abstract void Кадр(float dt, Герой герой);

    /// <summary>Замолчать: герой уже не здесь, а сам узел ещё не убран.</summary>
    public void Погасить()
    {
        Visible = false;
        foreach (var з in _звуки)
            if (IsInstanceValid(з))
                з.QueueFree();
        _звуки.Clear();
        foreach (var п in _предметы)
            if (IsInstanceValid(п))
                п.Активен = false;
    }

    // -------------------------------------------------------------- кирпичи

    private readonly List<Node> _звуки = new();

    protected AudioStreamPlayer? Гул(string имя, float дб, float высота = 1f)
    {
        if (Звуки.Взять(имя, петля: true) is not { } поток)
            return null;
        var п = new AudioStreamPlayer { Stream = поток, VolumeDb = дб, PitchScale = высота, Bus = Шины.ФОН, Name = "гул_" + имя };
        AddChild(п);
        п.Play((float)GD.RandRange(0.0, 1.0));
        _звуки.Add(п);
        return п;
    }

    protected AudioStreamPlayer3D Точка(string имя, Vector3 где, float дб, float размер, float дальше, bool петля, Node3D? куда = null)
    {
        var п = Звуки.Точка(куда ?? this, имя, где, дб, размер, дальше, петля);
        п.Play();
        _звуки.Add(п);
        return п;
    }

    protected static Godot.Environment Новый_воздух(string фон, string свет, float сила, string туман, float плотность) => new()
    {
        BackgroundMode = Godot.Environment.BGMode.Color,
        BackgroundColor = new Color(фон),
        AmbientLightSource = Godot.Environment.AmbientSource.Color,
        AmbientLightColor = new Color(свет),
        AmbientLightEnergy = сила,
        FogEnabled = true,
        FogLightColor = new Color(туман),
        FogDensity = плотность,
        TonemapMode = Godot.Environment.ToneMapper.Filmic,
    };

    protected static StandardMaterial3D Краска(string цвет, float светит = 0f, float шерох = 0.95f) => new()
    {
        AlbedoColor = new Color(цвет), Roughness = шерох,
        EmissionEnabled = светит > 0f, Emission = new Color(цвет), EmissionEnergyMultiplier = светит,
    };

    /// <summary>Краска с картинкой: плитка — метров на картинку, по осям мира.</summary>
    protected static StandardMaterial3D Плиткой(string путь, float плитка, string оттенок = "#ffffff", float шерох = 0.95f)
    {
        var м = new StandardMaterial3D
        {
            AlbedoColor = new Color(оттенок), Roughness = шерох, Uv1Triplanar = true, Uv1WorldTriplanar = true,
            Uv1Scale = Vector3.One / плитка, TextureFilter = BaseMaterial3D.TextureFilterEnum.NearestWithMipmaps,
        };
        if (ResourceLoader.Exists(путь))
            м.AlbedoTexture = GD.Load<Texture2D>(путь);
        else
            GD.PrintErr($"нет текстуры {путь}");
        return м;
    }

    protected MeshInstance3D Брус(Vector3 размер, Vector3 где, Material м, Node3D? куда = null)
    {
        var б = new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где, MaterialOverride = м };
        (куда ?? this).AddChild(б);
        return б;
    }

    /// <summary>Твёрдость коробками: одно тело на место, форм — сколько нужно.</summary>
    protected StaticBody3D Твердь(Node3D куда, string поверхность, params (Vector3 размер, Vector3 где)[] коробки)
    {
        var т = new StaticBody3D { CollisionLayer = 1, CollisionMask = 0, Name = "твердь" };
        Поверхность.Пометить(т, поверхность);
        foreach (var (размер, где) in коробки)
            т.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = размер }, Position = где });
        куда.AddChild(т);
        return т;
    }

    protected Node3D? Модель(string путь, Vector3 где, float рыск, float мерка = 1f, Node3D? куда = null)
    {
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь)?.Instantiate() is not Node3D м)
        {
            GD.PrintErr($"нет модели {путь}");
            return null;
        }
        var у = new Node3D { Position = где, RotationDegrees = new(0, рыск, 0), Scale = Vector3.One * мерка };
        у.AddChild(м);
        (куда ?? this).AddChild(у);
        return у;
    }
}
