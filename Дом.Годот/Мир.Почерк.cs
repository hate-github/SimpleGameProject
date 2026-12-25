// Написанное от руки (25.12.2026). Записка на двери висела буквами в воздухе, а мел, маркер и
// объявление были одним экранным шрифтом. Теперь буквы — почерком (`Стиль.Почерк`) и сеткой, а не
// подписью: краска лежит на стене, темнеет вместе с ней и крошится, как мел; бумага — листок
// из тетради на синей изоленте, с отставшим углом. Размеры и место — `Дом.Экран/Почерк.cs`.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private const string КРОШКА = """
        shader_type spatial;
        render_mode cull_disabled, specular_disabled;
        uniform vec3 ink : source_color = vec3(1.0);
        uniform float holes = 0.0;
        uniform float grain = 90.0;
        varying vec3 spot;
        float dice(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float cloud(vec2 p) {
            vec2 i = floor(p), f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(dice(i), dice(i + vec2(1.0, 0.0)), f.x), mix(dice(i + vec2(0.0, 1.0)), dice(i + vec2(1.0, 1.0)), f.x), f.y);
        }
        void vertex() { spot = VERTEX; }
        void fragment() {
            float n = cloud(spot.xy * grain) * 0.6 + cloud(spot.xy * grain * 0.23 + 7.0) * 0.4;
            if (n < holes) discard;
            ALBEDO = ink * (0.86 + 0.28 * n);
            ROUGHNESS = 1.0;
        }
        """;

    private static Shader? _крошка;
    private static readonly Dictionary<(Писано чем, string цвет), ShaderMaterial> _чернила = new();

    private static ShaderMaterial Чернила(Писано чем, string цвет)
    {
        if (_чернила.TryGetValue((чем, цвет), out var есть) && IsInstanceValid(есть))
            return есть;
        var м = new ShaderMaterial { Shader = _крошка ??= new Shader { Code = КРОШКА } };
        м.SetShaderParameter("ink", new Color(цвет));
        м.SetShaderParameter("holes", чем switch { Писано.МЕЛ => 0.36f, Писано.КРАСКА => 0.24f, Писано.МАРКЕР => 0.12f, _ => 0f });
        return _чернила[(чем, цвет)] = м;
    }

    /// <summary>Написанное: буквы сеткой, серединой в нуле, лицом к +Z; рост — прописной буквы, в метрах.</summary>
    internal static MeshInstance3D Написать(string текст, Писано чем, string цвет, float рост, float ширина = 0, Font? буквами = null)
    {
        const int КЕГЛЬ = 48;
        float точка = рост / (Почерк.ПРОПИСНАЯ * КЕГЛЬ);
        var сетка = new TextMesh
        {
            Text = текст,
            Font = буквами ?? Стиль.Почерк(чем != Писано.РУЧКА),
            FontSize = КЕГЛЬ,
            PixelSize = точка,
            Depth = 0,
            CurveStep = 4,
            Width = ширина > 0 ? ширина / точка : 500,
            AutowrapMode = ширина > 0 ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
        };
        return new MeshInstance3D
        {
            Mesh = сетка, MaterialOverride = Чернила(чем, цвет), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Name = "написано",
        };
    }

    private static float Ширина_слова(string слово, bool жирно)
        => Стиль.Почерк(жирно).GetStringSize(слово, HorizontalAlignment.Left, -1, 64).X / 64f;

    private static ArrayMesh? _листок_сетка;
    private static StandardMaterial3D? _листок_краска, _изолента;

    /// <summary>Листок: нижние углы отстали, середина чуть горбом.</summary>
    private static ArrayMesh Листок_сетка()
    {
        if (_листок_сетка is not null)
            return _листок_сетка;
        const int Ш = 10, В = 8;
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        ст.SetSmoothGroup(0);
        for (int j = 0; j <= В; j++)
            for (int i = 0; i <= Ш; i++)
            {
                float u = i / (float)Ш, v = j / (float)В;
                float правый = Mathf.Max(0, u + v - 1.45f), левый = Mathf.Max(0, 1 - u + v - 1.7f);
                float z = 0.16f * правый * правый + 0.2f * левый * левый + 0.004f * Mathf.Sin(u * Mathf.Pi) * v;
                ст.SetUV(new Vector2(u, v));
                ст.AddVertex(new Vector3((u - 0.5f) * Почерк.ЛИСТ_Ш, (0.5f - v) * Почерк.ЛИСТ_В, z));
            }
        for (int j = 0; j < В; j++)
            for (int i = 0; i < Ш; i++)
            {
                int а = j * (Ш + 1) + i, б = а + 1, в = а + Ш + 1, г = в + 1;
                foreach (int n in new[] { а, б, г, а, г, в })
                    ст.AddIndex(n);
            }
        ст.GenerateNormals();
        return _листок_сетка = ст.Commit();
    }

    /// <summary>Листок на изоленте, с написанным ручкой: лицом к +Z, спиной на нуле.</summary>
    private static Node3D Листок(string текст)
    {
        _листок_краска ??= new StandardMaterial3D
        {
            AlbedoTexture = GD.Load<Texture2D>("res://модели/дом/отделка/notepaper.jpg"),
            Roughness = 1f, MetallicSpecular = 0.1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        _изолента ??= Материал(new Color("#1f3f7d"), 0.45f);
        var лист = new Node3D();
        лист.AddChild(new MeshInstance3D { Mesh = Листок_сетка(), MaterialOverride = _листок_краска, Name = "листок" });
        foreach (int с in new[] { -1, 1 })
            лист.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.085f, 0.022f, 0.002f) },
                MaterialOverride = _изолента,
                Position = new Vector3(с * (Почерк.ЛИСТ_Ш / 2 - 0.02f), Почерк.ЛИСТ_В / 2 - 0.012f, 0.003f),
                RotationDegrees = new Vector3(0, 0, с > 0 ? -38 : 44),
            });
        float ш = Почерк.ЛИСТ_Ш - 2 * Почерк.ПОЛЕ, в = Почерк.ЛИСТ_В - 2 * Почерк.ПОЛЕ;
        float рост = Почерк.Рост(текст, ш, в, Почерк.РОСТ_ОТ, Почерк.РОСТ_ДО, с => Ширина_слова(с, true));
        var буквы = Написать(текст, Писано.РУЧКА, "#23243a", рост, ш, Стиль.Почерк(жирно: true));
        буквы.Position = new Vector3(0, 0.005f, 0.0065f);
        лист.AddChild(буквы);
        return лист;
    }

    private readonly Dictionary<int, (string что, Node3D узел)> _записки = new();

    /// <summary>
    /// Что написано на дверях: мел — прямо по двери, бумага — листком.
    /// Решает `Дом.Экран.Беседы.Записки`; здесь только лепят.
    /// </summary>
    public void Записки(IReadOnlyList<Записка> что)
    {
        var по_номеру = что.ToDictionary(з => з.квартира);
        foreach (var д in _двери)
        {
            по_номеру.TryGetValue(д.квартира, out var з);
            string ключ = з is null ? "" : $"{з.чем} {з.текст}";
            if (_записки.TryGetValue(д.квартира, out var прежняя))
            {
                if (прежняя.что == ключ && IsInstanceValid(прежняя.узел))
                    continue;
                if (IsInstanceValid(прежняя.узел))
                    прежняя.узел.QueueFree();
                _записки.Remove(д.квартира);
            }
            if (з is null || !IsInstanceValid(д.узел))
                continue;
            bool мел = з.чем == Чем.МЕЛ;
            var узел = мел
                ? Написать(з.текст, Писано.МЕЛ, "#e6e1d4",
                           Почерк.Рост(з.текст, Почерк.МЕЛ_Ш, Почерк.МЕЛ_В, 0.03f, Почерк.МЕЛ_РОСТ, с => Ширина_слова(с, true)), Почерк.МЕЛ_Ш)
                : Листок(з.текст);
            узел.Name = "записка";
            узел.Position = new Vector3(д.в_дом * (д.лицо + (мел ? 0.012f : 0.004f)), Почерк.ЛИСТ_Y, 0);
            узел.RotationDegrees = new Vector3(0, д.в_дом * 90, Почерк.Криво(д.квартира));
            д.узел.AddChild(узел);
            _записки[д.квартира] = (ключ, узел);
        }
    }
}
