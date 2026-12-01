// Огни дальних домов (план ночи 02.12.2026, блок 37). Дальние дома за валом
// были тёмными коробками с полосами окон — и до метели, и вечером, когда весь
// город светится. Теперь поверх полос — россыпь горящих окон: вечером видно,
// пока в городе есть ток (до метели — всегда, в метель — пока есть у нас:
// одна сеть), и гаснет в сгоревшем и рухнувшем доме. Какие окна горят —
// по зерну этажа, постоянно.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly List<(string место, MeshInstance3D огни, StandardMaterial3D мат)> _огни_города = new();
    private readonly Dictionary<string, bool> _места_целы = new(StringComparer.Ordinal);
    private bool _город_со_светом = true;
    private float _ночь_города = -1;

    private void Огни_далёкие(Node3D здание, string место, Vector3 р, int этаж)
    {
        int окон = Math.Max(2, (int)(р.X / 1.4f));
        // окно и простенок через пиксель: соседние горящие не сливаются в полосу
        var картинка = Image.CreateEmpty(окон * 2, 1, false, Image.Format.Rgba8);
        // своё зерно от имени места: string.GetHashCode в .NET меняется от запуска к запуску
        int зерно = этаж;
        foreach (char c in место)
            зерно = зерно * 31 + c;
        var кость = new System.Random(зерно);
        for (int i = 0; i < окон; i++)
        {
            картинка.SetPixel(i * 2, 0, кость.NextDouble() < 0.45
                ? new Color(1.0f, 0.78f, 0.48f, 1f) : new Color(0, 0, 0, 0));
            картинка.SetPixel(i * 2 + 1, 0, new Color(0, 0, 0, 0));
        }
        var мат = new StandardMaterial3D
        {
            AlbedoTexture = ImageTexture.CreateFromImage(картинка),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(0, 0, 0, 1),
        };
        var огни = new MeshInstance3D
        {
            Name = "огни",
            Mesh = new BoxMesh { Size = new Vector3(р.X * 0.9f, 0.55f, р.Z + 0.1f) },
            MaterialOverride = мат,
            Position = new Vector3(0, ЭТАЖ * этаж + 1.5f, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        здание.AddChild(огни);
        _огни_города.Add((место, огни, мат));
    }

    /// <summary>Есть ли в городе ток — ставит узел (до метели — да, в метель — как у нас).</summary>
    public void Город_со_светом(bool есть)
    {
        if (есть == _город_со_светом)
            return;
        _город_со_светом = есть;
        Огни_по_ночи(_ночь_города < 0 ? 0 : _ночь_города, заново: true);
    }

    private void Огни_места(string место, bool цело)
    {
        _места_целы[место] = цело;
        Огни_по_ночи(_ночь_города < 0 ? 0 : _ночь_города, заново: true);
    }

    private void Огни_по_ночи(float ночь, bool заново)
    {
        if (!заново && Mathf.Abs(ночь - _ночь_города) < 0.02f)
            return;
        _ночь_города = ночь;
        foreach (var (место, огни, мат) in _огни_города)
        {
            if (!GodotObject.IsInstanceValid(огни))
                continue;
            bool видно = _город_со_светом && ночь > 0.05f && _места_целы.GetValueOrDefault(место, true);
            огни.Visible = видно;
            float я = 0.85f * ночь;
            мат.AlbedoColor = new Color(я, я, я, 1);
        }
    }

    /// <summary>Сколько этажей дальних домов сейчас светится (проба).</summary>
    public int Огней_города() => _огни_города.Count(о => GodotObject.IsInstanceValid(о.огни) && о.огни.Visible);
}
