// Маска сварщика (25.12.2026, пересмотр мини-игр, 3.4): горит дуга — на глазах тёмное зелёное
// стекло, свет комнаты гаснет, видно только то, что освещает сама дуга; погасла — маска вверх.
// Стекло и рамка — щит перед камерой объёма, а не рисунок поверх: он ложится под зерно и карточку.

using Godot;

namespace Дом.Годот;

public partial class Стол3D
{
    private MeshInstance3D? _щиток;
    private ShaderMaterial? _стекло;
    private OmniLight3D? _дуга;

    private const string ЩИТОК = @"shader_type spatial;
render_mode unshaded, depth_test_disabled, cull_disabled, shadows_disabled, fog_disabled;
varying vec2 p;
void vertex() { p = VERTEX.xy; }
float window(vec2 q, vec2 b, float r) {
    vec2 d = abs(q) - b + r;
    return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0) - r;
}
void fragment() {
    float d = window(p, vec2(0.118, 0.059), 0.013);
    float rim = 1.0 - smoothstep(0.0, 0.004, abs(d - 0.0035));
    float frame = step(0.0, d);
    ALBEDO = mix(vec3(0.010, 0.075, 0.028), vec3(0.003) + vec3(0.030, 0.034, 0.030) * rim, frame);
    ALPHA = mix(0.50, 1.0, frame);
}";

    /// <summary>
    /// Маска: <paramref name="на"/> — насколько опущена (0 — поднята); <paramref name="дуга"/> — где горит
    /// (в осях доски) или null. Свет комнаты гаснет вместе со стеклом, дуга светит сама; в первый миг,
    /// пока стекло не дошло, она слепит.
    /// </summary>
    public void Маска(float на, Vector3? дуга)
    {
        if (!_готов || на <= 0.001f && дуга is null && _щиток is null)
            return;
        if (_щиток is null)
        {
            _стекло = new ShaderMaterial { Shader = new Shader { Code = ЩИТОК }, RenderPriority = 100 };
            _щиток = new MeshInstance3D
            {
                Mesh = new QuadMesh { Size = new Vector2(0.62f, 0.32f) },
                MaterialOverride = _стекло,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            _камера.AddChild(_щиток);
            _дуга = new OmniLight3D { OmniRange = 1.1f, OmniAttenuation = 1.4f, LightColor = new Color(0.80f, 0.95f, 1f), LightEnergy = 0f, Visible = false };
            _доска.AddChild(_дуга);
        }
        float свет = Mathf.Lerp(1f, 0.07f, на);
        _среда.AmbientLightEnergy = 0.5f * свет;
        _лампа.LightEnergy = 1.15f * свет;
        _сбоку.LightEnergy = 0.45f * свет;
        _щиток.Visible = на > 0.001f;
        // щиток падает сверху: на половине пути рамка уже видна
        _щиток.Position = new Vector3(0, 0.24f * (1f - на), -0.25f);
        _дуга!.Visible = дуга is not null;
        if (дуга is { } где)
        {
            _дуга.Position = где + new Vector3(0.02f, 0.02f, 0.10f);
            _дуга.LightEnergy = Mathf.Lerp(6f, 0.75f, на) * _сл.RandfRange(0.8f, 1.1f);
        }
    }
}
