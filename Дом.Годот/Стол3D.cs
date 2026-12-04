// Поле сценки мини-игры в объёме (план ночи 05.12, п. 4; автор: «сделай мини
// игры не 2д а 3д»). Логика сценок прежняя — `Дом.Экран.Кухня`, `Руками`,
// `Замки`, поле 1.6 × 1, проверяется ботами в консоли; здесь поле лежит
// в своём маленьком мире (`SubViewport` со своим World3D): столом — камера
// сверху наискось (готовка, волок) — или стеной — камера спереди (рама,
// доска на козлах, дверь, замок, решётка, гермодверь).
//
// Рисуется «сразу»: каждый кадр сценка заново ставит фигуры — шар (эллипсоид),
// цилиндр, брус, палку, шестигранник — из пула, лишние прячутся. Свет — лампа
// сверху сбоку с тенью, мягкий заполняющий; подсветка того, куда действовать, —
// фигуры со свечением (`свет`).
//
// Оси доски: x — по полю вправо (середина поля — ноль), y — вверх по экрану
// (поле y вниз), z — к зрителю (над столом — вверх). `П(x, y, h)` переводит
// точку поля на высоте h. Мышь — луч камеры в плоскость доски на высоте
// руки (`Поле_под`): у стола предмет выше плоскости сдвинулся бы под рукой.

using Godot;
using System.Collections.Generic;
using Дом.Экран;

namespace Дом.Годот;

public partial class Стол3D : SubViewportContainer
{
    public enum Вид { СТОЛ, СТЕНА }

    /// <summary>Камера стола: высота и отступ к зрителю, угол обзора — поле 1.6 × 1
    /// целиком при соотношении окна 1.6 (с запасом на то, что торчит над столом).</summary>
    public static readonly Vector3 КАМЕРА_СТОЛА = new(0, 1.75f, 1.05f);
    public const float FOV_СТОЛА = 32f;
    public static readonly Vector3 КАМЕРА_СТЕНЫ = new(0, 0.25f, 2.05f);
    public const float FOV_СТЕНЫ = 31f;

    private SubViewport _вид = null!;
    private Camera3D _камера = null!;
    private Node3D _доска = null!;
    private Вид _как = Вид.СТОЛ;
    private bool _готов;

    private const int ШАР = 0, ЦИЛИНДР = 1, БРУС = 2, ШЕСТЬ = 3;
    private static readonly Mesh[] МЕШИ =
    {
        new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 24, Rings = 12 },
        new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1f, RadialSegments = 20, Rings = 1 },
        new BoxMesh { Size = Vector3.One },
        new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1f, RadialSegments = 6, Rings = 1 },
    };
    private readonly List<MeshInstance3D>[] _пул = { new(), new(), new(), new() };
    private readonly int[] _занято = new int[4];
    private readonly Dictionary<long, StandardMaterial3D> _краски = new();

    /// <summary>Модели вещей (нож, доска, молоток…) — пул копий по пути файла
    /// и рамка модели в её осях; файла нет — `есть` ложно, и сценка рисует
    /// вещь фигурами, как прежде.</summary>
    private sealed class Модели
    {
        public PackedScene? сцена;
        public Aabb рамка;
        public readonly List<Node3D> пул = new();
        public int занято;
    }
    private readonly Dictionary<string, Модели> _модели = new(System.StringComparer.Ordinal);

    /// <summary>Фигур в кадре — сколько поставлено (проба).</summary>
    public int Фигур => _занято[0] + _занято[1] + _занято[2] + _занято[3];

    /// <summary>Моделей в кадре — по файлу (проба).</summary>
    public string Моделей()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var (путь, м) in _модели)
            if (м.занято > 0)
                sb.Append(sb.Length > 0 ? ", " : "").Append(путь[(путь.LastIndexOf('/') + 1)..]).Append(м.занято > 1 ? $"×{м.занято}" : "");
        return sb.Length == 0 ? "моделей нет" : sb.ToString();
    }
    public Вид Как => _как;

    public override void _Ready()
    {
        Stretch = true;
        MouseFilter = MouseFilterEnum.Ignore;
        _вид = new SubViewport
        {
            OwnWorld3D = true,
            Msaa3D = Viewport.Msaa.Msaa4X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible,
            HandleInputLocally = false,
        };
        AddChild(_вид);
        var среда = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.05f, 0.045f, 0.04f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.62f, 0.6f, 0.56f),
            AmbientLightEnergy = 0.5f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        _вид.AddChild(new WorldEnvironment { Environment = среда });
        var лампа = new DirectionalLight3D
        {
            ShadowEnabled = true,
            DirectionalShadowMaxDistance = 6f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            LightEnergy = 1.15f,
            LightColor = new Color(1f, 0.95f, 0.86f),
            RotationDegrees = new Vector3(-58, -32, 0),
        };
        _вид.AddChild(лампа);
        _вид.AddChild(new OmniLight3D
        {
            OmniRange = 5f,
            LightEnergy = 0.45f,
            LightColor = new Color(1f, 0.86f, 0.68f),
            Position = new Vector3(0.9f, 1.3f, 1.2f),
        });
        _камера = new Camera3D { Current = true };
        _вид.AddChild(_камера);
        _доска = new Node3D();
        _вид.AddChild(_доска);
        _готов = true;
        Поставить(Вид.СТОЛ);
    }

    /// <summary>Повернуть доску и камеру: столом (доска лежит, z — вверх) или стеной.</summary>
    private void Поставить(Вид как)
    {
        _как = как;
        if (как == Вид.СТОЛ)
        {
            _доска.Rotation = new Vector3(-Mathf.Pi / 2, 0, 0);
            _камера.Fov = FOV_СТОЛА;
            _камера.LookAtFromPosition(КАМЕРА_СТОЛА, new Vector3(0, 0, 0.06f), Vector3.Up);
        }
        else
        {
            _доска.Rotation = Vector3.Zero;
            _камера.Fov = FOV_СТЕНЫ;
            _камера.LookAtFromPosition(КАМЕРА_СТЕНЫ, new Vector3(0, 0.02f, 0), Vector3.Up);
        }
    }

    /// <summary>Начать кадр: все фигуры — снова в пул.</summary>
    public void Начать(Вид как)
    {
        if (!_готов)
            return;
        if (как != _как)
            Поставить(как);
        System.Array.Clear(_занято);
        foreach (var м in _модели.Values)
            м.занято = 0;
    }

    /// <summary>Кончить кадр: что не поставлено в этом кадре — спрятать.</summary>
    public void Кончить()
    {
        for (int ф = 0; ф < _пул.Length; ф++)
            for (int i = _занято[ф]; i < _пул[ф].Count; i++)
                _пул[ф][i].Visible = false;
        foreach (var м in _модели.Values)
            for (int i = м.занято; i < м.пул.Count; i++)
                м.пул[i].Visible = false;
    }

    // ---- модели ----

    private Модели Файл(string путь)
    {
        if (_модели.TryGetValue(путь, out var м))
            return м;
        м = new Модели();
        if (ResourceLoader.Exists(путь) && GD.Load<PackedScene>(путь) is { } сцена)
        {
            м.сцена = сцена;
            var корень = сцена.Instantiate<Node3D>();
            bool первая = true;
            var меши = new List<(MeshInstance3D, Transform3D)>();
            if (корень is MeshInstance3D сам && сам.Mesh is not null)
                меши.Add((сам, Transform3D.Identity));
            меши.AddRange(Меши(корень, Transform3D.Identity));
            foreach (var (меш, т) in меши)
            {
                var р = т * меш.GetAabb();
                м.рамка = первая ? р : м.рамка.Merge(р);
                первая = false;
            }
            корень.Free();
            if (первая)
                м.сцена = null;     // в файле нет ни одного меша — рисовать фигурами
        }
        _модели[путь] = м;
        return м;
    }

    private static IEnumerable<(MeshInstance3D, Transform3D)> Меши(Node узел, Transform3D выше)
    {
        foreach (var ребёнок in узел.GetChildren())
        {
            var т = ребёнок is Node3D н ? выше * н.Transform : выше;
            if (ребёнок is MeshInstance3D меш && меш.Mesh is not null)
                yield return (меш, т);
            foreach (var x in Меши(ребёнок, т))
                yield return x;
        }
    }

    /// <summary>Рамка модели в её осях (null — файла нет).</summary>
    public Aabb? Рамка(string путь)
        => _готов && Файл(путь) is { сцена: not null } м ? м.рамка : null;

    /// <summary>Поставить модель в осях доски; false — файла нет (рисуй фигурами).</summary>
    public bool Модель(string путь, Transform3D т, Color? налёт = null)
    {
        if (!_готов || Файл(путь) is not { сцена: { } сцена } м)
            return false;
        if (м.занято == м.пул.Count)
        {
            var н = сцена.Instantiate<Node3D>();
            _доска.AddChild(н);
            м.пул.Add(н);
        }
        var копия = м.пул[м.занято++];
        копия.Visible = true;
        копия.Transform = т;
        // налёт — краска поверх своей (лом красным: чёрный на тёмной двери пропадал)
        var поверх = налёт is { } ц ? Налёт(ц) : null;
        if (копия.GetMeta("nalyot", "").AsString() != (поверх is null ? "" : ц_ключ(налёт!.Value)))
        {
            копия.SetMeta("nalyot", поверх is null ? "" : ц_ключ(налёт!.Value));
            foreach (var (меш, _) in Меши(копия, Transform3D.Identity))
                меш.MaterialOverlay = поверх;
        }
        return true;
    }

    private static string ц_ключ(Color ц) => ц.ToHtml();

    private readonly Dictionary<string, StandardMaterial3D> _налёты = new(System.StringComparer.Ordinal);

    private StandardMaterial3D Налёт(Color ц)
    {
        string к = ц_ключ(ц);
        if (!_налёты.TryGetValue(к, out var м))
            _налёты[к] = м = new StandardMaterial3D
            {
                AlbedoColor = ц,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                Roughness = 0.55f,
                Metallic = 0.2f,
            };
        return м;
    }

    /// <summary>Точка поля на высоте h — в оси доски.</summary>
    public static Vector3 П(float x, float y, float h = 0f) => new(x - Сценка.ШИРИНА / 2, 0.5f - y, h);

    /// <summary>Где на поле мышь: луч камеры в плоскость доски на высоте <paramref name="высота"/>.</summary>
    public Vector2? Поле_под(Vector2 мышь, float высота = 0f)
    {
        if (!_готов || !IsInsideTree())
            return null;
        var о = _камера.ProjectRayOrigin(мышь);
        var н = _камера.ProjectRayNormal(мышь);
        var т = _доска.GlobalTransform;
        var нормаль = т.Basis.Z.Normalized();
        var точка = т * new Vector3(0, 0, высота);
        float д = н.Dot(нормаль);
        if (Mathf.Abs(д) < 1e-4f)
            return null;
        float t = (точка - о).Dot(нормаль) / д;
        if (t < 0)
            return null;
        var л = т.AffineInverse() * (о + н * t);
        return new Vector2(л.X + Сценка.ШИРИНА / 2, 0.5f - л.Y);
    }

    /// <summary>Где на окне точка поля на высоте h (подписи поверх объёма).</summary>
    public Vector2 На_окне(float x, float y, float h = 0f)
        => _готов ? _камера.UnprojectPosition(_доска.GlobalTransform * П(x, y, h)) : Vector2.Zero;

    // ---- фигуры ----

    private MeshInstance3D Взять(int ф, Color цвет, float свет, bool металл)
    {
        var пул = _пул[ф];
        if (_занято[ф] == пул.Count)
        {
            var н = new MeshInstance3D { Mesh = МЕШИ[ф] };
            _доска.AddChild(н);
            пул.Add(н);
        }
        var м = пул[_занято[ф]++];
        м.Visible = true;
        м.MaterialOverride = Краска(цвет, свет, металл);
        м.CastShadow = цвет.A < 0.99f || свет > 0
            ? GeometryInstance3D.ShadowCastingSetting.Off
            : GeometryInstance3D.ShadowCastingSetting.On;
        return м;
    }

    private StandardMaterial3D Краска(Color ц, float свет, bool металл)
    {
        long ключ = ((long)ц.ToRgba32() << 9) | ((long)Mathf.Clamp((int)(свет * 64), 0, 255) << 1) | (металл ? 1L : 0L);
        if (_краски.TryGetValue(ключ, out var к))
            return к;
        к = new StandardMaterial3D
        {
            AlbedoColor = ц,
            Roughness = металл ? 0.38f : 0.78f,
            Metallic = металл ? 0.55f : 0f,
        };
        if (ц.A < 0.99f)
            к.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        if (свет > 0)
        {
            к.EmissionEnabled = true;
            к.Emission = new Color(ц.R, ц.G, ц.B);
            к.EmissionEnergyMultiplier = свет;
        }
        if (_краски.Count > 4000)
            _краски.Clear();          // прожар и пульс красят много оттенков — кэш не растёт без меры
        _краски[ключ] = к;
        return к;
    }

    /// <summary>Эллипсоид: середина и полуоси (x, y — по полю, z — высота).</summary>
    public void Шар(Vector3 ц, Vector3 r, Color цвет, float свет = 0f, bool металл = false)
        => Взять(ШАР, цвет, свет, металл).Transform = new Transform3D(Basis.FromScale(r * 2), ц);

    public void Шар(Vector3 ц, float r, Color цвет, float свет = 0f, bool металл = false)
        => Шар(ц, new Vector3(r, r, r), цвет, свет, металл);

    /// <summary>Цилиндр стоймя (ось — z доски): низ, радиус, высота.</summary>
    public void Цилиндр(Vector3 низ, float r, float высота, Color цвет, float свет = 0f, bool металл = false)
        => Взять(ЦИЛИНДР, цвет, свет, металл).Transform = new Transform3D(
            new Basis(Vector3.Right, Mathf.Pi / 2) * Basis.FromScale(new Vector3(2 * r, высота, 2 * r)),
            низ + new Vector3(0, 0, высота / 2));

    /// <summary>Шестигранная призма стоймя (гайка), повёрнутая вокруг своей оси.</summary>
    public void Шестигранник(Vector3 низ, float r, float высота, float поворот, Color цвет, float свет = 0f, bool металл = true)
        => Взять(ШЕСТЬ, цвет, свет, металл).Transform = new Transform3D(
            new Basis(Vector3.Right, Mathf.Pi / 2) * new Basis(Vector3.Up, поворот) * Basis.FromScale(new Vector3(2 * r, высота, 2 * r)),
            низ + new Vector3(0, 0, высота / 2));

    /// <summary>Палка (цилиндр) от точки до точки.</summary>
    public void Палка(Vector3 а, Vector3 б, float r, Color цвет, float свет = 0f, bool металл = false)
    {
        var д = б - а;
        float l = д.Length();
        if (l < 1e-5f)
            return;
        var н = д / l;
        Basis пов = н.Y < -0.9999f ? new Basis(Vector3.Right, Mathf.Pi)
                  : н.Y > 0.9999f ? Basis.Identity
                  : new Basis(new Quaternion(Vector3.Up, н));
        Взять(ЦИЛИНДР, цвет, свет, металл).Transform = new Transform3D(
            пов * Basis.FromScale(new Vector3(2 * r, l, 2 * r)), (а + б) / 2);
    }

    /// <summary>Брус: середина, размер (по осям доски до поворота), поворот вокруг z доски
    /// (против часовой при y вверх — то есть по часовой на поле с y вниз).</summary>
    public void Брус(Vector3 ц, Vector3 размер, Color цвет, float поворот = 0f, float свет = 0f, bool металл = false)
        => Взять(БРУС, цвет, свет, металл).Transform = new Transform3D(
            new Basis(Vector3.Back, поворот) * Basis.FromScale(размер), ц);

    /// <summary>Брус по полю: прямоугольник поля (x, y — левый верх, ш, в) на высоте от h0 толщиной t.</summary>
    public void Плита(float x, float y, float ш, float в, float h0, float t, Color цвет, float свет = 0f, bool металл = false)
        => Брус(П(x + ш / 2, y + в / 2, h0 + t / 2), new Vector3(ш, в, t), цвет, 0f, свет, металл);

    /// <summary>Дуга окружности поля (углы — как у 2D: от оси x поля к оси y поля,
    /// то есть по часовой на экране) палками на высоте h.</summary>
    public void Дуга(float x, float y, float r, float а0, float а1, float h, float толщина, Color цвет, float свет = 0f, int n = 24, bool металл = false)
    {
        if (n < 1)
            return;
        var пред = П(x + r * Mathf.Cos(а0), y + r * Mathf.Sin(а0), h);
        for (int k = 1; k <= n; k++)
        {
            float а = а0 + (а1 - а0) * k / n;
            var т = П(x + r * Mathf.Cos(а), y + r * Mathf.Sin(а), h);
            Палка(пред, т, толщина / 2, цвет, свет, металл);
            пред = т;
        }
    }

    /// <summary>Стенка по кругу поля (борт кастрюли, сковороды): n брусков
    /// касательной от h0 до h1, середина стенки — на радиусе r.</summary>
    public void Стенка(float x, float y, float r, float h0, float h1, float толщина, Color цвет, int n = 28, bool металл = false)
    {
        float шаг = Mathf.Tau / n;
        float длина = 2 * (r + толщина / 2) * Mathf.Tan(шаг / 2) + 0.002f;
        for (int k = 0; k < n; k++)
        {
            float а = k * шаг;
            // касательная на поле (−sin, cos) при y вниз — в осях доски (−sin, −cos)
            Брус(П(x + r * Mathf.Cos(а), y + r * Mathf.Sin(а), (h0 + h1) / 2), new Vector3(длина, толщина, h1 - h0),
                 цвет, Mathf.Atan2(-Mathf.Cos(а), -Mathf.Sin(а)), 0f, металл);
        }
    }

    /// <summary>Пульс подсветки: 0.35…1 раз в секунду — «сюда».</summary>
    public static float Пульс(float фаза = 0f)
        => 0.675f + 0.325f * Mathf.Sin((float)(Time.GetTicksMsec() / 1000.0 * Mathf.Tau) + фаза);
}
