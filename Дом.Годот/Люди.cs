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
                                BoneAttachment3D кисть, BoneAttachment3D левая);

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
        код.Append("void fragment() {\n    vec3 c = own.rgb;\n");
        foreach (var к in краски)
            код.Append($"    if (role == {(int)к}) c = {Тела.Униформа(к)}.rgb;\n");
        код.Append("    ALBEDO = min(c * shade, vec3(1.0));\n    ROUGHNESS = 0.95;\n}\n");
        return код.ToString();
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
        return new Модель(корень, игрок, скелет, кисть, левая);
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
            сетка.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, исходная.SurfaceGetArrays(s), flags: формат);
            int новая = сетка.GetSurfaceCount() - 1;
            сетка.SurfaceSetName(новая, зона);
            var свой = Свой(исходная, s);
            сетка.SurfaceSetMaterial(новая, ТЕЛО.зоны.TryGetValue(зона, out var краска)
                ? Краской(краска, свой, 1f)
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
    private static ShaderMaterial Краской(Краска краска, Color свой, float доля)
    {
        string ключ = $"{(int)краска}|{свой.ToHtml()}|{доля:0.000}";
        if (_материалы.TryGetValue(ключ, out var м))
            return м;
        м = new ShaderMaterial { Shader = _шейдер };
        м.SetShaderParameter("role", (int)краска);
        м.SetShaderParameter("own", свой);
        м.SetShaderParameter("shade", доля);
        _материалы[ключ] = м;
        return м;
    }
}
