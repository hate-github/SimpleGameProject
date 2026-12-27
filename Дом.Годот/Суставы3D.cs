// Суставы соседа поверх клипа (22.12.2026): рука достаёт до настоящей точки
// в мире — товара на полке, кнопки звонка, ленты, створки — и ни в одном
// клипе не проходит сквозь тело. Правило — `Дом.Экран/РукиТела.cs`, здесь
// только кости.
//
// Порядок за кадр: наклон к далёкой цели (спина, три кости поровну), рука
// к цели, обе руки мимо тела. Стоит после `Взгляд3D`: тот доворачивает верх
// спины вместе с плечами, и мерить руку надо уже там.
//
// Форма туловища снимается один раз — с вершин куртки и штанов, по костям
// привязки (`Skin`), а не по покою скелета: покой у файла автора бывает
// развёрнут (`Люди.Лицом_вперёд`), а привязка всегда та, в которой одевали.
//
// Рука к цели — сдвигом, а не приклеиванием: на сколько ладонь клипа
// в миг касания (`Анимации.Касание`) не доходит до точки, на столько
// и сдвинут весь замах. Клип остаётся собой — кулак стучит трижды,
// а не липнет к двери.

using Godot;
using Дом.Экран;
using Ч = System.Numerics;

namespace Дом.Годот;

public partial class Суставы3D : SkeletonModifier3D
{
    private const string К = "mixamorig_";
    private static readonly string[] ТУЛОВИЩЕ = { "Hips", "Spine", "Spine1", "Spine2" };
    private static readonly string[] СЛЕДОМ = { "Spine", "Spine1", "Spine2", "Neck" };

    /// <summary>От запястья до середины ладони, м: брать — ладонью.</summary>
    public const float ЛАДОНЬ = 0.09f;
    /// <summary>Круче не наклоняется: дальше человек шагнул бы.</summary>
    public const float НАКЛОН_ПРЕДЕЛ = 0.75f;
    /// <summary>Наклона мало — таз вперёд не дальше этого, м: стопы стоят.</summary>
    public const float ПОДАТЬСЯ_ДО = 0.14f;
    /// <summary>За вещью ниже этого — приседает, м от пола; и ниже чем на столько — нет.</summary>
    public const float ПРИСЕСТЬ_НИЖЕ = 0.95f, ПРИСЕСТЬ_ДО = 0.4f;

    /// <summary>Высота, на которой клип считает пол (линия ступеней под телом); null — ступеней рядом нет.</summary>
    public float? Линия { get; set; }
    /// <summary>На сколько эта линия выше пола под телом: ноль — под ним уже ровно.</summary>
    public float Над_полом { get; set; }
    private readonly float[] _стопа = new float[2];
    private readonly int[] _носки = { -1, -1 };
    private readonly float?[] _стопа_z = new float?[2];
    private readonly float[] _стопа_едет = new float[2];
    private readonly (РукаТела нога, float стопа, float скорость)[] _нога = new (РукаТела, float, float)[2];
    private float _таз, _колени;           // таз поднят за опорной ногой; колени ведут вперёд — на столько

    /// <summary>След пробы: зазор лодыжек и носков над ступенью под ними, м, — в клипе и после правки (меньше — глубже).</summary>
    /// <summary>Для следа: таз поднят, м; наибольший развал колена до и после, доля вылета; высота таза в мире, м.</summary>
    internal (float поднят, float вбок_был, float вбок, float над) Таз_след { get; private set; }

    internal (float было_л, float было_н, float стало_л, float стало_н) Зазор { get; private set; } = (9f, 9f, 9f, 9f);

    /// <summary>Сдвиг правой кисти в мире и его доля (0…1) — ставит `Сосед3D`.</summary>
    public Vector3 Сдвиг { get; set; }
    public float Доля { get; set; }
    /// <summary>Где в мире стоять левой кисти (цевьё ружья), запястье и поворот, —
    /// ставит `Сосед3D`; null — рука, как в клипе. Приходит и уходит плавно.</summary>
    public Transform3D? Левая_кисть { get; set; }
    /// <summary>Стоя прямо: ни приседа, ни поклона (`Достать.Прямо`) — у двери.</summary>
    public bool Прямо { get; set; }
    private float Наклон_до => Прямо ? Достать.ПРЯМО_НАКЛОН : НАКЛОН_ПРЕДЕЛ;
    /// <summary>То же правой (шейка ружья, которое несут двумя); дело рукой
    /// (`Доля`) важнее.</summary>
    public Transform3D? Правая_кисть { get; set; }
    /// <summary>Как повернуть кисть в мире, не двигая руку: вещь в кулаке смотрит, куда её
    /// несут (`КистьСоседа.Несёт`); запястье гнётся не дальше <see cref="Гнётся"/> градусов.</summary>
    public Basis? Правая_ладонь { get; set; }
    public Basis? Левая_ладонь { get; set; }
    public float Гнётся { get; set; } = КистьСоседа.ГНЁТСЯ;
    /// <summary>Пальцы сжаты на вещи: сгиб трёх суставов, градусы; null — как в клипе.</summary>
    public (float а, float б, float в)? Правая_сжата { get; set; }
    public (float а, float б, float в)? Левая_сжата { get; set; }
    /// <summary>Руку с вещью — от бедра на столько, м: вещь лежит в кулаке, а не рядом с ним.</summary>
    public float Наружу { get; set; }
    /// <summary>В какой руке вещь (её и отводят): корзинка — в левой.</summary>
    public bool Вещь_слева { get; set; }
    /// <summary>В правой, в левой висит тяжёлое (пакет, корзинка): рука — вниз вдоль
    /// бока и с шагом почти не ходит (24.12: корзинка моталась, как пустая рука).</summary>
    public bool Висит_справа { get; set; }
    public bool Висит_слева { get; set; }
    /// <summary>Сколько от размаха клипа остаётся у руки с ношей.</summary>
    public const float НОША_МАШЕТ = 0.22f;
    private readonly float[] _висит = new float[2];
    private float _правая_доля;
    private Transform3D _правая_где;
    private float _левая_доля;
    private Transform3D _левая_где;
    private readonly Кулак[] _кулаки = { new(), new() };
    /// <summary>На сколько спина сейчас наклонена к вещи, рад (осмотр, стенд).</summary>
    public float Наклон { get; private set; }
    /// <summary>Выключить — стенд показывает «как было».</summary>
    public bool Мимо_тела { get; set; } = true;

    private sealed class Кости
    {
        public int плечо = -1, локоть = -1, кисть = -1, палец = -1;
        public float поворот;            // локоть сейчас отведён на столько
        public Vector3 наружу;           // кисть вынута из тела на столько
        public Ч.Vector3 отведена;       // вся рука отведена от бока
    }

    /// <summary>Кисть на вещи: поворот и сгиб пальцев приходят и уходят плавно.</summary>
    private sealed class Кулак
    {
        public readonly int[] пальцы = { -1, -1, -1 };
        public Quaternion куда = Quaternion.Identity;
        public float доля, сжата, наружу;
        public (float а, float б, float в) сгиб;
    }

    private readonly Кости[] _руки = { new(), new() };        // правая, левая
    private readonly int[] _тело = { -1, -1, -1, -1 };
    private readonly Кости[] _ноги = { new(), new() };
    private readonly ТелоСейчас _сейчас = new();
    private bool _есть;
    private ulong _был_кадр;

    private static Dictionary<string, ФормаЧасти>? _форма;

    /// <summary>Насколько руки в теле сейчас, м (стенд): до правки и после.</summary>
    public float Было_в_теле { get; private set; }
    public float Стало_в_теле { get; private set; }

    public override void _Ready()
    {
        if (GetSkeleton() is not { } скелет)
            return;
        for (int i = 0; i < 4; i++)
            _тело[i] = скелет.FindBone(К + ТУЛОВИЩЕ[i]);
        foreach (var (р, сторона) in new[] { (_руки[0], "Right"), (_руки[1], "Left") })
        {
            р.плечо = скелет.FindBone(К + сторона + "Arm");
            р.локоть = скелет.FindBone(К + сторона + "ForeArm");
            р.кисть = скелет.FindBone(К + сторона + "Hand");
            р.палец = скелет.FindBone(К + сторона + "HandMiddle1");
            for (int k = 0; k < 3; k++)
                _кулаки[сторона == "Right" ? 0 : 1].пальцы[k] = скелет.FindBone(К + сторона + "HandIndex" + (k + 1));
        }
        foreach (var (н, сторона) in new[] { (_ноги[0], "Right"), (_ноги[1], "Left") })
        {
            н.плечо = скелет.FindBone(К + сторона + "UpLeg");
            н.локоть = скелет.FindBone(К + сторона + "Leg");
            н.кисть = скелет.FindBone(К + сторона + "Foot");
            _носки[сторона == "Right" ? 0 : 1] = скелет.FindBone(К + сторона + "ToeBase");
        }
        _форма ??= Снять_форму(скелет);
        _есть = _форма.Count > 0 && _тело.All(к => к >= 0) && _руки.Concat(_ноги).All(р => р.плечо >= 0 && р.локоть >= 0 && р.кисть >= 0);
    }

    // ------------------------------------------------------------ форма

    private static Dictionary<string, ФормаЧасти> Снять_форму(Skeleton3D скелет)
    {
        var форма = new Dictionary<string, ФормаЧасти>(System.StringComparer.Ordinal);
        float м = скелет.GlobalBasis.Scale.X;
        var точки = ТУЛОВИЩЕ.ToDictionary(т => т, _ => new List<Ч.Vector3>(), System.StringComparer.Ordinal);
        var рукав = new Dictionary<string, List<(float д, float r)>>(System.StringComparer.Ordinal);
        var след = new Dictionary<string, Ч.Vector3>(System.StringComparer.Ordinal);
        foreach (var меш in скелет.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
        {
            if (!меш.Visible || меш.Skin is not { } кожа || меш.Mesh is not ArrayMesh сетка)
                continue;
            var имена = new string[кожа.GetBindCount()];
            for (int b = 0; b < имена.Length; b++)
            {
                string имя = кожа.GetBindName(b);
                if (имя.Length == 0 && кожа.GetBindBone(b) is >= 0 and var кость)
                    имя = скелет.GetBoneName(кость);
                имена[b] = имя;
            }
            // место следующей кости в осях этой — по привязкам одной и той же вещи:
            // у шапки и у куртки начало сетки разное, и смешивать их нельзя
            for (int i = 0; i < ТУЛОВИЩЕ.Length; i++)
            {
                int своя = System.Array.IndexOf(имена, К + ТУЛОВИЩЕ[i]), дальше = System.Array.IndexOf(имена, К + СЛЕДОМ[i]);
                if (своя >= 0 && дальше >= 0)
                    след.TryAdd(ТУЛОВИЩЕ[i], Ч_(кожа.GetBindPose(своя) * кожа.GetBindPose(дальше).AffineInverse().Origin * м));
            }
            for (int s = 0; s < сетка.GetSurfaceCount(); s++)
            {
                var части = сетка.SurfaceGetArrays(s);
                var верш = части[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var кости = части[(int)Mesh.ArrayType.Bones].AsInt32Array();
                var веса = части[(int)Mesh.ArrayType.Weights].AsFloat32Array();
                if (верш.Length == 0 || кости.Length == 0)
                    continue;
                int n = кости.Length / верш.Length;
                for (int v = 0; v < верш.Length; v++)
                {
                    int лучший = 0;
                    for (int k = 1; k < n; k++)
                        if (веса[v * n + k] > веса[v * n + лучший])
                            лучший = k;
                    int bind = кости[v * n + лучший];
                    string имя = имена[bind];
                    if (имя is К + "RightArm" or К + "RightForeArm")
                    {
                        // рукав: насколько он толще кости — доля вдоль кости и радиус
                        int дальше = System.Array.IndexOf(имена, имя == К + "RightArm" ? К + "RightForeArm" : К + "RightHand");
                        if (дальше >= 0)
                        {
                            var конец = кожа.GetBindPose(bind) * кожа.GetBindPose(дальше).AffineInverse().Origin;
                            var т = кожа.GetBindPose(bind) * верш[v];
                            float д = т.Dot(конец) / конец.LengthSquared();
                            if (!рукав.TryGetValue(имя, out var р))
                                рукав[имя] = р = new();
                            р.Add((д, (т - конец * д).Length() * м));
                        }
                    }
                    if (имя.StartsWith(К) && точки.TryGetValue(имя[К.Length..], out var список))
                        список.Add(Ч_(кожа.GetBindPose(bind) * верш[v] * м));
                }
            }
        }
        for (int i = 0; i < ТУЛОВИЩЕ.Length; i++)
        {
            if (!след.TryGetValue(ТУЛОВИЩЕ[i], out var к) || точки[ТУЛОВИЩЕ[i]].Count < 20)
                continue;
            float длина = к.Length();
            // подол куртки и таз — ниже кости бёдер; верх — до шеи
            float от = i == 0 ? -0.16f : -0.01f;
            форма[ТУЛОВИЩЕ[i]] = new ФормаЧасти(ТУЛОВИЩЕ[i], к, точки[ТУЛОВИЩЕ[i]], от, длина + 0.01f);
        }
        Рукав_словами = string.Join("; ", рукав.Select(р => р.Key[К.Length..] + ": " + string.Join(" ", Enumerable.Range(0, 5).Select(i =>
        {
            var тут = р.Value.Where(т => (int)(т.д * 5) == i && т.д >= 0).Select(т => т.r).Order().ToList();
            return тут.Count == 0 ? "—" : $"{тут[тут.Count / 2] * 100:0.0}";
        }))));
        return форма;
    }

    /// <summary>Радиус рукава по пятым долям плеча и предплечья, см — с него
    /// взяты `РукаТела.РУКАВ_*` (стенд печатает).</summary>
    public static string Рукав_словами { get; private set; } = "";

    /// <summary>Радиус одежды по кругу посередине каждой части (стенд, проба).</summary>
    public static string Форма_словами()
        => _форма is null ? "нет" : string.Join("; ", _форма.Values.Select(ф =>
            $"{ф.кость} {ф.от:0.00}…{ф.до:0.00}: " + string.Join(" ", Enumerable.Range(0, 8).Select(у =>
                $"{ф.Радиус((ф.от + ф.до) / 2, у * Mathf.Tau / 8) * 100:0}"))));

    // ------------------------------------------------------------ кадр

    public override void _ProcessModification()
    {
        // вне дерева — фигура прежнего мира (см. `Взгляд3D`)
        if (!_есть || GetSkeleton() is not { } скелет || !скелет.IsInsideTree())
            return;
        long т = Куски.Начать();
        ulong кадр = Time.GetTicksUsec();
        float dt = Mathf.Min((кадр - _был_кадр) / 1e6f, 0.1f);
        bool впервые = _был_кадр == 0;
        _был_кадр = кадр;
        Наклон = 0f;
        bool тянется = Доля > 0.001f && Сдвиг.LengthSquared() > 1e-6f;
        var мир = скелет.GlobalTransform;
        По_ступеням(скелет, мир, dt);
        if (тянется)
        {
            var цель = Место_г(скелет, мир, _руки[0].кисть) + Сдвиг * Доля;
            Присесть(скелет, мир, цель);
            Наклониться(скелет, мир, цель);
            _к = цель;
        }
        Тело_сейчас(скелет, мир);
        т = Куски.Отметить(т, "суставы: тело");
        for (int i = 0; i < 2; i++)
        {
            var р = _руки[i];
            var была = new РукаТела(Место(скелет, мир, р.плечо), Место(скелет, мир, р.локоть), Место(скелет, мир, р.кисть));
            var стала = i == 0 && тянется ? была.Согнуть(Ч_(_к)) : была;
            if (i == 0)
            {
                if (Правая_кисть is { } пц)
                    _правая_где = пц;
                _правая_доля = Mathf.MoveToward(_правая_доля, Правая_кисть is null || тянется ? 0f : 1f, 6f * dt);
                if (_правая_доля > 0f)
                    стала = была.Согнуть(Ч_(Г(стала.кисть).Lerp(_правая_где.Origin, _правая_доля)));
            }
            if (i == 1)
            {
                if (Левая_кисть is { } л)
                    _левая_где = л;
                _левая_доля = Mathf.MoveToward(_левая_доля, Левая_кисть is null ? 0f : 1f, 6f * dt);
                // запястье — там, откуда ладонь ложится на цевьё, а не в него
                if (_левая_доля > 0f)
                    стала = была.Согнуть(Ч_(Г(была.кисть).Lerp(_левая_где.Origin, _левая_доля)));
            }
            bool висит = i == 0 ? Висит_справа && !тянется && Правая_кисть is null : Висит_слева && Левая_кисть is null;
            _висит[i] = Mathf.MoveToward(_висит[i], висит ? 1f : 0f, 5f * dt);
            if (_висит[i] > 0f)
                стала = была.Согнуть(Ч_(Г(стала.кисть).Lerp(Вдоль_бока(была, скелет, мир, i), _висит[i] * (1f - НОША_МАШЕТ))));
            var кулак = _кулаки[i];
            кулак.наружу = Mathf.MoveToward(кулак.наружу, (i == 1) == Вещь_слева && !(i == 0 && тянется) ? Наружу : 0f, 0.4f * dt);
            if (кулак.наружу > 0f)
                стала = была.Согнуть(стала.кисть + Ч_(Наружу_от_бока(стала, скелет, мир, i) * кулак.наружу));
            т = Куски.Отметить(т, "суставы: рука клипа");
            if (i == 0)
                Было_в_теле = стала.Задевает(_сейчас);
            else
                Было_в_теле = Mathf.Max(Было_в_теле, стала.Задевает(_сейчас));
            if (Мимо_тела)
            {
                // плавно: клип сменился — локоть отходит, а не скачет
                // отходит быстро, возвращается не спеша: в теле рука видна, рядом — нет
                var наружу = Г(стала.Кисть_наружу(_сейчас));
                float д = наружу.LengthSquared() > р.наружу.LengthSquared() ? 1f : Скоро(false);
                р.наружу = р.наружу.Lerp(наружу, д);
                if (р.наружу.LengthSquared() > 1e-6f)
                    стала = стала.Согнуть(стала.кисть + Ч_(р.наружу));
                float мимо = стала.Локоть_мимо(_сейчас, р.поворот);
                р.поворот = Mathf.Lerp(р.поворот, мимо, Скоро(Mathf.Abs(мимо) > Mathf.Abs(р.поворот)));
                if (Mathf.Abs(р.поворот) > 0.005f)
                    стала = стала.Повернуть(р.поворот);
                var отвести = стала.Отвести_мимо(_сейчас);
                р.отведена = Ч.Vector3.Lerp(р.отведена, отвести, Скоро(отвести.LengthSquared() > р.отведена.LengthSquared()));
                стала = стала.Отвести(р.отведена);
            }
            float Скоро(bool наружу) => впервые ? 1f : 1f - Mathf.Exp((наружу ? -26f : -8f) * dt);
            float теперь = стала.Задевает(_сейчас);
            Стало_в_теле = i == 0 ? теперь : Mathf.Max(Стало_в_теле, теперь);
            т = Куски.Отметить(т, "суставы: мимо тела");
            if (стала != была)
                Поставить(скелет, мир, р, была, стала);
            т = Куски.Отметить(т, "суставы: поставить");
            Кисть_на_вещи(скелет, мир, i, i == 0 && тянется, dt);
            т = Куски.Отметить(т, "суставы: кисть");
        }
    }

    /// <summary>
    /// Кисть — по вещи (25.12): повернуть так, чтобы вещь в кулаке смотрела, куда её
    /// несут, и сжать пальцы. После руки: предплечье уже там, где будет, и запястье
    /// гнётся от него. Тянется за чем-то (дверь, полка) — кисть клипа, кулак сжат.
    /// </summary>
    private void Кисть_на_вещи(Skeleton3D скелет, Transform3D мир, int i, bool тянется, float dt)
    {
        var (р, к) = (_руки[i], _кулаки[i]);
        var точно = i == 0 ? Правая_кисть : Левая_кисть;
        var надо = тянется ? null : точно?.Basis ?? (i == 0 ? Правая_ладонь : Левая_ладонь);
        if (надо is { } н)
        {
            var q = н.Orthonormalized().GetRotationQuaternion();
            к.куда = к.доля <= 0f ? q : к.куда.Slerp(q, 1f - Mathf.Exp(-16f * dt)).Normalized();
        }
        к.доля = Mathf.MoveToward(к.доля, надо is null ? 0f : 1f, 6f * dt);
        if (к.доля > 0f)
        {
            var клип = (мир.Basis * скелет.GetBoneGlobalPose(р.кисть).Basis).Orthonormalized().GetRotationQuaternion();
            var предплечье = Место_г(скелет, мир, р.кисть) - Место_г(скелет, мир, р.локоть);
            var б = new Basis(к.куда);
            var о = КистьСоседа.Не_дальше(new ОсиКисти(Ч_(б.X), Ч_(б.Y), Ч_(б.Z)), Ч_(предплечье), точно is null ? Гнётся : КистьСоседа.ГНЁТСЯ_ЦЕЛЯСЬ);
            var станет = клип.Slerp(new Basis(Г(о.X), Г(о.Y), Г(о.Z)).Orthonormalized().GetRotationQuaternion(), к.доля).Normalized();
            Повернуть_кость(скелет, мир, р.кисть, (станет * клип.Inverse()).Normalized());
        }
        var сжать = i == 0 ? Правая_сжата : Левая_сжата;
        if (сжать is { } с)
            к.сгиб = с;
        к.сжата = Mathf.MoveToward(к.сжата, сжать is null ? 0f : 1f, 8f * dt);
        if (к.сжата <= 0f)
            return;
        for (int k = 0; k < 3; k++)
        {
            if (к.пальцы[k] < 0)
                continue;
            float у = k == 0 ? к.сгиб.а : k == 1 ? к.сгиб.б : к.сгиб.в;
            var покой = скелет.GetBoneRest(к.пальцы[k]).Basis.Orthonormalized().GetRotationQuaternion();
            var сжат = покой * new Quaternion(Vector3.Right, у * (Mathf.Pi / 180f));
            скелет.SetBonePoseRotation(к.пальцы[k], скелет.GetBonePoseRotation(к.пальцы[k]).Slerp(сжат, к.сжата).Normalized());
        }
    }

    private Vector3 Наружу_от_бока(РукаТела рука, Skeleton3D скелет, Transform3D мир, int i)
        => ((Г(рука.плечо) - Место_г(скелет, мир, _руки[1 - i].плечо)) with { Y = 0 }).Normalized();

    /// <summary>Где кисть у руки, опущенной с ношей: под плечом, чуть наружу.</summary>
    private Vector3 Вдоль_бока(РукаТела рука, Skeleton3D скелет, Transform3D мир, int i)
    {
        Vector3 п = Г(рука.плечо), л = Г(рука.локоть), к = Г(рука.кисть);
        var наружу = Наружу_от_бока(рука, скелет, мир, i);
        float длина = (п.DistanceTo(л) + л.DistanceTo(к)) * 0.97f;
        return п + (Vector3.Down + наружу * 0.16f).Normalized() * длина;
    }

    private void Тело_сейчас(Skeleton3D скелет, Transform3D мир)
    {
        _сейчас.Сначала();
        for (int i = 0; i < 4; i++)
        {
            if (!_форма!.TryGetValue(ТУЛОВИЩЕ[i], out var часть))
                continue;
            var т = мир * скелет.GetBoneGlobalPose(_тело[i]);
            var к = т.Basis.Orthonormalized().GetRotationQuaternion();
            _сейчас.Часть(часть, Ч_(т.Origin), new Ч.Quaternion(к.X, к.Y, к.Z, к.W));
        }
    }

    private Vector3 _к;              // куда ведут запястье в этом кадре

    /// <summary>Каждая стопа — на своей ступени (`Дом.Экран.ПоСтупеням`): клип шагает по ровному полу.</summary>
    private void По_ступеням(Skeleton3D скелет, Transform3D мир, float dt)
    {
        if (Линия is null && _стопа[0] == 0f && _стопа[1] == 0f && _таз == 0f && _колени == 0f)
        {
            if (Сосед3D.След is not null)
            {
                var ровно = Зазоры(скелет, мир);
                Зазор = (ровно.л, ровно.н, ровно.л, ровно.н);
            }
            return;
        }
        var был = Сосед3D.След is null ? default : Зазоры(скелет, мир);
        for (int i = 0; i < 2; i++)
        {
            var н = _ноги[i];
            var стопа = Место_г(скелет, мир, н.кисть);
            var носок = _носки[i] < 0 ? стопа + (мир.Basis * Vector3.Back).Normalized() * 0.15f : Место_г(скелет, мир, _носки[i]);
            // скорость стопы — с памятью: тело ходит по кадрам физики, а кости — по кадрам экрана
            float едет = dt > 1e-4f && _стопа_z[i] is float была_z ? (стопа.Z - была_z) / dt : 0f;
            _стопа_z[i] = Линия is null ? null : стопа.Z;
            _стопа_едет[i] = Mathf.Lerp(_стопа_едет[i], Mathf.Clamp(едет, -4f, 4f), 1f - Mathf.Exp(-22f * dt));
            float надо = Линия is float линия
                ? ПоСтупеням.Надо(Мир.Марш_стопы(стопа, линия) ?? Мир.Марш_стопы(носок, линия), линия,
                                  new ПоСтупеням.Стопа(стопа.Y, стопа.Z, носок.Y, носок.Z, _стопа_едет[i])) : 0f;
            _стопа[i] = ПоСтупеням.Идти(_стопа[i], надо, dt);
            _нога[i] = (new РукаТела(Место(скелет, мир, н.плечо), Место(скелет, мир, н.локоть), Ч_(стопа)), _стопа[i], _стопа_едет[i]);
        }
        // таз — за ногой, на которой стоят; колени — вперёд; стопы — на свои ступени
        _таз = ПоСтупеням.Таз_идти(_таз, Линия is null ? 0f : ПоСтупеням.Таз(_нога, Над_полом), dt);
        _колени = Mathf.MoveToward(_колени, Линия is null ? 0f : 1f, 4f * dt);
        if (_таз > 0.002f)
        {
            int таз = _тело[0], отец = скелет.GetBoneParent(таз);
            var о = мир.Basis * (отец < 0 ? Basis.Identity : скелет.GetBoneGlobalPose(отец).Basis);
            скелет.SetBonePosePosition(таз, скелет.GetBonePosePosition(таз) + о.Inverse() * (Vector3.Up * _таз));
        }
        var вперёд = Ч_((мир.Basis * Vector3.Back with { Y = 0 }).Normalized());
        var выше = new Ч.Vector3(0f, _таз > 0.002f ? _таз : 0f, 0f);
        (float был, float стал) развал = default;
        for (int i = 0; i < 2; i++)
        {
            var (нога, стопа, _) = _нога[i];
            var была = new РукаТела(нога.плечо + выше, нога.локоть + выше, нога.кисть + выше);
            var стала = ПоСтупеням.Колено(Mathf.Abs(стопа - выше.Y) < 0.004f ? была : была.Согнуть(нога.кисть + new Ч.Vector3(0f, стопа, 0f)),
                                          вперёд, _колени);
            if (стала != была)
                Поставить(скелет, мир, _ноги[i], была, стала);
            if (Сосед3D.След is not null)
                развал = (Mathf.Max(развал.был, ПоСтупеням.Развал(нога, вперёд)), Mathf.Max(развал.стал, ПоСтупеням.Развал(стала, вперёд)));
        }
        if (Сосед3D.След is not null)
        {
            var стал = Зазоры(скелет, мир);
            Зазор = (был.л, был.н, стал.л, стал.н);
            Таз_след = (_таз, развал.был, развал.стал, Место_г(скелет, мир, _тело[0]).Y);
        }
    }

    private (float л, float н) Зазоры(Skeleton3D скелет, Transform3D мир)
    {
        float Над(int кость)
        {
            var т = Место_г(скелет, мир, кость);
            return т.Y - (Линия is float линия && Мир.Марш_стопы(т, линия) is { } м ? ПоСтупеням.Верх(м, т.Z) : Линия ?? мир.Origin.Y);
        }
        return (Mathf.Min(Над(_ноги[0].кисть), Над(_ноги[1].кисть)),
                _носки[0] < 0 || _носки[1] < 0 ? 9f : Mathf.Min(Над(_носки[0]), Над(_носки[1])));
    }

    /// <summary>Вещь низко — присесть: таз ниже, стопы на месте, колени вперёд.
    /// Одним наклоном до нижней полки не достать, а складываться пополам
    /// при живых коленях никто не станет.</summary>
    private void Присесть(Skeleton3D скелет, Transform3D мир, Vector3 цель)
    {
        float выше_пола = Место_г(скелет, мир, _руки[0].кисть).Y + Сдвиг.Y - мир.Origin.Y;
        float ниже = Прямо ? 0f : Mathf.Clamp((ПРИСЕСТЬ_НИЖЕ - выше_пола) * 1.1f, 0f, ПРИСЕСТЬ_ДО) * Доля;
        // и наклоном не достать — подать таз вперёд, перенести вес: стопы на месте
        float вперёд = Mathf.Clamp(Недостаёт(скелет, мир, цель) + 0.02f, 0f, Прямо ? Достать.ПРЯМО_ПОДАТЬСЯ : ПОДАТЬСЯ_ДО) * Доля;
        if (ниже < 0.005f && вперёд < 0.005f)
            return;
        var ноги = new РукаТела[2];
        for (int i = 0; i < 2; i++)
            ноги[i] = new РукаТела(Место(скелет, мир, _ноги[i].плечо), Место(скелет, мир, _ноги[i].локоть), Место(скелет, мир, _ноги[i].кисть));
        // таз — и чуть назад: иначе присевший валился бы вперёд
        var назад = (мир.Basis * Vector3.Forward with { Y = 0 }).Normalized();
        var к_цели = ((цель - Место_г(скелет, мир, _тело[0])) with { Y = 0 }).Normalized();
        var сдвиг = Vector3.Down * (ниже + вперёд * 0.15f) + назад * (ниже * 0.35f) + к_цели * вперёд;
        int таз = _тело[0], отец = скелет.GetBoneParent(таз);
        var о = мир.Basis * (отец < 0 ? Basis.Identity : скелет.GetBoneGlobalPose(отец).Basis);
        скелет.SetBonePosePosition(таз, скелет.GetBonePosePosition(таз) + о.Inverse() * сдвиг);
        for (int i = 0; i < 2; i++)
        {
            var съехала = new РукаТела(ноги[i].плечо + Ч_(сдвиг), ноги[i].локоть + Ч_(сдвиг), ноги[i].кисть + Ч_(сдвиг));
            Поставить(скелет, мир, _ноги[i], съехала, съехала.Согнуть(ноги[i].кисть));
        }
    }

    /// <summary>Сколько не хватает руке при самом выгодном наклоне, м (меньше нуля — достаёт).</summary>
    private float Недостаёт(Skeleton3D скелет, Transform3D мир, Vector3 цель)
    {
        var р = _руки[0];
        Vector3 п = Место_г(скелет, мир, р.плечо), л = Место_г(скелет, мир, р.локоть), к = Место_г(скелет, мир, р.кисть);
        float длина = (п.DistanceTo(л) + л.DistanceTo(к)) * 0.97f, меньше = п.DistanceTo(цель) - длина;
        var низ = Место_г(скелет, мир, _тело[1]);
        var куда = (цель - низ) with { Y = 0 };
        if (меньше <= 0 || куда.LengthSquared() < 1e-4f)
            return меньше;
        var ось = Vector3.Up.Cross(куда.Normalized()).Normalized();
        for (float у = 0.05f; у <= Наклон_до; у += 0.05f)
            меньше = Mathf.Min(меньше, (низ + (п - низ).Rotated(ось, у)).DistanceTo(цель) - длина);
        return меньше;
    }

    /// <summary>Рука коротка — нагнуться: спина вперёд к цели, ровно на сколько
    /// не хватает (ищется делением пополам), не круче предела.</summary>
    private void Наклониться(Skeleton3D скелет, Transform3D мир, Vector3 цель)
    {
        var р = _руки[0];
        Vector3 п = Место_г(скелет, мир, р.плечо), л = Место_г(скелет, мир, р.локоть), к = Место_г(скелет, мир, р.кисть);
        float длина = (п.DistanceTo(л) + л.DistanceTo(к)) * 0.97f;
        if (п.DistanceTo(цель) <= длина)
            return;
        var низ = Место_г(скелет, мир, _тело[1]);
        var куда = (цель - низ) with { Y = 0 };
        if (куда.LengthSquared() < 1e-4f)
            return;
        var ось = Vector3.Up.Cross(куда.Normalized()).Normalized();       // наклон вперёд
        float Не_хватает(float у) => (низ + (п - низ).Rotated(ось, у)).DistanceTo(цель) - длина;
        float от = 0, до = Наклон_до;
        if (Не_хватает(до) > 0)
        {
            // и на пределе не достаёт — наклон, при котором ближе всего
            float лучше = 0, меньше = Не_хватает(0);
            for (float у = 0.05f; у <= Наклон_до; у += 0.05f)
                if (Не_хватает(у) < меньше)
                    (лучше, меньше) = (у, Не_хватает(у));
            до = лучше;
        }
        else
            for (int k = 0; k < 8; k++)
            {
                float с = (от + до) / 2;
                if (Не_хватает(с) > 0) от = с; else до = с;
            }
        Наклон = до;
        var q = new Quaternion(ось, до / 3f);
        for (int i = 1; i < 4; i++)
            Повернуть_кость(скелет, мир, _тело[i], q);
    }

    /// <summary>Повернуть кость поворотом мира; что ниже по цепи — едет с ней.</summary>
    private static void Повернуть_кость(Skeleton3D скелет, Transform3D мир, int кость, Quaternion в_мире)
    {
        var с = мир.Basis.Orthonormalized().GetRotationQuaternion();
        var в_скелете = с.Inverse() * в_мире * с;
        int отец = скелет.GetBoneParent(кость);
        var о = отец < 0 ? Quaternion.Identity : скелет.GetBoneGlobalPose(отец).Basis.Orthonormalized().GetRotationQuaternion();
        скелет.SetBonePoseRotation(кость, (о.Inverse() * в_скелете * о * скелет.GetBonePoseRotation(кость)).Normalized());
    }

    private static void Поставить(Skeleton3D скелет, Transform3D мир, Кости р, РукаТела была, РукаТела стала)
    {
        // ладонь смотрит, куда смотрела в клипе: её поворот возвращается после руки
        var ладонь = скелет.GetBoneGlobalPose(р.кисть).Basis.Orthonormalized().GetRotationQuaternion();
        var плечо = Дуга(Г(была.локоть - была.плечо), Г(стала.локоть - стала.плечо));
        Повернуть_кость(скелет, мир, р.плечо, плечо);
        Повернуть_кость(скелет, мир, р.локоть, Дуга(плечо * Г(была.кисть - была.локоть), Г(стала.кисть - стала.локоть)));
        var предплечье = скелет.GetBoneGlobalPose(р.локоть).Basis.Orthonormalized().GetRotationQuaternion();
        скелет.SetBonePoseRotation(р.кисть, (предплечье.Inverse() * ладонь).Normalized());
    }

    private static Quaternion Дуга(Vector3 из, Vector3 в)
    {
        if (из.LengthSquared() < 1e-9f || в.LengthSquared() < 1e-9f)
            return Quaternion.Identity;
        из = из.Normalized();
        в = в.Normalized();
        var ось = из.Cross(в);
        float s = ось.Length();
        return s < 1e-6f ? Quaternion.Identity : new Quaternion(ось / s, Mathf.Atan2(s, из.Dot(в)));
    }

    private static Vector3 Место_г(Skeleton3D скелет, Transform3D мир, int кость) => мир * скелет.GetBoneGlobalPose(кость).Origin;
    private static Ч.Vector3 Место(Skeleton3D скелет, Transform3D мир, int кость) => Ч_(Место_г(скелет, мир, кость));
    private static Ч.Vector3 Ч_(Vector3 в) => new(в.X, в.Y, в.Z);
    private static Vector3 Г(Ч.Vector3 в) => new(в.X, в.Y, в.Z);
}
