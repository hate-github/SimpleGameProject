// Комната за горящим окном соседа (ночь 05.12; правило — `Дом.Экран/Комнаты.cs`,
// шейдер — `модели/квартиры/комната.gdshader`). Перед наружной гранью каждого
// стекла квартиры — непрозрачная плоскость с шейдером «интерьер в стекле»:
// луч взгляда уходит в коробку комнаты за стеклом. Светло в ней настолько,
// насколько светится стекло (`Мир.Окна_по_часу`, `Окна_кадр`: ночь, свеча,
// телевизор и гирлянда — цветом света), плёнка и иней — пеленой; днём,
// за одеялом, в выбитом и своём окне её нет. Ставится лениво: стекло ещё
// не в дереве — подождём кадр.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string КОМНАТА_ШЕЙДЕР = "res://модели/квартиры/комната.gdshader";
    private Shader? _комната_шейдер;
    private readonly Dictionary<int, List<(MeshInstance3D плоскость, ShaderMaterial мат)>> _комнаты = new();
    private readonly Dictionary<int, Дом.Экран.Прихожая> _прихожие_окон = new();
    private readonly Dictionary<int, (float видно, Color свет, float пелена, float шторы)> _комнаты_было = new();
    private readonly Dictionary<int, float> _шторы = new();

    /// <summary>Какая прихожая у квартиры — по виду двери (тот же снимок, что окна):
    /// комната за окном берёт её отделку и уклад.</summary>
    private void Комната_знать(Дом.Экран.ДверьСнаружи д)
    {
        var п = Дом.Экран.Прихожие.Какая(д);
        // свет прихожей комнате не нужен: её свет — окно (`Комнаты_кадр`)
        if (_прихожие_окон.TryGetValue(д.квартира, out var было) && было with { свет = п.свет } == п)
            return;
        _прихожие_окон[д.квартира] = п;
        if (_комнаты.TryGetValue(д.квартира, out var плоскости))
        {
            foreach (var (пл, _) in плоскости)
                if (GodotObject.IsInstanceValid(пл))
                    пл.QueueFree();
            _комнаты.Remove(д.квартира);
            _комнаты_было.Remove(д.квартира);
        }
    }

    // словами один раз: свечи дрожат, и окна красят каждый кадр — по три новых слова движку на стекло
    private static readonly StringName К_ВИДНО = "shown", К_СВЕТ = "light_col", К_ПЕЛЕНА = "veil", К_ШТОРЫ = "drawn";

    private void Комнаты_кадр(double delta)
    {
        foreach (var (кв, стекло) in _стёкла_квартир)
        {
            if (кв == _своя || кв == _кв_старика || !_окна_квартир.TryGetValue(кв, out var м))
                continue;
            float видно = Дом.Экран.Комнаты.Видно(_горят.Contains(кв), _свечи_окон.Contains(кв),
                                                  м.EmissionEnergyMultiplier, _сквозь.GetValueOrDefault(кв, 1f));
            if (!_комнаты.TryGetValue(кв, out var плоскости))
            {
                if (видно <= 0.01f || !GodotObject.IsInstanceValid(стекло) || !стекло.IsInsideTree()
                    || !_прихожие_окон.TryGetValue(кв, out var п))
                    continue;
                _комнаты[кв] = плоскости = Комнаты_у(кв, стекло, п);
            }
            var свет = м.Emission;
            float пелена = Дом.Экран.Комнаты.Пелена(_сквозь.GetValueOrDefault(кв, 1f));
            // шторы съезжают за две секунды; комнату не видно — встают сразу
            float шторы_цель = Дом.Экран.Комнаты.Задёрнуто(кв, _час_мира) ? 1f : 0f;
            float шторы = видно <= 0.01f || !_шторы.TryGetValue(кв, out var ш) ? шторы_цель
                        : Mathf.MoveToward(ш, шторы_цель, (float)delta * 0.5f);
            _шторы[кв] = шторы;
            if (_комнаты_было.TryGetValue(кв, out var было) && Mathf.Abs(было.видно - видно) < 0.01f && было.пелена == пелена
                && было.шторы == шторы
                && Mathf.Abs(было.свет.R - свет.R) + Mathf.Abs(было.свет.G - свет.G) + Mathf.Abs(было.свет.B - свет.B) < 0.01f)
                continue;
            _комнаты_было[кв] = (видно, свет, пелена, шторы);
            foreach (var (пл, мат) in плоскости)
            {
                if (!GodotObject.IsInstanceValid(пл))
                    continue;
                пл.Visible = видно > 0.01f;
                мат.SetShaderParameter(К_ВИДНО, видно);
                мат.SetShaderParameter(К_СВЕТ, свет);
                мат.SetShaderParameter(К_ПЕЛЕНА, пелена);
                мат.SetShaderParameter(К_ШТОРЫ, шторы);
            }
        }
    }

    /// <summary>Плоскости комнат перед стёклами квартиры: по одной на окно.</summary>
    private List<(MeshInstance3D, ShaderMaterial)> Комнаты_у(int кв, MeshInstance3D стекло, Дом.Экран.Прихожая п)
    {
        var итог = new List<(MeshInstance3D, ShaderMaterial)>();
        _комната_шейдер ??= ResourceLoader.Exists(КОМНАТА_ШЕЙДЕР) ? GD.Load<Shader>(КОМНАТА_ШЕЙДЕР) : null;
        if (_комната_шейдер is null || стекло.Mesh is not { } меш || меш.GetSurfaceCount() == 0)
            return итог;
        var т = стекло.GlobalTransform;
        var треугольники = new List<System.Numerics.Vector3>();
        for (int s = 0; s < меш.GetSurfaceCount(); s++)
        {
            var массивы = меш.SurfaceGetArrays(s);
            var вершины = массивы[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var индексы = массивы[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil
                ? Enumerable.Range(0, вершины.Length).ToArray()
                : массивы[(int)Mesh.ArrayType.Index].AsInt32Array();
            foreach (int i in индексы)
            {
                var в = т * вершины[i];
                треугольники.Add(new System.Numerics.Vector3(в.X, в.Y, в.Z));
            }
        }
        var стёкла = Дом.Экран.Комнаты.Стёкла(треугольники, System.Numerics.Vector3.Zero);
        int кухня = Дом.Экран.Комнаты.Кухня(стёкла);
        for (int i = 0; i < стёкла.Count; i++)
        {
            var с = стёкла[i];
            var к = Дом.Экран.Комнаты.Какая(п, i == кухня, кв, i);
            var мат = new ShaderMaterial { Shader = _комната_шейдер };
            мат.SetShaderParameter("pane", new Vector2(с.ширина, с.высота));
            мат.SetShaderParameter("sill", Дом.Экран.Комнаты.ПОДОКОННИК);
            мат.SetShaderParameter("ceil_h", Дом.Экран.Комнаты.ПОТОЛОК);
            мат.SetShaderParameter("depth", к.глубина);
            мат.SetShaderParameter("side", к.сбоку);
            мат.SetShaderParameter("wall_kind", к.обои);
            мат.SetShaderParameter("floor_kind", к.пол);
            мат.SetShaderParameter("lamp_kind", к.лампа);
            мат.SetShaderParameter("decor", к.убранство);
            мат.SetShaderParameter("kitchen", к.кухня ? 1 : 0);
            мат.SetShaderParameter("wardrobe", (float)к.шкаф);
            мат.SetShaderParameter("soot", к.копоть ? 1f : 0f);
            мат.SetShaderParameter("seed", (float)(кв * 3 + i));
            мат.SetShaderParameter("shown", 0f);
            var вдоль = new Vector3(с.вдоль.X, с.вдоль.Y, с.вдоль.Z);
            var наружу = new Vector3(с.наружу.X, с.наружу.Y, с.наружу.Z);
            var середина = new Vector3(с.середина.X, с.середина.Y, с.середина.Z);
            var пл = new MeshInstance3D
            {
                Name = $"комната_в_окне{кв}_{i}",
                Mesh = new QuadMesh { Size = new Vector2(с.ширина, с.высота) },
                MaterialOverride = мат,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            AddChild(пл);
            // плоскость лицом наружу (+Z квада), x — вдоль фасада, чуть перед стеклом
            пл.GlobalTransform = new Transform3D(new Basis(вдоль, Vector3.Up, наружу),
                                                 середина + наружу * Дом.Экран.Комнаты.ПЕРЕД_СТЕКЛОМ);
            итог.Add((пл, мат));
        }
        return итог;
    }

    /// <summary>Сколько комнат за окнами видно сейчас и что в них (проба).</summary>
    public string Комнаты_вид()
    {
        var строки = new List<string>();
        foreach (var (кв, плоскости) in _комнаты.OrderBy(к => к.Key))
        {
            var п = _прихожие_окон.GetValueOrDefault(кв);
            int видно = плоскости.Count(к => GodotObject.IsInstanceValid(к.плоскость) && к.плоскость.Visible);
            строки.Add($"кв{кв} {п?.уклад} окон {плоскости.Count} видно {видно} сила {_комнаты_было.GetValueOrDefault(кв).видно:0.00}"
                       + $" шторы {_шторы.GetValueOrDefault(кв):0.00}");
        }
        return строки.Count == 0 ? "комнат нет" : string.Join("; ", строки);
    }
}
