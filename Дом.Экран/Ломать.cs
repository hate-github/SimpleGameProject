// Ломать мебель (24.12.2026, пересмотр мини-игр, 3.7; автор: «пила для мебели
// не подходит… мебель разбивают: руками — дольше всего, молотком — быстрее, топором —
// быстрее всего. Бьём по конструкции — она расшатывается и разваливается. Вид зависит
// от вещи»). Прежде и стол, и парты играла `Пила`.
//
// Вещь собрана из досок (`Ломаемое.Детали`) и стоит на полу. Бьют с размаху (автор
// 24.12, из игры: «не просто лкм, а именно зажимаешь лкм вдалеке и дальше ведёшь мышку
// к объекту, от скорости зависит, сколько урона нанесёшь; если слишком быстро вести, то
// отскочит, медленно — урона не будет»). Удар — там, где инструмент вошёл в вещь: она
// качается, перекашивается сильнее с каждым ударом, доски отходят, отлетают в кучу,
// и наконец всё рушится. По стыку — доска выходит целой; посередине —
// трескается и ложится двумя обломками: по куче и видно, как ломали. Выбил две
// опоры — рухнет раньше. Срока нет: никто не гонит.

using System.Numerics;
using Дом.Ядро;

namespace Дом.Экран;

/// <summary>Чем покрыта доска — какая модель (`модели/сценки/Break*.glb`).</summary>
public enum Дерево { ШПОН, КРАСКА, ДОСКА, ГАРЬ, ОБИВКА }

/// <summary>Доска вещи: середина и размер (м; x — вправо, y — от пола вверх, z — к нам),
/// чем покрыта, держит ли на себе вещь, повёрнута ли сверх осей вещи.</summary>
public readonly record struct Деталь(Vector3 где, Vector3 размер, Дерево дерево, bool опора = false, Quaternion? крен = null);

public sealed class Ломать : Сценка
{
    /// <summary>Место доски в осях доски сценки: середина и поворот (X — вдоль волокна, Y — толщина).</summary>
    public readonly record struct Поза(Vector3 центр, Quaternion поворот);

    /// <summary>Что рисовать: доска целиком или обломок (рваный край — +X), длина × толщина × ширина.</summary>
    public readonly record struct Кусок(Дерево дерево, bool обломок, Поза поза, Vector3 размер, bool в_куче);

    /// <summary>Где это: дома, в брошенной школе или на пепелище — такие и стена с полом.</summary>
    public enum Где { ДОМА, ШКОЛА, ПЕПЕЛИЩЕ }
    public Где где => что switch
    {
        "доски" or "балки" => Где.ПЕПЕЛИЩЕ,
        "парта" or "верстак" or "лавка" or "стеллаж" or "шведская стенка" => Где.ШКОЛА,
        _ => Где.ДОМА,
    };

    public readonly string что;
    public readonly ЧемЛомать чем;
    public readonly IReadOnlyList<Деталь> детали;
    /// <summary>Во сколько раз вещь в сценке меньше настоящей.</summary>
    public readonly float мера;

    // оси доски сценки — как у `ВещиНаДоске.П`: x — вправо, y — вверх, z — к зрителю
    /// <summary>Откуда смотрит камера стены (`Стол3D.КАМЕРА_СТЕНЫ`) — луч щелчка идёт из неё.</summary>
    public static readonly Vector3 ГЛАЗ = new(0, 0.25f, 2.05f);
    /// <summary>Пол и стена за вещью.</summary>
    public const float ПОЛ = -0.44f, СТЕНА = -0.55f;
    public static readonly Vector3 СТОИТ = new(-0.06f, ПОЛ, -0.06f);
    /// <summary>Вещь стоит вполоборота: видно и лицо, и бок.</summary>
    public const float РЫСК = 0.46f;

    /// <summary>За сколько снова замахнётся в полную силу (с).</summary>
    public const double УДАР_РУКОЙ = 0.62, УДАР_МОЛОТКОМ = 0.46, УДАР_ТОПОРОМ = 0.46;
    /// <summary>Как быстро рука входит в вещь (поле в секунду): медленнее — только толкнёт, с
    /// такой — удар в полную силу, быстрее — отскочит (со Смекалкой позже).</summary>
    public const double МЕДЛЕННО = 0.6, ПОЛНЫЙ = 2.4, РВАНУЛ = 4.5;
    /// <summary>Самый слабый и самый сильный удар против полного.</summary>
    public const double СЛАБЫЙ = 0.5, СИЛЬНЫЙ = 1.25;
    /// <summary>Слабее этого доска посередине ещё не трескается.</summary>
    public const double ТРЕСНЕТ = 0.7;
    /// <summary>Зажал прямо на вещи — столько надо провести, чтобы вышел замах (поле).</summary>
    public const float РАЗБЕГ = 0.16f;
    /// <summary>Ударил — отвести назад на столько, чтобы замахнуться снова, не выходя из вещи.</summary>
    public const float ОТВЁЛ = 0.08f;
    /// <summary>На сколько инструмент заходит в вещь глубже края.</summary>
    public const float ГЛУБЖЕ = 0.05f;
    /// <summary>Сила удара: руки — единица.</summary>
    public const double СИЛА_МОЛОТКА = 1.7, СИЛА_ТОПОРА = 2.7;
    /// <summary>Доля крепости вещи, которую держит доска и которую — опора.</summary>
    public const double ДОСКА_ДЕРЖИТ = 0.13, ОПОРА_ДЕРЖИТ = 0.2;
    /// <summary>Сколько опор выбить, чтобы рухнуло само; сколько досок оставить.</summary>
    public const int БЕЗ_ОПОР = 2, ПОСЛЕДНИЕ = 2;
    /// <summary>Ближе этого к соседней доске — стык (в мерах вещи, метры).</summary>
    public const float СТЫК = 0.055f;
    /// <summary>Чего стоит треснувшая доска против целой.</summary>
    public const double ЦЕНА_ОБЛОМКА = 0.35;
    public const double ЛЕТИТ = 0.5, ПОСЛЕ_ОБВАЛА = 1.3;

    /// <summary>Сколько ещё держит доска: 1 — как была, 0 — отлетела.</summary>
    public readonly double[] держит;
    public readonly bool[] треснула;
    /// <summary>Крепость вещи — сколько ударов руками.</summary>
    public readonly double крепость;
    /// <summary>Сколько уже набито.</summary>
    public double набито { get; private set; }
    public bool рухнуло { get; private set; }
    public int ударов { get; private set; }

    /// <summary>Только что ударил: ещё не замахнётся как следует.</summary>
    public bool занят => _с_удара < удар_секунд;
    /// <summary>Кнопка зажата, инструмент занесён.</summary>
    public bool занёс { get; private set; }
    /// <summary>По которой доске пришёлся последний удар; −1 — ещё не бил.</summary>
    public int бьёт { get; private set; } = -1;
    /// <summary>Где инструмент: под мышью, а ударил — там, куда попал.</summary>
    public Vector3 цель { get; private set; } = new(0.1f, 0, 0.3f);
    /// <summary>1 — занесено, 0 — достало вещь.</summary>
    public double взмах { get; private set; } = ДЕРЖИТ_НАГОТОВЕ;
    /// <summary>Куда бьёт (единица, поле): с этой стороны от вещи и рука, и рукоять.</summary>
    public Vector2 куда { get; private set; } = new(-1, 0);
    private const double ДЕРЖИТ_НАГОТОВЕ = 0.75;
    /// <summary>Быстрее этого инструмент отскочит (поле в секунду).</summary>
    public double предел => РВАНУЛ * Math.Sqrt(лёгкость);

    /// <summary>Сколько даёт удар, вошедший в вещь с такой скоростью: 0 — толкнул, 1 — полный.</summary>
    public static double Крепко(double скорость)
        => скорость < МЕДЛЕННО ? 0 : Math.Min(СИЛЬНЫЙ, СЛАБЫЙ + (1 - СЛАБЫЙ) * (скорость - МЕДЛЕННО) / (ПОЛНЫЙ - МЕДЛЕННО));

    /// <summary>Перекос вещи: на сколько верх уходит вбок и к нам на единицу высоты.</summary>
    public Vector2 перекос => _осел + _качка;

    private readonly double[] _крепка;
    private readonly Quaternion[] _лежит;
    private readonly Vector3[] _вразброд;
    private readonly bool[,] _рядом;
    private readonly double[] _отлетела, _ждёт;
    private readonly Поза[] _с_места;
    private readonly (Поза поза, bool есть)[,] _в_куче;
    private readonly List<(Vector3 где, float r)> _куча = new();
    private readonly List<(int доска, Vector3 место)> _зарубки = new();
    private Vector2 _осел, _качка, _ход;
    private double _после, _стукнуло = -1;
    private readonly Рука _рука = new(0.03);
    private Vector2 _мышь, _откуда, _бил;          // где рука, откуда замах, куда шёл последний удар
    private bool _есть_мышь, _готов, _снаружи;     // замах есть; рука вне вещи — войдёт и ударит
    private float _глубина, _z = 0.3f;
    private readonly float _перед;                 // ближний к нам край вещи: пока не бьёт, рука перед ней, а не внутри
    private readonly Vector2 _центр;
    private double _с_удара = 9, _стоит, _отлёт;   // секунд после удара; ещё стоит, где ударил; ещё отлетает
    private Vector3 _попал, _отстал;

    public Ломать(string слово, string что, ЧемЛомать чем, int зерно, double лёгкость)
        : base(слово, БЕЗ_СРОКА, зерно, лёгкость)
    {
        (this.что, this.чем) = (что, чем);
        (детали, мера, крепость) = Ломаемое.Вещь(что);
        int n = детали.Count;
        держит = Enumerable.Repeat(1.0, n).ToArray();
        треснула = new bool[n];
        _крепка = детали.Select(д => крепость * (д.опора ? ОПОРА_ДЕРЖИТ : ДОСКА_ДЕРЖИТ)).ToArray();
        _лежит = детали.Select(Волокном).ToArray();
        _вразброд = детали.Select(_ => new Vector3((float)ген.Д(-1, 1), (float)ген.Д(-1, 1), (float)ген.Д(-1, 1))).ToArray();
        _отлетела = Enumerable.Repeat(-1.0, n).ToArray();
        _ждёт = new double[n];
        _с_места = new Поза[n];
        _в_куче = new (Поза, bool)[n, 2];
        середина = Поставить();
        var углы = Enumerable.Range(0, n * 8).Select(k => На_месте(k / 8) is var п
            ? п.центр + Vector3.Transform(Размер(k / 8) / 2 * new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1), п.поворот) : default).ToList();
        _z = _перед = углы.Max(у => у.Z);
        var (сx, сy) = На_поле((углы.Aggregate(Vector3.Min) + углы.Aggregate(Vector3.Max)) / 2);
        _центр = new Vector2(сx, сy);
        _рядом = new bool[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                _рядом[i, j] = i != j && До_ящика(детали[j], Ближняя(детали[i], детали[j].где)) < 0.05f;
    }

    public override string Подсказка => "зажми в стороне от вещи и веди к ней — ударишь с размаху";

    public double сила => чем switch { ЧемЛомать.ТОПОР => СИЛА_ТОПОРА, ЧемЛомать.МОЛОТОК => СИЛА_МОЛОТКА, _ => 1.0 };
    public double удар_секунд => чем switch { ЧемЛомать.ТОПОР => УДАР_ТОПОРОМ, ЧемЛомать.МОЛОТОК => УДАР_МОЛОТКОМ, _ => УДАР_РУКОЙ };
    /// <summary>Сколько ударов вещь выдержит этим инструментом, если не выбивать опоры.</summary>
    public int Всего_ударов => (int)Math.Ceiling(крепость / сила - 1e-9);

    /// <summary>Насколько расшатана: 0 — стоит, 1 — рушится.</summary>
    public double шатается => Math.Clamp(набито / крепость, 0.0, 1.0);
    public override double сделано => рухнуло ? 1.0 : 0.98 * шатается;

    public bool Отлетела(int i) => _отлетела[i] >= 0;

    public override double качество
    {
        get
        {
            double всего = 0, цело = 0;
            for (int i = 0; i < детали.Count; i++)
            {
                var р = детали[i].размер;
                double о = р.X * р.Y * р.Z;
                всего += о;
                цело += о * (треснула[i] ? ЦЕНА_ОБЛОМКА : 1.0);
            }
            return Доля(сделано * цело / всего);
        }
    }

    // ---- где что стоит ----

    /// <summary>Поворот плахи в осях вещи: X — по длинной стороне, Y — по тонкой.</summary>
    private static Quaternion Волокном(Деталь д)
    {
        var (a, b, _) = Стороны(д.размер);
        Vector3 вдоль = Ось(a), тонко = Ось(b), вширь = Vector3.Cross(вдоль, тонко);
        var м = new Matrix4x4(вдоль.X, вдоль.Y, вдоль.Z, 0, тонко.X, тонко.Y, тонко.Z, 0,
                              вширь.X, вширь.Y, вширь.Z, 0, 0, 0, 0, 1);
        var q = Quaternion.CreateFromRotationMatrix(м);
        return Quaternion.Normalize(д.крен is { } к ? к * q : q);
    }

    private static Vector3 Ось(int i) => i == 0 ? Vector3.UnitX : i == 1 ? Vector3.UnitY : Vector3.UnitZ;

    /// <summary>Номера осей: самая длинная, самая тонкая, оставшаяся.</summary>
    private static (int длина, int толщина, int ширина) Стороны(Vector3 р)
    {
        float[] с = { р.X, р.Y, р.Z };
        int a = Array.IndexOf(с, с.Max()), b = -1;
        for (int i = 0; i < 3; i++)
            if (i != a && (b < 0 || с[i] < с[b]))
                b = i;
        return (a, b, 3 - a - b);
    }

    /// <summary>Длина × толщина × ширина доски в сценке.</summary>
    public Vector3 Размер(int i)
    {
        var р = детали[i].размер;
        var (a, b, c) = Стороны(р);
        return new Vector3(р[a], р[b], р[c]) * мера;
    }

    /// <summary>Середина вещи на полу: глубокую — от стены к нам, провалившуюся — вверх до пола.</summary>
    public readonly Vector3 середина;

    private Vector3 Поставить()
    {
        float низ = 0, сзади = 0;
        var рыск = Quaternion.CreateFromAxisAngle(Vector3.UnitY, РЫСК);
        for (int i = 0; i < детали.Count; i++)
        {
            var р = Размер(i) / 2;
            var q = рыск * _лежит[i];
            var м = Vector3.Transform(детали[i].где * мера, рыск);
            for (int k = 0; k < 8; k++)
            {
                var у = м + Vector3.Transform(new Vector3((k & 1) == 0 ? р.X : -р.X, (k & 2) == 0 ? р.Y : -р.Y, (k & 4) == 0 ? р.Z : -р.Z), q);
                (низ, сзади) = (Math.Min(низ, у.Y), Math.Min(сзади, у.Z));
            }
        }
        return new Vector3(СТОИТ.X, СТОИТ.Y - низ, Math.Max(СТОИТ.Z, СТЕНА + 0.02f - сзади));
    }

    /// <summary>Доска на своём месте в расшатанной вещи.</summary>
    public Поза На_месте(int i)
    {
        var д = детали[i];
        float ш = (float)шатается, отошла = (float)(1.0 - держит[i]);
        var наружу = д.где with { Y = 0 };
        наружу = наружу.LengthSquared() > 1e-6f ? Vector3.Normalize(наружу) : Vector3.UnitZ;
        var м = (д.где + наружу * (0.022f * ш + 0.045f * отошла)) * мера;
        var рыск = Quaternion.CreateFromAxisAngle(Vector3.UnitY, РЫСК);
        м = Vector3.Transform(м, рыск);
        var п = перекос;
        var сдвиг = new Vector3(п.X * м.Y, -0.5f * п.LengthSquared() * м.Y, п.Y * м.Y);
        // стоячие доски кренятся вслед за верхом, лежачие — лишь чуть
        bool стоит = Стороны(д.размер).длина == 1;
        var крен = К_верху(new Vector3(п.X, 1, п.Y) * 1f, стоит ? 1f : 0.2f);
        var врозь = _вразброд[i] * (0.035f * ш + 0.13f * отошла);
        var q = Quaternion.Normalize(крен * рыск * Quaternion.CreateFromYawPitchRoll(врозь.Y, врозь.X, врозь.Z) * _лежит[i]);
        return new Поза(середина + м + сдвиг, q);
    }

    /// <summary>Поворот, что кладёт «вверх» на <paramref name="куда"/>, — на долю пути.</summary>
    private static Quaternion К_верху(Vector3 куда, float доля)
    {
        куда = Vector3.Normalize(куда);
        var ось = Vector3.Cross(Vector3.UnitY, куда);
        float s = ось.Length();
        return s < 1e-5f ? Quaternion.Identity
            : Quaternion.CreateFromAxisAngle(ось / s, доля * MathF.Atan2(s, куда.Y));
    }

    /// <summary>Доски и обломки этого кадра.</summary>
    public IEnumerable<Кусок> Куски()
    {
        for (int i = 0; i < детали.Count; i++)
        {
            var р = Размер(i);
            bool летит = Отлетела(i);
            if (!треснула[i])
            {
                yield return new Кусок(детали[i].дерево, false, летит ? В_полёте(i, 0) : На_месте(i), р, летит);
                continue;
            }
            for (int к = 0; к < 2; к++)
                yield return new Кусок(детали[i].дерево, true, летит ? В_полёте(i, к) : Половина(На_месте(i), р, к, 0.07f),
                                       р with { X = р.X * ОБЛОМОК }, летит);
        }
    }
    /// <summary>Обломок длиннее половины: края заходят друг за друга.</summary>
    public const float ОБЛОМОК = 0.56f;

    /// <summary>Половина треснувшей доски: рваным краем к середине, надломлена на <paramref name="угол"/>.</summary>
    private static Поза Половина(Поза п, Vector3 р, int к, float угол)
    {
        float знак = к == 0 ? 1f : -1f;
        var q = п.поворот * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, знак * угол);
        if (к == 1)
            q *= Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI);
        return new Поза(п.центр - Vector3.Transform(new Vector3(знак * р.X * (0.5f - ОБЛОМОК / 2), 0, 0), п.поворот), Quaternion.Normalize(q));
    }

    /// <summary>Летит на своё место в куче, стукнулась — лежит.</summary>
    private Поза В_полёте(int i, int к)
    {
        float t = (float)Math.Clamp(_отлетела[i] / ЛЕТИТ, 0.0, 1.0);
        var с = треснула[i] ? Половина(_с_места[i], Размер(i), к, 0.07f) : _с_места[i];
        var в = _в_куче[i, к].поза;
        var м = Vector3.Lerp(с.центр, в.центр, 1f - (1f - t) * (1f - t));
        м.Y = с.центр.Y + (в.центр.Y - с.центр.Y) * t * t + 0.10f * t * (1f - t);
        return new Поза(м, Quaternion.Slerp(с.поворот, в.поворот, t));
    }

    /// <summary>Скол: длина вдоль волокна и ширина (в осях доски сценки).</summary>
    public const float СКОЛ_ДЛИНА = 0.17f, СКОЛ_ШИРИНА = 0.05f;

    /// <summary>
    /// Сколы там, куда попал инструмент (автор 27.12: «появляется овал, а должен скол»): щепа вырвана вдоль волокна.
    /// X — длина, Y — ширина, Z — от грани, в которую пришлось; за край доски скол не выходит. Пока доска держится.
    /// </summary>
    public IEnumerable<(ВещиНаДоске.Место где, float зерно)> Сколы()
    {
        for (int k = 0; k < _зарубки.Count; k++)
        {
            var (i, место) = _зарубки[k];
            if (Отлетела(i))
                continue;
            var (п, пол) = (На_месте(i), Размер(i) / 2);
            int грань = 0;
            for (int о = 1; о < 3; о++)
                if (пол[о] - MathF.Abs(место[о]) < пол[грань] - MathF.Abs(место[грань]))
                    грань = о;
            int вдоль = грань == 0 ? (пол.Y > пол.Z ? 1 : 2) : 0, поперёк = 3 - грань - вдоль;
            float зерно_ = 0.37f * k + 0.11f * i, разный = 0.8f + 0.45f * (зерно_ * 7.3f % 1f), знак = место[грань] < 0 ? -1f : 1f;
            float длина = Math.Min(СКОЛ_ДЛИНА * разный, 1.7f * пол[вдоль]), ширина = Math.Min(СКОЛ_ШИРИНА * (1.75f - 0.6f * разный), 1.7f * пол[поперёк]);
            Vector3 Ось(int о) => о == 0 ? Vector3.UnitX : о == 1 ? Vector3.UnitY : Vector3.UnitZ;
            Vector3 z = Ось(грань) * знак, x = Ось(вдоль), y = Vector3.Cross(z, x);
            место[вдоль] = Math.Clamp(место[вдоль], длина / 2 - пол[вдоль], пол[вдоль] - длина / 2);
            место[поперёк] = Math.Clamp(место[поперёк], ширина / 2 - пол[поперёк], пол[поперёк] - ширина / 2);
            место[грань] = знак * (пол[грань] + 0.0008f + 0.00008f * k);
            Vector3 В(Vector3 v) => Vector3.Transform(v, п.поворот);
            yield return (new ВещиНаДоске.Место(В(x) * длина, В(y) * ширина, В(z), п.центр + В(место)), зерно_);
        }
    }

    // ---- куда попал ----

    /// <summary>Точка сценки — на поле, куда её видит камера.</summary>
    public static (float x, float y) На_поле(Vector3 т)
    {
        float k = ГЛАЗ.Z / (ГЛАЗ.Z - т.Z);
        var п = ГЛАЗ + (т - ГЛАЗ) * k;
        return (п.X + ШИРИНА / 2, 0.5f - п.Y);
    }

    /// <summary>Доска под точкой поля и место на ней; −1 — мимо вещи.</summary>
    public (int доска, Vector3 где) Под(float x, float y)
    {
        var луч = Vector3.Normalize(new Vector3(x - ШИРИНА / 2, 0.5f - y, 0) - ГЛАЗ);
        int лучшая = -1;
        float ближе = float.MaxValue;
        for (int i = 0; i < детали.Count; i++)
            if (!Отлетела(i) && Луч(На_месте(i), Размер(i) / 2, луч) is float t && t < ближе)
                (ближе, лучшая) = (t, i);
        return (лучшая, лучшая >= 0 ? ГЛАЗ + луч * ближе : Vector3.Zero);
    }

    private bool На_вещи(Vector2 т) => Под(т.X, т.Y).доска >= 0;

    /// <summary>Где луч из глаза входит в доску.</summary>
    private static float? Луч(Поза п, Vector3 пол, Vector3 луч)
    {
        var назад = Quaternion.Conjugate(п.поворот);
        Vector3 о = Vector3.Transform(ГЛАЗ - п.центр, назад), н = Vector3.Transform(луч, назад);
        float от = 0, до = float.MaxValue;
        for (int i = 0; i < 3; i++)
        {
            if (MathF.Abs(н[i]) < 1e-7f)
            {
                if (MathF.Abs(о[i]) > пол[i])
                    return null;
                continue;
            }
            float a = (-пол[i] - о[i]) / н[i], b = (пол[i] - о[i]) / н[i];
            (от, до) = (Math.Max(от, Math.Min(a, b)), Math.Min(до, Math.Max(a, b)));
        }
        return от <= до ? от : null;
    }

    /// <summary>У стыка ли точка доски (в её осях, от середины): рядом соседняя, что ещё держится.</summary>
    public bool У_стыка(int i, Vector3 место)
    {
        var т = детали[i].где + Vector3.Transform(место / мера, _лежит[i]);
        for (int j = 0; j < детали.Count; j++)
            if (_рядом[i, j] && !Отлетела(j) && До_ящика(детали[j], т) < СТЫК * Math.Min(1.5f, (float)лёгкость))
                return true;
        return false;
    }

    private static float До_ящика(Деталь д, Vector3 т)
    {
        if (д.крен is { } к)
            т = д.где + Vector3.Transform(т - д.где, Quaternion.Conjugate(к));
        return Vector3.Distance(т, Vector3.Clamp(т, д.где - д.размер / 2, д.где + д.размер / 2));
    }

    /// <summary>Точка доски, ближняя к <paramref name="к"/> (грубо — середина, концы и края).</summary>
    private static Vector3 Ближняя(Деталь д, Vector3 к)
    {
        var т = д.крен is { } кр ? д.где + Vector3.Transform(к - д.где, Quaternion.Conjugate(кр)) : к;
        т = Vector3.Clamp(т, д.где - д.размер / 2, д.где + д.размер / 2);
        return д.крен is { } к2 ? д.где + Vector3.Transform(т - д.где, к2) : т;
    }

    // ---- удар ----

    protected override void Шаг(double dt, Ввод в)
    {
        Качаться((float)dt);
        Лететь(dt);
        _с_удара += dt;
        var сейчас = new Vector2(в.x, в.y);
        var было = _есть_мышь ? _мышь : сейчас;
        if (!_есть_мышь && Vector2.Distance(_центр, сейчас) > 0.01f)
            куда = Vector2.Normalize(_центр - сейчас);
        (_мышь, _есть_мышь) = (сейчас, true);
        if (рухнуло)
        {
            занёс = false;
            Держать(dt);
            if ((_после += dt) >= ПОСЛЕ_ОБВАЛА)
                Кончить();
            return;
        }
        if (в.зажата && !занёс)
        {
            // занёс: в стороне — ударит, как войдёт в вещь; прямо на ней — после разбега
            (занёс, _готов, _снаружи) = (true, true, !На_вещи(сейчас));
            (_откуда, _бил) = (сейчас, Vector2.Zero);
            _рука.Забыть();
            _скорость = 0;
        }
        else if (!в.зажата && занёс)
        {
            // ткнул в вещь, не замахнувшись, — только скрипнула
            if (_готов && !_снаружи && !занят)
                Достать(сейчас, Vector2.Zero, 0);
            занёс = _готов = false;
        }
        else if (занёс)
            Вести(было, сейчас, _скорость = _рука.Прошла(dt, Vector2.Distance(было, сейчас)));
        Держать(dt);
    }

    /// <summary>Рука с занесённым прошла от <paramref name="было"/> до <paramref name="стало"/> —
    /// и где-то по дороге могла войти в вещь.</summary>
    private void Вести(Vector2 было, Vector2 стало, double скорость)
    {
        var ход = стало - было;
        float путь = ход.Length();
        if (путь < 1e-6f)
            return;
        var куда = _рука_шла = ход / путь;
        int шагов = Math.Max(1, (int)MathF.Ceiling(путь / 0.01f));
        for (int k = 1; k <= шагов; k++)
        {
            var т = было + ход * (k / (float)шагов);
            if (!На_вещи(т))
            {
                (_снаружи, _готов, _откуда, _бил) = (true, true, т, Vector2.Zero);
                continue;
            }
            // едва ударил — замаха ещё нет, рука проходит над вещью
            bool успел = _с_удара >= 0.4 * удар_секунд;
            if (_снаружи)
            {
                _снаружи = false;
                if (успел)
                {
                    Достать(т, куда, скорость);
                    return;
                }
                (_готов, _бил, _глубина) = (false, куда, Vector2.Dot(т, куда));
                continue;
            }
            if (!_готов)
            {
                float глубина = Vector2.Dot(т, _бил);
                _глубина = Math.Max(_глубина, глубина);
                if (_глубина - глубина >= ОТВЁЛ)
                    (_готов, _откуда) = (true, т);
                continue;
            }
            // отводит назад или повернул — замах считается отсюда
            if (Vector2.Dot(т - _откуда, куда) < 0 || Vector2.Dot(куда, _бил) < 0)
                _откуда = т;
            if (успел && Vector2.Distance(т, _откуда) >= РАЗБЕГ)
            {
                Достать(т, куда, скорость);
                return;
            }
        }
    }

    /// <summary>Точка доски сценки — в осях доски вещи, от её середины.</summary>
    private Vector3 В_осях(int i, Vector3 т)
    {
        var п = На_месте(i);
        return Vector3.Transform(т - п.центр, Quaternion.Conjugate(п.поворот));
    }

    /// <summary>Инструмент дошёл до вещи в точке <paramref name="т"/>: удар, толчок или отскок — по скорости.</summary>
    private void Достать(Vector2 т, Vector2 куда, double скорость)
    {
        // достаётся не самому краю, а глубже: по дороге стык — ему, нет — докуда та же вещь
        (бьёт, var место) = Под(т.X, т.Y);
        _попал = место;
        for (int k = 1; k <= 5 && !У_стыка(бьёт, В_осях(бьёт, место)); k++)
        {
            var (доска, где) = Под(т.X + куда.X * ГЛУБЖЕ / 5, т.Y + куда.Y * ГЛУБЖЕ / 5);
            if (доска < 0)
                break;
            (бьёт, место, т) = (доска, где, т + куда * (ГЛУБЖЕ / 5));
            if (k == 1)
                _попал = где;                         // а сам инструмент — у края: тонкую ножку не протыкает
        }
        double замах = Math.Clamp(_с_удара / удар_секунд, 0.0, 1.0);
        (цель, взмах, _стоит, _с_удара) = (_попал, 0, 0.09, 0);
        (_готов, _снаружи, _бил, _глубина) = (false, false, куда, Vector2.Dot(т, куда));
        double k_ = Крепко(скорость) * замах;
        if (скорость > предел || Подвела())
        {
            // рванул — вскользь: отбило в сторону, вещь стоит
            (_стоит, _отлёт, _с_удара) = (0, ОТЛЁТ, -ОТЛЁТ);
            Толкнуть(_попал, куда, 0.3f, осела: false);
            Звук("отскочил");
            Отозваться("отскочил", т.X, т.Y, Вышло.НЕ_ВЫШЛО);
        }
        else if (k_ <= 0)
        {
            Толкнуть(_попал, куда, 0.3f, осела: false);
            Звук("вещь скрипит");
        }
        else
            Удар(т, место, куда, k_);
    }

    /// <summary>Сколько секунд инструмент летит назад, когда отскочил.</summary>
    private const double ОТЛЁТ = 0.3;

    /// <summary>Где инструмент в руке: под мышью; ударил — стоит, куда попал, пока руку не отвели.</summary>
    private void Держать(double dt)
    {
        var было = цель;
        Повернуться(dt);
        if (_отлёт > 0)
        {
            _отлёт = Math.Max(0.0, _отлёт - dt);
            float п = (float)(1.0 - _отлёт / ОТЛЁТ);
            цель = _попал + new Vector3(-_бил.X * 0.2f, _бил.Y * 0.2f, 0.12f) * MathF.Sin(п * MathF.PI / 2);
            взмах = Math.Min(1.0, взмах + dt * 12);
            _отстал = Vector3.Zero;
            _куда_ушёл = true;
            return;
        }
        var (доска, где) = Под(_мышь.X, _мышь.Y);
        if (_стоит > 0 || занёс && !_готов && доска >= 0)
        {
            _стоит -= dt;
            взмах += (0.12 - взмах) * Math.Min(1.0, dt * (_стоит > 0 ? 0 : 6));
            _куда_ушёл = true;
            return;
        }
        // сколько осталось до вещи: чем ближе, тем ниже занесённое
        double до = 1, скоро = 18;
        float z = доска >= 0 ? где.Z : _перед;
        if (занёс && доска < 0 && _рука_шла != Vector2.Zero)
            for (int k = 1; k <= 30; k++)                   // шаг мельче ножки: иначе целит в то, что за ней
                if (Под(_мышь.X + _рука_шла.X * 0.01f * k, _мышь.Y + _рука_шла.Y * 0.01f * k) is { доска: >= 0 } впереди)
                {
                    (до, z, скоро) = (k / 30.0, впереди.где.Z + (_перед - впереди.где.Z) * k / 30f, 60);      // к удару — уже на глубине вещи
                    break;
                }
        if (занёс && доска >= 0)
            до = 1 - Vector2.Distance(_мышь, _откуда) / РАЗБЕГ;
        double надо = занёс ? Math.Clamp(до, 0.0, 1.0) : ДЕРЖИТ_НАГОТОВЕ;
        взмах += Math.Clamp(надо - взмах, -16 * dt, 9 * dt);
        _z += (z - _z) * (1f - (float)Math.Exp(-скоро * dt));
        var луч = new Vector3(_мышь.X - ШИРИНА / 2, 0.5f - _мышь.Y, 0) - ГЛАЗ;
        var там = ГЛАЗ + луч * ((ГЛАЗ.Z - _z) / ГЛАЗ.Z);
        if (_куда_ушёл)
            (_отстал, _куда_ушёл) = (было - там, false);       // догоняет мышь, а не прыгает к ней
        _отстал *= (float)Math.Exp(-14 * dt);
        цель = там + _отстал;
    }

    private bool _куда_ушёл;
    private Vector2 _рука_шла;
    private double _скорость;

    /// <summary>Рука заходит с той стороны, где она от вещи, а замахнулась — откуда ведёт.</summary>
    private void Повернуться(double dt)
    {
        bool бьёт_сейчас = _стоит > 0 && _бил != Vector2.Zero, ведёт = занёс && _готов && _скорость >= МЕДЛЕННО;
        var надо = бьёт_сейчас ? _бил : ведёт ? _рука_шла : _центр - _мышь;
        if (!бьёт_сейчас && !ведёт && (занёс && !_готов || На_вещи(_мышь)) || надо.LengthSquared() < 1e-6f)
            return;
        var к = Vector2.Lerp(куда, Vector2.Normalize(надо), 1f - (float)Math.Exp(-(бьёт_сейчас || ведёт ? 25 : 9) * dt));
        // навстречу прежнему — через бок, а не через ноль
        куда = Vector2.Normalize(к.LengthSquared() < 1e-3f ? new Vector2(-куда.Y, куда.X) : к);
    }

    /// <summary>Достал — с силой <paramref name="крепко"/> от полного удара.</summary>
    private void Удар(Vector2 т, Vector3 место, Vector2 куда, double крепко)
    {
        ударов++;
        int i = бьёт;
        bool у_стыка = У_стыка(i, В_осях(i, место)), треснула_сейчас = !у_стыка && !треснула[i] && крепко >= ТРЕСНЕТ;
        треснула[i] |= треснула_сейчас;
        if (_зарубки.Count < 24 && чем != ЧемЛомать.РУКИ)
            _зарубки.Add((i, В_осях(i, место)));
        набито += сила * крепко;
        держит[i] = Math.Max(0.0, держит[i] - сила * крепко / _крепка[i]);
        Толкнуть(место, куда, (float)крепко);
        bool всё = набито >= крепость - 1e-9;
        if (держит[i] <= 1e-9)
            Сорвать(i);
        всё |= Выбито_опор() >= БЕЗ_ОПОР || детали.Count - Enumerable.Range(0, детали.Count).Count(Отлетела) <= ПОСЛЕДНИЕ;
        if (всё)
        {
            Рухнуть(т.X, т.Y);
            return;
        }
        if (треснула_сейчас)
            Звук("доска треснула");
        else if (Отлетела(i))
            Звук("доска отлетела");
        else if (чем == ЧемЛомать.РУКИ)
            Звук("кулаком по вещи");
        else if (чем == ЧемЛомать.ТОПОР)
            Звук("топором по вещи");
        else
            Звук("молотком по вещи");
        Отозваться(треснула_сейчас ? "треснула" : "подалась", т.X, т.Y, треснула_сейчас ? Вышло.ДАЛЬШЕ : Вышло.ВЫШЛО);
    }

    private int Выбито_опор()
    {
        int n = 0;
        for (int i = 0; i < детали.Count; i++)
            if (детали[i].опора && Отлетела(i))
                n++;
        return n;
    }

    private void Рухнуть(float x, float y)
    {
        рухнуло = true;
        // нижние ложатся первыми, верхние — на них
        double позже = 0;
        foreach (int i in Enumerable.Range(0, детали.Count).Where(i => !Отлетела(i)).OrderBy(i => детали[i].где.Y).ToList())
            Сорвать(i, позже += 0.09 * ген.Д());
        Звук("вещь рухнула");
        Отозваться("рухнуло", x, y, Вышло.ВЫШЛО);
    }

    /// <summary>Удар качнул: туда, куда били, и от нас.</summary>
    private void Толкнуть(Vector3 где, Vector2 куда, float сильно, bool осела = true)
    {
        float выше = Math.Clamp((где.Y - ПОЛ) / 0.6f, 0.25f, 1.1f), s = (float)шатается, ш = 0.35f + 1.5f * s;
        var к = new Vector2(куда.X, -0.55f);
        _ход += к * (сильно * выше * ш * 0.9f);
        if (!осела)
            return;
        // осела туда же и сама уже не выпрямится
        к = new Vector2(к.X * 0.6f, к.Y * 0.4f);
        _осел += к / Math.Max(0.4f, к.Length()) * ((0.012f + 0.05f * s) * сильно);
        if (_осел.Length() > 0.2f)
            _осел *= 0.2f / _осел.Length();
    }

    /// <summary>Качка — пружина: чем расшатаннее, тем мягче и дольше.</summary>
    private void Качаться(float dt)
    {
        float s = (float)шатается, жёстко = 620f - 430f * s, тухнет = 9f - 5.5f * s;
        for (int к = 0; к < 4; к++)
        {
            _ход += (-жёстко * _качка - тухнет * _ход) * (dt / 4);
            _качка += _ход * (dt / 4);
        }
        if (_качка.Length() > 0.22f)
            _качка *= 0.22f / _качка.Length();
    }

    private void Лететь(double dt)
    {
        bool стукнуло = false;
        for (int i = 0; i < детали.Count; i++)
        {
            if (!Отлетела(i) || (_ждёт[i] -= dt) > 0)
                continue;
            стукнуло |= _отлетела[i] < ЛЕТИТ && _отлетела[i] + dt >= ЛЕТИТ;
            _отлетела[i] += dt;
        }
        // куча падает одним грохотом (`Рухнуть`), поодиночке — каждая слышна
        if (стукнуло && !рухнуло && часы - _стукнуло > 0.12)
        {
            _стукнуло = часы;
            Звук("доска упала");
        }
    }

    /// <summary>Доска отлетела: где ляжет — решено сразу, как и куча под ней.</summary>
    private void Сорвать(int i, double позже = 0)
    {
        _с_места[i] = На_месте(i);
        держит[i] = 0;
        (_отлетела[i], _ждёт[i]) = (0, позже);
        var р = Размер(i);
        float длина = треснула[i] ? р.X * ОБЛОМОК : р.X;
        for (int к = 0; к < (треснула[i] ? 2 : 1); к++)
        {
            // не дальше края кадра и не в стену — широкая доска ложится ближе к середине
            float r = MathF.Max(длина, р.Z) / 2, вдоль = (float)ген.Д(-0.6, 0.6) + (ген.Д() < 0.12 ? 1.2f : 0f);
            float вx = Math.Max(0.02f, 0.62f - r * MathF.Abs(MathF.Cos(вдоль))), вz = Math.Max(0.02f, 0.36f - MathF.Max(р.Z / 2, r * MathF.Abs(MathF.Sin(вдоль))));
            float x = Math.Clamp(_с_места[i].центр.X * 1.15f + (float)ген.Д(-0.3, 0.3), -вx, вx);
            float z = Math.Clamp(-0.08f + (float)ген.Д(-0.34, 0.34), -0.08f - вz, -0.08f + вz);
            float на = ПОЛ;
            foreach (var (где, rr) in _куча)
                if (MathF.Abs(где.X - x) < (rr + r) * 0.55f && MathF.Abs(где.Z - z) < (rr + р.Z / 2) * 0.35f + 0.03f)
                    на = MathF.Max(на, где.Y);
            bool на_других = на > ПОЛ + 0.005f;
            float крен = на_других ? (float)ген.Д(-0.1, 0.1) : 0f;
            float выше = р.Y / 2 + MathF.Abs(MathF.Sin(крен)) * r * 0.5f;
            var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, вдоль) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, крен);
            if (к == 1 || ген.Д() < 0.5)
                q *= Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI);
            _в_куче[i, к] = (new Поза(new Vector3(x, на + выше, z), q), true);
            _куча.Add((new Vector3(x, Math.Min(на + р.Y + (на_других ? 0.01f : 0f), ПОЛ + 0.26f), z), r));
        }
    }

    /// <summary>Куда бить, чтобы вышло целой: стык ближней к нам доски, что держится слабее всех.</summary>
    public (float x, float y)? Где_стык()
    {
        (float x, float y)? лучше = null;
        double слабее = double.MaxValue;
        for (int i = 0; i < детали.Count; i++)
        {
            if (Отлетела(i) || держит[i] >= слабее)
                continue;
            if (Стык(i) is { } т)
                (лучше, слабее) = (т, держит[i]);
        }
        return лучше;
    }

    /// <summary>Где на доске искать стык: сперва концы.</summary>
    private static readonly float[] ГДЕ_СТЫК = { 0.44f, -0.44f, 0.38f, -0.38f, 0.3f, -0.3f, 0.22f, -0.22f, 0.14f, -0.14f, 0.06f, -0.06f };

    /// <summary>Видный нам стык доски; null — его отсюда не достать.</summary>
    public (float x, float y)? Стык(int i)
    {
        var р = Размер(i);
        var п = На_месте(i);
        foreach (float доля in ГДЕ_СТЫК)
        {
            var (x, y) = На_поле(п.центр + Vector3.Transform(new Vector3(р.X * доля, 0, 0), п.поворот));
            var (д, где) = Под(x, y);
            if (д == i && x is >= 0.1f and <= 1.5f && y is >= 0.06f and <= 0.98f && У_стыка(i, В_осях(i, где)))
                return (x, y);
        }
        return null;
    }

    /// <summary>Откуда вести, чтобы удар пришёлся в точку: снаружи — если до края вещи недалеко,
    /// иначе с разбега по самой вещи.</summary>
    public (float x, float y) Откуда(float x, float y)
    {
        var т = new Vector2(x, y);
        (float мельче, var лучше, bool есть) = (float.MaxValue, т, false);
        for (int н = 0; н < 24; н++)
        {
            var d = new Vector2(MathF.Cos(н * MathF.Tau / 24), MathF.Sin(н * MathF.Tau / 24));
            // докуда в эту сторону тянется вещь — и свободно ли за ней замахнуться
            float край = 0;
            for (float s = 0.01f; s <= 0.4f; s += 0.01f)
                if (На_вещи(т + d * s))
                    край = s;
            var от = т + d * (край + ЗАМАХ);
            if (край < ГЛУБЖЕ + 0.01f && край < мельче && от.X is > 0.03f and < ШИРИНА - 0.03f && от.Y is > 0.03f and < 0.97f)
                (мельче, лучше, есть) = (край, от, true);
        }
        if (есть)
            return (лучше.X, лучше.Y);
        for (int н = 0; н < 24; н++)
        {
            var d = new Vector2(MathF.Cos(н * MathF.Tau / 24), MathF.Sin(н * MathF.Tau / 24));
            bool по_вещи = true;
            for (float s = 0; s <= РАЗБЕГ + 0.005f; s += 0.01f)
                по_вещи &= На_вещи(т + d * s);
            if (по_вещи)
                return (x + d.X * (РАЗБЕГ + 0.005f), y + d.Y * (РАЗБЕГ + 0.005f));
        }
        return (x < ШИРИНА / 2 ? x - 0.3f : x + 0.3f, y);
    }
    /// <summary>С какого расстояния замахиваются (поле).</summary>
    private const float ЗАМАХ = 0.2f;

    /// <summary>Середина первой доски, что ещё держится, — туда потянется и тот, кто ничего не читал.</summary>
    public (float x, float y) Середина()
    {
        for (int i = 0; i < детали.Count; i++)
            if (!Отлетела(i))
                return На_поле(На_месте(i).центр);
        return (ШИРИНА / 2, 0.6f);
    }
}

/// <summary>Из чего собрана вещь: доски, мера в сценке, крепость (ударов руками).</summary>
public static class Ломаемое
{
    public static readonly string[] ВИДЫ = { "табурет", "стул", "стол", "шкаф", "тумба",
                                             "парта", "верстак", "лавка", "стеллаж", "шведская стенка", "доски", "балки", "диван", "книжная_полка" };

    private sealed class Сборка
    {
        public readonly List<Деталь> доски = new();
        private readonly Дерево _дерево;
        public Сборка(Дерево д) => _дерево = д;

        /// <summary>Доска: середина x, низ y, середина z; ширина, высота, глубина.</summary>
        public Сборка Д(float x, float низ, float z, float ш, float в, float г, bool опора = false, Дерево? дерево = null, Quaternion? крен = null)
        {
            доски.Add(new Деталь(new Vector3(x, низ + в / 2, z), new Vector3(ш, в, г), дерево ?? _дерево, опора, крен));
            return this;
        }

        /// <summary>Четыре ножки по углам.</summary>
        public Сборка Ножки(float x, float z, float толщина, float высота)
        {
            foreach (float сx in new[] { -1f, 1f })
                foreach (float сz in new[] { 1f, -1f })
                    Д(сx * x, 0, сz * z, толщина, высота, толщина, опора: true);
            return this;
        }
    }

    public static (IReadOnlyList<Деталь> доски, float мера, double крепость) Вещь(string что)
    {
        switch (что)
        {
            case "табурет":
            {
                var с = new Сборка(Дерево.КРАСКА).Д(0, 0.42f, 0, 0.37f, 0.03f, 0.18f).Ножки(0.145f, 0.145f, 0.04f, 0.42f);
                с.доски[0] = с.доски[0] with { где = new Vector3(0, 0.435f, 0.0925f) };
                с.Д(0, 0.42f, -0.0925f, 0.37f, 0.03f, 0.18f);
                foreach (float к in new[] { 1f, -1f })
                    с.Д(0, 0.35f, к * 0.145f, 0.25f, 0.07f, 0.018f).Д(к * 0.145f, 0.35f, 0, 0.018f, 0.07f, 0.25f)
                     .Д(к * 0.145f, 0.13f, 0, 0.022f, 0.03f, 0.25f);
                с.Д(0, 0.13f, 0, 0.27f, 0.03f, 0.022f);
                return (с.доски, 1.3f, 12);
            }
            case "стул":
            {
                var с = new Сборка(Дерево.ШПОН).Д(0, 0.44f, 0, 0.42f, 0.02f, 0.42f).Д(0, 0.46f, 0.01f, 0.39f, 0.035f, 0.37f, дерево: Дерево.ОБИВКА);
                foreach (float к in new[] { -1f, 1f })
                    с.Д(к * 0.185f, 0, 0.185f, 0.036f, 0.44f, 0.036f, опора: true).Д(к * 0.185f, 0, -0.22f, 0.036f, 0.9f, 0.036f, опора: true)
                     .Д(к * 0.185f, 0.37f, -0.02f, 0.018f, 0.07f, 0.35f).Д(к * 0.185f, 0.16f, -0.02f, 0.018f, 0.03f, 0.35f);
                с.Д(0, 0.37f, 0.185f, 0.33f, 0.07f, 0.018f).Д(0, 0.78f, -0.22f, 0.33f, 0.1f, 0.018f).Д(0, 0.62f, -0.22f, 0.33f, 0.06f, 0.018f);
                return (с.доски, 0.92f, 12);
            }
            case "стол":
            {
                var с = new Сборка(Дерево.ШПОН);
                foreach (float z in new[] { 0.245f, 0f, -0.245f })
                    с.Д(0, 0.72f, z, 1.3f, 0.03f, 0.24f);
                с.Ножки(0.57f, 0.29f, 0.06f, 0.72f);
                foreach (float к in new[] { 1f, -1f })
                    с.Д(0, 0.61f, к * 0.29f, 1.08f, 0.11f, 0.02f).Д(к * 0.57f, 0.61f, 0, 0.02f, 0.11f, 0.52f);
                return (с.доски, 0.8f, 18);
            }
            case "тумба":
            {
                var с = new Сборка(Дерево.ШПОН).Д(0, 0.57f, 0, 1.1f, 0.03f, 0.46f)
                    .Д(-0.52f, 0, 0, 0.025f, 0.57f, 0.42f, опора: true).Д(0.52f, 0, 0, 0.025f, 0.57f, 0.42f, опора: true)
                    .Д(0, 0.06f, 0, 1.01f, 0.025f, 0.42f).Д(0, 0.31f, -0.02f, 1.01f, 0.02f, 0.36f)
                    .Д(0, 0.09f, -0.215f, 1.01f, 0.47f, 0.012f).Д(0, 0, 0.16f, 1.01f, 0.06f, 0.02f);
                foreach (float к in new[] { -1f, 1f })
                    с.Д(к * 0.255f, 0.09f, 0.222f, 0.5f, 0.47f, 0.02f);
                return (с.доски, 0.92f, 13);
            }
            case "шкаф":
            {
                var с = new Сборка(Дерево.ШПОН).Д(-0.62f, 0, 0, 0.025f, 1.8f, 0.42f, опора: true).Д(0.62f, 0, 0, 0.025f, 1.8f, 0.42f, опора: true)
                    .Д(0, 1.8f, 0, 1.3f, 0.03f, 0.46f).Д(0, 0.08f, 0, 1.21f, 0.025f, 0.42f).Д(0, 0, 0.18f, 1.21f, 0.08f, 0.02f)
                    .Д(0, 0.95f, -0.02f, 1.21f, 0.022f, 0.36f).Д(0, 1.4f, -0.02f, 1.21f, 0.022f, 0.36f);
                foreach (float к in new[] { -1f, 1f })
                    с.Д(к * 0.305f, 0.11f, 0.222f, 0.6f, 1.68f, 0.022f).Д(к * 0.305f, 0.11f, -0.215f, 0.6f, 1.68f, 0.012f);
                return (с.доски, 0.46f, 24);
            }
            case "парта":
            {
                // старая деревянная: крышка наклонно, скамья — на тех же полозьях
                var наклон = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.2f);
                var с = new Сборка(Дерево.КРАСКА).Д(0, 0.7f, 0.2f, 1.14f, 0.025f, 0.38f, крен: наклон).Д(0, 0.745f, -0.05f, 1.14f, 0.025f, 0.12f)
                    .Д(0, 0.4f, 0.34f, 1.06f, 0.24f, 0.018f).Д(0, 0.4f, -0.46f, 1.12f, 0.03f, 0.26f).Д(0, 0.62f, -0.6f, 1.12f, 0.12f, 0.022f);
                foreach (float к in new[] { -1f, 1f })
                    с.Д(к * 0.5f, 0, -0.12f, 0.05f, 0.06f, 1.1f).Д(к * 0.5f, 0.06f, 0.15f, 0.045f, 0.62f, 0.26f, опора: true)
                     .Д(к * 0.5f, 0.06f, -0.46f, 0.045f, 0.34f, 0.2f, опора: true).Д(к * 0.5f, 0.4f, -0.575f, 0.04f, 0.36f, 0.03f);
                return (с.доски, 0.64f, 18);
            }
            case "верстак":
            {
                var с = new Сборка(Дерево.ДОСКА);
                foreach (float z in new[] { 0.19f, -0.19f })
                    с.Д(0, 0.78f, z, 1.6f, 0.06f, 0.36f);
                с.Ножки(0.64f, 0.27f, 0.09f, 0.78f);
                foreach (float к in new[] { 1f, -1f })
                    с.Д(0, 0.66f, к * 0.27f, 1.19f, 0.12f, 0.03f).Д(к * 0.64f, 0.2f, 0, 0.04f, 0.09f, 0.45f);
                с.Д(0, 0.29f, 0.11f, 1.36f, 0.025f, 0.2f).Д(0, 0.29f, -0.11f, 1.36f, 0.025f, 0.2f);
                return (с.доски, 0.7f, 18);
            }
            case "лавка":
            {
                // стол столовой с лавкой перед ним
                var с = new Сборка(Дерево.КРАСКА).Д(0, 0.7f, -0.09f, 1.5f, 0.035f, 0.3f).Д(0, 0.7f, -0.4f, 1.5f, 0.035f, 0.3f);
                foreach (float к in new[] { -1f, 1f })
                    с.Д(к * 0.6f, 0, -0.24f, 0.05f, 0.7f, 0.46f, опора: true).Д(к * 0.55f, 0, 0.36f, 0.04f, 0.42f, 0.24f, опора: true);
                с.Д(0, 0.36f, -0.24f, 1.15f, 0.1f, 0.03f).Д(0, 0.42f, 0.36f, 1.4f, 0.035f, 0.28f).Д(0, 0.26f, 0.36f, 1.06f, 0.07f, 0.025f);
                return (с.доски, 0.62f, 18);
            }
            case "стеллаж":
            {
                var с = new Сборка(Дерево.ДОСКА).Д(-0.55f, 0, 0, 0.03f, 1.9f, 0.32f, опора: true).Д(0.55f, 0, 0, 0.03f, 1.9f, 0.32f, опора: true);
                foreach (float y in new[] { 0.1f, 0.48f, 0.86f, 1.24f, 1.62f })
                    с.Д(0, y, 0, 1.07f, 0.028f, 0.3f);
                с.Д(0, 1.7f, -0.165f, 1.13f, 0.12f, 0.015f).Д(0, 0.8f, -0.165f, 1.13f, 0.12f, 0.015f);
                return (с.доски, 0.45f, 16);
            }
            case "шведская стенка":
            {
                var с = new Сборка(Дерево.ДОСКА).Д(-0.42f, 0, 0, 0.05f, 2.0f, 0.12f, опора: true).Д(0.42f, 0, 0, 0.05f, 2.0f, 0.12f, опора: true);
                for (int i = 0; i < 9; i++)
                    с.Д(0, 0.16f + i * 0.2f, 0.01f, 0.79f, 0.045f, 0.045f);
                return (с.доски, 0.43f, 14);
            }
            case "доски":
            {
                // горелый пол: лаги провисли, доски над ними — их и срывают
                var крен = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.62f);
                var с = new Сборка(Дерево.ГАРЬ);
                Vector3 Н(float x, float выше, float z) => new Vector3(0, 0.33f, 0) + Vector3.Transform(new Vector3(x, выше, z), крен);
                foreach (float x in new[] { -0.46f, 0.46f })
                {
                    var т = Н(x, -0.05f, 0);
                    с.Д(т.X, т.Y - 0.04f, т.Z, 0.08f, 0.08f, 0.95f, опора: true, крен: крен);
                }
                for (int i = 0; i < 5; i++)
                {
                    var т = Н(i % 2 == 0 ? 0.03f : -0.04f, 0.008f, 0.38f - i * 0.19f);
                    с.Д(т.X, т.Y - 0.016f, т.Z, 1.25f, 0.032f, 0.175f, крен: крен);
                }
                return (с.доски, 0.8f, 10);
            }
            case "балки":
            {
                var с = new Сборка(Дерево.ГАРЬ);
                void Балка(float x, float y, float z, float длина, float рыск, float угол, bool опора = false)
                    => с.Д(x, y - 0.065f, z, длина, 0.13f, 0.13f, опора,
                           крен: Quaternion.CreateFromAxisAngle(Vector3.UnitY, рыск) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, угол));
                Балка(0, 0.065f, 0.28f, 1.35f, 0.12f, 0f, true);
                Балка(0.05f, 0.075f, -0.22f, 1.3f, -0.1f, 0f, true);
                Балка(-0.22f, 0.42f, 0.02f, 1.2f, 0.5f, 0.62f);
                Балка(0.24f, 0.4f, 0f, 1.15f, -0.45f, -0.6f);
                Балка(0.02f, 0.21f, 0.03f, 1.2f, 1.25f, 0.05f);
                return (с.доски, 0.68f, 12);
            }
            case "диван":
            {
                // короб, подлокотники, три подушки сиденья и три спинки; внутри — планки
                var с = new Сборка(Дерево.ШПОН).Д(0, 0.12f, 0.33f, 1.72f, 0.16f, 0.03f).Д(0, 0.12f, -0.33f, 1.72f, 0.16f, 0.03f)
                    .Д(0, 0.34f, -0.385f, 1.72f, 0.44f, 0.02f);
                foreach (float к in new[] { -1f, 1f })
                    с.Д(к * 0.895f, 0, 0, 0.07f, 0.56f, 0.76f, опора: true);
                foreach (float x in new[] { -0.57f, 0f, 0.57f })
                    с.Д(x, 0.14f, 0, 0.07f, 0.04f, 0.62f).Д(x, 0.28f, 0.03f, 0.56f, 0.15f, 0.66f, дерево: Дерево.ОБИВКА)
                     .Д(x, 0.44f, -0.29f, 0.56f, 0.36f, 0.14f, дерево: Дерево.ОБИВКА);
                return (с.доски, 0.56f, 20);
            }
            case "книжная_полка":
            {
                var с = new Сборка(Дерево.ШПОН).Д(-0.39f, 0, 0, 0.02f, 1.78f, 0.26f, опора: true).Д(0.39f, 0, 0, 0.02f, 1.78f, 0.26f, опора: true)
                    .Д(0, 1.78f, 0, 0.82f, 0.02f, 0.27f).Д(0, 0, 0.10f, 0.76f, 0.075f, 0.015f)
                    .Д(0, 0.08f, -0.125f, 0.76f, 0.84f, 0.008f).Д(0, 0.93f, -0.125f, 0.76f, 0.84f, 0.008f);
                foreach (float y in new[] { 0.075f, 0.40f, 0.725f, 1.05f, 1.375f })
                    с.Д(0, y, 0, 0.76f, 0.02f, 0.24f);
                return (с.доски, 0.47f, 15);
            }
            default:
                throw new ArgumentException($"не из чего собрать «{что}»");
        }
    }

    /// <summary>Ключ сценки: что ломают и чем.</summary>
    public static string Ключ(string что, ЧемЛомать чем) => $"{КЛЮЧ}{что}:{чем}";
    public const string КЛЮЧ = "ломать:";

    /// <summary>Разобрать ключ; null — не он.</summary>
    public static (string что, ЧемЛомать чем)? Из_ключа(string ключ)
    {
        if (!ключ.StartsWith(КЛЮЧ, StringComparison.Ordinal))
            return null;
        string[] ч = ключ[КЛЮЧ.Length..].Split(':');
        return ч.Length == 2 && ВИДЫ.Contains(ч[0]) && Enum.TryParse<ЧемЛомать>(ч[1], out var чем) ? (ч[0], чем) : null;
    }
}
