// Иконки ячеек инвентаря — снимки моделей автора (docs/ЕДА_ПЛАН.md,
// этап 2). Рисовать иконки отдельно не нужно: у каждого варианта есть
// модель, и иконка снимается с неё — плесень на батоне и вскрытая банка
// видны в ячейке сразу.
//
// Снимок — маленькое окно своего мира (`SubViewport`, свой World3D,
// прозрачный фон), которое рисуется один раз и держит картинку. Окно
// на вариант, а не на вещь: вариантов у еды десятки, вещей — сотни.
// Окна живут, пока жив экран: текстура окна — это и есть картинка.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ИконкиЕды : Node
{
    private const int РАЗМЕР = 160;
    private readonly Dictionary<string, SubViewport> _снимки = new(StringComparer.Ordinal);

    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    /// <summary>Иконка варианта — или null, если модели нет: тогда ячейка
    /// обходится словом.</summary>
    public Texture2D? Дай(string модель, IReadOnlyList<string> меши)
    {
        if (МоделиАвтора.Первый(модель, меши) is not { } н)
            return null;
        string ключ = модель + "|" + н.имя;
        if (!_снимки.TryGetValue(ключ, out var окно))
        {
            окно = Снять(н);
            _снимки[ключ] = окно;
        }
        return окно.GetTexture();
    }

    /// <summary>Картинка ячейки окошка (27.12.2026): еда — её модель, инструмент — вещь, что видна
    /// в руке, запас — та же вещь, что стоит на полке. Нечем — null, и ячейка обходится словом.</summary>
    public Texture2D? Дай(Вещица в) => в switch
    {
        { еда: { } е } => Дай(е.модель, е.меши),
        { род: РодВещицы.КЛЮЧ } => Дай_узел("ключ", Коридор3D.Ключ_с_биркой),
        { ассет: { Length: > 0 } ассет } => Дай_вещь(ассет),
        { род: РодВещицы.РЕСУРС } => Запас(в.ключ) is { } сделать ? Дай_узел("запас|" + в.ключ, сделать) : null,
        _ => null,
    };

    /// <summary>Чем показать запас: моделью с полки; у чего её нет — сложено из простых тел.</summary>
    private static System.Func<Node3D>? Запас(string ресурс)
    {
        if (Мир.Модель_запаса(ресурс) is { } путь)
            return () => ResourceLoader.Load<PackedScene>(путь).Instantiate<Node3D>();
        static MeshInstance3D Тело(Mesh м, string цвет, Vector3 где, Vector3 поворот = default)
            => new() { Mesh = м, Position = где, RotationDegrees = поворот, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(цвет), Roughness = 0.7f } };
        return ресурс switch
        {
            "патроны" => () =>
            {
                var у = new Node3D();
                foreach (var (x, z, наклон) in new[] { (-0.5f, 0f, 6f), (0f, 0.25f, -4f), (0.5f, 0f, 10f) })
                {
                    var п = new Node3D { Position = new Vector3(x, 0, z), RotationDegrees = new Vector3(0, 0, наклон) };
                    п.AddChild(Тело(new CylinderMesh { TopRadius = 0.2f, BottomRadius = 0.2f, Height = 0.9f }, "#a8321f", new Vector3(0, 0.25f, 0)));
                    п.AddChild(Тело(new CylinderMesh { TopRadius = 0.21f, BottomRadius = 0.23f, Height = 0.3f }, "#c9a24a", new Vector3(0, -0.35f, 0)));
                    у.AddChild(п);
                }
                return у;
            },
            "движок" => () =>
            {
                var у = new Node3D();
                у.AddChild(Тело(new BoxMesh { Size = new Vector3(1, 0.7f, 0.7f) }, "#6b2f22", Vector3.Zero));
                у.AddChild(Тело(new CylinderMesh { TopRadius = 0.3f, BottomRadius = 0.3f, Height = 0.4f }, "#6d6a63", new Vector3(0.6f, 0, 0), new Vector3(0, 0, 90)));
                for (int i = 0; i < 4; i++)
                    у.AddChild(Тело(new BoxMesh { Size = new Vector3(0.5f, 0.05f, 0.5f) }, "#85817a", new Vector3(-0.15f, 0.42f + i * 0.1f, 0)));
                return у;
            },
            "мясо" => () =>
            {
                var у = new Node3D();
                у.AddChild(Тело(new BoxMesh { Size = new Vector3(1, 0.4f, 0.7f) }, "#b9a27c", Vector3.Zero));
                у.AddChild(Тело(new BoxMesh { Size = new Vector3(1.03f, 0.43f, 0.05f) }, "#5a4630", Vector3.Zero));
                у.AddChild(Тело(new BoxMesh { Size = new Vector3(0.05f, 0.43f, 0.73f) }, "#5a4630", Vector3.Zero));
                return у;
            },
            _ => null,
        };
    }

    /// <summary>Иконка вещи в руках по ассету (ночь 30.11, блок 29): модель
    /// автора или сделанная кодом (`Руки3D.Модель`), иначе заглушка — снимок
    /// той же вещи, что видна в руке.</summary>
    public Texture2D Дай_вещь(string ассет)
        => Дай_узел("вещь|" + ассет, () => Руки3D.Модель(ассет) ?? Руки3D.Заглушка(ассет));

    /// <summary>Сама вещь узлом — для руки (`Герой.Рука_в_карман`): большая сторона равна
    /// <paramref name="размер"/>, середина в нуле. Модели нет — свёрток.</summary>
    public static Node3D Узел_вещи(Вещица в, float размер)
    {
        var сам = в switch
        {
            { еда: { } е } when МоделиАвтора.Первый(е.модель, е.меши) is { } н => МоделиАвтора.Узел(н, 1f),
            { ассет: { Length: > 0 } ассет } => Руки3D.Модель(ассет) ?? Руки3D.Заглушка(ассет),
            { род: РодВещицы.РЕСУРС } when Запас(в.ключ) is { } сделать => сделать(),
            _ => Запас("мясо")!(),
        };
        return В_единицу(сам, размер);
    }

    /// <summary>Рамка вещи по её сеткам — в <paramref name="размер"/>, серединой в ноль.</summary>
    private static Node3D В_единицу(Node3D вещь, float размер = 1f)
    {
        var рамка = new Aabb();
        bool есть = false;
        foreach (var н in вещь.FindChildren("*", "MeshInstance3D", true, false).Append(вещь))
        {
            if (н is not MeshInstance3D mi)
                continue;
            var т = Transform3D.Identity;
            for (Node? у = mi; у is not null; у = у.GetParent())       // и свой поворот вещи: модели автора стоят повёрнутыми
                if (у is Node3D у3)
                    т = у3.Transform * т;
            var р = т * mi.GetAabb();
            рамка = есть ? рамка.Merge(р) : р;
            есть = true;
        }
        float больше = Math.Max(рамка.Size.X, Math.Max(рамка.Size.Y, рамка.Size.Z));
        var держатель = new Node3D { Scale = Vector3.One * (больше > 1e-6f ? размер / больше : размер) };
        var внутри = new Node3D { Position = -рамка.GetCenter() };
        внутри.AddChild(вещь);
        держатель.AddChild(внутри);
        return держатель;
    }

    private Texture2D Дай_узел(string ключ, System.Func<Node3D> сделать)
    {
        if (!_снимки.TryGetValue(ключ, out var окно))
        {
            окно = new SubViewport
            {
                Size = new Vector2I(РАЗМЕР, РАЗМЕР),
                OwnWorld3D = true,
                TransparentBg = true,
                RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
                Msaa3D = Viewport.Msaa.Msaa4X,
            };
            // длинное и тонкое (молоток, топор) — наискось, стоячее (банка с водой, дрова) — прямо
            bool в_руку = ключ.StartsWith("вещь|", StringComparison.Ordinal);
            var ось = new Node3D { RotationDegrees = в_руку ? new Vector3(15, 40, -35) : new Vector3(20, 32, 0) };
            ось.AddChild(В_единицу(сделать()));
            окно.AddChild(ось);
            Свет_и_глаз(окно, даль: в_руку ? 2.0f : 2.15f);
            AddChild(окно);
            _снимки[ключ] = окно;
        }
        return окно.GetTexture();
    }

    /// <summary>Свет и глаз окна снимка — без модели (для вещей в руках).</summary>
    private static void Свет_и_глаз(SubViewport окно, float даль)
    {
        окно.AddChild(new Camera3D
        {
            Position = new Vector3(0, 0, даль),
            Fov = 35,
            Near = 0.01f,
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.ClearColor,
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color("#9a948a"),
                AmbientLightEnergy = 0.9f,
            },
            Current = true,
        });
        окно.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-40, 30, 0),
            LightEnergy = 1.3f,
            LightColor = new Color("#f2e6d0"),
        });
    }

    private SubViewport Снять(МоделиАвтора.Найдено н)
    {
        var окно = new SubViewport
        {
            Size = new Vector2I(РАЗМЕР, РАЗМЕР),
            OwnWorld3D = true,
            TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
            Msaa3D = Viewport.Msaa.Msaa4X,
        };
        Сцена(окно, н, рыск: 35f, тангаж: 22f, даль: 2.05f, фон: null);
        AddChild(окно);
        return окно;
    }

    /// <summary>
    /// Поставить модель в окно: ось с моделью, середина которой в нуле,
    /// свет и глаз. Общая для иконки и карточки — чтобы вещь в ячейке
    /// и в карточке выглядела одинаково. Возвращает ось: её и крутят.
    /// </summary>
    public static Node3D Сцена(SubViewport окно, МоделиАвтора.Найдено н, float рыск, float тангаж,
                               float даль, Color? фон)
    {
        var ось = new Node3D { RotationDegrees = new Vector3(тангаж, рыск, 0) };
        окно.AddChild(ось);
        var модель = МоделиАвтора.Узел(н, 1.0f);
        // Узел ставит низ на ноль — поднять середину в центр оси
        var р = н.рамка;
        float больше = Math.Max(р.Size.X, Math.Max(р.Size.Y, р.Size.Z));
        float высота = больше > 1e-6f ? р.Size.Z / больше : 0f;
        модель.Position = new Vector3(0, -высота / 2, 0);
        ось.AddChild(модель);

        var среда = new Godot.Environment
        {
            BackgroundMode = фон is null ? Godot.Environment.BGMode.ClearColor : Godot.Environment.BGMode.Color,
            BackgroundColor = фон ?? new Color(0, 0, 0, 0),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("#9a948a"),
            AmbientLightEnergy = 0.9f,
        };
        окно.AddChild(new Camera3D
        {
            Position = new Vector3(0, 0, даль),
            Fov = 35,
            Near = 0.01f,
            Environment = среда,
            Current = true,
        });
        окно.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-40, 30, 0),
            LightEnergy = 1.3f,
            LightColor = new Color("#f2e6d0"),
        });
        окно.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-10, -150, 0),
            LightEnergy = 0.35f,
            LightColor = new Color("#b8c8e0"),
        });
        return ось;
    }
}
