// Кабинеты школы и больницы изнутри (25.12.2026): вещи по таблице `Дом.Экран.Кабинеты`, рамы,
// батареи и свет из окон. Коробку здания строит `Мир.Строения.cs`, модели — `модели/кабинеты/`.
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Слой теней: только вещи кабинета заслоняют свет окна — у стен вместо проёмов пластины,
    /// и от стены комната ушла бы во тьму.</summary>
    private const uint СЛОЙ_ТЕНИ_КАБИНЕТА = 1u << 14;

    private static ImageTexture? _свет_окон;

    /// <summary>Расставить вещи кабинета; те, что разбирают, — в <paramref name="части"/>.</summary>
    private void Кабинет_обставить(string вид, Vector3 центр, List<Node3D> части)
    {
        foreach (var (в, разбирают) in Кабинеты.Обстановка(вид))
        {
            if (Вещь_склада(в, центр) is not { } узел)
                continue;
            Заслоняет_окно(узел);
            if (в.файл.EndsWith("/Film", StringComparison.Ordinal))      // плёнка — прозрачная
                foreach (var м in узел.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                    for (int i = 0; i < м.Mesh.GetSurfaceCount(); i++)
                        if (м.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D { AlbedoTexture: null } плёнка && плёнка.AlbedoColor.B > 0.7f)
                        {
                            м.SetSurfaceOverrideMaterial(i, ПЛЁНКА);
                            м.Layers = 1;
                        }
            if (разбирают)
                части.Add(узел);
        }
    }

    private static readonly StandardMaterial3D ПЛЁНКА = new()
    {
        AlbedoColor = new Color(0.72f, 0.79f, 0.83f, 0.38f), Roughness = 0.25f,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    private static void Заслоняет_окно(Node3D узел)
    {
        foreach (var м in узел.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            м.Layers = 1 | СЛОЙ_ТЕНИ_КАБИНЕТА;
    }

    /// <summary>Рамы с подоконниками, батареи — и свет: пятна окон ложатся на пол, вещи дают в них тень.</summary>
    private void Кабинет_окна(int номер, Vector3 центр, Color свет)
    {
        foreach (var в in Кабинеты.Окна(номер))
            if (Вещь_склада(в, центр) is { } узел)
                Заслоняет_окно(узел);
        // светит издали, чтобы пятна легли в комнату, а не разъехались к соседям
        var откуда = new Vector3(0, 9f, -16f);
        var куда = new Vector3(0, Кабинеты.ОКНО_НИЗ + Кабинеты.ОКНО_В / 2, Кабинеты.ОКНА_Z);
        var лампа = new SpotLight3D
        {
            Name = "свет_окон",
            Position = центр + откуда,
            LightColor = свет,
            LightEnergy = 3.4f,
            LightSpecular = 0.2f,
            LightProjector = _свет_окон ??= Свет_окон(откуда, куда),
            ShadowEnabled = true,
            ShadowCasterMask = СЛОЙ_ТЕНИ_КАБИНЕТА,
            ShadowBlur = 2.5f,
            SpotRange = 40f,
            SpotAttenuation = 0f,
            SpotAngle = СВЕТ_УГОЛ,
            SpotAngleAttenuation = 8f,
        };
        AddChild(лампа);
        лампа.LookAt(ToGlobal(центр + куда));
    }

    private const float СВЕТ_УГОЛ = 9.4f;

    /// <summary>Что пропускают два окна с переплётом, глядя из точки лампы: края мягкие — метель, а не солнце.</summary>
    private static ImageTexture Свет_окон(Vector3 откуда, Vector3 куда)
    {
        const int N = 192;
        var к = Image.CreateEmpty(N, N, false, Image.Format.Rgb8);
        var вперёд = (куда - откуда).Normalized();
        var вправо = вперёд.Cross(Vector3.Up).Normalized();
        var вверх = вправо.Cross(вперёд);
        float t = MathF.Tan(Mathf.DegToRad(СВЕТ_УГОЛ));
        const float мягко = 0.11f;
        float Внутри(float x, float от, float до) => Mathf.SmoothStep(-мягко, мягко, x - от) * Mathf.SmoothStep(-мягко, мягко, до - x);
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                float u = ((i + 0.5f) / N * 2 - 1) * t, v = (1 - (j + 0.5f) / N * 2) * t;
                var луч = вперёд + вправо * u + вверх * v;
                var p = откуда + луч * ((куда.Z - откуда.Z) / луч.Z);
                float x = MathF.Abs(MathF.Abs(p.X) - Кабинеты.ОКНО_X), пол = Кабинеты.ОКНО_Ш / 2;
                float с = Внутри(x, -пол, пол) * Внутри(p.Y, Кабинеты.ОКНО_НИЗ, Кабинеты.ОКНО_НИЗ + Кабинеты.ОКНО_В);
                с *= 1 - 0.75f * Mathf.Exp(-x * x / 0.006f);                 // средник
                к.SetPixel(i, j, new Color(с, с, с));
            }
        return ImageTexture.CreateFromImage(к);
    }

    // ---------------------------------------------------------------- пепелище

    /// <summary>Вещь в саже: огонь не дошёл, дошёл дым — краска та же, но темнее.</summary>
    private Node3D? В_саже(string файл, Vector3 где, float рыск, params (float, float, float, float, float, float)[] твёрдо)
    {
        if (Вещь_склада(new ВещьСклада(файл, 0, 0, 0, рыск, твёрдо), где) is not { } узел)
            return null;
        foreach (var м in узел.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            for (int i = 0; i < м.Mesh.GetSurfaceCount(); i++)
                if (м.GetActiveMaterial(i)?.Duplicate() is StandardMaterial3D копия)
                {
                    Закоптить(копия, 0.72f);
                    м.SetSurfaceOverrideMaterial(i, копия);
                }
        return узел;
    }
}
