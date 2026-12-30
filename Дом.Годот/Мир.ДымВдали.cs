// Дым за городом в прологе (автор 24.12: «выглянул в окно, я как игрок ничего
// не увидел, а персонаж говорил про дым»; 26.12, F2 № 58: стоял за домом напротив, а горит на
// «Векторе-3»). Где он — `Дом.Экран/ДымЗавода.cs`: далеко, справа, из-за своего дома. Полоса
// с нарисованной струёй, без тумана места: дымка — в самой краске.

using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private Node3D? _дым_вдали;

    /// <summary>Куда смотреть на дым; его нет — некуда. Чуть ниже середины струи: в кадре остаются крыши.</summary>
    public Vector3? Дым_где
    {
        get
        {
            if (_дым_вдали is not { } д || !IsInstanceValid(д))
                return null;
            var (x, z) = ДымЗавода.Струя(ДымЗавода.ГЛЯДЯТ);
            return new Vector3(x, ДымЗавода.ВЫСОТА * 0.27f, z);
        }
    }

    /// <summary>Куда поворачивается сам герой у окна: вправо, но не в стену — остальное доделает
    /// взгляд от стекла (`ДомУзел.Выглянуть.cs`).</summary>
    public Vector3? Дым_вполоборота(Vector3 глаз)
        => Дым_где is { } дым && У_своего_окна(глаз) is { } у
           ? глаз + ((у.лицом - у.где) with { Y = 0 }).Normalized() + ((дым - глаз) with { Y = 0 }).Normalized() * 0.6f : null;

    /// <summary>Встать у своего окна, ближнего к <paramref name="где"/>: в шаге от стекла, лицом к нему.
    /// <paramref name="в_комнате"/> — только у окна комнаты: из него дует.</summary>
    public (Vector3 где, Vector3 лицом)? У_своего_окна(Vector3 где, bool в_комнате = false)
    {
        if (_свои_окна.Count == 0)
            return null;
        // ближнее — по дороге, а не по прямой: окно за стеной «ближе», а идти к нему
        // через две комнаты; и «внутрь» — от стены, а не от того, где герой стоит (24.12)
        var окно = в_комнате && _номера_окон.IndexOf(0) is >= 0 and var комнатное ? _свои_окна[комнатное]
                 : _свои_окна.MinBy(о => Дорога_к_окну(где, о));
        var внутрь = _окна_внутрь[окно];
        var место = (окно + внутрь * У_ОКНА) with { Y = где.Y };
        // напротив окна может стоять шкаф или стул: встать рядом, а не упереться и ждать, пока поставят (29.12, проба;
        // F2 31.12, № 14: ближе 0.7 м места не было, и сцена ставила героя на стул)
        if (_навигация is { готова: true } сетка && сетка.На_сетке(место) is var рядом && рядом.DistanceTo(место) is > 0.05f and < 1.8f)
            место = рядом with { Y = где.Y };
        return (место, (окно - внутрь * 2f) with { Y = где.Y });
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

    /// <summary>Глаз у стекла своего окна, ближнего к <paramref name="где"/>: в комнате, у левой створки, лбом к раме.
    /// Наружу не выходит (F2 29.12, № 20: «не нравится, что камера героя вылетает из окна»).</summary>
    public Vector3? Стекло_у(Vector3 где)
    {
        if (У_своего_окна(где) is not { } у)
            return null;
        var окно = _свои_окна.MinBy(о => о.DistanceSquaredTo(у.где));
        var наружу = ((у.лицом - у.где) with { Y = 0 }).Normalized();
        return окно - наружу * У_СТЕКЛА + new Vector3(наружу.Z, 0, -наружу.X) * 0.52f + Vector3.Up * 0.25f;
    }

    /// <summary>Сколько от глаза до стекла: ближе — в кадре уже не окно, а двор.</summary>
    private const float У_СТЕКЛА = 0.10f;

    /// <summary>Стёкла своих окон: лбом к стеклу мути на нём не видно (<paramref name="доля"/> — 1 у самого стекла).</summary>
    public void Стёкла_чище(float доля)
    {
        foreach (var с in _стёкла_своих)
            if (IsInstanceValid(с))
            {
                с.Transparency = доля;
                с.Visible = доля < 0.97f;
            }
    }

    private readonly List<MeshInstance3D> _стёкла_своих = new();

    /// <summary>Струя: клубы, что ползут по ветру, сверху светлее, к концу редеет. Цвет — «странный»:
    /// грязно-жёлтый с зеленью; дымка даль съедает сама (доля прозрачности).</summary>
    private const string СТРУЯ_ДЫМА = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;
        uniform vec3 dark : source_color;
        uniform vec3 light : source_color;
        float h(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5); }
        float n(vec2 p) {
            vec2 i = floor(p), f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(h(i), h(i + vec2(1.0, 0.0)), f.x), mix(h(i + vec2(0.0, 1.0)), h(i + vec2(1.0, 1.0)), f.x), f.y);
        }
        float puff(vec2 p) { return n(p) * 0.5 + n(p * 2.1 + 3.7) * 0.27 + n(p * 4.3 + 9.1) * 0.15 + n(p * 8.9) * 0.08; }
        void fragment() {
            float u = UV.x, v = 1.0 - UV.y;
            vec2 p = vec2(u * 2.8 - TIME * 0.014, v);
            float axis = 0.06 + 0.8 * u + (n(vec2(u * 7.0 - TIME * 0.03, 1.0)) - 0.5) * 0.1;
            float wide = 0.06 + 0.42 * u;
            float w = puff(p * 3.0);
            float big = n(p * 6.0 + w) * 0.55 + n(p * 13.0 + vec2(w * 2.0, 0.0)) * 0.3;
            float k = big + n(p * 27.0) * 0.15;
            // свет сверху: клуб сравнивается с тем, что чуть выше
            vec2 q = p + vec2(0.012, 0.03);
            float over = n(q * 6.0 + w) * 0.55 + n(q * 13.0 + vec2(w * 2.0, 0.0)) * 0.3;
            float d = 1.0 - abs(v - axis) / wide + (k - 0.5) * 1.9;
            float up = clamp((v - axis) / wide * 0.4 + 0.5 + (big - over) * 2.2, 0.0, 1.0);
            ALBEDO = mix(dark, light, smoothstep(0.1, 0.9, up));
            ALPHA = smoothstep(0.05, 0.55, d) * (0.95 - 0.95 * smoothstep(0.25, 0.95, u)) * smoothstep(0.0, 0.04, v) * smoothstep(1.0, 0.9, v);
        }
        """;

    /// <summary>Поставить дым над городом; уже стоит — пусть стоит.</summary>
    public void Дым_вдали()
    {
        if (Дым_где is not null)
            return;
        var (x, z0) = ДымЗавода.Струя(ДымЗавода.ОТ);
        float z1 = ДымЗавода.Струя(ДымЗавода.ДО).z, верх = ДымЗавода.ВЫСОТА;
        var лист = new SurfaceTool();
        лист.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (z, y, uv) in new[] { (z0, 0f, new Vector2(0, 1)), (z0, верх, new Vector2(0, 0)), (z1, верх, new Vector2(1, 0)), (z1, 0f, new Vector2(1, 1)) })
        {
            лист.SetUV(uv);
            лист.AddVertex(new Vector3(x, y, z));
        }
        foreach (int i in new[] { 0, 1, 2, 0, 2, 3 })
            лист.AddIndex(i);
        var краска = new ShaderMaterial { Shader = new Shader { Code = СТРУЯ_ДЫМА } };
        краска.SetShaderParameter("dark", new Color("#4d4a38"));
        краска.SetShaderParameter("light", new Color("#8c835c"));
        AddChild(_дым_вдали = new MeshInstance3D
        {
            Name = "дым_вдали", Mesh = лист.Commit(), MaterialOverride = краска,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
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
