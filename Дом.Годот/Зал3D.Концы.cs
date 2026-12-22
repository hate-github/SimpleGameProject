// Зал в конце пути (23.12.2026): вторая дверь — без номера, из-под неё свет;
// рассвет, который герой принёс с собой и который гаснет; и огонь, который
// есть, а не греет, — когда рассудок кончился.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Зал3D
{
    public static readonly Vector3 ВТОРАЯ_ГДЕ = new(3.55f, 0, -3.4f);
    private const float ВТОРАЯ_РЫСК = -24f;         // лицом к месту, где стоит герой, и между чаш: за чашей её не видно

    public Предмет Вторая { get; private set; } = null!;
    private Node3D _вторая = null!;
    private OmniLight3D _из_за_двери = null!;
    private CollisionShape3D _вторая_твердь = null!;
    private float _вторая_есть = -1f, _тепло, _остыло, _остыло_цель;

    private void Вторая_построить()
    {
        _вторая = new Node3D { Name = "вторая_дверь", Position = ВТОРАЯ_ГДЕ, RotationDegrees = new Vector3(0, ВТОРАЯ_РЫСК, 0), Visible = false };
        AddChild(_вторая);
        const string МОДЕЛЬ = "res://модели/мебель/door.glb";
        if (ResourceLoader.Exists(МОДЕЛЬ) && GD.Load<PackedScene>(МОДЕЛЬ)?.Instantiate() is Node3D сцена)
        {
            сцена.RotationDegrees = new Vector3(0, -90, 0);
            _вторая.AddChild(сцена);
        }
        // дневной свет — в щель под дверью и по краям полотна
        var день = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("#fff4d2"), DisableFog = true };
        void Щель(Vector3 размер, Vector3 где)
            => _вторая.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где, MaterialOverride = день, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Щель(new Vector3(0.96f, 0.035f, 0.03f), new Vector3(0, 0.02f, -0.05f));
        Щель(new Vector3(1.0f, 0.02f, 0.02f), new Vector3(0, 2.075f, -0.05f));
        foreach (int с in new[] { -1, 1 })
            Щель(new Vector3(0.018f, 2.06f, 0.02f), new Vector3(с * 0.5f, 1.04f, -0.05f));
        _вторая.AddChild(_из_за_двери = new OmniLight3D { Position = new Vector3(0, 0.25f, 0.45f), LightColor = new Color("#ffe9b8"), LightEnergy = 0f, OmniRange = 4.5f, OmniAttenuation = 1.2f });
        var тв = new StaticBody3D { Position = new Vector3(0, 1.03f, 0) };
        тв.AddChild(_вторая_твердь = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.06f, 2.06f, 0.16f) }, Disabled = true });
        _вторая.AddChild(тв);
        Вторая = Предмет.Вокруг(_вторая, new Aabb(new Vector3(-0.5f, 0, -0.1f), new Vector3(1f, 2.05f, 0.2f)), 0.14f, "дверь_жить");
    }

    /// <summary>Рядом с двенадцатой встаёт вторая дверь.</summary>
    public void Вторая_дверь()
    {
        _вторая.Visible = true;
        _вторая_твердь.Disabled = false;
        _вторая_есть = 0f;
        Звуки.Точка(this, "дверь_закрыть", ВТОРАЯ_ГДЕ + Vector3.Up, -10f, 3f).Play();
    }

    public bool Вторая_тут => _вторая_есть >= 0f;
    public Vector3 Вторая_где => GlobalPosition + ВТОРАЯ_ГДЕ + new Vector3(0, 1.1f, 0);

    /// <summary>Герой ещё в рассвете: тёплый воздух, что гаснет за несколько секунд.</summary>
    public void Рассвет() => _тепло = 1f;

    /// <summary>Гула нет, снизу никто не стонет — слушать некого.</summary>
    public void Тихо()
    {
        _гул?.Stop();
        foreach (var д in _души)
            д.Stop();
    }

    /// <summary>Огонь есть, тепла нет: серый. Назад — разгорается своим цветом.</summary>
    public void Не_греет(bool да, bool сразу = false)
    {
        _остыло_цель = да ? 1f : 0f;
        if (сразу)
            _остыло = _остыло_цель;
        Остудить();
    }

    private static Color Серее(Color к, float а)
    {
        float я = к.Luminance;
        return к.Lerp(new Color(я * 0.86f, я * 0.93f, я), а);
    }

    private void Остудить()
    {
        foreach (var о in _огни)
        {
            о.пламя.SetShaderParameter("core", Серее(о.ядро, _остыло));
            о.пламя.SetShaderParameter("mid", Серее(о.тело, _остыло));
            о.пламя.SetShaderParameter("edge", Серее(о.край, _остыло));
            о.пламя.SetShaderParameter("root", Серее(о.корень, _остыло));
            if (о.свет is { } с)
            {
                if (о.цвет.A <= 0f || о.цвет == default)
                    о.цвет = с.LightColor;
                с.LightColor = Серее(о.цвет, _остыло);
            }
        }
    }

    private static readonly Color ВОЗДУХ_СВЕТ = new("#4a2c1e"), ВОЗДУХ_ТУМАН = new("#120805"), УТРО_СВЕТ = new("#e0b277"), УТРО_ТУМАН = new("#8a6238");

    private void Концы_кадр(float dt)
    {
        if (_остыло != _остыло_цель)
        {
            _остыло = Mathf.MoveToward(_остыло, _остыло_цель, dt * 0.6f);
            Остудить();
        }
        if (_тепло > 0f)
        {
            _тепло = Mathf.MoveToward(_тепло, 0f, dt / 7f);
            float т = _тепло * _тепло * (3f - 2f * _тепло);
            Воздух.AmbientLightColor = ВОЗДУХ_СВЕТ.Lerp(УТРО_СВЕТ, т);
            Воздух.AmbientLightEnergy = 1.3f + 0.7f * т;
            Воздух.FogLightColor = Воздух.BackgroundColor = ВОЗДУХ_ТУМАН.Lerp(УТРО_ТУМАН, т);
            if (_тепло <= 0f)
                Воздух.BackgroundColor = new Color("#050302");
        }
        if (_вторая_есть >= 0f)
        {
            _вторая_есть += dt;
            // за дверью кто-то проходит — свет на миг перекрывает
            float мимо = Mathf.PosMod(_вторая_есть, 11f), тень = мимо is > 7f and < 7.9f ? 1f - 0.7f * Mathf.Sin((мимо - 7f) / 0.9f * Mathf.Pi) : 1f;
            _из_за_двери.LightEnergy = 1.9f * Mathf.Min(_вторая_есть / 1.5f, 1f) * тень;
        }
    }
}
