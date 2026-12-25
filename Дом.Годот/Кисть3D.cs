// Кисть героя на скелете (25.12.2026; автор: «кисть выполнена из отдельных
// частей и двигается крайне коряво»). Одна на всё, где видна его рука: вещь
// в руке (`Руки3D`), рука, что тянется и стучит (`РукаГероя`), мини-игры
// (`Стол3D`). Поза — числами из `Дом.Экран/Кисть.cs`, хват — в начале координат
// узла, ось рукояти — +Y, запястье — к +Z, тыл — в +X (у левой — в −X): вещи
// ставятся по этому уговору, а модель сама встаёт под толщину рукояти.

using Godot;
using System.Collections.Generic;
using Дом.Экран;

namespace Дом.Годот;

public partial class Кисть3D : Node3D
{
    public const string ПАПКА = "res://модели/руки/";
    private const int СУСТАВОВ = 3;

    private Node3D _модель = null!;
    private Skeleton3D _скелет = null!;
    // кость сустава и её полукость: палец · 3 + сустав
    private readonly int[] _кость = new int[15], _полукость = new int[15];
    private readonly Transform3D[] _покой = new Transform3D[15];
    private int _манжета, _полуманжета, _ладонь;
    private ПозаКисти _поза;
    private bool _стоит;

    public bool левая { get; private set; }

    /// <summary>Поза, в которой кисть сейчас.</summary>
    public ПозаКисти поза => _поза;

    private static readonly Dictionary<bool, PackedScene?> _сцены = new();

    /// <summary>Кисть в позе; нет файла — null, и вещь остаётся без руки, как было.</summary>
    public static Кисть3D? Создать(bool левая, in ПозаКисти поза)
    {
        if (!_сцены.TryGetValue(левая, out var сцена))
        {
            string путь = ПАПКА + (левая ? "HandL.glb" : "Hand.glb");
            _сцены[левая] = сцена = ResourceLoader.Exists(путь) ? GD.Load<PackedScene>(путь) : null;
        }
        if (сцена?.Instantiate() is not Node3D м || Скелет(м) is not { } скелет)
            return null;
        var к = new Кисть3D { левая = левая, _модель = м, _скелет = скелет };
        for (int п = 0; п < Кисть.ПАЛЬЦЫ.Length; п++)
            for (int j = 0; j < СУСТАВОВ; j++)
            {
                int i = п * СУСТАВОВ + j;
                к._кость[i] = скелет.FindBone($"{Кисть.ПАЛЬЦЫ[п]}{j + 1}");
                к._полукость[i] = скелет.FindBone($"{Кисть.ПАЛЬЦЫ[п]}{j + 1}h");
                if (к._кость[i] >= 0)
                    к._покой[i] = скелет.GetBoneRest(к._кость[i]);
            }
        к._манжета = скелет.FindBone("Cuff");
        // не по имени: у правой сетка тоже `Hand`, ввоз переименовывает кость, и запястье не гнулось (25.12)
        к._ладонь = к._манжета < 0 ? -1 : скелет.GetBoneParent(к._манжета);
        к._полуманжета = скелет.FindBone("Cuffh");
        Без_тени(м);
        к.AddChild(м);
        к.Поставить(поза);
        return к;
    }

    /// <summary>Рука у самой камеры тени не бросает: кулак ложился на рукав чёрной дырой.</summary>
    internal static void Без_тени(Node у)
    {
        if (у is GeometryInstance3D г)
            г.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        foreach (var р in у.GetChildren())
            Без_тени(р);
    }

    private static Skeleton3D? Скелет(Node у)
    {
        if (у is Skeleton3D с)
            return с;
        foreach (var р in у.GetChildren())
            if (Скелет(р) is { } найден)
                return найден;
        return null;
    }

    /// <summary>Поставить позу: углы — костям, модель — под хват. То же самое — ничего не делает.</summary>
    public void Поставить(in ПозаКисти п)
    {
        if (_стоит && п == _поза)
            return;
        _поза = п;
        _стоит = true;
        var м = Кисть.Посадка(п, левая);
        _модель.Transform = new Transform3D(new Basis(В(м.X), В(м.Y), В(м.Z)), В(м.начало));
        float с = левая ? -1f : 1f;
        for (int f = 0; f < Кисть.ПАЛЬЦЫ.Length; f++)
        {
            var у = п.Палец(f);
            for (int j = 0; j < СУСТАВОВ; j++)
            {
                int i = f * СУСТАВОВ + j;
                if (_кость[i] < 0)
                    continue;
                float сгиб = j == 0 ? у.первый : j == 1 ? у.второй : у.третий;
                var к = new Quaternion(Vector3.Right, -Mathf.DegToRad(сгиб));
                if (j == 0)
                    к = new Quaternion(Vector3.Back, -Mathf.DegToRad(у.вбок) * с) * new Quaternion(Vector3.Up, Mathf.DegToRad(у.скрутка) * с) * к;
                var покой = _покой[i];
                var р = покой.Basis.GetRotationQuaternion();
                _скелет.SetBonePoseRotation(_кость[i], р * к);
                if (_полукость[i] < 0)
                    continue;
                _скелет.SetBonePoseRotation(_полукость[i], р * Quaternion.Identity.Slerp(к, 0.5f));
                _скелет.SetBonePosePosition(_полукость[i], покой * new Vector3(0, 0, Кисть.Выпукло(j, сгиб)));
            }
        }
    }

    /// <summary>Манжета — к локтю: <paramref name="к_локтю"/> — направление рукава в осях
    /// родителя узла. Без этого согнутое запястье торчало из рукава обрубком.</summary>
    public void Локоть(Vector3 к_локтю)
    {
        if (_манжета < 0 || _ладонь < 0 || к_локтю.LengthSquared() < 1e-8f)
            return;
        var в_модели = _модель.Transform.Basis.Inverse() * (Transform.Basis.Inverse() * к_локтю);
        var покой = _скелет.GetBoneRest(_манжета).Basis.GetRotationQuaternion();
        var куда = (покой.Inverse() * (_скелет.GetBoneGlobalRest(_ладонь).Basis.Inverse() * в_модели)).Normalized();
        // сломанного запястья не бывает: дальше предела манжета не гнётся
        float угол = Vector3.Up.AngleTo(куда);
        var к = угол < 1e-3f ? Quaternion.Identity : new Quaternion(Vector3.Up.Cross(куда).Normalized(), Mathf.Min(угол, 1.3f));
        _скелет.SetBonePoseRotation(_манжета, покой * к);
        if (_полуманжета >= 0)
            _скелет.SetBonePoseRotation(_полуманжета, покой * Quaternion.Identity.Slerp(к, 0.5f));
    }

    // ---- по кисть ----

    private ShaderMaterial? _тает;
    private static Shader? _шейдер, _шейдер_изнанки, _шейдер_запястья;

    // Три слоя: кисть — плотная, с глубиной; поверх тает запястье — сперва дальняя стенка, потом
    // ближняя. Одним прозрачным материалом грани ложились не по глубине, и у сгиба проступали
    // заплаты изнанки; без дальней стенки за донышком сразу шёл фон — резкий край обрубка (25.12).
    private const string ПЛОТНАЯ = @"
shader_type spatial;
render_mode cull_disabled;
uniform sampler2D tint : source_color, filter_linear_mipmap;
void fragment() {
    if (UV2.x > -0.30) discard;
    ALBEDO = texture(tint, UV).rgb;
    ROUGHNESS = 0.88;
}";
    private const string ТАЕТ = @"
shader_type spatial;
render_mode СТОРОНА;
uniform sampler2D tint : source_color, filter_linear_mipmap;
void fragment() {
    if (UV2.x <= -0.30) discard;
    ALBEDO = texture(tint, UV).rgb;
    ROUGHNESS = 0.88;
    ALPHA = 1.0 - smoothstep(-0.30, 0.85, UV2.x);
}";

    /// <summary>Рука без рукава (мини-игры): манжета к концу тает, а не обрывается обрубком.</summary>
    public void По_кисть()
    {
        if (_тает is not null || Сетка(_модель) is not { } сетка)
            return;
        var ближняя = new ShaderMaterial { RenderPriority = 2, Shader = _шейдер_запястья ??= new Shader { Code = ТАЕТ.Replace("СТОРОНА", "cull_back") } };
        var дальняя = new ShaderMaterial { RenderPriority = 1, NextPass = ближняя, Shader = _шейдер_изнанки ??= new Shader { Code = ТАЕТ.Replace("СТОРОНА", "cull_front") } };
        _тает = new ShaderMaterial { Shader = _шейдер ??= new Shader { Code = ПЛОТНАЯ }, NextPass = дальняя };
        if (сетка.GetActiveMaterial(0) is BaseMaterial3D { AlbedoTexture: { } краска })
        {
            foreach (var слой in new[] { _тает, дальняя, ближняя })
                слой.SetShaderParameter("tint", краска);
        }
        сетка.MaterialOverride = _тает;
    }

    private static MeshInstance3D? Сетка(Node у)
    {
        if (у is MeshInstance3D { Mesh: not null } м)
            return м;
        foreach (var р in у.GetChildren())
            if (Сетка(р) is { } найдена)
                return найдена;
        return null;
    }

    // ---- ссадины ----
    // Маска поверх кожи (`конвейер/ссадины.py`): костяшки, порез, царапины. Отдельным слоем на той же
    // сетке: сама кисть и её запястье о ссадинах не знают. Свежая — красная, старая — бурая корка.

    private static readonly Vector3[] _ободрана = new Vector3[2];
    private static readonly ShaderMaterial?[] _ссадины = new ShaderMaterial?[2];
    private static event System.Action? Ободралась;
    private static readonly StringName СИЛА = "fresh";
    private const string ССАДИНА = @"
shader_type spatial;
render_mode cull_back;
uniform sampler2D scrapes : filter_linear_mipmap;
uniform vec3 fresh = vec3(0.0);
void fragment() {
    vec3 m = texture(scrapes, UV).rgb;
    vec3 k = m * step(vec3(0.001), fresh);
    float s = max(k.r, max(k.g, k.b));
    float now = k.r >= s ? fresh.r : (k.g >= s ? fresh.g : fresh.b);
    vec3 raw = mix(vec3(0.44, 0.13, 0.09), vec3(0.23, 0.012, 0.010), smoothstep(0.35, 0.85, s));
    vec3 crust = mix(vec3(0.33, 0.15, 0.10), vec3(0.11, 0.035, 0.025), smoothstep(0.35, 0.85, s));
    ALBEDO = mix(crust, raw, smoothstep(0.45, 0.95, now));
    ROUGHNESS = mix(0.9, 0.42, smoothstep(0.9, 1.0, now) * smoothstep(0.5, 0.9, s));
    ALPHA = smoothstep(0.06, 0.6, s) * smoothstep(0.0, 0.5, now) * 0.94;
}";

    /// <summary>Как ободрана рука героя: костяшки, порез, царапины — от нуля до единицы (сегодня).</summary>
    public static void Ободрать(bool левая, Vector3 как)
    {
        int i = левая ? 1 : 0;
        if (_ободрана[i] == как)
            return;
        _ободрана[i] = как;
        _ссадины[i]?.SetShaderParameter(СИЛА, как);
        Ободралась?.Invoke();
    }

    public override void _EnterTree()
    {
        Ободралась += Ссадины;
        Ссадины();
    }

    public override void _ExitTree() => Ободралась -= Ссадины;

    private void Ссадины()
    {
        if (Сетка(_модель) is not { } сетка)
            return;
        int i = левая ? 1 : 0;
        if (_ободрана[i] == Vector3.Zero)
        {
            сетка.MaterialOverlay = null;
            return;
        }
        if (_ссадины[i] is null)
        {
            string путь = ПАПКА + (левая ? "HandL_scrapes.png" : "Hand_scrapes.png");
            if (!ResourceLoader.Exists(путь))
                return;
            var м = _ссадины[i] = new ShaderMaterial { Shader = new Shader { Code = ССАДИНА }, RenderPriority = 3 };
            м.SetShaderParameter("scrapes", GD.Load<Texture2D>(путь));
            м.SetShaderParameter(СИЛА, _ободрана[i]);
        }
        сетка.MaterialOverlay = _ссадины[i];
    }

    private static Vector3 В(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);

    /// <summary>Запястье — в осях родителя узла: сюда приходит рукав.</summary>
    public Vector3 Запястье => Transform * _модель.Transform.Origin;

    /// <summary>Куда от запястья смотрит кисть (к костяшкам) — в осях родителя.</summary>
    public Vector3 Вперёд => -(Transform.Basis * _модель.Transform.Basis.Z).Normalized();
}
