// Огни дальних домов (план ночи 02.12.2026, блок 37). Дальние дома за валом
// были тёмными — и до метели, и вечером, когда весь город светится. Теперь
// поверх стёкол — россыпь горящих окон (с 23.12 — по плану `Панелька`): вечером видно,
// пока в городе есть ток (до метели — всегда, в метель — пока есть у нас:
// одна сеть), и гаснет в сгоревшем и рухнувшем доме. Какие окна горят —
// по зерну этажа, постоянно.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private readonly List<(string место, MeshInstance3D огни, StandardMaterial3D мат)> _огни_города = new();
    private readonly Dictionary<string, bool> _места_целы = new(StringComparer.Ordinal);
    private bool _город_со_светом = true;
    private float _ночь_города = -1;

    /// <summary>Горящие окна одного этажа — листами чуть поверх стёкол, у каждого
    /// свой тон (лампа, люстра, телевизор); какие горят — `Панелька.План`.</summary>
    private void Огни_далёкие(Node3D здание, string место, Панелька.Вид вид, List<Панелька.Окно> горят, Vector3 р)
    {
        var ст = new SurfaceTool();
        ст.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var о in горят)
            Лист_окна(ст, вид, о, р, 0.06f, 0.84f, ТОНА_ОКОН[о.тон]);
        var мат = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            AlbedoColor = new Color(0, 0, 0, 1),
        };
        var огни = new MeshInstance3D
        {
            Name = "огни",
            Mesh = ст.Commit(),
            MaterialOverride = мат,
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
        Дым_города();                       // котельная топится от той же сети (`Мир.Панельки.cs`)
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
