// Краска из баллончика на стене (F2 № 51 и 38, 26.12.2026). Картинка — где краска (`data/граффити.json`,
// `конвейер/граффити_кодом.py`), цвет — здесь. На ровной стене — лист у стены; на заборе — тот же забор
// вторым слоем (`MaterialOverlay`): краска ложится на ромбы, а не висит перед ними.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private const string ГРАФФИТИ = "res://модели/граффити/";

    /// <summary>on_wall = 1 — место по миру (забор стоит вдоль x, лицом к +Z), 0 — по самому листу.</summary>
    private const string СТРУЯ = """
        shader_type spatial;
        render_mode blend_mix, depth_draw_never, cull_back, specular_disabled;
        uniform sampler2D paint : filter_linear_mipmap, repeat_disable;
        uniform vec3 ink : source_color = vec3(0.1);
        uniform vec2 from = vec2(0.0);
        uniform vec2 size = vec2(1.0);
        uniform float on_wall = 0.0;
        varying vec3 place;
        varying vec3 side;
        void vertex() {
            place = mix(VERTEX, (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz, on_wall);
            side = mix(NORMAL, (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz, on_wall);
        }
        void fragment() {
            vec2 uv = vec2(place.x - from.x, from.y - place.y) / size;
            if (uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0 || normalize(side).z < 0.15) discard;
            ALPHA = texture(paint, uv).r;
            ALBEDO = ink;
            ROUGHNESS = 0.85;
        }
        """;

    private static Shader? _баллон;
    private static readonly Dictionary<string, ImageTexture> _краска_картинки = new(StringComparer.Ordinal);

    /// <summary>Картинка с уменьшенными копиями: издали мелкие подтёки иначе мерцают.</summary>
    private static ImageTexture? Краска_картинка(string файл)
    {
        if (_краска_картинки.TryGetValue(файл, out var есть) && IsInstanceValid(есть))
            return есть;
        if (!ResourceLoader.Exists(ГРАФФИТИ + файл + ".png") || GD.Load<Texture2D>(ГРАФФИТИ + файл + ".png")?.GetImage() is not { } к)
        {
            GD.PrintErr($"нет надписи {файл}.png");
            return null;
        }
        if (к.IsCompressed())
            к.Decompress();
        к.GenerateMipmaps();
        return _краска_картинки[файл] = ImageTexture.CreateFromImage(к);
    }

    private static ShaderMaterial Струя(ImageTexture картинка, string цвет, Vector2 откуда, Vector2 размер, bool по_миру)
    {
        var м = new ShaderMaterial { Shader = _баллон ??= new Shader { Code = СТРУЯ } };
        м.SetShaderParameter("paint", картинка);
        м.SetShaderParameter("ink", new Color(цвет));
        м.SetShaderParameter("from", откуда);
        м.SetShaderParameter("size", размер);
        м.SetShaderParameter("on_wall", по_миру ? 1f : 0f);
        return м;
    }

    /// <summary>Надпись листом у ровной стены: серединой в нуле, лицом к +Z; рост — прописной буквы, м.</summary>
    private static MeshInstance3D? Набрызгать(string файл, string цвет, float буква)
    {
        if (Краска_картинка(файл) is not { } к)
            return null;
        var р = new Vector2(к.GetWidth(), к.GetHeight()) * Граффити.Метров_в_точке(буква);
        return new MeshInstance3D
        {
            Name = "граффити", Mesh = new QuadMesh { Size = р }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = Струя(к, цвет, new Vector2(-р.X, р.Y) / 2, р, по_миру: false),
        };
    }
}
