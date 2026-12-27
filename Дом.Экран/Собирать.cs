// Собрать буржуйку (автор 27.12, F2 № 16: «это должно быть не просто закручивание гаек… он собирает
// буржуйку»). Части лежат вокруг: рама с ножками, короб, решётка внутрь, крышка с воротником, дверца
// на штыри, труба. Взял — поднёс — отпустил, и печь растёт на глазах; что без чего не встанет, решает
// сама вещь: решётку под крышку уже не положишь, трубе без крышки не на что встать. Гаек всего две —
// ими короб держится за раму. Поставил наспех — встало криво: хлопнул по ней — села.
//
// Здесь же — где что лежит и стоит (`ПечьИзЧастей`): части — узлы одной модели, снятой собранной
// (`конвейер/печь_кодом.py`, StoveKit), поэтому «на месте» у всех одно и то же место. Рука всегда
// под курсором: часть висит на руке за край, а не наоборот. Рисует — `СитуацияUI.Сборка.cs`.

using System.Numerics;

namespace Дом.Экран;

public enum ЧастьПечи { РАМА, КОРОБ, РЕШЁТКА, КРЫШКА, ДВЕРЦА, ТРУБА }

/// <summary>Печь по частям на доске: метры модели (низ на нуле, дверцей к зрителю) и оси доски.</summary>
public static class ПечьИзЧастей
{
    public const string НАБОР = "модели/печь/StoveKit.glb";
    /// <summary>Узлы модели — в порядке `ЧастьПечи`.</summary>
    public static readonly string[] УЗЛЫ = { "#Base", "#Box", "#Grate", "#Lid", "#Door", "#Pipe" };
    public static string Модель(ЧастьПечи ч) => НАБОР + УЗЛЫ[(int)ч];

    /// <summary>Метр печи на доске; пол и стена комнаты; откуда на это смотрят — стоя, сверху вниз. Весь кадр
    /// лежит на поле сценки: рука-подсказка и отклики за поле не ходят.</summary>
    public const float МЕРА = 0.56f, ПОЛ = -0.26f, СТЕНА = -0.385f;
    public static readonly Vector3 ГЛАЗ = new(0f, 0.685f, 1.295f), ВЗГЛЯД = new(0f, 0.048f, 0f);

    /// <summary>Короб: ширина, глубина, низ и верх, м (`печь_кодом.py`: Ш, Г, НИЗ, ВЕРХ).</summary>
    public const float Ш = 0.52f, Г = 0.42f, НИЗ = 0.15f, ВЕРХ = 0.72f;
    /// <summary>Петли дверцы: ось, вокруг которой она закрывается.</summary>
    public const float ПЕТЛЯ_X = -0.182f, ПЕТЛЯ_Z = 0.220f;
    /// <summary>Шпильки рамы, на них гайки: где торчат, от какой плоскости и до какой.</summary>
    public const float ШПИЛЬКА_X = 0.205f, ШПИЛЬКА_Y = 0.132f, ШПИЛЬКА_ОТ = 0.222f, ШПИЛЬКА_ДО = 0.262f;
    public const float ГАЙКА_Р = 0.026f, ГАЙКА_ВЫС = 0.018f;

    /// <summary>Рамки частей в модели, м: по ним они лежат на полу и у стены (сверяет раздел «буржуйка»).</summary>
    private static readonly (Vector3 мин, Vector3 макс)[] РАМКИ =
    {
        (new(-0.256f, 0f, -0.214f), new(0.256f, 0.150f, 0.262f)),
        (new(-0.266f, 0.102f, -0.210f), new(0.266f, 0.720f, 0.225f)),
        (new(-0.234f, 0.326f, -0.180f), new(0.234f, 0.339f, 0.180f)),
        (new(-0.270f, 0.710f, -0.220f), new(0.270f, 0.887f, 0.220f)),
        (new(-0.191f, 0.330f, 0.211f), new(0.198f, 0.630f, 0.239f)),
        (new(0.061f, 0.770f, -0.159f), new(0.179f, 1.320f, -0.041f)),
    };
    public static (Vector3 мин, Vector3 макс) Рамка(ЧастьПечи ч) => РАМКИ[(int)ч];

    /// <summary>За что держат, м модели: рама и плоское — за передний край, дверца — за свободный,
    /// труба — за бок; куда смотрит большой палец и толщина того, что в кулаке.</summary>
    private static readonly (Vector3 где, Vector3 вдоль, float р)[] ХВАТ =
    {
        (new(0f, 0.133f, 0.212f), -Vector3.UnitX, 0.016f),
        (new(0f, 0.712f, 0.208f), -Vector3.UnitX, 0.010f),
        (new(0f, 0.332f, 0.176f), -Vector3.UnitX, 0.010f),
        (new(-0.14f, 0.726f, 0.216f), -Vector3.UnitX, 0.010f),
        (new(0.166f, 0.545f, 0.218f), Vector3.UnitY, 0.010f),
        (new(0.12f, 1.05f, -0.10f), Vector3.UnitY, 0.058f),
    };

    /// <summary>На сколько выше своего места часть отпускают, м: решётку — в открытый верх короба,
    /// дверцу — чуть над штырями.</summary>
    private static readonly float[] ВЫШЕ = { 0.05f, 0.09f, 0.45f, 0.06f, 0.055f, 0.08f };

    /// <summary>Как лежит: поворот и где на полу; у стены — прислонена к ней.</summary>
    private static readonly (Quaternion как, float x, float? z)[] ЛЕЖИТ =
    {
        (Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.22f), -0.39f, 0.07f),
        (Quaternion.CreateFromAxisAngle(Vector3.UnitY, -0.16f), 0.49f, -0.04f),
        (Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.28f) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2), -0.25f, null),
        (Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.25f), -0.56f, null),
        (Quaternion.CreateFromAxisAngle(Vector3.UnitX, -0.20f), 0.28f, null),
        (Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.12f) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2), 0.385f, 0.217f),
    };

    private static readonly Vector3[] ЦЕНТР_ЛЕЖА = Enumerable.Range(0, УЗЛЫ.Length).Select(Лёг).ToArray();

    /// <summary>Куда лёг центр рамки: низ — на полу, у стены — задом к ней.</summary>
    private static Vector3 Лёг(int i)
    {
        var (как, x, z) = ЛЕЖИТ[i];
        float низ = float.MaxValue, зад = float.MaxValue;
        foreach (var у in Углы(РАМКИ[i]))
        {
            var т = Vector3.Transform(у - Центр(РАМКИ[i]), как) * МЕРА;
            (низ, зад) = (MathF.Min(низ, т.Y), MathF.Min(зад, т.Z));
        }
        return new Vector3(x, ПОЛ - низ, z ?? СТЕНА + 0.004f - зад);
    }

    private static Vector3 Центр((Vector3 мин, Vector3 макс) р) => (р.мин + р.макс) / 2;

    private static IEnumerable<Vector3> Углы((Vector3 мин, Vector3 макс) р)
    {
        for (int k = 0; k < 8; k++)
            yield return new Vector3((k & 1) == 0 ? р.мин.X : р.макс.X, (k & 2) == 0 ? р.мин.Y : р.макс.Y, (k & 4) == 0 ? р.мин.Z : р.макс.Z);
    }

    /// <summary>Как встала бы модель, повёрнутая на <paramref name="как"/>, точкой <paramref name="м"/> в <paramref name="где"/>.</summary>
    public static ВещиНаДоске.Место Поставить(Quaternion как, Vector3 м, Vector3 где)
    {
        var б = new ВещиНаДоске.Место(Vector3.Transform(Vector3.UnitX, как) * МЕРА, Vector3.Transform(Vector3.UnitY, как) * МЕРА,
                                      Vector3.Transform(Vector3.UnitZ, как) * МЕРА, Vector3.Zero);
        return б with { начало = где - б.Точка(м) };
    }

    /// <summary>Точка модели, когда печь стоит, — в осях доски.</summary>
    public static Vector3 Стоя(Vector3 м) => м * МЕРА + new Vector3(0f, ПОЛ, 0f);

    public static Quaternion Как_лежит(ЧастьПечи ч) => ЛЕЖИТ[(int)ч].как;
    public static (Vector3 где, Vector3 вдоль, float р) За_что(ЧастьПечи ч) => ХВАТ[(int)ч];

    /// <summary>Точка хвата, пока часть лежит, и там, где её отпускают над местом.</summary>
    public static Vector3 Хват_лёжа(ЧастьПечи ч)
        => ЦЕНТР_ЛЕЖА[(int)ч] + Vector3.Transform(ХВАТ[(int)ч].где - Центр(РАМКИ[(int)ч]), ЛЕЖИТ[(int)ч].как) * МЕРА;
    public static Vector3 Хват_над_местом(ЧастьПечи ч) => Стоя(ХВАТ[(int)ч].где + new Vector3(0f, ВЫШЕ[(int)ч], 0f));

    // ---- что где на экране ----

    /// <summary>Где на поле видна точка доски (мышь ходит в плоскости нуля).</summary>
    public static (float x, float y) Видна(Vector3 т)
    {
        var п = ГЛАЗ + (т - ГЛАЗ) * (-ГЛАЗ.Z / (т.Z - ГЛАЗ.Z));
        return (п.X + Сценка.ШИРИНА / 2, 0.5f - п.Y);
    }

    /// <summary>Точка доски под курсором на глубине <paramref name="z"/>.</summary>
    public static Vector3 На_луче(float x, float y, float z)
    {
        var п = new Vector3(x - Сценка.ШИРИНА / 2, 0.5f - y, 0f);
        return ГЛАЗ + (п - ГЛАЗ) * ((z - ГЛАЗ.Z) / -ГЛАЗ.Z);
    }

    /// <summary>Прямоугольник поля, который занимает часть: лёжа или на месте.</summary>
    public static (float x0, float y0, float x1, float y1) Видно(ЧастьПечи ч, bool стоит)
    {
        int i = (int)ч;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        foreach (var у in Углы(РАМКИ[i]))
        {
            var (x, y) = Видна(стоит ? Стоя(у) : ЦЕНТР_ЛЕЖА[i] + Vector3.Transform(у - Центр(РАМКИ[i]), ЛЕЖИТ[i].как) * МЕРА);
            (x0, y0, x1, y1) = (MathF.Min(x0, x), MathF.Min(y0, y), MathF.Max(x1, x), MathF.Max(y1, y));
        }
        return (x0, y0, x1, y1);
    }

    /// <summary>Середина гайки, накрученной на <paramref name="тяга"/> (0…1), — в осях доски.</summary>
    public static Vector3 Гайка(int i, double тяга)
        => Стоя(new Vector3(i == 0 ? -ШПИЛЬКА_X : ШПИЛЬКА_X, ШПИЛЬКА_Y,
                            ШПИЛЬКА_ОТ + (ШПИЛЬКА_ДО - ШПИЛЬКА_ОТ - ГАЙКА_ВЫС) * (1f - (float)Math.Clamp(тяга, 0, 1))));
}

/// <summary>Собрать печь: взял часть, поднёс, отпустил; короб — двумя гайками к раме.</summary>
public sealed class Собирать : Сценка
{
    public const int ЧАСТЕЙ = 6, ГАЕК = 2;
    private static readonly ЧастьПечи[] ВСЕ = Enum.GetValues<ЧастьПечи>();

    public readonly bool[] стоит = new bool[ЧАСТЕЙ];
    /// <summary>Насколько криво встала: −1…1, ноль — ровно; сколько секунд назад встала.</summary>
    public readonly double[] криво = new double[ЧАСТЕЙ], встала = new double[ЧАСТЕЙ];
    /// <summary>Гайка: 0 — на кончике шпильки, 1 — прижала.</summary>
    public readonly double[] тяга = new double[ГАЕК];

    public ЧастьПечи? несёт { get; private set; }
    /// <summary>1 — только взял с пола, 0 — в руке.</summary>
    public double берёт { get; private set; }
    /// <summary>На какой гайке ключ (−1 — ни на какой) и куда смотрит его рукоять (рад, по часовой плюс).</summary>
    public int крутит { get; private set; } = -1;
    public double ключ_угол { get; private set; } = 0.75;
    public int мимо { get; private set; }
    public int соскочил { get; private set; }
    /// <summary>Что подбивает и сколько ещё длится удар (1…0).</summary>
    public ЧастьПечи? подбивает { get; private set; }
    public double удар { get; private set; }
    /// <summary>Печь шатается: 1 — только что задели, 0 — стоит; пока гайки не прижаты.</summary>
    public double шатает { get; private set; }
    public float x { get; private set; } = 0.8f;
    public float y { get; private set; } = 0.8f;

    /// <summary>С какого расстояния часть садится и с какой его доли — ровно.</summary>
    public const float БЛИЗКО = 0.12f, РОВНО = 0.40f, У_ГАЙКИ = 0.055f;
    public const double ВЗЯТЬ = 0.22, СЕСТЬ = 0.18, УДАР = 0.24, ПОДБИТЬ = 0.6, ПАУЗА = 1.1, ПАУЗА_КРИВО = 2.2, ОБОРОТОВ = 1.0;
    public const double ЦЕНА_КРИВОЙ = 0.55, ЦЕНА_МИМО = 0.03, ЦЕНА_СОСКОЧИЛ = 0.05;
    /// <summary>Отпустил раньше и почти не сдвинув — это щелчок: часть осталась в руке.</summary>
    private const double ЩЕЛЧОК = 0.30;
    private const float СДВИНУЛ = 0.035f;

    // откуда упала обратно (уронил, не донёс): доезжает до своего места на полу
    private readonly (Vector3 откуда, double t)[] _назад = new (Vector3, double)[ЧАСТЕЙ];
    private bool _тянет, _снова, _подвела;
    private double _держит, _ждёт, _щёлк;
    private float _взял_x, _взял_y;
    private double? _угол;

    public Собирать(string слово, int зерно, double лёгкость) : base(слово, БЕЗ_СРОКА, зерно, лёгкость) { }

    public override string Подсказка => "бери части и ставь; гайки — ключом по часовой";

    public bool Стоит(ЧастьПечи ч) => стоит[(int)ч];
    public bool Все_стоят => стоит.All(с => с);
    public bool Прижата(int i) => тяга[i] >= 1.0;
    public bool Затянуто => тяга.All(т => т >= 1.0);
    public bool Всё => Все_стоят && Затянуто;

    public override double сделано => (стоит.Count(с => с) + тяга.Sum()) / (ЧАСТЕЙ + ГАЕК);

    public override double качество
    {
        get
        {
            double частями = Enumerable.Range(0, ЧАСТЕЙ).Sum(i => стоит[i] ? 1 - ЦЕНА_КРИВОЙ * Math.Abs(криво[i]) : 0) / ЧАСТЕЙ;
            return Доля(0.85 * частями + 0.15 * тяга.Sum() / ГАЕК - ЦЕНА_МИМО * мимо - ЦЕНА_СОСКОЧИЛ * соскочил);
        }
    }

    /// <summary>Есть ли части на что встать.</summary>
    public bool Можно(ЧастьПечи ч) => !Стоит(ч) && ч switch
    {
        ЧастьПечи.РАМА => true,
        ЧастьПечи.КОРОБ => Стоит(ЧастьПечи.РАМА),
        ЧастьПечи.РЕШЁТКА or ЧастьПечи.ДВЕРЦА => Стоит(ЧастьПечи.КОРОБ),
        ЧастьПечи.КРЫШКА => Стоит(ЧастьПечи.РЕШЁТКА),
        _ => Стоит(ЧастьПечи.КРЫШКА),
    };

    /// <summary>Можно ли сейчас крутить гайки: короб сел на раму ровно и не затянут.</summary>
    public bool Гайки_ждут => Стоит(ЧастьПечи.КОРОБ) && криво[(int)ЧастьПечи.КОРОБ] == 0 && !Затянуто;
    /// <summary>В руке ключ: руки пусты, а гайки ждут.</summary>
    public bool С_ключом => несёт is null && удар <= 0 && Гайки_ждут;

    /// <summary>Где на поле гайка и место части — туда и подносят.</summary>
    public (float x, float y) Где_гайка(int i) => ПечьИзЧастей.Видна(ПечьИзЧастей.Гайка(i, тяга[i]));
    public static (float x, float y) Куда(ЧастьПечи ч) => ПечьИзЧастей.Видна(ПечьИзЧастей.Хват_над_местом(ч));
    /// <summary>Где на поле за лежащую часть берутся.</summary>
    public static (float x, float y) Откуда(ЧастьПечи ч) => ПечьИзЧастей.Видна(ПечьИзЧастей.Хват_лёжа(ч));

    private float близко => БЛИЗКО * (float)Math.Min(1.5, Math.Sqrt(лёгкость));
    private float До_места(ЧастьПечи ч, Ввод в) => Куда(ч) is var (мx, мy) ? Расст(мx, мy, в.x, в.y) / близко : 9f;

    /// <summary>Лежащая часть под курсором — ближняя к глазу.</summary>
    public ЧастьПечи? Под_рукой(float mx, float my)
    {
        ЧастьПечи? какая = null;
        float ближе = float.MinValue;
        foreach (var ч in ВСЕ)
        {
            if (Стоит(ч) || несёт == ч || !В(ПечьИзЧастей.Видно(ч, стоит: false), mx, my, 0.007f))
                continue;
            float z = ПечьИзЧастей.Хват_лёжа(ч).Z;
            if (z > ближе)
                (какая, ближе) = (ч, z);
        }
        return какая;
    }

    /// <summary>Где на поле её взять, чтобы под рукой была она, а не та, что ближе.</summary>
    public (float x, float y) Взять_за(ЧастьПечи ч)
    {
        var (x0, y0, x1, y1) = ПечьИзЧастей.Видно(ч, стоит: false);
        var (лучше_x, лучше_y, до) = ((x0 + x1) / 2, (y0 + y1) / 2, float.MaxValue);
        for (int i = 1; i < 8; i++)
            for (int k = 1; k < 8; k++)
            {
                float мx = x0 + (x1 - x0) * i / 8, мy = y0 + (y1 - y0) * k / 8, д = Math.Abs(i - 4) + Math.Abs(k - 4);
                if (д < до && Под_рукой(мx, мy) == ч)
                    (лучше_x, лучше_y, до) = (мx, мy, д);
            }
        return (лучше_x, лучше_y);
    }

    /// <summary>Криво стоящая часть под курсором — та, что поставлена последней.</summary>
    public ЧастьПечи? Кривая(float mx, float my)
    {
        for (int i = ЧАСТЕЙ - 1; i >= 0; i--)
            if (стоит[i] && криво[i] != 0 && В(ПечьИзЧастей.Видно((ЧастьПечи)i, стоит: true), mx, my, 0.014f))
                return (ЧастьПечи)i;
        return null;
    }

    public int Гайка_под(float mx, float my)
    {
        int лучшая = -1;
        float до = У_ГАЙКИ * (float)Math.Sqrt(лёгкость);
        for (int i = 0; Гайки_ждут && i < ГАЕК; i++)
        {
            var (гx, гy) = Где_гайка(i);
            if (!Прижата(i) && Расст(гx, гy, mx, my) is var д && д < до)
                (лучшая, до) = (i, д);
        }
        return лучшая;
    }

    private static bool В((float x0, float y0, float x1, float y1) р, float mx, float my, float запас)
        => mx > р.x0 - запас && mx < р.x1 + запас && my > р.y0 - запас && my < р.y1 + запас;

    protected override void Шаг(double dt, Ввод в)
    {
        (x, y) = (в.x, в.y);
        for (int i = 0; i < ЧАСТЕЙ; i++)
        {
            встала[i] += dt;
            _назад[i].t = Math.Max(0, _назад[i].t - dt / ВЗЯТЬ);
        }
        берёт = Math.Max(0, берёт - dt / ВЗЯТЬ);
        удар = Math.Max(0, удар - dt / УДАР);
        шатает = Math.Max(0, шатает - dt / 0.7);
        if (в.нажал)
            Нажал(в);
        else if (крутит >= 0)
        {
            if (в.зажата)
                Крутить(dt, в);
            else
                (крутит, _угол) = (-1, null);
        }
        else if (несёт is { } ч && _тянет)
        {
            _держит += dt;
            float до = До_места(ч, в);
            if (Можно(ч) && берёт <= 0 && до <= (в.зажата ? РОВНО : 1f))
                Поставить(ч, в, до);                       // поднёс — встала; отпустил рядом — тоже, но как вышло
            else if (!в.зажата)
            {
                _тянет = false;
                if (_снова || _держит > ЩЕЛЧОК || Расст(_взял_x, _взял_y, в.x, в.y) > СДВИНУЛ)
                    Уронить(ч, в, до);
            }
        }
        if (Всё && !в.зажата)
        {
            if ((_ждёт += dt) >= (криво.Any(к => к != 0) ? ПАУЗА_КРИВО : ПАУЗА))
                Кончить();
        }
        else
            _ждёт = 0;
    }

    private void Нажал(Ввод в)
    {
        if (несёт is { } ч)
        {
            float до = До_места(ч, в);
            if (Можно(ч) && до <= 1f)
                Поставить(ч, в, до);
            else
                (_тянет, _снова, _держит) = (true, true, 0);        // понёс дальше зажатой; отпустит не у места — положит
            return;
        }
        крутит = Гайка_под(в.x, в.y);
        if (крутит >= 0)
        {
            (_угол, _щёлк) = (null, 0);
            return;
        }
        if (Под_рукой(в.x, в.y) is { } лежит)
        {
            (несёт, берёт, _тянет, _снова, _держит) = (лежит, 1, true, false, 0);
            (_взял_x, _взял_y) = (в.x, в.y);
            _назад[(int)лежит].t = 0;
            Звук("взял железо");
        }
        else if (Кривая(в.x, в.y) is { } кривая)
            Подбить_(кривая, в);
    }

    private void Поставить(ЧастьПечи ч, Ввод в, float до)
    {
        int i = (int)ч;
        double мимо_на = Math.Max(0, (до - РОВНО * лёгкость) / Math.Max(0.05, 1 - РОВНО * лёгкость));
        if (Подвела())
            мимо_на = Math.Max(мимо_на, 0.5);              // рука новичка: поставил, а поехало
        double куда = в.x >= Куда(ч).x ? 1 : -1;
        криво[i] = мимо_на < 0.12 ? 0 : куда * Math.Clamp(0.25 + 0.75 * мимо_на, 0, 1);
        (стоит[i], встала[i], несёт, _тянет, _ждёт) = (true, 0, null, false, 0);
        Качнуть();
        bool ровно = криво[i] == 0;
        Отозваться(ровно ? "встала" : "криво", в.x, в.y, ровно ? Вышло.ВЫШЛО : Вышло.ДАЛЬШЕ);
        Звук(ч is ЧастьПечи.РАМА or ЧастьПечи.КОРОБ or ЧастьПечи.КРЫШКА ? "лист встал" : "труба села");
    }

    /// <summary>Не донёс или некуда: легла туда, где лежала. Мимо — только если место для неё было.</summary>
    private void Уронить(ЧастьПечи ч, Ввод в, float до)
    {
        _назад[(int)ч] = (Рука_где(ч), 1);
        (несёт, _тянет) = (null, false);
        if (Можно(ч) && до < 2.2f)
        {
            мимо++;
            Отозваться("мимо", в.x, в.y, Вышло.НЕ_ВЫШЛО);
        }
        Звук("трубой мимо");
    }

    private void Подбить_(ЧастьПечи ч, Ввод в)
    {
        int i = (int)ч;
        криво[i] *= 1 - ПОДБИТЬ;
        if (Math.Abs(криво[i]) < 0.2)
            криво[i] = 0;
        (подбивает, удар, _ждёт) = (ч, 1, 0);
        Качнуть();
        Отозваться("подбил", в.x, в.y, криво[i] == 0 ? Вышло.ВЫШЛО : Вышло.ДАЛЬШЕ);
        Звук("подбил трубу");
    }

    /// <summary>Пока гайки не прижаты, короб на раме ходит от каждого толчка.</summary>
    private void Качнуть()
    {
        if (Стоит(ЧастьПечи.КОРОБ) && !Затянуто)
            шатает = 1;
    }

    private void Крутить(double dt, Ввод в)
    {
        int i = крутит;
        var (гx, гy) = Где_гайка(i);
        if (Расст(в.x, в.y, гx, гy) <= 0.012f || Прижата(i))
            return;                                        // прижал — ключ стоит, пока не отпустит
        double а = Math.Atan2(в.y - гy, в.x - гx);
        if (_угол is double был)
        {
            double d = Угол_между(был, а);                 // y вниз: по часовой — плюс
            if (Math.Abs(d) < 0.8)
            {
                ключ_угол += d;
                double стало = Math.Clamp(тяга[i] + d / (Math.Tau * ОБОРОТОВ), 0, 1);
                if (d > 0 && (_щёлк -= dt) <= 0)
                {
                    Звук("ключ");
                    _подвела = Подвела();
                    _щёлк = 0.2;
                }
                if (стало >= 1 && тяга[i] < 1)
                {
                    Звук("туго");
                    Отозваться("села", гx, гy - 0.05f, Вышло.ВЫШЛО);
                }
                тяга[i] = стало;
            }
        }
        else
            ключ_угол = а;                                 // ключ лёг рукоятью к руке
        _угол = а;
        if (_подвела)
        {
            (_подвела, крутит, _угол) = (false, -1, null);
            соскочил++;
            Отозваться("соскочил", гx, гy - 0.05f, Вышло.НЕ_ВЫШЛО);
            Звук("соскочил");
        }
    }

    // ---- где сейчас каждая часть ----

    /// <summary>Глубина руки: с частью — перед всем, что стоит, у места — на его глубине.</summary>
    private const float РУКА_Z = 0.30f;

    /// <summary>Где рука с частью: всегда под курсором, глубина сходит к месту.</summary>
    private Vector3 Рука_где(ЧастьПечи ч)
    {
        var место = ПечьИзЧастей.Хват_над_местом(ч);
        var (мx, мy) = Куда(ч);
        float к = Можно(ч) ? Math.Clamp(1f - (Расст(мx, мy, x, y) / близко - 0.5f) / 1.5f, 0f, 1f) : 0f;
        к = к * к * (3f - 2f * к);
        var т = ПечьИзЧастей.На_луче(x, y, РУКА_Z + (место.Z - РУКА_Z) * к);
        if (берёт > 0)
            т = Vector3.Lerp(ПечьИзЧастей.Хват_лёжа(ч), т, Плавно(1 - берёт));
        // низ части — не под полом: рука опустилась — часть легла на него
        float низ = т.Y - (ПечьИзЧастей.За_что(ч).где.Y - ПечьИзЧастей.Рамка(ч).мин.Y) * ПечьИзЧастей.МЕРА;
        return низ < ПечьИзЧастей.ПОЛ ? т with { Y = т.Y + ПечьИзЧастей.ПОЛ - низ } : т;
    }

    private static float Плавно(double t)
    {
        float к = (float)Math.Clamp(t, 0, 1);
        return к * к * (3f - 2f * к);
    }

    /// <summary>Как встать модели этой части сейчас.</summary>
    public ВещиНаДоске.Место Где(ЧастьПечи ч)
    {
        int i = (int)ч;
        var (хват, _, _) = ПечьИзЧастей.За_что(ч);
        var лежит = ПечьИзЧастей.Как_лежит(ч);
        if (несёт == ч)
            return ПечьИзЧастей.Поставить(Quaternion.Slerp(лежит, Quaternion.Identity, Плавно(1 - берёт)), хват, Рука_где(ч));
        if (!стоит[i])
        {
            float назад = Плавно(_назад[i].t);
            return ПечьИзЧастей.Поставить(Quaternion.Slerp(лежит, Quaternion.Identity, назад), хват,
                                          Vector3.Lerp(ПечьИзЧастей.Хват_лёжа(ч), _назад[i].откуда, назад));
        }
        // села с ходу: последние сантиметры — рывком вниз
        float осталось = (float)Math.Clamp(1 - встала[i] / СЕСТЬ, 0, 1);
        var над = Vector3.UnitY * ((ПечьИзЧастей.Хват_над_местом(ч) - ПечьИзЧастей.Стоя(хват)).Y * осталось * осталось);
        float к = (float)криво[i];
        var м = ч switch
        {
            // дверцу надел на штыри открытой — закрылась сама; криво — висит на одной петле
            ЧастьПечи.ДВЕРЦА => (как: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -0.09f * Math.Abs(к))
                                      * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -1.05f * (1f - Плавно((встала[i] - СЕСТЬ) / 0.5)) - 0.22f * Math.Abs(к)),
                                 вокруг: new Vector3(ПечьИзЧастей.ПЕТЛЯ_X, 0.58f, ПечьИзЧастей.ПЕТЛЯ_Z)),
            ЧастьПечи.ТРУБА => (как: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -0.11f * к), вокруг: new Vector3(0.12f, 0.80f, -0.10f)),
            ЧастьПечи.РЕШЁТКА => (как: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -0.10f * к), вокруг: new Vector3(0f, 0.33f, 0f)),
            _ => (как: Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.12f * к), вокруг: new Vector3(0f, ПечьИзЧастей.Рамка(ч).мин.Y, 0f)),
        };
        if (шатает > 0 && ч != ЧастьПечи.РАМА)
            м.как = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.022f * (float)(шатает * шатает) * MathF.Sin((float)(1 - шатает) * 26f)) * м.как;
        return ПечьИзЧастей.Поставить(м.как, м.вокруг, ПечьИзЧастей.Стоя(м.вокруг) + над);
    }

    /// <summary>Рука: на части за край; у гайки — на ключе (его ставит узел); пустая — над полом под курсором.</summary>
    public КистьНаДоске? Рука()
    {
        const float М = 0.74f;
        if (несёт is { } ч)
        {
            var (где, вдоль, р) = ПечьИзЧастей.За_что(ч);
            var м = Где(ч);
            var ось = Vector3.Normalize(м.Точка(где + вдоль) - м.Точка(где));
            return РукаСценки.Обхватить(м.Точка(где), ось, РукаСценки.У_СТЕНЫ, М, р * ПечьИзЧастей.МЕРА);
        }
        if (удар > 0 && подбивает is { } бьют)
            return РукаСценки.Кулаком(ПечьИзЧастей.На_луче(x, y, ПечьИзЧастей.Стоя(ПечьИзЧастей.За_что(бьют).где).Z + 0.02f), new Vector2(-0.5f, 0.4f),
                                      MathF.Sin(MathF.PI * (float)удар));
        return С_ключом ? null : РукаСценки.Встать(Ладонь(), Vector3.UnitY, РукаСценки.У_СТЕНЫ, М, Кисть.ПОКОЙ);
    }

    /// <summary>Пустая рука под курсором — не ниже пола.</summary>
    private Vector3 Ладонь()
    {
        var т = ПечьИзЧастей.На_луче(x, y, 0.21f);
        return т with { Y = MathF.Max(т.Y, ПечьИзЧастей.ПОЛ + 0.055f) };
    }

    /// <summary>Ключ: середина кольца на доске и куда рукоять (поле). Надет — на гайке, нет — под курсором.</summary>
    public (Vector3 где, float dx, float dy) Ключ()
    {
        if (крутит >= 0)
        {
            var г = ПечьИзЧастей.Гайка(крутит, тяга[крутит]);
            return (г, (float)Math.Cos(ключ_угол), (float)Math.Sin(ключ_угол));
        }
        var т = ПечьИзЧастей.На_луче(x, y, ПечьИзЧастей.Гайка(0, 0).Z + 0.02f);
        return (т with { Y = MathF.Max(т.Y, ПечьИзЧастей.ПОЛ + 0.02f) }, ВещиНаДоске.КЛЮЧ_ПОКОЙ_X, ВещиНаДоске.КЛЮЧ_ПОКОЙ_Y);
    }
}
