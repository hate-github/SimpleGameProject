// Ролик дела поверх игры (24.12.2026, правило — `Дом.Экран.Ролики`): съёмка на две-три
// секунды, обработанная под плёнку — выцветшая, крупным зерном, с дрожью кадра и
// срывом строк. Поверх всего, мыши не берёт, игру не останавливает. Файлы лежат
// рядом с данными, а не в проекте: положил — и работает, собирать не надо.

using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class РоликUI : Control
{
    private const string ПЛЁНКА = @"
shader_type canvas_item;
uniform float t = 0.0;
uniform float k = 0.0;
float h(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
void fragment() {
    float f = floor(t * 12.0);
    vec2 uv = UV + (vec2(h(vec2(f, 1.0)), h(vec2(f, 2.0))) - 0.5) * 0.008;
    float band = step(0.93, h(vec2(floor(uv.y * 40.0), f)));
    uv.x += band * (h(vec2(f, floor(uv.y * 40.0))) - 0.5) * 0.08;
    uv = (floor(uv * vec2(256.0, 144.0)) + 0.5) / vec2(256.0, 144.0);
    vec3 c = texture(TEXTURE, clamp(uv, vec2(0.0), vec2(1.0))).rgb;
    float y = dot(c, vec3(0.3, 0.59, 0.11));
    c = mix(vec3(y), c, 0.25) * vec3(1.02, 0.96, 0.8);
    c = (c - 0.5) * 1.3 + 0.56;
    c += (h(floor(uv * vec2(256.0, 144.0)) + f) - 0.5) * 0.22;
    c *= 0.82 + 0.18 * step(0.5, fract(uv.y * 72.0));
    c *= 1.0 - 1.1 * dot(UV - 0.5, UV - 0.5);
    COLOR = vec4(c, k);
}";

    private VideoStreamPlayer _видео = null!;
    private ShaderMaterial _плёнка = null!;
    private AudioStreamPlayer _голос = null!, _шум = null!;
    private double _прошло, _секунд;

    public bool Идёт { get; private set; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = 100;
        Visible = false;
        _плёнка = new ShaderMaterial { Shader = new Shader { Code = ПЛЁНКА } };
        // свой звук съёмки молчит: слышно плёнку и голос
        _видео = new VideoStreamPlayer { Expand = true, MouseFilter = MouseFilterEnum.Ignore, Material = _плёнка, VolumeDb = -80f };
        AddChild(_видео);
        _видео.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _голос = new AudioStreamPlayer { Bus = Шины.ШАГИ, VolumeDb = -4f };
        AddChild(_голос);
        _шум = new AudioStreamPlayer { Bus = Шины.ШАГИ, VolumeDb = -14f };
        AddChild(_шум);
    }

    /// <summary>Файл съёмки — или null, когда его ещё не положили.</summary>
    public static string? Файл(string ролик)
    {
        string путь = System.IO.Path.Combine(Пути.Данные, Ролики.ПАПКА, ролик + ".ogv");
        return System.IO.File.Exists(путь) ? путь : null;
    }

    /// <summary>Голос с цифрой: ogg, mp3 или wav.</summary>
    public static AudioStream? Голос(int цифра)
    {
        string п = System.IO.Path.Combine(Пути.Данные, Ролики.ПАПКА, Ролики.ЦИФРЫ, цифра.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (System.IO.File.Exists(п + ".ogg"))
            return AudioStreamOggVorbis.LoadFromFile(п + ".ogg");
        if (System.IO.File.Exists(п + ".mp3"))
            return new AudioStreamMP3 { Data = System.IO.File.ReadAllBytes(п + ".mp3") };
        return System.IO.File.Exists(п + ".wav") ? AudioStreamWav.LoadFromFile(п + ".wav") : null;
    }

    public void Показать(string файл, double секунд, AudioStream? голос)
    {
        _видео.Stream = new VideoStreamTheora { File = файл };
        _видео.Play();
        (_прошло, _секунд, Идёт, Visible) = (0, секунд, true, true);
        if (Звуки.Взять("радио_помехи") is { } шум)
        {
            _шум.Stream = шум;
            _шум.Play();
        }
        if (голос is not null)
        {
            _голос.Stream = голос;
            _голос.Play();
        }
    }

    public void Прервать()
    {
        (Идёт, Visible) = (false, false);
        _видео.Stop();
        _видео.Stream = null;
        _шум.Stop();
    }

    public override void _Process(double delta)
    {
        if (!Идёт)
            return;
        _прошло += delta;
        if (_прошло >= _секунд || !_видео.IsPlaying() && _прошло > 0.3)
        {
            Прервать();                 // голос договорит сам
            return;
        }
        _плёнка.SetShaderParameter("t", (float)_прошло);
        // врывается сразу, уходит за долю секунды
        _плёнка.SetShaderParameter("k", (float)Mathf.Clamp((_секунд - _прошло) / 0.15, 0.0, 1.0));
    }
}
