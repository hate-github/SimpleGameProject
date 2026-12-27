// Люди — тело автора со скелетом Mixamo (`модели/люди`), вещи на нём и клипы
// (`модели/анимации` — с 10.12 отдельно от тела, как у автора),
// переложенные в имена игры (`Дом.Экран.Анимации.ЛЮДИ`).
//
// Тело одно на всех: сетка тела, вещи и скелет — из файла тела
// (`Дом.Экран.Тела`), клипы — из всех файлов клипов в одну библиотеку,
// общую для всех соседей. При загрузке:
//   · клипы сняты со старого скелета (модель ростом 11 м, до правки плеч):
//     повороты костей в них ложатся на любое тело Mixamo, а ход бёдер
//     переводится в рост тела — от покоя бёдер клипа к покою бёдер тела;
//     прочие сдвиги и масштабы костей из клипов вынуты, иначе клип тянул бы
//     кости тела к длинам старого скелета;
//   · из шага (ходьба, бег, лестница) вынимается ход вперёд — средняя
//     скорость бёдер за круг: фигуру ведёт навигация, а клип, уходящий
//     вперёд, отдёргивал бы её назад на каждом круге; качание и шаг
//     вбок остаются, на лестнице уходит и подъём;
//   · у шага запоминается, сколько метров в секунду он проходит сам —
//     аниматор подгоняет под это скорость ног (`Аниматор.Скорость`);
//   · петлёй — состояния (стоит, идёт, говорит, сидит); жест и переход позы —
//     раз и замереть на последнем кадре (`Дом.Экран.РежимКлипа`); у строки таблицы
//     бывает отрезок файла и «туда-обратно»; стык петли сводится к первому
//     кадру; клипы позы выровнены по концу клипа входа в неё (ночь 10.12);
//   · рост — 1.75 м по скелету в покое;
//   · лицом в −Z, как ходит фигура соседа; Mixamo ставит лицом в +Z;
//   · покой скелета бывает развёрнут: в файле с курткой (30.09) он стоял лицом
//     в +Z, в файле с одеждой (02.10, сохранён из Blender) — в +X, как привязка.
//     Клипы задают повороты костей целиком, и на ходу тело смотрит одинаково,
//     а покой — нет; где покой нужен (предмет в кисти), он сперва
//     поворачивается вокруг вертикали лицом в +Z (`Лицом_вперёд`);
//   · краска — по зонам и материалам (`Дом.Экран.Тела`): зона тела — цветом
//     соседа для неё, серое у вещи — цветом соседа для этой вещи (пальто,
//     брюки, обувь, шапка, перчатки), цветное — как у автора. Цвета соседа —
//     `instance uniform`, сетки и материалы — одни на всех; шейдер собирается
//     из списка красок, и новая краска — строка в `Тела.Униформа`.
//     Зоны тела под одеждой (`ВещьТела.прячет`) вынуты из сетки тела.
// Нет файлов — null, и сосед остаётся капсулой: без модели игра идёт.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public static class Люди
{
    private const string ПАПКА = "res://модели/люди";
    /// <summary>Клипы — отдельно от тела (ночь 10.12): автор хранит их так же.</summary>
    public const string КЛИПЫ = "res://модели/анимации";
    private const string БЁДРА = "mixamorig_Hips";
    public const string КИСТЬ = "mixamorig_RightHand";
    public const float РОСТ = 1.75f;

    /// <summary>Тело, которое носят соседи. Пока одно — мужское, с курткой.</summary>
    public static readonly Тело ТЕЛО = Тела.МУЖЧИНА;

    /// <summary>Модель соседа: корень (его вешают в фигуру), клипы, скелет
    /// и гнездо в правой кисти — туда ложится то, что в руках.</summary>
    public sealed record Модель(Node3D корень, AnimationPlayer проигрыватель, Skeleton3D скелет,
                                BoneAttachment3D кисть, BoneAttachment3D левая, MeshInstance3D? тело);

    /// <summary>Левая кисть — в ней висит корзинка (вечер 10.12).</summary>
    public const string ЛЕВАЯ = "mixamorig_LeftHand";

    /// <summary>Цвета соседа по краске: верхняя вещь, кожа, кофта, брюки, обувь, шапка, перчатки.</summary>
    public sealed record Цвета(IReadOnlyDictionary<Краска, Color> краски);

    private static bool _пробовали;
    private static PackedScene? _основа;
    private static AnimationLibrary? _клипы;
    private static ArrayMesh? _тело;
    private static readonly Dictionary<string, Mesh> _вещи = new(System.StringComparer.Ordinal);
    private static float _масштаб = 1f;
    private static Vector3 _бёдра;
    private static float _рост_скелета = 1f;
    private static readonly Dictionary<string, float> _шаг = new(System.StringComparer.Ordinal);

    /// <summary>Сколько метров в секунду проходят ноги в клипе шага.</summary>
    public static IReadOnlyDictionary<string, float> Шаг => _шаг;

    /// <summary>Во сколько раз модель изменена до роста в 1.75 м.</summary>
    public static float Масштаб => _масштаб;

    /// <summary>
    /// Шейдер людей: role — номер `Дом.Экран.Краска` (0 — свой цвет из файла),
    /// на каждую краску с цветом соседа — свой `instance uniform` из `Тела.Униформа`.
    /// </summary>
    private static string Шейдер()
    {
        var краски = System.Enum.GetValues<Краска>().Where(к => Тела.Униформа(к) is not null).ToList();
        var код = new System.Text.StringBuilder();
        код.Append("shader_type spatial;\nrender_mode diffuse_lambert, specular_disabled;\n");
        foreach (var к in краски)
            код.Append($"instance uniform vec4 {Тела.Униформа(к)} : source_color = vec4(0.5, 0.5, 0.5, 1.0);\n");
        код.Append("uniform int role = 0;\n");
        код.Append("uniform vec4 own : source_color = vec4(0.8, 0.8, 0.8, 1.0);\n");
        код.Append("uniform float shade = 1.0;\n");
        код.Append("uniform bool drawn = false;\n");
        код.Append(ЧЕРТЫ);
        код.Append("void fragment() {\n    vec3 c = own.rgb;\n");
        foreach (var к in краски)
            код.Append($"    if (role == {(int)к}) c = {Тела.Униформа(к)}.rgb;\n");
        // рисованный вид (22.12, `Дом.Экран.Комикс`): краска гуще и ярче — под тушью
        // тёмное пальто сливалось с тенью
        код.Append("    c *= shade;\n    if (drawn) {\n        float m = dot(c, vec3(0.299, 0.587, 0.114));\n");
        код.Append($"        c = max(mix(vec3(m), c, role == {(int)Краска.КОЖА} ? 0.95 : 1.35), vec3(0.0)) * 1.5 + 0.012;\n    }}\n");
        код.Append("    if (drawn && face_zone) c *= 1.0 - features(UV);\n");
        код.Append("    ALBEDO = min(c, vec3(1.0));\n    ROUGHNESS = 0.95;\n}\n");
        код.Append(СВЕТ);
        return код.ToString();
    }

    /// <summary>
    /// Свет на человеке. Рисованный — ступенью: свет и тень с узкой границей,
    /// в тени — доля того же света (лицо против лампы видно, а в темноте никто
    /// не светится), и кромка светом там, где тело отворачивается от глаз.
    /// Без него — прежний ламберт.
    /// </summary>
    private const string СВЕТ = """
        void light() {
            float nl = dot(NORMAL, LIGHT);
            float d = clamp(nl, 0.0, 1.0);
            if (drawn) {
                d = mix(0.30, 1.0, smoothstep(-0.04, 0.10, nl) * (0.65 + 0.35 * d));
                float rim = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
                d += smoothstep(0.62, 0.78, rim) * 0.45;
            }
            DIFFUSE_LIGHT += d * ATTENUATION * LIGHT_COLOR / PI;
        }
        """;

    /// <summary>
    /// Черты лица тушью (`Дом.Экран.Черты`). UV лица — от нас (`Развёртка_лица`):
    /// x — от уха до уха (−1..1), y — от низа зоны вверх, в тех же долях.
    /// Моргает от TIME со своей фазой, рот шевелится, пока сосед говорит.
    /// </summary>
    private const string ЧЕРТЫ = """
        uniform bool face_zone = false;
        // брови: наклон, толщина; глаза; рот
        instance uniform vec4 look = vec4(0.0, 1.0, 1.0, 0.0);
        // морщины, женское, щетина, усы
        instance uniform vec4 look2 = vec4(0.0);
        // рот шевелится, фаза
        instance uniform vec2 alive = vec2(0.0);

        float stroke(vec2 p, vec2 a, vec2 b, float w) {
            vec2 ab = b - a;
            float t = clamp(dot(p - a, ab) / dot(ab, ab), 0.0, 1.0);
            // мазок кистью: к концу тоньше
            float d = length(p - a - ab * t) - w * (1.0 - 0.55 * t);
            return 1.0 - smoothstep(-0.012, 0.012, d);
        }

        float features(vec2 uv) {
            vec2 p = vec2(abs(uv.x), uv.y);
            float ink = 0.0;
            // глаза: тёмная впадина, белок и зрачок; моргает раз в несколько секунд
            float eye_y = 1.62;
            float blink = step(0.965, fract(TIME * 0.27 + alive.y * 7.0));
            vec2 e = (p - vec2(0.37, eye_y)) / vec2(0.19 * look.z, mix(0.085, 0.012, blink) * look.z);
            float r = length(e);
            float lid = 1.0 - smoothstep(0.0, 0.05, abs(r - 1.0) - 0.16);
            float pupil = 1.0 - smoothstep(0.045, 0.07, length((p - vec2(0.36, eye_y)) * vec2(1.0, 0.85)));
            ink = max(ink, max(lid, r < 1.0 ? pupil : 0.0));
            // верхнее веко — жирнее; у женщин — с ресницей наружу
            ink = max(ink, stroke(p, vec2(0.18, eye_y + 0.07), vec2(0.56, eye_y + 0.055 + 0.06 * look2.y), 0.028));
            // брови
            float b = look.x;
            ink = max(ink, stroke(p, vec2(0.15, eye_y + 0.24 - 0.11 * b), vec2(0.62, eye_y + 0.24 + 0.09 * b), 0.055 * look.y));
            // складка хмурых бровей
            ink = max(ink, stroke(p, vec2(0.05, eye_y + 0.05), vec2(0.07, eye_y + 0.24), 0.018) * smoothstep(0.6, 0.9, b));
            // нос: тень сбоку и ноздри
            ink = max(ink, stroke(uv, vec2(0.10, 1.12), vec2(0.05, 1.50), 0.030));
            ink = max(ink, stroke(uv, vec2(-0.10, 1.10), vec2(0.12, 1.10), 0.026));
            // рот: линия с уголками, говорит — открывается
            float open = alive.x * (0.5 + 0.5 * sin(TIME * 13.0 + alive.y * 40.0)) * (0.6 + 0.4 * sin(TIME * 5.3));
            float mw = 0.24 - 0.05 * alive.x;
            float my = 0.80 + look.w * 0.10 * (p.x / mw) * (p.x / mw);
            float mouth = 1.0 - smoothstep(-0.012, 0.012, max(abs(uv.y - my) - 0.018 - 0.075 * max(open, 0.0) * (1.0 - (p.x / mw) * (p.x / mw)), p.x - mw));
            ink = max(ink, mouth);
            ink = max(ink, stroke(uv, vec2(-0.09, 0.68), vec2(0.09, 0.68), 0.016) * 0.8);
            // губы у женщин — вторая линия ниже
            ink = max(ink, look2.y * stroke(uv, vec2(-0.13, 0.715), vec2(0.13, 0.715), 0.022) * 0.7);
            // усы
            ink = max(ink, look2.w * stroke(p, vec2(0.0, 0.94), vec2(0.30, 0.86), 0.055));
            // морщины: под глазами, от носа к рту, лоб
            float old = look2.x;
            ink = max(ink, old * 0.9 * stroke(p, vec2(0.20, eye_y - 0.19), vec2(0.52, eye_y - 0.13), 0.016));
            ink = max(ink, old * 0.9 * stroke(p, vec2(0.18, 1.08), vec2(0.36, 0.74), 0.018));
            ink = max(ink, old * 0.7 * stroke(p, vec2(0.0, 2.05), vec2(0.42, 2.03), 0.014));
            // щетина — штрихом по челюсти
            float jaw = smoothstep(1.0, 0.72, uv.y) * smoothstep(0.10, 0.22, abs(uv.y - 0.80) + 0.55 * max(0.0, p.x - 0.12));
            float hatch = smoothstep(0.55, 0.75, abs(fract((uv.x + uv.y * 0.6) * 9.0) - 0.5) * 2.0);
            ink = max(ink, look2.z * 0.55 * jaw * hatch);
            return clamp(ink, 0.0, 1.0) * 0.97;
        }

        """;

    private static readonly StringName ВИД = "look", ВИД2 = "look2", ЖИВОЕ = "alive";

    /// <summary>Нарисовать соседу лицо: черты, говорит ли, своя фаза (моргает вразнобой).</summary>
    public static void Лицо(MeshInstance3D тело, Черты ч, bool говорит, float фаза)
    {
        тело.SetInstanceShaderParameter(ВИД, new Vector4(ч.брови, ч.густые, ч.глаза, ч.рот));
        тело.SetInstanceShaderParameter(ВИД2, new Vector4(ч.морщины, ч.женское ? 1 : 0, ч.щетина, ч.усы ? 1 : 0));
        тело.SetInstanceShaderParameter(ЖИВОЕ, new Vector2(говорит ? 1 : 0, фаза));
    }

    /// <summary>Зона лица в теле автора — на ней рисуются черты.</summary>
    public const string ЗОНА_ЛИЦА = "face zone";

    /// <summary>Развёртка лица — проекцией спереди, по рамке зоны: вверх — самая
    /// длинная сторона, вбок — та, что посередине тела (лицо симметрично).</summary>
    private static void Развёртка_лица(Godot.Collections.Array массивы)
    {
        var т = массивы[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var р = new Aabb(т[0], Vector3.Zero);
        foreach (var в in т)
            р = р.Expand(в);
        int вверх = (int)р.Size.MaxAxisIndex();
        var прочие = new[] { 0, 1, 2 }.Where(о => о != вверх).ToArray();
        float Мимо(int о) => Mathf.Abs(р.GetCenter()[о]) / Mathf.Max(р.Size[о], 1e-9f);
        int вбок = Мимо(прочие[0]) < Мимо(прочие[1]) ? прочие[0] : прочие[1];
        float пол = р.Size[вбок] / 2;
        массивы[(int)Mesh.ArrayType.TexUV] = т.Select(в =>
            new Vector2((в[вбок] - р.GetCenter()[вбок]) / пол, (в[вверх] - р.Position[вверх]) / пол)).ToArray();
    }

    private static bool _рисованные;

    /// <summary>Рисованный вид людей — всем материалам, нынешним и будущим (`ДомУзел.Вид_поставить`).</summary>
    public static void Рисованными(bool да)
    {
        _рисованные = да;
        foreach (var м in _материалы.Values)
            м.SetShaderParameter("drawn", да);
    }

    private static Shader? _шейдер;
    private static readonly Dictionary<string, ShaderMaterial> _материалы = new(System.StringComparer.Ordinal);

    // соседи различаются не только пальто: кофта, брюки, обувь и кожа — свои,
    // от имени, как пальто (`Мир.Пальто`), — тот же человек в каждой жизни тот же
    private static readonly Color[] КОФТЫ =
    {
        new("#5b5f66"), new("#6b5a4c"), new("#4f5b4f"), new("#6a4f55"), new("#585858"), new("#4c5566"),
    };
    private static readonly Color[] БРЮКИ =
    {
        new("#2c2f36"), new("#3a3a3a"), new("#2f3a33"), new("#3b342e"), new("#22262e"),
    };
    private static readonly Color[] ОБУВЬ = { new("#1c1917"), new("#2a2320"), new("#1a1c20") };
    private static readonly Color[] КОЖА = { new("#8a6f56"), new("#93775d"), new("#7f654f"), new("#9a806a") };
    // шапка у автора — тёмно-серая (0.32 при эталоне 0.8), и цвет соседа темнеет
    // до 0.4: поэтому шапки ярче прочего — вязаные, в цвет, а не в тон пальто
    private static readonly Color[] ШАПКИ =
    {
        new("#8c3b3b"), new("#3d5a8c"), new("#4f7a4f"), new("#8c7a52"), new("#9a9a9a"), new("#6b4f8c"), new("#3a3a3a"),
    };
    private static readonly Color[] ПЕРЧАТКИ = { new("#2b2b2b"), new("#3d3027"), new("#45474f"), new("#5c4033"), new("#2f3640") };

    /// <summary>Цвета соседа по имени: пальто и лицо даёт мир, прочее — выбор от имени.</summary>
    public static Цвета Цвета_соседа(string id, Color пальто, Color лицо)
    {
        static int Выбор(string id, string соль, int n)
        {
            int h = 0;
            foreach (char c in соль + id)
                h = unchecked(h * 31 + c);
            return (h & 0x7fffffff) % n;
        }
        var кожа = КОЖА[Выбор(id, "кожа", КОЖА.Length)];
        return new Цвета(new Dictionary<Краска, Color>
        {
            [Краска.ВЕРХ] = пальто,
            [Краска.КОЖА] = лицо.Lerp(кожа, 0.5f),        // лицо от мира — основа, оттенок кожи — от имени
            [Краска.КОФТА] = КОФТЫ[Выбор(id, "кофта", КОФТЫ.Length)],
            [Краска.БРЮКИ] = БРЮКИ[Выбор(id, "брюки", БРЮКИ.Length)],
            [Краска.ОБУВЬ] = ОБУВЬ[Выбор(id, "обувь", ОБУВЬ.Length)],
            [Краска.ШАПКА] = ШАПКИ[Выбор(id, "шапка", ШАПКИ.Length)],
            [Краска.ПЕРЧАТКИ] = ПЕРЧАТКИ[Выбор(id, "перчатки", ПЕРЧАТКИ.Length)],
        });
    }

    /// <summary>Собрать модель человека в цветах соседа. Нет файлов — null.</summary>
    public static Модель? Собрать(Цвета цвета)
    {
        if (!Загрузить())
            return null;
        var корень = _основа!.Instantiate<Node3D>();
        // скелет в этом файле `Загрузить` уже нашёл; не нашёлся — капсула, а не падение
        if (корень.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().FirstOrDefault() is not { } скелет)
        {
            корень.Free();
            return null;
        }
        var игрок = корень.FindChildren("*", "AnimationPlayer", true, false).Cast<AnimationPlayer>().FirstOrDefault();
        if (игрок is null)
        {
            // тело без своей анимации (сохранено из Blender, 02.10) импорт оставляет
            // без проигрывателя — заводим его у корня, где его кладёт импорт Mixamo
            игрок = new AnimationPlayer { Name = "AnimationPlayer" };
            корень.AddChild(игрок);
        }
        foreach (var имя in игрок.GetAnimationLibraryList())
            игрок.RemoveAnimationLibrary(имя);
        игрок.AddAnimationLibrary("", _клипы);
        // физических костей у соседа нет — узел импорта не нужен
        foreach (var лишнее in скелет.FindChildren("*", "PhysicalBoneSimulator3D", true, false))
            лишнее.Free();
        foreach (var меш in скелет.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
        {
            string имя = меш.Name;
            if (имя == ТЕЛО.сетка)
                меш.Mesh = _тело;
            else if (_вещи.TryGetValue(имя, out var вещь))
                меш.Mesh = вещь;
            else
            {
                меш.Visible = false;        // сетки нет в таблице — не надевать (консоль «люди» об этом скажет)
                continue;
            }
            foreach (var (краска, цвет) in цвета.краски)
                if (Тела.Униформа(краска) is { } униформа)
                    меш.SetInstanceShaderParameter(униформа, цвет);
        }
        корень.Scale = Vector3.One * _масштаб;
        корень.RotationDegrees = new Vector3(0, 180, 0);      // Mixamo — лицом в +Z, сосед ходит в −Z
        var кисть = new BoneAttachment3D { Name = "кисть", BoneName = КИСТЬ };
        скелет.AddChild(кисть);
        var левая = new BoneAttachment3D { Name = "кисть_левая", BoneName = ЛЕВАЯ };
        скелет.AddChild(левая);
        var тело = скелет.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().FirstOrDefault(м => м.Mesh == _тело);
        return new Модель(корень, игрок, скелет, кисть, левая, тело);
    }

    /// <summary>
    /// Где гнездо кисти в покое — в осях того, кто держит модель (корень
    /// модели стоит в нём с поворотом и масштабом <see cref="Собрать"/>).
    /// По нему руки кладутся в ладонь: их место в кисти считается один раз.
    /// Покой — лицом в +Z, как у Mixamo, каким бы его ни сохранил файл.
    /// </summary>
    public static Transform3D Кисть_в_покое(Модель м, bool левая = false)
    {
        int кость = м.скелет.FindBone(левая ? ЛЕВАЯ : КИСТЬ);
        return м.корень.Transform * м.скелет.Transform * Лицом_вперёд(м.скелет) * м.скелет.GetBoneGlobalRest(кость);
    }

    /// <summary>
    /// Поворот покоя скелета вокруг вертикали так, чтобы левая нога была
    /// в +X — лицом в +Z, как у Mixamo. У файла с курткой (30.09) — без
    /// поворота, у файла из Blender (02.10) — на −90°.
    /// </summary>
    public static Transform3D Лицом_вперёд(Skeleton3D скелет)
    {
        int л = скелет.FindBone("mixamorig_LeftUpLeg"), п = скелет.FindBone("mixamorig_RightUpLeg");
        if (л < 0 || п < 0)
            return Transform3D.Identity;
        var влево = скелет.GetBoneGlobalRest(л).Origin - скелет.GetBoneGlobalRest(п).Origin;
        return new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(влево.Z, влево.X)), Vector3.Zero);
    }

    // ---------------------------------------------------------- ладонь (22.12)

    private static readonly Dictionary<(string, double, float), Vector3?> _ладони = new();

    /// <summary>Середина правой ладони в осях кости кисти: от запястья к среднему
    /// пальцу на `Суставы3D.ЛАДОНЬ` метров (в единицах скелета).</summary>
    public static Vector3 Ладонь_в_кисти(Skeleton3D скелет, float вылет = Суставы3D.ЛАДОНЬ)
    {
        int палец = скелет.FindBone("mixamorig_RightHandMiddle1");
        var куда = палец >= 0 ? скелет.GetBoneRest(палец).Origin : Vector3.Up;
        return куда.Normalized() * (вылет / _масштаб);
    }

    /// <summary>Где середина правой ладони в миг <paramref name="t"/> клипа —
    /// в осях того, в ком стоит модель (фигура лицом в −Z), м. Клипа нет — null.</summary>
    public static Vector3? Ладонь_в_касании(string клип, double t, float вылет = Суставы3D.ЛАДОНЬ)
    {
        if (_ладони.TryGetValue((клип, t, вылет), out var готова))
            return готова;
        Vector3? где = null;
        if (_клипы?.HasAnimation(клип) == true && _основа is not null)
        {
            var образец = _основа.Instantiate<Node3D>();
            if (образец.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().FirstOrDefault() is { } скелет
                && скелет.FindBone(КИСТЬ) is >= 0 and var кисть)
            {
                образец.Scale = Vector3.One * _масштаб;
                образец.RotationDegrees = new Vector3(0, 180, 0);
                var поза = Поза_клипа(_клипы.GetAnimation(клип), скелет, кисть, t);
                var путь = Transform3D.Identity;
                for (Node? у = скелет; у is Node3D н; у = н == образец ? null : н.GetParent())
                    путь = н.Transform * путь;
                где = путь * (поза * Ладонь_в_кисти(скелет, вылет));
            }
            образец.Free();
        }
        _ладони[(клип, t, вылет)] = где;
        return где;
    }

    /// <summary>Поза кости в миг клипа, в осях скелета: по дорожкам, без проигрывателя.</summary>
    private static Transform3D Поза_клипа(Animation клип, Skeleton3D скелет, int кость, double t)
    {
        var вращ = new Dictionary<string, int>(System.StringComparer.Ordinal);
        var сдвиг = new Dictionary<string, int>(System.StringComparer.Ordinal);
        for (int т = 0; т < клип.GetTrackCount(); т++)
        {
            string путь = клип.TrackGetPath(т).ToString();
            string имя = путь[(путь.LastIndexOf(':') + 1)..];
            if (клип.TrackGetType(т) == Animation.TrackType.Rotation3D)
                вращ[имя] = т;
            else if (клип.TrackGetType(т) == Animation.TrackType.Position3D)
                сдвиг[имя] = т;
        }
        var поза = Transform3D.Identity;
        for (int b = кость; b >= 0; b = скелет.GetBoneParent(b))
        {
            var покой = скелет.GetBoneRest(b);
            string имя = скелет.GetBoneName(b);
            var своя = new Transform3D(
                вращ.TryGetValue(имя, out int тр) ? new Basis(клип.RotationTrackInterpolate(тр, t)) : покой.Basis,
                сдвиг.TryGetValue(имя, out int тс) ? клип.PositionTrackInterpolate(тс, t) : покой.Origin);
            поза = своя * поза;
        }
        return поза;
    }

    private static bool Загрузить()
    {
        if (_пробовали)
            return _основа is not null;
        _пробовали = true;
        string основа = $"{ПАПКА}/{ТЕЛО.файл}.fbx";
        if (!ResourceLoader.Exists(основа))
        {
            GD.PrintErr($"нет модели человека {основа} — соседи капсулами");
            return false;
        }
        _основа = GD.Load<PackedScene>(основа);
        if (_основа is null)
        {
            GD.PrintErr($"{основа} не читается как сцена — соседи капсулами");
            return false;
        }

        // Файлы приходят от автора из разных программ (Mixamo, Blender), и чего
        // в них нет, заранее не скажешь: тело из Blender пришло без проигрывателя
        // анимации (02.10). Чего не хватает — строка в журнале и капсула или
        // заглушка, а не исключение посреди постройки мира
        var образец = _основа.Instantiate<Node3D>();
        if (образец.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().FirstOrDefault() is not { } скелет)
        {
            GD.PrintErr($"в {основа} нет скелета — соседи капсулами");
            образец.Free();
            _основа = null;
            return false;
        }
        (_бёдра, _рост_скелета) = Покой(скелет);
        _масштаб = РОСТ / _рост_скелета;
        _шейдер = new Shader { Code = Шейдер() };
        var прятать = ТЕЛО.под_вещами.ToHashSet(System.StringComparer.Ordinal);
        foreach (var меш in скелет.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
        {
            string имя = меш.Name;
            if (имя == ТЕЛО.сетка)
                _тело = Сетка_тела((ArrayMesh)меш.Mesh, прятать);
            else if (ТЕЛО.вещи.FirstOrDefault(в => в.сетка == имя) is { } вещь)
                _вещи[имя] = Сетка_вещи((ArrayMesh)меш.Mesh, вещь.краска);
            else
                GD.PrintErr($"в {основа} сетка «{имя}» не из таблицы тела — не надевается");
        }
        var кости = Enumerable.Range(0, скелет.GetBoneCount()).Select(b => (string)скелет.GetBoneName(b)).ToHashSet(System.StringComparer.Ordinal);
        образец.Free();
        if (_тело is null)
        {
            GD.PrintErr($"в {основа} нет сетки тела «{ТЕЛО.сетка}» — соседи капсулами");
            _основа = null;
            return false;
        }

        _клипы = new AnimationLibrary();
        // Один файл читается один раз, сколько бы имён игры он ни получил (удар
        // сверху — и топор, и дубина, и замок). Но в библиотеку под каждым именем
        // идёт своя копия: один и тот же ресурс под двумя именами проигрыватель
        // кэширует дважды и на каждом соседе пишет ошибку движка
        // `animation_track_num_to_track_cache.has(p_animation)` — 18 имён из 10
        // файлов давали восемь таких строк на постройку мира, в журналах
        // партий автора их набралось 1024 (обзор 27.10.2026). С 10.12 каждая
        // строка таблицы собирает свою копию сама (`Клип_строки`): отрезок,
        // режим и стык у строк одного файла бывают разные
        var сырые = new Dictionary<string, (Animation клип, double контакт)>(System.StringComparer.Ordinal);
        var негодные = new HashSet<string>(System.StringComparer.Ordinal);
        var готовые = new Dictionary<string, Animation>(System.StringComparer.Ordinal);
        foreach (var к in Анимации.ЛЮДИ)
        {
            if (негодные.Contains(к.файл))
                continue;
            if (!сырые.TryGetValue(к.файл, out var сырой))
            {
                string путь = $"{КЛИПЫ}/{к.файл}.fbx";
                if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь) is not { } сцена)
                {
                    GD.PrintErr($"нет клипа {путь} — «{к.клип}» будет заглушкой");
                    негодные.Add(к.файл);
                    continue;
                }
                var узел = сцена.Instantiate<Node3D>();
                var игрок = узел.FindChildren("*", "AnimationPlayer", true, false).Cast<AnimationPlayer>().FirstOrDefault();
                var свой = узел.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().FirstOrDefault();
                if (игрок is null || свой is null || игрок.GetAnimationList().Length == 0)
                {
                    GD.PrintErr($"в {путь} нет {(свой is null ? "скелета" : "анимации")} — "
                                + $"«{к.клип}» и другие клипы из него будут заглушкой");
                    узел.Free();
                    негодные.Add(к.файл);
                    continue;
                }
                // клип кодом — покой скелета, на котором собран (`КлипЧеловека.покой`)
                var (бёдра, рост) = к.покой is { } п && Покой_файла(п) is { } чужой ? чужой : Покой(свой);
                var клип = (Animation)игрок.GetAnimation(игрок.GetAnimationList()[0]).Duplicate(true);
                Свести_пути(клип);
                Вернуть_кости(клип, свой, кости);
                // миг левой ноги впереди — по своему скелету клипа, до перевода на тело
                double контакт = Анимации.ЛЮДИ.Any(р => р.файл == к.файл && р.шаг) ? Найти_контакт(клип, свой) : 0;
                узел.Free();
                На_тело(клип, бёдра, _рост_скелета / Mathf.Max(0.01f, рост));
                сырой = (клип, контакт);
                сырые[к.файл] = сырой;
            }
            var готовый = Клип_строки(сырой.клип, к);
            if (к.шаг)
            {
                _шаг[к.клип] = Без_хода(готовый) * _масштаб;
                _контакт[к.клип] = (float)сырой.контакт;
            }
            if (к.режим == РежимКлипа.Петля)
                _стык[к.клип] = Свести_стык(готовый, 0.005f * _рост_скелета);
            готовые[к.клип] = готовый;
            Загрузка.Пульс("клип");
        }
        Выровнять_позы(готовые);
        foreach (var к in Анимации.ЛЮДИ)
            if (готовые.TryGetValue(к.клип, out var клип))
                _клипы.AddAnimation(к.клип, клип);
        return true;
    }

    // ===================== клип строки таблицы (ночь 10.12) =====================

    private static readonly Dictionary<string, float> _контакт = new(System.StringComparer.Ordinal);
    private static readonly Dictionary<string, float> _стык = new(System.StringComparer.Ordinal);
    private static readonly Dictionary<string, Vector3> _поза_сдвиг = new(System.StringComparer.Ordinal);

    /// <summary>Миг (с), когда в клипе шага левая нога дальше всего впереди по ходу:
    /// от него аниматор меряет долю круга (`Анимации.Доля_круга`).</summary>
    public static IReadOnlyDictionary<string, float> Контакт => _контакт;

    /// <summary>На сколько градусов расходились последний и первый кадр петли
    /// до сведения стыка (`Свести_стык`) — для пробы и журнала.</summary>
    public static IReadOnlyDictionary<string, float> Стык => _стык;

    /// <summary>На сколько сдвинуты бёдра клипов позы к концу её входа (в метрах тела)
    /// и сколько осталось от конца выхода до покоя стоя (`Выровнять_позы`).</summary>
    public static IReadOnlyDictionary<string, Vector3> Поза_сдвиг => _поза_сдвиг;

    /// <summary>Где бёдра сидящего от бёдер стоящего (м, в осях фигуры: −Z — лицом):
    /// сиденье ставят туда, фигуру — перед ним. Нет клипа «сесть» — ноль.</summary>
    public static Vector3 Сидя_бёдра
    {
        get
        {
            Загрузить();              // мир ставит сиденье раньше, чем собран первый сосед
            return _сидя_бёдра;
        }
    }

    private static Vector3 _сидя_бёдра;

    /// <summary>
    /// Копия клипа файла под строку таблицы: отрезок (`с`…`до`, и обратно, если
    /// `туда_обратно`), режим петли. Разовое и «держать» — без петли: доиграло —
    /// стоит на последнем кадре, пока аниматор не сменит его смешением.
    /// </summary>
    private static Animation Клип_строки(Animation сырой, КлипЧеловека к)
    {
        var клип = к.с > 0f || к.до > 0f || к.туда_обратно
            ? Отрезок(сырой, к.с, к.до, к.туда_обратно)
            : (Animation)сырой.Duplicate(true);
        клип.LoopMode = к.режим == РежимКлипа.Петля ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
        return клип;
    }

    /// <summary>Отрезок клипа [с, до] с ключами на обоих концах; туда-обратно —
    /// и он же задом наперёд следом.</summary>
    private static Animation Отрезок(Animation исх, float с, float до, bool туда_обратно)
    {
        double конец = до > 0f ? System.Math.Min(до, исх.Length) : исх.Length;
        double начало = System.Math.Clamp(с, 0, конец);
        double длина = System.Math.Max(конец - начало, 1.0 / 30);
        var клип = new Animation();
        for (int т = 0; т < исх.GetTrackCount(); т++)
        {
            var вид = исх.TrackGetType(т);
            if (вид is not (Animation.TrackType.Rotation3D or Animation.TrackType.Position3D or Animation.TrackType.Scale3D))
                continue;
            int н = клип.AddTrack(вид);
            клип.TrackSetPath(н, исх.TrackGetPath(т));
            клип.TrackSetInterpolationType(н, исх.TrackGetInterpolationType(т));
            var ключи = new List<(double t, Variant v)> { (0, Значение(исх, т, начало)) };
            for (int k = 0; k < исх.TrackGetKeyCount(т); k++)
            {
                double t = исх.TrackGetKeyTime(т, k);
                if (t > начало + 1e-4 && t < начало + длина - 1e-4)
                    ключи.Add((t - начало, исх.TrackGetKeyValue(т, k)));
            }
            ключи.Add((длина, Значение(исх, т, начало + длина)));
            if (туда_обратно)
                for (int i = ключи.Count - 2; i >= 0; i--)
                    ключи.Add((2 * длина - ключи[i].t, ключи[i].v));
            foreach (var (t, v) in ключи)
                клип.TrackInsertKey(н, t, v);
        }
        клип.Length = (float)(туда_обратно ? 2 * длина : длина);
        return клип;
    }

    private static Variant Значение(Animation клип, int т, double t) => клип.TrackGetType(т) switch
    {
        Animation.TrackType.Rotation3D => клип.RotationTrackInterpolate(т, t),
        Animation.TrackType.Position3D => клип.PositionTrackInterpolate(т, t),
        _ => клип.ScaleTrackInterpolate(т, t),
    };

    /// <summary>
    /// Свести стык петли: если последний кадр расходится с первым больше чем
    /// на 2° (поворот кости) или <paramref name="сдвиг_допуск"/> (бёдра),
    /// последние 0.3 с (не больше четверти круга) плавно сводятся к первому
    /// кадру — петля не дёргается на круге. Возвращает, на сколько градусов
    /// расходились повороты до сведения.
    /// </summary>
    private static float Свести_стык(Animation клип, float сдвиг_допуск)
    {
        double L = клип.Length;
        double W = System.Math.Min(0.3, L / 4);
        float худший = 0f;
        for (int т = 0; т < клип.GetTrackCount(); т++)
        {
            var вид = клип.TrackGetType(т);
            int n = клип.TrackGetKeyCount(т);
            if (n < 2 || вид is not (Animation.TrackType.Rotation3D or Animation.TrackType.Position3D))
                continue;
            bool вращение = вид == Animation.TrackType.Rotation3D;
            var первый = Значение(клип, т, 0);
            var последний = Значение(клип, т, L);
            float расхождение = вращение
                ? Mathf.RadToDeg(((Quaternion)первый).Normalized().AngleTo(((Quaternion)последний).Normalized()))
                : ((Vector3)первый).DistanceTo((Vector3)последний);
            if (вращение)
                худший = Mathf.Max(худший, расхождение);
            if (вращение ? расхождение <= 2f : расхождение <= сдвиг_допуск)
                continue;
            for (int k = 0; k < n; k++)
            {
                double t = клип.TrackGetKeyTime(т, k);
                if (t <= L - W)
                    continue;
                float w = (float)System.Math.Clamp((t - (L - W)) / W, 0, 1);
                w = w * w * (3 - 2 * w);
                var v = клип.TrackGetKeyValue(т, k);
                клип.TrackSetKeyValue(т, k, вращение
                    ? ((Quaternion)v).Normalized().Slerp(((Quaternion)первый).Normalized(), w)
                    : ((Vector3)v).Lerp((Vector3)первый, w));
            }
            if (клип.TrackGetKeyTime(т, n - 1) < L - 1e-4)
                клип.TrackInsertKey(т, L, первый);
        }
        return худший;
    }

    /// <summary>Где бёдра клипа в миг <paramref name="t"/> (единицы скелета тела).</summary>
    private static Vector3? Бёдра_в(Animation клип, double t)
    {
        for (int т = 0; т < клип.GetTrackCount(); т++)
            if (клип.TrackGetType(т) == Animation.TrackType.Position3D
                && клип.TrackGetPath(т).ToString().EndsWith(":" + БЁДРА, System.StringComparison.Ordinal))
                return клип.PositionTrackInterpolate(т, t);
        return null;
    }

    private static void Сдвинуть_бёдра(Animation клип, Vector3 сдвиг)
    {
        for (int т = 0; т < клип.GetTrackCount(); т++)
            if (клип.TrackGetType(т) == Animation.TrackType.Position3D
                && клип.TrackGetPath(т).ToString().EndsWith(":" + БЁДРА, System.StringComparison.Ordinal))
                for (int k = 0; k < клип.TrackGetKeyCount(т); k++)
                    клип.TrackSetKeyValue(т, k, (Vector3)клип.TrackGetKeyValue(т, k) + сдвиг);
    }

    /// <summary>
    /// Корни поз в одно место. Вход в позу («сесть») держит свой ход: бёдра
    /// уходят назад и вниз на сиденье. Начало входа ставится на бёдра покоя
    /// (`Idle`), петли позы («сидит», «говорит сидя») — на конец входа, выход
    /// («встать») — началом туда же; где выход кончается против покоя —
    /// в `Поза_сдвиг` (смешение в покой его скроет, проба его меряет). Без этого
    /// на стыке «сел → сидит» тело прыгало бы на те 0.45 м, что ушло назад.
    /// </summary>
    private static void Выровнять_позы(Dictionary<string, Animation> готовые)
    {
        if (!готовые.TryGetValue(nameof(Анимация.Idle), out var покой) || Бёдра_в(покой, 0) is not { } стоя)
            return;
        foreach (var поза in System.Enum.GetValues<ПозаТела>())
        {
            if (поза == ПозаТела.Стоя)
                continue;
            string вход = Анимации.Клипы(Анимации.Вход(поза))[0];
            string выход = Анимации.Клипы(Анимации.Выход(поза))[0];
            if (!готовые.TryGetValue(вход, out var в) || Бёдра_в(в, 0) is not { } начало)
                continue;
            var к_покою = (стоя - начало) with { Y = 0 };
            Сдвинуть_бёдра(в, к_покою);
            var якорь = Бёдра_в(в, в.Length)!.Value;
            _поза_сдвиг[вход] = к_покою * _масштаб;
            foreach (var (имя, клип) in готовые)
            {
                if (имя == вход || имя == выход || Анимации.Движение_клипа(имя) is not { } д
                    || Анимации.Поза_движения(д) != поза || Бёдра_в(клип, 0) is not { } своё)
                    continue;
                var к_якорю = (якорь - своё) with { Y = 0 };
                Сдвинуть_бёдра(клип, к_якорю);
                _поза_сдвиг[имя] = к_якорю * _масштаб;
            }
            if (готовые.TryGetValue(выход, out var из) && Бёдра_в(из, 0) is { } встаёт)
            {
                Сдвинуть_бёдра(из, (якорь - встаёт) with { Y = 0 });
                // остаток: где выход кончается против покоя (смешение в покой его скроет)
                _поза_сдвиг[выход] = ((Бёдра_в(из, из.Length)!.Value - стоя) with { Y = 0 }) * _масштаб;
            }
            if (поза == ПозаТела.Сидя)
                _сидя_бёдра = (якорь - стоя) * _масштаб;
        }
    }

    /// <summary>
    /// Миг, когда левая нога дальше всего впереди по ходу клипа (с): стопы —
    /// прямой цепочкой костей своего скелета клипа (покой каждой кости
    /// и поворот из клипа), ход — по бёдрам за круг; хода нет — вперёд +Z
    /// (Mixamo смотрит в +Z). Нет стоп в скелете — ноль.
    /// </summary>
    private static double Найти_контакт(Animation клип, Skeleton3D скелет)
    {
        int л = скелет.FindBone("mixamorig_LeftFoot"), п = скелет.FindBone("mixamorig_RightFoot");
        if (л < 0 || п < 0 || клип.Length <= 0)
            return 0;
        var вращ = new Dictionary<string, int>(System.StringComparer.Ordinal);
        var сдвиг = new Dictionary<string, int>(System.StringComparer.Ordinal);
        for (int т = 0; т < клип.GetTrackCount(); т++)
        {
            string путь = клип.TrackGetPath(т).ToString();
            string кость = путь[(путь.LastIndexOf(':') + 1)..];
            if (клип.TrackGetType(т) == Animation.TrackType.Rotation3D)
                вращ[кость] = т;
            else if (клип.TrackGetType(т) == Animation.TrackType.Position3D)
                сдвиг[кость] = т;
        }
        Transform3D Где(int b, double t)
        {
            var покой = скелет.GetBoneRest(b);
            string имя = скелет.GetBoneName(b);
            var базис = вращ.TryGetValue(имя, out int тр) ? new Basis(клип.RotationTrackInterpolate(тр, t)) : покой.Basis;
            var место = сдвиг.TryGetValue(имя, out int тс) ? клип.PositionTrackInterpolate(тс, t) : покой.Origin;
            var своё = new Transform3D(базис, место);
            int р = скелет.GetBoneParent(b);
            return р < 0 ? своё : Где(р, t) * своё;
        }
        var вперёд = Vector3.Back;      // +Z
        int бёдра = скелет.FindBone(БЁДРА);
        if (бёдра >= 0)
        {
            var ход = (Где(бёдра, клип.Length).Origin - Где(бёдра, 0).Origin) with { Y = 0 };
            if (ход.Length() > 1e-3f)
                вперёд = ход.Normalized();
        }
        const int N = 64;
        double лучший = 0;
        float больше = float.MinValue;
        for (int k = 0; k < N; k++)
        {
            double t = клип.Length * k / N;
            float d = (Где(л, t).Origin - Где(п, t).Origin).Dot(вперёд);
            if (d > больше)
            {
                больше = d;
                лучший = t;
            }
        }
        return лучший;
    }

    /// <summary>Покой скелета: где бёдра и сколько от носков до макушки.</summary>
    /// <summary>Покой скелета другого файла клипов (клипы кодом собраны на Idle,
    /// а покоем у них записан первый кадр). Нет файла — null.</summary>
    private static (Vector3 бёдра, float рост)? Покой_файла(string файл)
    {
        string путь = $"{КЛИПЫ}/{файл}.fbx";
        if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь) is not { } сцена)
            return null;
        var узел = сцена.Instantiate<Node3D>();
        var скелет = узел.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().FirstOrDefault();
        (Vector3, float)? покой = скелет is null ? null : Покой(скелет);
        узел.Free();
        return покой;
    }

    /// <summary>
    /// Путь дорожки — к скелету тела: «Skeleton3D:кость». Клипы кодом выгружены
    /// из Blender с узлом «Armature» над скелетом, и путь у них
    /// «Armature/Skeleton3D:кость» — на теле такого узла нет, клип молчал бы.
    /// </summary>
    private static void Свести_пути(Animation клип)
    {
        for (int т = 0; т < клип.GetTrackCount(); т++)
        {
            string путь = клип.TrackGetPath(т).ToString();
            int двоеточие = путь.IndexOf(':');
            int косая = двоеточие < 0 ? -1 : путь.LastIndexOf('/', двоеточие);
            if (косая >= 0)
                клип.TrackSetPath(т, путь[(косая + 1)..]);
        }
    }

    /// <summary>Дорожку, равную покою своего файла, импорт Godot выбрасывает
    /// (`remove_immutable_tracks`), и кость держит позу прежнего клипа: у клипов
    /// из Blender покой — первый кадр, и всё, что в клипе не движется, стояло
    /// не там (24.12: рука клала товар на 20 см левее цели — неподвижные ключицы
    /// остались от стойки). Возвращается та же поза одним ключом.</summary>
    private static void Вернуть_кости(Animation клип, Skeleton3D свой, HashSet<string> кости)
    {
        var есть = new HashSet<string>(System.StringComparer.Ordinal);
        string? корень = null;
        for (int т = 0; т < клип.GetTrackCount(); т++)
        {
            string путь = клип.TrackGetPath(т).ToString();
            int двоеточие = путь.LastIndexOf(':');
            корень ??= двоеточие < 0 ? null : путь[..двоеточие];
            if (клип.TrackGetType(т) == Animation.TrackType.Rotation3D)
                есть.Add(путь[(двоеточие + 1)..]);
        }
        if (корень is null)
            return;
        // и высоту бёдер: у «Pistol Aim» они стоят на месте, и целящийся проваливался
        // в пол по грудь — покой тела у файла автора в самих бёдрах (25.12)
        if (свой.FindBone(БЁДРА) is >= 0 and var таз
            && !Enumerable.Range(0, клип.GetTrackCount()).Any(т => клип.TrackGetType(т) == Animation.TrackType.Position3D
                                                                   && клип.TrackGetPath(т).ToString().EndsWith(":" + БЁДРА, System.StringComparison.Ordinal)))
        {
            int т = клип.AddTrack(Animation.TrackType.Position3D);
            клип.TrackSetPath(т, корень + ":" + БЁДРА);
            клип.PositionTrackInsertKey(т, 0, свой.GetBoneRest(таз).Origin);
        }
        for (int b = 0; b < свой.GetBoneCount(); b++)
        {
            string кость = свой.GetBoneName(b);
            if (есть.Contains(кость) || !кости.Contains(кость))
                continue;
            int т = клип.AddTrack(Animation.TrackType.Rotation3D);
            клип.TrackSetPath(т, корень + ":" + кость);
            клип.RotationTrackInsertKey(т, 0, свой.GetBoneRest(b).Basis.Orthonormalized().GetRotationQuaternion());
        }
    }

    private static (Vector3 бёдра, float рост) Покой(Skeleton3D скелет)
    {
        float низ = float.MaxValue, верх = float.MinValue;
        for (int b = 0; b < скелет.GetBoneCount(); b++)
        {
            float y = скелет.GetBoneGlobalRest(b).Origin.Y;
            низ = Mathf.Min(низ, y);
            верх = Mathf.Max(верх, y);
        }
        int бёдра = скелет.FindBone(БЁДРА);
        return (бёдра >= 0 ? скелет.GetBoneRest(бёдра).Origin : Vector3.Zero, Mathf.Max(0.01f, верх - низ));
    }

    /// <summary>
    /// Клип чужого скелета — на тело: повороты остаются (кости Mixamo
    /// в покое все без поворота, и поворот из клипа кладёт кость так же),
    /// ход бёдер — от их покоя в клипе, в масштабе тела, к покою бёдер тела;
    /// прочие сдвиги и масштабы костей вынуты.
    /// </summary>
    private static void На_тело(Animation клип, Vector3 бёдра_клипа, float к)
    {
        for (int т = клип.GetTrackCount() - 1; т >= 0; т--)
        {
            var вид = клип.TrackGetType(т);
            bool бёдра = клип.TrackGetPath(т).ToString().EndsWith(":" + БЁДРА, System.StringComparison.Ordinal);
            if (вид == Animation.TrackType.Scale3D || вид == Animation.TrackType.Position3D && !бёдра)
            {
                клип.RemoveTrack(т);
                continue;
            }
            if (вид != Animation.TrackType.Position3D)
                continue;
            for (int k = 0; k < клип.TrackGetKeyCount(т); k++)
            {
                var v = (Vector3)клип.TrackGetKeyValue(т, k);
                клип.TrackSetKeyValue(т, k, _бёдра + (v - бёдра_клипа) * к);
            }
        }
    }

    /// <summary>
    /// Вынуть из шага ход вперёд: бёдра к концу круга там же, где в начале, —
    /// из каждого ключа вычитается средняя скорость за круг. Возвращает,
    /// сколько единиц модели в секунду клип проходил (по пути, с подъёмом).
    /// </summary>
    private static float Без_хода(Animation клип)
    {
        for (int т = 0; т < клип.GetTrackCount(); т++)
        {
            if (клип.TrackGetType(т) != Animation.TrackType.Position3D
                || !клип.TrackGetPath(т).ToString().EndsWith(":" + БЁДРА, System.StringComparison.Ordinal))
                continue;
            int n = клип.TrackGetKeyCount(т);
            if (n < 2)
                return 0f;
            var начало = (Vector3)клип.TrackGetKeyValue(т, 0);
            var конец = (Vector3)клип.TrackGetKeyValue(т, n - 1);
            double t0 = клип.TrackGetKeyTime(т, 0), t1 = клип.TrackGetKeyTime(т, n - 1);
            if (t1 - t0 < 1e-6)
                return 0f;
            var скорость = (конец - начало) / (float)(t1 - t0);
            for (int k = 0; k < n; k++)
            {
                double t = клип.TrackGetKeyTime(т, k);
                var v = (Vector3)клип.TrackGetKeyValue(т, k);
                клип.TrackSetKeyValue(т, k, v - скорость * (float)(t - t0));
            }
            return скорость.Length();
        }
        return 0f;
    }

    /// <summary>Имя материала поверхности — как у автора в Blender.</summary>
    private static string Материал(ArrayMesh меш, int s) =>
        меш.SurfaceGetMaterial(s)?.ResourceName is { Length: > 0 } имя ? имя : меш.SurfaceGetName(s);

    /// <summary>Цвет поверхности из файла (sRGB, как отдаёт движок); материала
    /// нет — эталонный серый, то есть ровно цвет соседа.</summary>
    private static Color Свой(ArrayMesh меш, int s) =>
        (меш.SurfaceGetMaterial(s) as BaseMaterial3D)?.AlbedoColor
        ?? new Color((float)Тела.ЭТАЛОН, (float)Тела.ЭТАЛОН, (float)Тела.ЭТАЛОН).LinearToSrgb();

    private static ArrayMesh? _тело_целиком;

    /// <summary>Снять верхнее: осталось тело в робе — торс, руки, кисти и ступни
    /// на месте (у соседа они вырезаны под курткой). Капсулы колонии.</summary>
    public static void Без_верхнего(Модель м)
    {
        if (м.тело is not { } тело || _основа is null)
            return;
        if (_тело_целиком is null)
        {
            var образец = _основа.Instantiate<Node3D>();
            if (образец.FindChildren(ТЕЛО.сетка, "MeshInstance3D", true, false).OfType<MeshInstance3D>().FirstOrDefault()?.Mesh is ArrayMesh своя)
                _тело_целиком = Сетка_тела(своя, new HashSet<string>());
            образец.Free();
        }
        if (_тело_целиком is null)
            return;
        тело.Mesh = _тело_целиком;
        foreach (var вещь in ТЕЛО.вещи)
            foreach (var н in м.корень.FindChildren(вещь.сетка, "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                н.Visible = false;
    }

    /// <summary>
    /// Сетка тела для соседей: без зон, что прячутся под одеждой, и каждая
    /// зона — краской из таблицы. Зона не из таблицы — своим цветом (консоль
    /// «люди» об этом скажет).
    /// </summary>
    private static ArrayMesh Сетка_тела(ArrayMesh исходная, IReadOnlySet<string> прятать)
    {
        var сетка = new ArrayMesh();
        for (int s = 0; s < исходная.GetSurfaceCount(); s++)
        {
            string зона = Материал(исходная, s);
            if (прятать.Contains(зона))
                continue;
            var формат = исходная.SurfaceGetFormat(s) & Mesh.ArrayFormat.FlagUse8BoneWeights;
            var массивы = исходная.SurfaceGetArrays(s);
            if (зона == ЗОНА_ЛИЦА)
                Развёртка_лица(массивы);
            сетка.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, массивы, flags: формат);
            int новая = сетка.GetSurfaceCount() - 1;
            сетка.SurfaceSetName(новая, зона);
            var свой = Свой(исходная, s);
            сетка.SurfaceSetMaterial(новая, ТЕЛО.зоны.TryGetValue(зона, out var краска)
                ? Краской(краска, свой, 1f, лицо: зона == ЗОНА_ЛИЦА)
                : Краской(Краска.СВОЯ, свой, 1f));
        }
        return сетка;
    }

    /// <summary>Вещь: серые материалы — цветом соседа для вещи, цветные — свои
    /// (`Тела.Покраска`; альбедо в Godot — sRGB, правило — в линейных).</summary>
    private static ArrayMesh Сетка_вещи(ArrayMesh исходная, Краска вещи)
    {
        var сетка = (ArrayMesh)исходная.Duplicate();
        for (int s = 0; s < сетка.GetSurfaceCount(); s++)
        {
            var свой = Свой(сетка, s);
            var л = свой.SrgbToLinear();
            var (краска, доля) = Тела.Покраска(вещи, л.R, л.G, л.B);
            сетка.SurfaceSetMaterial(s, Краской(краска, свой, (float)доля));
        }
        return сетка;
    }

    /// <summary>Материал краски: один на все одинаковые — цвета соседа идут через instance uniform.</summary>
    private static ShaderMaterial Краской(Краска краска, Color свой, float доля, bool лицо = false)
    {
        string ключ = $"{(int)краска}|{свой.ToHtml()}|{доля:0.000}|{лицо}";
        if (_материалы.TryGetValue(ключ, out var м))
            return м;
        м = new ShaderMaterial { Shader = _шейдер };
        м.SetShaderParameter("role", (int)краска);
        м.SetShaderParameter("own", свой);
        м.SetShaderParameter("shade", доля);
        м.SetShaderParameter("drawn", _рисованные);
        м.SetShaderParameter("face_zone", лицо);
        _материалы[ключ] = м;
        return м;
    }
}
