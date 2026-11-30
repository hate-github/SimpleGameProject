// Сосульки на козырьке подъезда (план ночи 30.11.2026, блок 44). Подъезд
// топится остатком отопления, тепло уходит сквозь плиту козырька — снег на нём
// подтаивает и стекает с края. Чем дольше метель, тем длиннее сосульки:
// по ним со двора видно, сколько дней дом стоит в снегу. До метели — ни одной.
//
// Сколько — решает узел по дню дома (`ДомУзел.Пар_кадр`, пока дом спит);
// здесь только лёд. Длины у сосулек свои и постоянные (от номера), растут
// все разом долей.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly List<(MeshInstance3D лёд, float длина, float низ_плиты)> _сосульки = new();
    private float _сосульки_рост = -1;

    /// <summary>Ряд сосулек вдоль переднего края козырька: <paramref name="край"/> —
    /// середина низа плиты по краю, <paramref name="ширина"/> — по X.</summary>
    private void Сосульки_под(Vector3 край, float ширина)
    {
        var лёд = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.86f, 0.93f, 1f, 0.78f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = 0.08f,
            ClearcoatEnabled = true,
        };
        const int СКОЛЬКО = 15;
        for (int i = 0; i < СКОЛЬКО; i++)
        {
            // своя длина у каждой: неровный ряд, как настоящий, но без броска
            float длина = 0.12f + 0.42f * ((i * 7919 + 13) % 97) / 96f;
            float x = край.X - ширина / 2 + 0.08f + (ширина - 0.16f) * i / (СКОЛЬКО - 1)
                      + 0.03f * ((i * 31) % 5 - 2);
            var м = new MeshInstance3D
            {
                Name = $"сосулька{i}",
                Mesh = new CylinderMesh
                {
                    TopRadius = 0.022f + 0.012f * (i % 3),
                    BottomRadius = 0.001f,
                    Height = 1f,
                    RadialSegments = 6,
                },
                MaterialOverride = лёд,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(x, край.Y, край.Z + 0.04f),
                Visible = false,
            };
            AddChild(м);
            _сосульки.Add((м, длина, край.Y));
        }
        if (_сосульки_рост >= 0)
        {
            float был = _сосульки_рост;
            _сосульки_рост = -1;
            Сосульки(был);
        }
    }

    /// <summary>Насколько выросли сосульки, 0…1 (0 — ни одной).</summary>
    public void Сосульки(float рост)
    {
        рост = Mathf.Clamp(рост, 0f, 1f);
        if (Mathf.Abs(рост - _сосульки_рост) < 0.01f)
            return;
        _сосульки_рост = рост;
        foreach (var (лёд, длина, низ) in _сосульки)
        {
            if (!IsInstanceValid(лёд))
                continue;
            float д = длина * рост;
            лёд.Visible = д > 0.02f;
            лёд.Scale = new Vector3(1, Mathf.Max(д, 0.001f), 1);
            лёд.Position = лёд.Position with { Y = низ - д / 2 };
        }
    }

    /// <summary>Сколько сосулек видно и длиннейшая (проба).</summary>
    public string Сосульки_видно()
    {
        var видно = _сосульки.Where(с => IsInstanceValid(с.лёд) && с.лёд.Visible).ToList();
        return $"{видно.Count} шт., длиннейшая {(видно.Count == 0 ? 0 : видно.Max(с => с.лёд.Scale.Y)):F2} м";
    }
}
