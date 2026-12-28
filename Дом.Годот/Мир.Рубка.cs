// Деревья двора под топор (24.12.2026, пересмотр мини-игр, 3.7; правила —
// `Дом.Ядро/Петля/Рубка.cs`, дела — `ДомУзел.Рубка.cs`). У каждого дерева по гнезду сцены —
// область под прицелом у ствола. Срубленное прячется: на его месте пень, рядом лежит
// ствол, а когда наколото — остаток поленьев. Модель — `конвейер/дрова_кодом.py`
// (`FelledTree`: пень, ствол вдоль +Z комлем в нуле, поленья).

using Godot;
using Дом.Ядро;

namespace Дом.Годот;

public partial class Мир
{
    private sealed class ДеревоДвора
    {
        public required string имя;
        public required Vector3 где;
        public required float высота;
        public required Node3D? стоит;
        public required Предмет предмет;
        public Node3D? пень, ствол, поленья;
        public required CollisionShape3D ствол_твёрдый;
    }

    /// <summary>Радиус ствола у земли — доля высоты дерева: в него упираются (F2 29.12, № 25), а ветви не держат.</summary>
    private const float СТВОЛ_ДОЛЯ = 0.062f;

    private readonly List<ДеревоДвора> _рубят = new();

    /// <summary>Область у ствола и у пня с тем, что лежит рядом (м).</summary>
    private static readonly Vector3 У_СТВОЛА = new(0.7f, 2.2f, 0.7f), У_ПНЯ = new(1.5f, 0.9f, 1.5f);

    /// <summary>Деревья под прицелом: гнездо сцены и предмет.</summary>
    public IEnumerable<(string дерево, Предмет предмет)> Деревья_предметы => _рубят.Select(д => (д.имя, д.предмет));

    private void Дерево_под_топор(string имя, Vector3 где, float высота, Node3D? стоит)
    {
        var п = Предмет.Вокруг(this, new Aabb(где - new Vector3(У_СТВОЛА.X / 2, 0, У_СТВОЛА.Z / 2), У_СТВОЛА), 0f, $"под_топор_{имя}");
        п.Активен = false;                      // незачем — под прицелом пусто (`ДомУзел.Рубка`)
        _рубят.Add(new ДеревоДвора { имя = имя, где = где, высота = высота, стоит = стоит, предмет = п, ствол_твёрдый = Ствол_твёрдый(где, высота) });
    }

    /// <summary>Твёрдость ствола — для тела героя: сетка ходьбы её не видит, прицел сквозь неё берёт дерево.</summary>
    private CollisionShape3D Ствол_твёрдый(Vector3 где, float высота)
    {
        var форма = new CollisionShape3D { Shape = new CylinderShape3D { Radius = высота * СТВОЛ_ДОЛЯ, Height = 2.4f } };
        var тело = new StaticBody3D { Name = "ствол", CollisionLayer = СЛОЙ_ПЕРИЛ, CollisionMask = 0, Position = где + Vector3.Up * 1.2f };
        тело.AddChild(форма);
        AddChild(тело);
        return форма;
    }

    /// <summary>Как стоят и лежат деревья: из округи — после дела, загрузки и новой жизни.</summary>
    public void Деревья_двора(Рубка? рубка, bool есть_зачем)
    {
        foreach (var д in _рубят)
        {
            var что = рубка?.Что(д.имя) ?? ЧтоСДеревом.СТОИТ;
            double у_пня = рубка?.У_пня(д.имя) ?? 0.0;
            bool стоит = что == ЧтоСДеревом.СТОИТ;
            д.предмет.Активен = что switch { ЧтоСДеревом.ПЕНЬ => у_пня > 0, _ => есть_зачем };
            if (!стоит && д.пень is null)
                Свалить(д);
            if (д.стоит is not null)
                д.стоит.Visible = стоит;
            д.ствол_твёрдый.Disabled = !стоит;
            if (д.пень is not null)
                д.пень.Visible = !стоит;
            if (д.ствол is not null)
                д.ствол.Visible = что == ЧтоСДеревом.ЛЕЖИТ;
            if (д.поленья is not null)
                д.поленья.Visible = что == ЧтоСДеревом.ПЕНЬ && у_пня > 0;
            var размер = стоит ? У_СТВОЛА : У_ПНЯ;
            var сдвиг = стоит ? Vector3.Zero : Куда_валить(д.где) * 0.4f;
            if (д.предмет.GetChildOrNull<CollisionShape3D>(0) is { Shape: BoxShape3D коробка })
            {
                коробка.Size = размер;
                д.предмет.Position = д.где + сдвиг + Vector3.Up * (размер.Y / 2);
            }
            // снежок летит сквозь срубленное: ствола больше нет
            _деревья.RemoveAll(x => x.где.IsEqualApprox(д.где));
            if (стоит)
                _деревья.Add((д.где, д.высота));
        }
    }

    /// <summary>Длина лежащего ствола и сколько свободного места ему надо по сторонам (м).</summary>
    private const float СТВОЛ_ДЛИНА = 3.6f, СТВОЛУ_МЕСТА = 0.5f;

    /// <summary>Куда валят: от дома, наружу — тропа соседей идёт у подъезда; лёг бы
    /// в сугроб или в вал вокруг двора — отворачивают (`Рубка.Куда`).</summary>
    private Vector3 Куда_валить(Vector3 где)
    {
        var сугробы = Гнёзда("сугроб").Select(с => (x: с.где.Origin.X, z: с.где.Origin.Z,
            r: Mathf.Max(с.где.Basis.Scale.X, с.где.Basis.Scale.Z) / 2 + СТВОЛУ_МЕСТА)).ToList();
        double Снег(double x, double z)
            => сугробы.Any(с => Math.Pow(x - с.x, 2) + Math.Pow(z - с.z, 2) < с.r * с.r) ? 1.0 : Дом.Экран.ВалСнега.Высота(_горбы_вала, x, z);
        float угол = (float)Рубка.Куда(где.X, где.Z, СТВОЛ_ДЛИНА, Снег);
        return new Vector3(Mathf.Sin(угол), 0, Mathf.Cos(угол));
    }

    private void Свалить(ДеревоДвора д)
    {
        var куда = Куда_валить(д.где);
        float рыск = Mathf.RadToDeg(Mathf.Atan2(куда.X, куда.Z));
        д.пень = Часть_рубки("Stump", д.где, рыск);
        д.ствол = Часть_рубки("Trunk", д.где + куда * 0.45f, рыск);
        д.поленья = Часть_рубки("Pile", д.где + куда * 0.85f, рыск + 78f);
    }

    /// <summary>Часть модели на своём месте: оси и нуль — из файла (низ в нуле).</summary>
    private Node3D? Часть_рубки(string часть, Vector3 где, float поворот)
    {
        const string ФАЙЛ = ДВОР_GLB + "FelledTree.glb";
        if (!ResourceLoader.Exists(ФАЙЛ) || GD.Load<PackedScene>(ФАЙЛ)?.Instantiate() is not Node3D сцена)
        {
            GD.PrintErr($"нет модели {ФАЙЛ}");
            return null;
        }
        foreach (var н in сцена.FindChildren("*", "MeshInstance3D", true, false))
            ((Node3D)н).Visible = н.Name.ToString().Contains(часть, StringComparison.Ordinal);
        сцена.Position = где;
        сцена.RotationDegrees = new Vector3(0, поворот, 0);
        AddChild(сцена);
        return сцена;
    }

    /// <summary>Проба: что с деревьями сейчас и куда лёг ствол.</summary>
    public string Деревья_словами()
        => string.Join("; ", _рубят.Select(д => $"{д.имя} {д.где.X:0.0}/{д.где.Z:0.0} {(д.стоит?.Visible == true ? "стоит" : д.ствол?.Visible == true ? "лежит" : "пень")}"
                                                + $"{(д.поленья?.Visible == true ? " с поленьями" : "")}{(д.предмет.Активен ? "" : " (не берут)")}"));
}
