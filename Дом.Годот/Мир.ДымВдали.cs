// Дым за городом в прологе (автор 24.12: «выглянул в окно, я как игрок ничего
// не увидел, а персонаж говорил про дым»). Столб ставится туда, куда смотрит окно,
// у которого стоит герой, — выше крыш напротив и без тумана: сквозь пелену его
// было бы не разглядеть. Цвет — не дымный: с зеленью, снизу зарево.

using System.Linq;
using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private Node3D? _дым_вдали;

    /// <summary>Как далеко и как высоко стоит дым, м: дом напротив закрывает из окна
    /// всё, что ниже градусов двадцати, — столб выше.</summary>
    private const float ДЫМ_ДАЛЬ = 95f, ДЫМ_ВЫСОТА = 80f;

    /// <summary>Куда смотреть на дым; его нет — некуда.</summary>
    public Vector3? Дым_где => _дым_вдали is { } д && IsInstanceValid(д) ? д.GlobalPosition + Vector3.Up * (ДЫМ_ВЫСОТА * 0.5f) : null;

    /// <summary>Встать у своего окна, ближнего к <paramref name="где"/>: в шаге от стекла, лицом к нему.</summary>
    public (Vector3 где, Vector3 лицом)? У_своего_окна(Vector3 где)
    {
        if (_свои_окна.Count == 0)
            return null;
        // ближнее — по дороге, а не по прямой: окно за стеной «ближе», а идти к нему
        // через две комнаты; и «внутрь» — от стены, а не от того, где герой стоит (24.12)
        var окно = _свои_окна.MinBy(о => Дорога_к_окну(где, о));
        var внутрь = _окна_внутрь[окно];
        return ((окно + внутрь * У_ОКНА) with { Y = где.Y }, (окно - внутрь * 2f) with { Y = где.Y });
    }

    /// <summary>Сколько идти до места у окна; сетки или пути нет — по прямой.</summary>
    private float Дорога_к_окну(Vector3 где, Vector3 окно)
    {
        var место = (окно + _окна_внутрь[окно] * У_ОКНА) with { Y = где.Y };
        if (место.DistanceTo(где) < 1f || _навигация?.Путь(где, место) is not { } путь)
            return место.DistanceTo(где);
        float м = 0;
        for (int i = 1; i < путь.Length; i++)
            м += путь[i].DistanceTo(путь[i - 1]);
        return м;
    }

    /// <summary>Проба: своё окно — где, куда от него комната, сколько до него идти и докуда сетка.</summary>
    public string Окна_пробе(Vector3 где) => string.Join(" | ", _свои_окна.Select(о =>
    {
        var место = (о + _окна_внутрь[о] * У_ОКНА) with { Y = где.Y };
        var путь = _навигация?.Путь(где, место);
        return $"{о} внутрь {_окна_внутрь[о]}: место {место}, дорога {Дорога_к_окну(где, о):0.0}, путь "
               + (путь is null ? "нет" : string.Join(" ", путь.Select(т => $"({т.X:0.0};{т.Z:0.0})")));
    }));

    /// <summary>Шаг от стекла: батарея под окном и плечи.</summary>
    private const float У_ОКНА = 0.62f;

    /// <summary>Глаз за стеклом своего окна, ближнего к <paramref name="где"/>: снаружи рамы, у левой створки.</summary>
    public Vector3? Стекло_у(Vector3 где)
    {
        if (У_своего_окна(где) is not { } у)
            return null;
        var окно = _свои_окна.MinBy(о => о.DistanceSquaredTo(у.где));
        var наружу = ((у.лицом - у.где) with { Y = 0 }).Normalized();
        return окно + наружу * 0.22f + new Vector3(наружу.Z, 0, -наружу.X) * 0.3f + Vector3.Up * 0.25f;
    }

    /// <summary>Поставить дым за окном, у которого стоит герой (<paramref name="глаз"/>);
    /// уже стоит — пусть стоит.</summary>
    public void Дым_вдали(Vector3 глаз)
    {
        if (Дым_где is not null || _свои_окна.Count == 0)
            return;
        var окно = _свои_окна.MinBy(о => о.DistanceSquaredTo(глаз));
        var туда = new Vector3(окно.X - глаз.X, 0, окно.Z - глаз.Z);
        // наружу — по оси стены, в которой окно
        туда = Mathf.Abs(туда.X) > Mathf.Abs(туда.Z) ? new Vector3(Mathf.Sign(туда.X), 0, 0) : new Vector3(0, 0, Mathf.Sign(туда.Z));
        var д = new Node3D { Name = "дым_вдали", Position = new Vector3(окно.X, 0, окно.Z) + туда * ДЫМ_ДАЛЬ };
        var цвет = new Gradient();
        цвет.SetColor(0, new Color("#c08a4a", 0f));
        цвет.SetColor(1, new Color("#8fa39a", 0f));
        цвет.AddPoint(0.06f, new Color("#8a6a3a", 0.8f));
        цвет.AddPoint(0.22f, new Color("#33473a", 0.92f));
        цвет.AddPoint(0.7f, new Color("#4a6355", 0.7f));
        var рост = new Curve { MaxValue = 4f };
        рост.AddPoint(new Vector2(0, 0.7f));
        рост.AddPoint(new Vector2(1, 3.4f));
        var вбок = new Vector3(туда.Z, 0, -туда.X);
        д.AddChild(new CpuParticles3D
        {
            Name = "столб", Amount = 120, Lifetime = 20, Preprocess = 20,
            Direction = Vector3.Up + вбок * 0.12f, Spread = 5, InitialVelocityMin = 3.6f, InitialVelocityMax = 4.4f,
            Gravity = вбок * 0.05f, ScaleAmountMin = 0.8f, ScaleAmountMax = 1.3f, ScaleAmountCurve = рост, ColorRamp = цвет,
            AngleMin = 0, AngleMax = 360, AngularVelocityMin = -8, AngularVelocityMax = 8,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new QuadMesh
            {
                Size = new Vector2(8f, 8f),
                Material = new StandardMaterial3D
                {
                    AlbedoTexture = Пятно(), VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, DisableFog = true,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                },
            },
        });
        AddChild(д);
        _дым_вдали = д;
    }

    /// <summary>Снять дым: новый день, новая жизнь.</summary>
    public void Дым_вдали_убрать()
    {
        if (_дым_вдали is { } д && IsInstanceValid(д))
            д.QueueFree();
        _дым_вдали = null;
    }

    /// <summary>Дверь квартиры на высоте глаз — на неё смотрят (`смотреть: дверь:N`).</summary>
    public Vector3? Дверь_лицо(int квартира)
        => _двери.FirstOrDefault(д => д.квартира == квартира) is { узел: not null } д && IsInstanceValid(д.узел)
           ? д.узел.GlobalPosition with { Y = д.узел.GlobalPosition.Y + 0.35f } : null;
}
