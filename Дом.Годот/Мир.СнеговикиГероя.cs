// Снеговики героя (вечер 02.12.2026): слепил у сугроба — стоит перед ним, лицом
// к нему: три кома, камешки вместо глаз, без носа (морковка нужнее в супе). Метель
// заносит его, как снеговика у качелей (`Фон.Снеговик`), но от дня лепки. Мимо
// сохранения: новая жизнь и загрузка строят двор заново.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private readonly List<(Node3D узел, float низ, int день_метели, int день_героя)> _снеговики_героя = new();

    /// <summary>Сколько снеговиков герой слепил в этом мире.</summary>
    public int Снеговиков_героя => _снеговики_героя.Count;

    /// <summary>Лепил ли в этот день героя (раз в день).</summary>
    public bool Лепил_в_день(int день_героя) => _снеговики_героя.Any(с => с.день_героя == день_героя);

    /// <summary>Поставить снеговика героя: низом на <paramref name="где"/>, повёрнутым
    /// на <paramref name="поворот"/> (лицо — −Z узла).</summary>
    public void Слепить_снеговика(Vector3 где, float поворот, int день_метели, int день_героя)
    {
        var снег = new StandardMaterial3D { AlbedoColor = new Color("#e6ebef"), Roughness = 0.95f };
        var камень = new StandardMaterial3D { AlbedoColor = new Color("#2a2826"), Roughness = 0.9f };
        var с = new Node3D { Name = $"снеговик_героя{_снеговики_героя.Count}" };
        foreach (var (r, y) in new[] { (0.3f, 0.26f), (0.22f, 0.66f), (0.15f, 0.96f) })
            с.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = r, Height = r * 1.85f, RadialSegments = 10, Rings = 5 },
                MaterialOverride = снег,
                Position = new Vector3(0, y, 0),
            });
        foreach (float x in new[] { -0.05f, 0.05f })
            с.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.02f, Height = 0.04f },
                MaterialOverride = камень,
                Position = new Vector3(x, 1.0f, -0.135f),
            });
        AddChild(с);
        с.GlobalPosition = где;
        с.Rotation = new Vector3(0, поворот, 0);
        _снеговики_героя.Add((с, где.Y, день_метели, день_героя));
    }

    /// <summary>Метель заносит снеговиков героя — от дня лепки; ушёл в снег
    /// по макушку — не видно.</summary>
    public void Снеговики_героя(int день_метели)
    {
        foreach (var (у, низ, день, _) in _снеговики_героя)
        {
            if (!IsInstanceValid(у))
                continue;
            double г = Math.Max(0.0, Дом.Экран.Фон.Снеговик(день_метели) - Дом.Экран.Фон.Снеговик(день));
            у.Visible = г < 1.0;
            у.GlobalPosition = у.GlobalPosition with { Y = низ - (float)г };
        }
    }

    /// <summary>Где последний снеговик героя и виден ли (проба).</summary>
    public string Снеговик_героя_где()
        => _снеговики_героя.Count == 0 || !IsInstanceValid(_снеговики_героя[^1].узел) ? "нет"
         : $"{_снеговики_героя[^1].узел.GlobalPosition.Y:0.00} (лепил на {_снеговики_героя[^1].низ:0.00}), виден {_снеговики_героя[^1].узел.Visible}";
}
