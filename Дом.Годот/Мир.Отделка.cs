// Отделка своей квартиры (план ночи 30.11.2026). Интерьер — коробки заготовки
// (`квартира_двушка.tscn`), и при доме из файла они
// выделялись: снаружи тёмное пятно на фасаде, внутри всё одного бурого цвета.
// Теперь — текстурами в той же манере, что дом: наружная стена снаружи —
// панель фасада, внутри — обои; перегородки — обои; пол — крашеная доска;
// потолок — побелка. Текстура кладётся по миру (триплан): коробки разные,
// а рисунок идёт ровно, без швов на стыках.
//
// С 23.12.2026 — по комнатам (`Дом.Экран.Отделка`, гнёзда `отделка_…` заготовок):
// в зале олива с розетками, в спальне голубые с веточкой, в прихожей «под кирпич»,
// в кладовке газеты, на кухне масляная краска с побелкой и кафельный фартук
// (`отделка_фартук<n>` — ящик: X — длина, Y — высота, Z — толщина), на полу
// линолеум или доски, по прихожей — ковровая дорожка (`дорожка<n>`). Одна
// коробка — стена двух комнат, поэтому обои выбирает шейдер: по точке в шаге
// перед стеной. Нет гнёзд — старые обои, как были. Картинки —
// `конвейер/отделка_квартиры.py`.
//
// Наружная стена (`стена_зад`, `стена_фасад`, `стена_торец`) делится по
// толщине: две трети снаружи — панель, треть внутри — обои. Наружу — там,
// где у стены нет квартиры: торец — к концу дома по X, фасадные — по знаку Z.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private StandardMaterial3D? _обои, _пол_доской, _побелка, _панель, _дорожка_мат;
    private ShaderMaterial? _комнаты_мат;
    private const string ОТДЕЛКА = "res://модели/дом/отделка/";

    // Обои и полы по комнатам: чья стена — по точке в шаге перед ней (правило —
    // `Дом.Экран.Отделка.Чья`). Градиенты координат берутся до выбора картинки:
    // иначе на границе комнат шла бы полоска чужого уровня размытия.
    private const string ШЕЙДЕР_КОМНАТ = """
        shader_type spatial;
        render_mode diffuse_lambert, specular_disabled;
        uniform sampler2D wall0 : source_color, filter_linear_mipmap, repeat_enable;
        uniform sampler2D wall1 : source_color, filter_linear_mipmap, repeat_enable;
        uniform sampler2D wall2 : source_color, filter_linear_mipmap, repeat_enable;
        uniform sampler2D wall3 : source_color, filter_linear_mipmap, repeat_enable;
        uniform sampler2D wall4 : source_color, filter_linear_mipmap, repeat_enable;
        uniform sampler2D old_wall : source_color, filter_linear_mipmap, repeat_enable;
        uniform sampler2D white : source_color, filter_linear_mipmap, repeat_enable;
        uniform sampler2D apron : source_color, filter_linear_mipmap, repeat_enable;
        uniform sampler2D lino : source_color, filter_linear_mipmap, repeat_enable;
        uniform sampler2D planks : source_color, filter_linear_mipmap, repeat_enable;
        uniform vec4 rooms[8];
        uniform float kinds[8];
        uniform int room_count = 0;
        uniform vec4 wall_tile = vec4(1.0);
        uniform vec2 floor_tile = vec2(1.0);
        uniform int hall_planks = 0;
        uniform vec3 apron_from[2];
        uniform vec3 apron_to[2];
        uniform int apron_count = 0;
        uniform float floor_y = 0.0;
        uniform float step_out = 0.09;
        uniform float nobody = 0.3;
        uniform float paint_top = 1.5;
        uniform float skirting = 0.08;
        uniform float border = 2.5;
        uniform float not_floor = 0.3;
        varying vec3 world;
        varying vec3 facing;

        void vertex() {
            world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
            facing = normalize(mat3(MODEL_MATRIX) * NORMAL);
        }

        int room_at(vec2 p) {
            float best = nobody;
            int kind = -1;
            for (int i = 0; i < room_count; i++) {
                vec2 d = max(vec2(0.0), max(rooms[i].xy - p, p - rooms[i].zw));
                float far = length(d);
                if (far < best) {
                    best = far;
                    kind = int(kinds[i] + 0.5);
                }
            }
            return kind;
        }

        void fragment() {
            ROUGHNESS = 0.92;
            if (abs(facing.y) > 0.7 && world.y - floor_y > not_floor) {
                ALBEDO = texture(white, world.xz * 0.7).rgb;
            } else if (abs(facing.y) > 0.7) {
                vec2 f = world.xz;
                vec2 fx = dFdx(f), fy = dFdy(f);
                int k = room_at(f);
                if (k == 3 || (k == 2 && hall_planks == 0)) {
                    float t = floor_tile.x;
                    ALBEDO = textureGrad(lino, f / t, fx / t, fy / t).rgb;
                    ROUGHNESS = 0.7;
                } else {
                    float t = floor_tile.y;
                    ALBEDO = textureGrad(planks, f / t, fx / t, fy / t).rgb;
                }
            } else {
                bool along_x = abs(facing.z) > abs(facing.x);
                vec2 uv = vec2(along_x ? world.x : world.z, -(world.y - floor_y));
                vec2 ux = dFdx(uv), uy = dFdy(uv);
                float h = world.y - floor_y;
                int k = room_at(world.xz + facing.xz * step_out);
                vec3 c;
                if (k == 0) c = textureGrad(wall0, uv / wall_tile.x, ux / wall_tile.x, uy / wall_tile.x).rgb;
                else if (k == 1) c = textureGrad(wall1, uv / wall_tile.y, ux / wall_tile.y, uy / wall_tile.y).rgb;
                else if (k == 2) c = textureGrad(wall2, uv / wall_tile.z, ux / wall_tile.z, uy / wall_tile.z).rgb;
                else if (k == 3) {
                    c = textureGrad(wall3, uv, ux, uy).rgb;
                    vec3 up = textureGrad(white, uv * 0.7, ux * 0.7, uy * 0.7).rgb;
                    c = h > paint_top ? up : c;
                    if (h > paint_top - 0.02 && h < paint_top + 0.012) c = vec3(0.09, 0.14, 0.13);
                    for (int i = 0; i < apron_count; i++) {
                        if (all(greaterThan(world, apron_from[i])) && all(lessThan(world, apron_to[i]))) {
                            vec2 t = vec2(uv.x, apron_to[i].y - world.y) / 0.6;
                            c = textureGrad(apron, t, ux / 0.6, uy / 0.6).rgb;
                            ROUGHNESS = 0.4;
                        }
                    }
                }
                else if (k == 4) c = textureGrad(wall4, uv / wall_tile.w, ux / wall_tile.w, uy / wall_tile.w).rgb;
                else c = textureGrad(old_wall, uv, ux, uy).rgb;
                if (k == 0 || k == 1) {
                    if (h > border && h < border + 0.05) c = mix(c, vec3(0.16, 0.09, 0.05), 0.75);
                }
                if (k >= 0 && h < skirting) c = h > skirting - 0.012 ? vec3(0.05, 0.025, 0.015) : vec3(0.20, 0.10, 0.055);
                ALBEDO = c;
            }
        }
        """;

    /// <summary>Комнаты своей квартиры — в шейдер отделки: до коробок (`Крыло`).
    /// Гнёзд нет — отделка прежняя.</summary>
    private void Комнаты_отделки(Заготовка з, float с, float y)
    {
        _комнаты_мат = null;
        var комнаты = new List<Vector4>();
        var виды = new List<float>();
        var от = new List<Vector3>();
        var до = new List<Vector3>();
        foreach (var (имя, где) in з.гнёзда)
        {
            var р = где.Basis.Scale;
            var м = Точка(с, где.Origin.X, y + где.Origin.Y, где.Origin.Z);
            if (Дом.Экран.Отделка.Вид(имя) is >= 0 and var вид && комнаты.Count < Дом.Экран.Отделка.КОМНАТ)
            {
                комнаты.Add(new Vector4(м.X - р.X / 2, м.Z - р.Z / 2, м.X + р.X / 2, м.Z + р.Z / 2));
                виды.Add(вид);
            }
            else if (имя.StartsWith(Дом.Экран.Отделка.ГНЕЗДО + Дом.Экран.Отделка.ФАРТУК, StringComparison.Ordinal)
                     && от.Count < Дом.Экран.Отделка.ФАРТУКОВ)
            {
                от.Add(м - р / 2);
                до.Add(м + р / 2);
            }
            else if (имя.StartsWith(Дом.Экран.Отделка.ДОРОЖКА, StringComparison.Ordinal))
                Дорожка_ковровая(имя, м, р, с * где.Basis.GetEuler().Y);
        }
        if (комнаты.Count == 0)
            return;
        var мат = new ShaderMaterial { Shader = new Shader { Code = ШЕЙДЕР_КОМНАТ } };
        void Картинка(string параметр, string путь)
        {
            if (ResourceLoader.Exists(путь))
                мат.SetShaderParameter(параметр, GD.Load<Texture2D>(путь));
            else
                GD.PrintErr($"нет текстуры отделки {путь}");
        }
        for (int i = 0; i < Дом.Экран.Отделка.ВИДЫ.Length; i++)
            Картинка($"wall{i}", ОТДЕЛКА + Дом.Экран.Отделка.ВИДЫ[i].стены + ".jpg");
        Картинка("old_wall", ОТДЕЛКА + "oboi.jpg");
        Картинка("apron", ОТДЕЛКА + "room_apron.jpg");
        Картинка("lino", ОТДЕЛКА + "room_linoleum.jpg");
        Картинка("planks", ОТДЕЛКА + "room_floor.jpg");
        Картинка("white", "res://модели/дом/дом_ceiling.jpg");
        мат.SetShaderParameter("room_count", комнаты.Count);
        мат.SetShaderParameter("apron_count", от.Count);
        while (комнаты.Count < Дом.Экран.Отделка.КОМНАТ) { комнаты.Add(Vector4.Zero); виды.Add(0); }
        while (от.Count < Дом.Экран.Отделка.ФАРТУКОВ) { от.Add(Vector3.Zero); до.Add(Vector3.Zero); }
        мат.SetShaderParameter("rooms", комнаты.ToArray());
        мат.SetShaderParameter("kinds", виды.ToArray());
        мат.SetShaderParameter("apron_from", от.ToArray());
        мат.SetShaderParameter("apron_to", до.ToArray());
        мат.SetShaderParameter("floor_y", y);
        мат.SetShaderParameter("step_out", Дом.Экран.Отделка.ШАГ);
        мат.SetShaderParameter("nobody", Дом.Экран.Отделка.НИЧЬЯ);
        мат.SetShaderParameter("paint_top", Дом.Экран.Отделка.ОТБИВКА);
        мат.SetShaderParameter("skirting", Дом.Экран.Отделка.ПЛИНТУС);
        мат.SetShaderParameter("border", Дом.Экран.Отделка.БОРДЮР);
        мат.SetShaderParameter("not_floor", Дом.Экран.Отделка.НЕ_ПОЛ);
        _комнаты_мат = мат;
    }

    /// <summary>Ковровая дорожка на полу: плоская, без твёрдости; ширина — X гнезда,
    /// длина — Z, рисунок по длине раз на ширину.</summary>
    private void Дорожка_ковровая(string имя, Vector3 где, Vector3 размер, float рыск)
    {
        string путь = ОТДЕЛКА + "room_runner.jpg";
        if (_без_дорожки || !ResourceLoader.Exists(путь))
            return;
        _дорожка_мат ??= new StandardMaterial3D { AlbedoTexture = GD.Load<Texture2D>(путь), Roughness = 1f };
        var мат = (StandardMaterial3D)_дорожка_мат.Duplicate();
        мат.Uv1Scale = new Vector3(1, размер.Z / размер.X, 1);
        var м = new MeshInstance3D
        {
            Name = имя,
            Mesh = new PlaneMesh { Size = new Vector2(размер.X, размер.Z) },
            MaterialOverride = мат,
            Position = где + new Vector3(0, ДОРОЖКА_НАД_ПОЛОМ, 0),
            Rotation = new Vector3(0, рыск, 0),
        };
        AddChild(м);
    }

    // Лампочки Ильича на кухне и в прихожей — по гнёздам `патрон<n>` заготовки:
    // провод, патрон, голая лампочка. Гасит каждую свой выключатель (`Мир.Свет.cs`): прежде вся квартира жила от одной лампы, и стены, что стоят к ней
    // спиной, — плита с фартуком, стена входной двери — были чёрными.
    private readonly List<OmniLight3D> _патроны = new();
    private const float ПАТРОН_СИЛА = 0.95f, ПАТРОН_ДАЛЬНОСТЬ = 4.2f;
    // блик от лампы на крашеной двери и стекле — пятно с ладонь: точечный свет ближе, чем настоящая лампочка
    private const float БЛИК_ЛАМПЫ = 0.08f;

    private void Патроны(Заготовка з, float с, float y)
    {
        _патроны.Clear();
        foreach (var (имя, где) in з.гнёзда)
        {
            if (!имя.StartsWith(Дом.Экран.Отделка.ПАТРОН, StringComparison.Ordinal))
                continue;
            var верх = Точка(с, где.Origin.X, y + ПОТОЛОК, где.Origin.Z);
            var колба = Светящаяся(null, new Color("#ffd9a0"));
            var чёрный = Материал(new Color("#1c1a18"), 0.6f);
            Меш(чёрный, new Vector3(0.008f, 0.3f, 0.008f), верх + new Vector3(0, -0.15f, 0));
            AddChild(new MeshInstance3D
            {
                Name = имя,
                Mesh = new CylinderMesh { TopRadius = 0.014f, BottomRadius = 0.022f, Height = 0.06f, RadialSegments = 8 },
                Position = верх + new Vector3(0, -0.32f, 0),
                MaterialOverride = чёрный,
            });
            AddChild(new MeshInstance3D
            {
                Name = имя + "_лампочка",
                Mesh = new SphereMesh { Radius = 0.035f, Height = 0.09f, RadialSegments = 10, Rings = 6 },
                Position = верх + new Vector3(0, -0.385f, 0),
                MaterialOverride = колба,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
            var свет = new OmniLight3D
            {
                Position = верх + new Vector3(0, -0.75f, 0),   // ниже: у потолка точка выжигает пятно
                LightColor = new Color("#ffe0b0"),
                LightEnergy = 0f,
                OmniRange = ПАТРОН_ДАЛЬНОСТЬ,
                LightSpecular = БЛИК_ЛАМПЫ,
                LightCullMask = СЛОИ_КВАРТИРЫ,
            };
            AddChild(свет);
            _патроны.Add(свет);
            int номер = int.Parse(имя[Дом.Экран.Отделка.ПАТРОН.Length..], System.Globalization.CultureInfo.InvariantCulture);
            var л = new ЛампаКомнаты { свет = свет, сила = ПАТРОН_СИЛА };
            л.горит.Add((колба, 3.0f));
            _лампы_комнат[Дом.Экран.ОбстановкаГероя.ПАТРОНЫ[номер]] = л;
        }
    }

    /// <summary>Слой вида своей квартиры. На сетку движок (Mobile) берёт не больше
    /// восьми точечных, и лампы подъезда — они светили сквозь стены — отнимали места
    /// у ламп комнат: какая стена оставалась чёрной, решал случай. Лампы подъезда
    /// этот слой не освещают, лампочки кухни и прихожей — только его.</summary>
    public const uint СЛОЙ_ВИДА_КВАРТИРЫ = 1u << 13;

    /// <summary>Вся своя квартира для ламп: стены и мелочь, что со двора не рисуется (`Мир.Начинка.cs`).</summary>
    public const uint СЛОИ_КВАРТИРЫ = СЛОЙ_ВИДА_КВАРТИРЫ | СЛОЙ_НАЧИНКИ_СВОЕЙ;

    /// <summary>Что стоит в зале: лампе зала видно только это (и людей).</summary>
    public const uint СЛОЙ_ЗАЛА = 1u << 11;

    /// <summary>Стены, пол и потолок подвала — одна сетка на сорок метров. На неё претендовали шестнадцать ламп, движок берёт
    /// восемь первых попавшихся, и у чужого подъезда под горящей лампочкой было темно (F2 01.01, № 28). Своим слоем лампы
    /// этажей её не достают, а подвальных разом горит не больше восьми (`Лампы_подвала_кадр`).</summary>
    public const uint СЛОЙ_ПОДВАЛА = 1u << 10;

    private Aabb? _зал_свой;

    /// <summary>Слой вещи в своей квартире по тому, где она стоит: в зале её освещает лампа зала.</summary>
    private uint Слой_места(Vector3 середина, uint слой)
        => _зал_свой is { } з && з.Grow(0.03f).HasPoint(середина) ? слой | СЛОЙ_ЗАЛА : слой;

    /// <summary>
    /// То, что появилось в квартире уже после постройки: еда на столе, поставленная сумка, продукты в холодильнике.
    /// Оно приходит с общим слоем, и его восемь ламп разбирают лампы подъезда — хлеб на освещённой доске был чёрным (F2
    /// 01.01, № 10). Спрятать и показать — чтобы движок пересчитал лампы: смена слоя сама их не пересчитывает.
    /// </summary>
    private void На_свой_свет(Node? узел)
    {
        if (узел is null)
            return;
        if (узел is VisualInstance3D в and not Light3D && в.IsInsideTree())
        {
            uint слой = Слой_места((в.GlobalTransform * в.GetAabb()).GetCenter(), СЛОЙ_ВИДА_КВАРТИРЫ);
            if (в.Layers != слой)
            {
                в.Layers = слой;
                Пересчитать_лампы(в);
            }
        }
        for (int i = 0, n = узел.GetChildCount(); i < n; i++)
            На_свой_свет(узел.GetChild(i));
    }

    private static void Пересчитать_лампы(VisualInstance3D в)
    {
        if (!в.Visible)
            return;
        в.Visible = false;
        в.Visible = true;
    }

    /// <summary>Всё, что поставила `Квартира`, — на её слой вида, а что в зале — ещё и на слой зала.</summary>
    private void Слой_квартиры(int с_какого, Заготовка? з = null, float с = 1, float y = 0)
    {
        Aabb? зал = null;
        foreach (var (имя, где) in з?.гнёзда ?? new())
            if (имя.StartsWith("комната_зал", StringComparison.Ordinal))
            {
                Vector3 a = Точка(с, где.Origin.X - где.Basis.X.Length() / 2, y, где.Origin.Z - где.Basis.Z.Length() / 2),
                        b = Точка(с, где.Origin.X + где.Basis.X.Length() / 2, y + ПОТОЛОК, где.Origin.Z + где.Basis.Z.Length() / 2);
                зал = new Aabb(a.Min(b), (b - a).Abs());
            }
        _зал_свой = зал;
        int до = GetChildCount();
        for (int i = с_какого; i < до; i++)
        {
            var у = GetChild(i);
            На_слой_квартиры(у);
            if (зал is { } к)
                В_зале(у, к);
        }
    }

    /// <summary>Узел и его вещи в зале — на слой зала; коробка через несколько комнат режется по его стенам.</summary>
    private static void В_зале(Node узел, Aabb зал)
    {
        foreach (var м in узел.FindChildren("*", "VisualInstance3D", true, false).OfType<VisualInstance3D>().Append(узел as VisualInstance3D))
        {
            if (м is null or Light3D || !м.IsInsideTree())
                continue;
            var рамка = м.GlobalTransform * м.GetAabb();
            if (!рамка.Grow(0.03f).Intersects(зал))
                continue;
            м.Layers |= СЛОЙ_ЗАЛА;
            if (м is not MeshInstance3D { Mesh: BoxMesh коробка } сетка || м.GlobalTransform.Basis != Basis.Identity)
                continue;
            var куски = Дом.Экран.Отделка.По_залу(рамка.Position.X, рамка.End.X, зал.Position.X - 0.06f, зал.End.X + 0.06f);
            if (куски.Count < 2)
                continue;
            var р = коробка.Size;
            var ц = сетка.Position;
            for (int i = 0; i < куски.Count; i++)
            {
                var (от, до, в_зале) = куски[i];
                var кусок = сетка;
                if (i > 0)
                {
                    кусок = (MeshInstance3D)сетка.Duplicate((int)DuplicateFlags.Groups);
                    сетка.GetParent().AddChild(кусок);
                }
                кусок.Mesh = Склейка.Общая(р with { X = до - от });
                кусок.Position = ц + new Vector3((от + до) / 2 - рамка.GetCenter().X, 0, 0);
                кусок.Layers = в_зале ? кусок.Layers | СЛОЙ_ЗАЛА : кусок.Layers & ~СЛОЙ_ЗАЛА;
            }
        }
    }

    private static void На_слой_квартиры(Node узел)
    {
        if (узел is VisualInstance3D в and not Light3D)
            в.Layers = СЛОЙ_ВИДА_КВАРТИРЫ;
        foreach (var д in узел.GetChildren())
            На_слой_квартиры(д);
    }

    private const float ДОРОЖКА_НАД_ПОЛОМ = 0.012f;       // интерьер толще на 3 мм (`Крыло`)

    private static StandardMaterial3D Триплан(string путь, float плитка, float шерох = 0.92f)
    {
        var м = new StandardMaterial3D
        {
            Roughness = шерох,
            Uv1Triplanar = true,
            Uv1WorldTriplanar = true,
            Uv1Scale = Vector3.One / плитка,
        };
        if (ResourceLoader.Exists(путь))
            м.AlbedoTexture = GD.Load<Texture2D>(путь);
        else
            GD.PrintErr($"нет текстуры отделки {путь}");
        return м;
    }

    /// <summary>
    /// Поставить коробку интерьера с отделкой. false — коробка не из отделки
    /// (её ставит `Крыло`, как прежде).
    /// </summary>
    private bool Отделать(string имя, Vector3 размер, Vector3 точка, float с, Vector3 местная)
    {
        _обои ??= Триплан("res://модели/дом/отделка/oboi.jpg", 1.0f);
        _пол_доской ??= Триплан("res://модели/дом/отделка/floor_wood.jpg", 1.0f, 0.8f);
        _побелка ??= Триплан("res://модели/дом/дом_ceiling.jpg", 1.5f);
        _панель ??= Триплан("res://модели/дом/дом_facade.jpg", 1.2f);

        if (имя.StartsWith("пол", StringComparison.Ordinal))
        {
            var пол = Коробка((Material?)_комнаты_мат ?? _пол_доской, размер, точка);
            пол.Name = имя;
            Поверхность.Пометить(пол, Поверхность.ДЕРЕВО);
            return true;
        }
        // плита под потолком (в заготовке она тоже «обои», но лежит)
        if (размер.Y < 0.3f && местная.Y > 2.0f)
        {
            Коробка(_побелка, размер, точка).Name = имя;
            return true;
        }
        bool наружная = имя.StartsWith("стена_зад", StringComparison.Ordinal)
                        || имя.StartsWith("стена_фасад", StringComparison.Ordinal)
                        || имя.StartsWith("стена_торец", StringComparison.Ordinal);
        if (!наружная)
        {
            if (!имя.StartsWith("обои", StringComparison.Ordinal) && !имя.StartsWith("стена", StringComparison.Ordinal))
                return false;
            Коробка((Material?)_комнаты_мат ?? _обои, размер, точка).Name = имя;
            return true;
        }
        // наружная: по тонкой оси — две трети панели снаружи, треть обоев внутри
        bool по_x = размер.X < размер.Z;
        float толщина = по_x ? размер.X : размер.Z;
        var наружу = по_x ? new Vector3(с, 0, 0) : new Vector3(0, 0, Mathf.Sign(местная.Z));
        float снаружи = толщина * 2 / 3, внутри = толщина - снаружи;
        var р_снаружи = по_x ? размер with { X = снаружи } : размер with { Z = снаружи };
        var р_внутри = по_x ? размер with { X = внутри } : размер with { Z = внутри };
        Коробка(_панель, р_снаружи, точка + наружу * (толщина / 2 - снаружи / 2)).Name = имя + "_снаружи";
        Коробка((Material?)_комнаты_мат ?? _обои, р_внутри, точка - наружу * (толщина / 2 - внутри / 2)).Name = имя + "_внутри";
        return true;
    }
}
