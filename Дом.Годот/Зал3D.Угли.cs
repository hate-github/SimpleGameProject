// Угли зала (25.12.2026, замечания автора № 51 и 55: «сами угольки переработать, неправильно
// смотрятся в чаше» — были кубики; «сделать анимацию, что он прибавляет, огонь вспыхивает»).
//
// Куча на дне чаши и отломки по одному — модели `конвейер/угли_кодом.py`: в цвете вершин у них
// накал куска (R), высота над золой (G) и «это зола» (B). Жар рисует шейдер: горит в щелях между
// кусками и трещинами по ним, сверху — чёрное и пепел. Тем же шейдером горят угли в горсти
// и те, что летят.

using Godot;
using Дом.Ядро;
using Дом.Экран;

namespace Дом.Годот;

public partial class Зал3D
{
    private const string ЖАР = @"
shader_type spatial;
uniform float t = 0.0;
uniform float heat = 1.0;
uniform float own = 0.0;          // свой накал отломка; у кучи он в вершинах
uniform vec3 tint : source_color = vec3(1.0, 0.36, 0.08);
varying vec3 at;
varying vec4 v;
float h(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
float n(vec3 p) { vec3 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
	return mix(mix(mix(h(i), h(i+vec3(1,0,0)), f.x), mix(h(i+vec3(0,1,0)), h(i+vec3(1,1,0)), f.x), f.y),
	           mix(mix(h(i+vec3(0,0,1)), h(i+vec3(1,0,1)), f.x), mix(h(i+vec3(0,1,1)), h(i+vec3(1,1,1)), f.x), f.y), f.z); }
void vertex() { at = VERTEX; v = COLOR; }
void fragment() {
	float k = v.r + own, up = v.g, bed = step(0.5, v.b);
	vec3 up_v = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	float big = n(at * 34.0 + k * 9.0), small = n(at * 95.0 + k * 17.0);
	// трещины по обугленному: горят тонко
	float crack = smoothstep(0.86, 0.98, 1.0 - abs(n(at * 52.0 + k * 31.0) * 2.0 - 1.0));
	float breath = 0.5 + 0.5 * sin(t * (0.7 + k) + k * 40.0 + big * 3.0);
	// чем ниже в куче и чем накалённее кусок — тем он горячее
	float hot = big * 0.55 + (1.0 - up) * 0.42 + k * 0.38 + breath * 0.12 - 0.66 + 0.10 * heat;
	hot = clamp(smoothstep(0.0, 0.42, hot) + crack * (0.35 + 0.5 * k), 0.0, 1.0);
	hot = mix(hot, smoothstep(0.34, 0.74, big * 0.7 + small * 0.3 + k * 0.5), bed);
	float ash = smoothstep(0.25, 0.85, up_v.y) * smoothstep(0.42, 0.66, small) * (1.0 - hot);
	ALBEDO = mix(mix(vec3(0.018, 0.013, 0.011), vec3(0.17, 0.155, 0.145), ash), vec3(0.10, 0.085, 0.078), bed * (1.0 - hot) * 0.7);
	ROUGHNESS = 1.0;
	vec3 glow = mix(tint * 0.30, tint, smoothstep(0.0, 0.55, hot));
	glow = mix(glow, tint * 0.25 + vec3(0.78, 0.66, 0.36) * (0.4 + tint.r * 0.6), smoothstep(0.62, 1.0, hot));
	EMISSION = glow * hot * heat;
}";

    private static Shader? _шейдер_жара;
    private static ArrayMesh[]? _отломки;
    private static Mesh? _куча;

    private static ShaderMaterial Жар(Color цвет, float свой, float сила)
    {
        var м = new ShaderMaterial { Shader = _шейдер_жара ??= new Shader { Code = ЖАР } };
        м.SetShaderParameter("tint", цвет);
        м.SetShaderParameter("own", свой);
        м.SetShaderParameter("heat", сила);
        return м;
    }

    /// <summary>Отдельные отломки: в горсти и в полёте.</summary>
    internal static ArrayMesh[] Отломки => _отломки ??= Меши("res://модели/зал/Embers.glb");

    private static ArrayMesh[] Меши(string файл)
    {
        var @out = new List<ArrayMesh>();
        if (ResourceLoader.Exists(файл) && GD.Load<PackedScene>(файл)?.Instantiate() is Node3D с)
        {
            foreach (var м in с.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                if (м.Mesh is ArrayMesh a)
                    @out.Add(a);
            с.Free();
        }
        if (@out.Count == 0)
            throw new System.InvalidOperationException($"{файл}: нет углей — собери `конвейер/угли_кодом.py` и сделай --import");
        return @out.ToArray();
    }

    /// <summary>Каким отломок горит: <paramref name="жар"/> — от чуть тлеющего до белого.</summary>
    internal static ShaderMaterial Уголь_горит(float жар = 1.1f) => Жар(new Color("#ff5a14"), Mathf.Clamp(жар * 0.55f - 0.5f, -0.5f, 0.45f), 0.6f + жар);

    /// <summary>Куча углей в чаше.</summary>
    private static MeshInstance3D Куча(Навык н, int i, out ShaderMaterial жар)
    {
        жар = Жар(н == Навык.КАРМАН ? new Color("#8a86a4") : new Color("#ff5a14"), 0f, 1f);
        return new MeshInstance3D
        {
            Name = "угли", Mesh = _куча ??= Меши("res://модели/зал/EmberBed.glb")[0], MaterialOverride = жар,
            Position = new Vector3(0, Зал.ЧАША_ВЕРХ, 0), Rotation = new Vector3(0, 1.9f * i, 0),
        };
    }

    // ------------------------------------------------------------- глаз прибавил

    /// <summary>Глаз прибавляет сам: из зрачка — струя искр, дугой в чашу. Последняя
    /// упала — <paramref name="упало"/>.</summary>
    public void Прибавить(Навык н, System.Action упало)
    {
        int i = _огни.FindIndex(о => о.навык == н);
        var куда = Жерло(i) - GlobalPosition;
        var от = _глаз_меш.Position + new Vector3(0, -0.4f, 0.6f);
        var м = Жар(_огни[i].ядро, 0.45f, 2.4f);
        const int ИСКР = 44;
        for (int k = 0; k < ИСКР; k++)
        {
            var у = new MeshInstance3D
            {
                Mesh = Отломки[k % Отломки.Length], MaterialOverride = м, Visible = false, Scale = Vector3.One * _бросок.RandfRange(2.4f, 5.2f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(у);
            _летят.Add(new Летит
            {
                что = у, от = от + new Vector3(_бросок.RandfRange(-0.5f, 0.5f), _бросок.RandfRange(-0.3f, 0.3f), 0),
                к = куда + new Vector3(_бросок.RandfRange(-0.16f, 0.16f), 0, _бросок.RandfRange(-0.16f, 0.16f)),
                t = -k * 0.024f, длина = 0.95f + _бросок.RandfRange(-0.08f, 0.10f), дуга = _бросок.RandfRange(0.9f, 1.7f),
                упал = k == ИСКР - 1 ? упало : null,
            });
        }
    }

    /// <summary>В темноте, до первого броска: краска искр собирается при первом показе.</summary>
    public void Прогреть_сноп()
    {
        if (_огни.Count > 0)
            Сноп(_огни[0], 0.1f);
    }

    /// <summary>Сноп искр из чаши — раз, когда она вспыхнула.</summary>
    private void Сноп(ШагиОгня о, float сила)
    {
        if (о.пламя_где is not { } где)
            return;
        var и = Искры();
        и.Name = "сноп";
        и.OneShot = true;
        и.Explosiveness = 0.85f;
        и.Amount = (int)(34 * сила);
        и.Lifetime = 1.5f;
        и.InitialVelocityMin = 1.4f * сила;
        и.InitialVelocityMax = 3.6f * сила;
        и.Gravity = new Vector3(0, -2.4f, 0);
        // без глубины: иначе контур рисунка обводит каждую искру поверх огня чёрным кольцом
        var м = Точкой(о.ядро);
        м.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        м.DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled;
        и.Mesh = new QuadMesh { Size = Vector2.One * 0.020f, Material = м };
        и.Finished += и.QueueFree;
        где.AddChild(и);
        и.Restart();
    }
}
