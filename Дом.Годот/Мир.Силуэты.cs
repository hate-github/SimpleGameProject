// Человек в окне (план ночи 02.12.2026, блок 4): когда — `Дом.Экран.Силуэт`,
// где — по стеклу квартиры из файла дома, как труба (`Стёкла_фасада`):
// первое окно фасада, тёмная фигура по стеклу снаружи, против света.
// Только вечером, только в горящем окне, и не за одеялом — сквозь него
// не видно; своё окно — без фигуры: ты не дома, раз смотришь на него.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly Dictionary<int, MeshInstance3D> _силуэты = new();
    private double _силуэты_t, _силуэты_след;
    private StandardMaterial3D? _силуэт_мат;

    private void Силуэты_кадр(double delta)
    {
        _силуэты_t += delta;
        if (_силуэты_t < _силуэты_след)
            return;
        _силуэты_след = _силуэты_t + 0.5;
        foreach (var (кв, стекло) in _стёкла_квартир)
        {
            bool стоит = кв != _своя && _горят.Contains(кв) && _ночь_окон > 0.35f
                         && _сквозь.GetValueOrDefault(кв, 1f) >= 0.6f
                         && (Проба_все_силуэты || Дом.Экран.Силуэт.Стоит(кв, _силуэты_t));
            if (!_силуэты.TryGetValue(кв, out var ф) || !GodotObject.IsInstanceValid(ф))
            {
                if (!стоит || !GodotObject.IsInstanceValid(стекло) || Силуэт_в(стекло) is not { } новый)
                    continue;
                _силуэты[кв] = ф = новый;
            }
            ф.Visible = стоит;
        }
    }

    /// <summary>Проба (ставит только песочница): у всех горящих окон разом.</summary>
    public bool Проба_все_силуэты { get; set; }

    /// <summary>Проба: всем, кто стоит на лестнице, — это в руки.</summary>
    public int Проба_в_руки(Дом.Экран.Руки руки)
    {
        int n = 0;
        foreach (var ф in _люди.Values.Where(GodotObject.IsInstanceValid))
        {
            ф.Держать(руки, new Дом.Экран.Движение(Дом.Экран.Анимация.Idle));
            n++;
        }
        return n;
    }

    /// <summary>Сколько фигур сейчас стоит в окнах (проба).</summary>
    public int Силуэтов_видно() => _силуэты.Values.Count(ф => GodotObject.IsInstanceValid(ф) && ф.Visible);

    private MeshInstance3D? Силуэт_в(MeshInstance3D стекло)
    {
        if (Стёкла_фасада(стекло) is not Aabb р || р.Size.Y < 0.5f)
            return null;
        if (!ResourceLoader.Exists("res://модели/квартира/силуэт.png"))
            return null;
        _силуэт_мат ??= new StandardMaterial3D
        {
            AlbedoTexture = GD.Load<Texture2D>("res://модели/квартира/силуэт.png"),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Back,
        };
        bool вдоль_x = р.Size.X >= р.Size.Z;
        float знак = вдоль_x ? (Mathf.Sign(р.GetCenter().Z) is 0 ? 1 : Mathf.Sign(р.GetCenter().Z))
                             : (Mathf.Sign(р.GetCenter().X) is 0 ? 1 : Mathf.Sign(р.GetCenter().X));
        var наружу = вдоль_x ? new Vector3(0, 0, знак) : new Vector3(знак, 0, 0);
        var вдоль = вдоль_x ? Vector3.Right : Vector3.Back;
        float начало = вдоль_x ? р.Position.X : р.Position.Z;
        var лицо = р.GetCenter() + наружу * ((вдоль_x ? р.Size.Z : р.Size.X) / 2 + 0.012f);
        float высота = р.Size.Y * 0.96f;
        // в первое окно фасада, ближе к середине его
        var где = лицо + вдоль * (начало + 0.6f - (вдоль_x ? лицо.X : лицо.Z))
                  + Vector3.Up * (р.Position.Y + высота / 2 - лицо.Y);
        float рыск = вдоль_x ? (знак > 0 ? 0 : 180) : (знак > 0 ? 90 : -90);
        var ф = new MeshInstance3D
        {
            Name = "силуэт_в_окне",
            Mesh = new QuadMesh { Size = new Vector2(высота / 1.5f, высота) },
            Position = где,
            RotationDegrees = new Vector3(0, рыск, 0),
            MaterialOverride = _силуэт_мат,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        AddChild(ф);
        return ф;
    }
}
