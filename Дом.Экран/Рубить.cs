// Рубка дров во дворе (24.12.2026, пересмотр мини-игр, 3.7; автор: «топором на улице
// рубят поленья и деревья, когда собирают ресурсы»). Две сценки, жест один — щелчок.
//
// `Рубить` — дерево стоит в снегу. Щелчок по стволу — удар топором туда, куда щёлкнул:
// остаётся зарубка. Бьёшь в неё снова — глубже и шире; бьёшь мимо — рядом появляется
// другая, и всё сначала. Две трети ствола — трещит, кренится и падает.
//
// `Колоть` — чурбак стоит на колоде. Щёлкнул по нему — топор сверху: по середине колется
// разом, по краю только трескается, с сучком держится до второго удара. Половины
// падают в снег, герой ставит следующий.
//
// Любой удар по дереву приближает конец, срока нет: никто не гонит.

using System.Numerics;

namespace Дом.Экран;

public sealed class Рубить : Сценка
{
    // оси доски сценки — как у `Ломать`: x — вправо, y — вверх, z — к зрителю
    /// <summary>Радиус ствола и где он выходит из снега.</summary>
    public const float СТВОЛ = 0.13f, СНЕГ = -0.47f;
    public const float X = -0.17f;
    /// <summary>Докуда достаёт топор: ниже — снег, выше — не замахнуться.</summary>
    public const float НИЗКО = -0.33f, ВЫСОКО = 0.16f;
    /// <summary>С какой стороны рубят — туда же и упадёт.</summary>
    public static readonly Vector3 СБОКУ = Vector3.Normalize(new(0.80f, 0, 0.60f));
    /// <summary>Насколько глубоко надо зарубить (м): дальше не держит.</summary>
    public const float ГЛУБОКО = 0.175f;
    /// <summary>Ударов в одну зарубку; сколько зарубок помнит ствол.</summary>
    public const int УДАРОВ = 9, ЗАРУБОК = 6;
    /// <summary>Ближе этого к зарубке — попал в неё; мимо ствола, но рядом — всё равно по нему.</summary>
    public const float ПОПАЛ = 0.07f, РЯДОМ = 0.13f;
    public const double УДАР = 0.56, ВВЕРХ = 0.46, ВНИЗ = 0.62, НАГОТОВЕ = 0.75;
    /// <summary>С какой доли глубины трещит; сколько секунд падает и ещё — пока оседает снег.</summary>
    public const double ТРЕЩИТ = 0.7, ПАДАЕТ = 1.25, ПОСЛЕ = 0.9;

    public sealed class Зарубка
    {
        public float y;
        public int ударов;
        public double доля => Math.Min(1.0, (double)ударов / УДАРОВ);
        /// <summary>Глубина от коры и полувысота раствора (м).</summary>
        public float глубина => (float)доля * ГЛУБОКО;
        public float раствор => 0.022f + 0.075f * (float)доля;
    }

    private readonly List<Зарубка> _зарубки = new();
    public IReadOnlyList<Зарубка> зарубки => _зарубки;
    public int ударов { get; private set; }
    public bool занят { get; private set; }
    public double взмах { get; private set; } = НАГОТОВЕ;
    public Vector3 цель { get; private set; } = new(X + СТВОЛ, -0.1f, 0.12f);
    /// <summary>Которая зарубка перерублена — по ней ствол и сломился.</summary>
    public Зарубка? перерублен { get; private set; }
    /// <summary>0 — стоит, 1 — лёг.</summary>
    public double упало => перерублен is null ? 0 : Math.Min(1.0, _падает / ПАДАЕТ);
    /// <summary>На сколько ствол отклонён в сторону зарубки (рад): крен, качка от удара, падение.</summary>
    public float крен
        => перерублен is null ? 0.022f * (float)(глубже * глубже) + _качка
         : 0.03f + 1.55f * MathF.Pow((float)упало, 2.4f);

    private (float x, float y)? _щёлкнул;
    private bool _по_стволу, _трещало;
    private double _фаза, _с_замаха, _падает;
    private float _качка, _ход;

    public Рубить(string слово, int зерно, double лёгкость) : base(слово, БЕЗ_СРОКА, зерно, лёгкость) { }

    public override string Подсказка => "щёлкай по стволу — рубит туда, куда щёлкнул";

    /// <summary>Самая глубокая зарубка — от нуля до единицы.</summary>
    public double глубже => _зарубки.Count == 0 ? 0 : _зарубки.Max(з => з.доля);
    public override double сделано => упало >= 1 ? 1.0 : 0.98 * глубже;
    /// <summary>Сколько ударов легло в дело: все в одну зарубку — единица.</summary>
    public override double качество => Доля(сделано * (ударов == 0 ? 1.0 : Math.Min(1.0, (double)УДАРОВ / ударов)));

    /// <summary>Точка ствола, куда смотрит щелчок поля; null — мимо дерева.</summary>
    public Vector3? Под(float x, float y)
    {
        // луч из глаза камеры — в плоскость перед стволом
        var луч = new Vector3(x - ШИРИНА / 2, 0.5f - y, 0) - Ломать.ГЛАЗ;
        var т = Ломать.ГЛАЗ + луч * ((СТВОЛ - Ломать.ГЛАЗ.Z) / луч.Z);
        if (MathF.Abs(т.X - X) > СТВОЛ + РЯДОМ * MathF.Min(1.5f, (float)лёгкость))
            return null;
        return На_стволе(Math.Clamp(т.Y, НИЗКО, ВЫСОКО));
    }

    /// <summary>Куда входит лезвие на этой высоте: кора, а в зарубке — её дно.</summary>
    public Vector3 На_стволе(float y)
    {
        float глубина = 0;
        foreach (var з in _зарубки)
            глубина = MathF.Max(глубина, з.глубина * (1 - MathF.Abs(y - з.y) / з.раствор));
        return new Vector3(X, y, 0) + СБОКУ * (СТВОЛ - глубина);
    }

    /// <summary>Где зарубка на поле (показ, проба); нет её — где рубить.</summary>
    public (float x, float y) Где()
        => Ломать.На_поле(new Vector3(X, _зарубки.Count == 0 ? -0.12f : _зарубки.MaxBy(з => з.ударов)!.y, СТВОЛ));

    protected override void Шаг(double dt, Ввод в)
    {
        if (в.нажал && перерублен is null)
            _щёлкнул = (в.x, в.y);
        for (int к = 0; к < 4; к++)                   // ствол дрожит от удара
        {
            _ход += (-900f * _качка - 9f * _ход) * (float)dt / 4;
            _качка += _ход * (float)dt / 4;
        }
        if (занят)
            Бить(dt);
        if (перерублен is not null)
        {
            Падать(dt);
            if (!занят)
                взмах += (НАГОТОВЕ - взмах) * Math.Min(1.0, dt * 6);
            return;
        }
        if (занят)
            return;
        взмах += (НАГОТОВЕ - взмах) * Math.Min(1.0, dt * 9);
        var под = Под(в.x, в.y);
        цель = под ?? new Vector3(в.x - ШИРИНА / 2, 0.5f - в.y, СТВОЛ);
        if (_щёлкнул is not { } щ)
            return;
        _щёлкнул = null;
        под = Под(щ.x, щ.y);
        _по_стволу = под is not null;
        цель = под ?? new Vector3(щ.x - ШИРИНА / 2, 0.5f - щ.y, СТВОЛ);
        (занят, _фаза, _с_замаха) = (true, 0, взмах);
    }

    private void Бить(double dt)
    {
        double было = _фаза;
        _фаза += dt / УДАР;
        взмах = _фаза < ВВЕРХ ? _с_замаха + (1.0 - _с_замаха) * Math.Sin(_фаза / ВВЕРХ * Math.PI / 2)
              : _фаза < ВНИЗ ? 1.0 - Math.Pow((_фаза - ВВЕРХ) / (ВНИЗ - ВВЕРХ), 2)
              : 0.35 * (_фаза - ВНИЗ) / (1 - ВНИЗ);
        if (было < ВНИЗ && _фаза >= ВНИЗ && _по_стволу)
            Удар();
        if (_фаза >= 1)
            занят = false;
    }

    private void Удар()
    {
        ударов++;
        float y = цель.Y;
        double ближе = ПОПАЛ * Math.Min(1.6, лёгкость);
        var з = _зарубки.OrderBy(к => MathF.Abs(к.y - y)).FirstOrDefault();
        bool новая = з is null || (_зарубки.Count < ЗАРУБОК && MathF.Abs(з.y - y) > Math.Max(ближе, з.раствор));
        if (новая)
            _зарубки.Add(з = new Зарубка { y = y });
        з!.ударов++;
        _ход += 0.35f;
        цель = На_стволе(новая ? y : з.y + (y - з.y) * 0.4f);
        var (px, py) = Ломать.На_поле(цель);
        if (з.доля >= 1)
        {
            перерублен = з;
            _щёлкнул = null;
            Звук("дерево трещит");
            Отозваться("пошло", px, py, Вышло.ВЫШЛО);
            return;
        }
        if (з.доля >= ТРЕЩИТ && !_трещало)
        {
            _трещало = true;
            Звук("дерево скрипит");
        }
        else
            Звук("топором по дереву");
        Отозваться(новая ? "зарубка" : "глубже", px, py, новая && ударов > 1 ? Вышло.ДАЛЬШЕ : Вышло.ВЫШЛО);
    }

    private void Падать(double dt)
    {
        double было = _падает;
        _падает += dt;
        if (было < ПАДАЕТ && _падает >= ПАДАЕТ)
        {
            Звук("дерево упало");
            Отозваться("легло", 1.3f, 0.85f, Вышло.ВЫШЛО);
        }
        if (_падает >= ПАДАЕТ + ПОСЛЕ)
            Кончить();
    }
}

public sealed class Колоть : Сценка
{
    /// <summary>Чурбак и колода: где стоят (поле), радиусы, высоты (м).</summary>
    public const float ЦX = 0.8f, ЦY = 0.52f, Р = 0.115f, ВЫС = 0.19f, КОЛОДА_Р = 0.185f, КОЛОДА = 0.13f;
    public const float ВЕРХ = КОЛОДА + ВЫС;
    public const int ЧУРБАКОВ = 5;
    /// <summary>Ближе этого к середине (в радиусах) — колется разом; рядом с чурбаком — по краю.</summary>
    public const float СЕРЕДИНА = 0.5f, РЯДОМ = 0.10f;
    public const double УДАР = 0.6, ВВЕРХ = 0.46, ВНИЗ = 0.62, НАГОТОВЕ = 0.75, СТАВИТ = 0.55, ЛЕТИТ = 0.42, ПОСЛЕ = 0.7;
    public const double ПО_КРАЮ = 0.5, С_СУЧКОМ = 1.6;

    /// <summary>Полено: место середины и поворот чурбака (Y — вдоль волокна), <paramref name="сторона"/> +1 — правое.</summary>
    public readonly record struct Кусок(int чурбак, int сторона, Vector3 центр, Quaternion поворот);

    /// <summary>У каких чурбаков сучок: одним ударом не взять.</summary>
    public readonly bool[] сучок;
    /// <summary>Который на колоде; <see cref="ЧУРБАКОВ"/> — все расколоты.</summary>
    public int номер { get; private set; }
    /// <summary>0 — ещё в снегу, 1 — стоит на колоде.</summary>
    public double ставит { get; private set; } = 1;
    public double набито { get; private set; }
    /// <summary>Трещина на чурбаке: где (от середины, м) и насколько раскрылась.</summary>
    public float трещина_x { get; private set; }
    public double трещина => номер < ЧУРБАКОВ ? Math.Min(1.0, набито / Крепость(номер)) : 0;
    public int ударов { get; private set; }
    public bool занят { get; private set; }
    public double взмах { get; private set; } = НАГОТОВЕ;
    public Vector3 цель { get; private set; } = new(0, 0.5f - ЦY, ВЕРХ);
    /// <summary>Лезвие прошло чурбак насквозь — топор в колоде.</summary>
    public bool насквозь { get; private set; }

    private readonly double[] _летит = Enumerable.Repeat(-1.0, ЧУРБАКОВ).ToArray();
    private readonly Quaternion[,] _лежит = new Quaternion[ЧУРБАКОВ, 2];
    private (float x, float y)? _щёлкнул;
    private int _куда;                                // 1 — по чурбаку, 0 — мимо
    private double _фаза, _с_замаха, _после, _надо;

    public Колоть(string слово, int зерно, double лёгкость) : base(слово, БЕЗ_СРОКА, зерно, лёгкость)
    {
        сучок = new bool[ЧУРБАКОВ];
        сучок[1 + (int)(ген.Д() * (ЧУРБАКОВ - 1)) % (ЧУРБАКОВ - 1)] = true;          // первый — чистый: понять, как колется
        for (int i = 0; i < ЧУРБАКОВ; i++)
        {
            _надо += сучок[i] ? 2 : 1;
            for (int с = 0; с < 2; с++)
                _лежит[i, с] = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)ген.Д(-0.5, 0.5));
        }
    }

    public override string Подсказка => "щёлкай по полену — топор бьёт туда, куда щёлкнул";

    public double Крепость(int i) => сучок[i] ? С_СУЧКОМ : 1.0;
    public override double сделано => (номер + (номер < ЧУРБАКОВ ? 0.9 * трещина : 0)) / ЧУРБАКОВ;
    public override double качество => Доля(сделано * (ударов == 0 ? 1.0 : Math.Min(1.0, _надо / ударов)));

    /// <summary>Где ждёт своей очереди чурбак <paramref name="i"/> — за колодой, рядком в снегу.</summary>
    public static Vector3 Ждёт(int i) => new(-0.42f + 0.26f * (i - 1) + (i % 2 == 0 ? 0.03f : 0f), 0.47f + (i % 2 == 0 ? 0.05f : 0f), ВЫС * 0.42f);

    /// <summary>Середина чурбака сейчас: в снегу, в руках или на колоде.</summary>
    public Vector3 Чурбак(int i)
    {
        var стоит = new Vector3(ЦX - ШИРИНА / 2, 0.5f - ЦY, КОЛОДА + ВЫС / 2);
        if (i != номер || ставит >= 1)
            return i == номер ? стоит : Ждёт(i);
        float t = (float)(ставит * ставит * (3 - 2 * ставит));
        return Vector3.Lerp(Ждёт(i), стоит, t) + new Vector3(0, 0, 0.16f * MathF.Sin(MathF.PI * t));
    }

    /// <summary>Расколотые половины: летят от колоды и лежат в снегу.</summary>
    public IEnumerable<Кусок> Поленья()
    {
        for (int i = 0; i < ЧУРБАКОВ; i++)
            if (_летит[i] >= 0)
                for (int с = -1; с <= 1; с += 2)
                    yield return new Кусок(i, с, Место(i, с), Поворот(i, с));
    }

    private float Т(int i) => (float)Math.Clamp(_летит[i] / ЛЕТИТ, 0.0, 1.0);

    /// <summary>Своё место в куче по эту сторону колоды: три внизу, два сверху.</summary>
    public static Vector3 В_куче(int i, int сторона)
    {
        float y = i < 3 ? 0.22f - 0.235f * i : 0.10f - 0.235f * (i - 3);
        return new Vector3(сторона * (0.47f + 0.035f * (i % 2)), y, i < 3 ? 0.085f : 0.185f);
    }

    private Vector3 Место(int i, int сторона)
    {
        float t = Т(i);
        var от = new Vector3(ЦX - ШИРИНА / 2, 0.5f - ЦY, КОЛОДА + ВЫС / 2);
        var м = Vector3.Lerp(от, В_куче(i, сторона), t);
        м.Z = от.Z + (В_куче(i, сторона).Z - от.Z) * t * t + 0.05f * MathF.Sin(MathF.PI * t);
        return м;
    }

    private Quaternion Поворот(int i, int сторона)
    {
        // стоял (Y модели — вверх по Z доски), валится наружу — и лёг: волокном поперёк поля
        var стоя = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2);
        var лёжа = _лежит[i, (сторона + 1) / 2] * Quaternion.CreateFromAxisAngle(Vector3.UnitY, сторона * MathF.PI / 2) * стоя;
        return Quaternion.Slerp(стоя, лёжа, Т(i));
    }

    /// <summary>Куда щёлкать: середина того, что на колоде.</summary>
    public (float x, float y) Где() => (ЦX, ЦY);

    protected override void Шаг(double dt, Ввод в)
    {
        for (int i = 0; i < ЧУРБАКОВ; i++)
        {
            if (_летит[i] < 0)
                continue;
            if (_летит[i] < ЛЕТИТ && _летит[i] + dt >= ЛЕТИТ)
                Звук("полено упало");
            _летит[i] += dt;
        }
        if (в.нажал && номер < ЧУРБАКОВ)
            _щёлкнул = (в.x, в.y);
        if (занят)
            Бить(dt);
        else
        {
            взмах += (НАГОТОВЕ - взмах) * Math.Min(1.0, dt * 8);
            цель = new Vector3(в.x - ШИРИНА / 2, 0.5f - в.y, ВЕРХ);
        }
        if (номер >= ЧУРБАКОВ)
        {
            if ((_после += dt) >= ПОСЛЕ + ЛЕТИТ)
                Кончить();
            return;
        }
        if (ставит < 1)
        {
            if (!занят && (ставит = Math.Min(1.0, ставит + dt / СТАВИТ)) >= 1)
                Звук("поставил полено");
            return;
        }
        if (занят || _щёлкнул is not { } щ)
            return;
        _щёлкнул = null;
        float dx = щ.x - ЦX, dy = щ.y - ЦY, r = MathF.Sqrt(dx * dx + dy * dy);
        _куда = r <= Р + РЯДОМ * MathF.Min(1.5f, (float)лёгкость) ? 1 : 0;
        if (_куда == 1 && r > Р * 0.86f)
            (dx, dy) = (dx * Р * 0.86f / r, dy * Р * 0.86f / r);          // рядом с чурбаком — по краю
        цель = new Vector3(ЦX + dx - ШИРИНА / 2, 0.5f - ЦY - dy, ВЕРХ);
        насквозь = false;
        (занят, _фаза, _с_замаха) = (true, 0, взмах);
    }

    private void Бить(double dt)
    {
        double было = _фаза;
        _фаза += dt / УДАР;
        взмах = _фаза < ВВЕРХ ? _с_замаха + (1.0 - _с_замаха) * Math.Sin(_фаза / ВВЕРХ * Math.PI / 2)
              : _фаза < ВНИЗ ? 1.0 - Math.Pow((_фаза - ВВЕРХ) / (ВНИЗ - ВВЕРХ), 2)
              : 0.35 * Math.Max(0, _фаза - 0.8) / 0.2;
        if (было < ВНИЗ && _фаза >= ВНИЗ)
            Удар();
        if (_фаза >= 1)
            (занят, насквозь) = (false, false);
    }

    private void Удар()
    {
        var (x, y) = (цель.X + ШИРИНА / 2, 0.5f - цель.Y);
        ударов++;
        if (_куда == 0)
        {
            Звук("топор в снег");
            Отозваться("мимо", x, y, Вышло.НЕ_ВЫШЛО);
            return;
        }
        float dx = x - ЦX;
        double сила = MathF.Abs(dx) <= Р * СЕРЕДИНА * (float)Math.Min(1.6, лёгкость) ? 1.0 : ПО_КРАЮ;
        трещина_x = набито <= 0 ? dx : (трещина_x + dx) / 2;
        набито += сила;
        if (набито < Крепость(номер) - 1e-9)
        {
            Звук("полено треснуло");
            Отозваться("треснуло", x, y, Вышло.ДАЛЬШЕ);
            return;
        }
        насквозь = true;
        _летит[номер] = 0;
        номер++;
        (набито, трещина_x) = (0, 0);
        if (номер < ЧУРБАКОВ)
            ставит = 0;
        Звук("полено раскололось");
        Отозваться("раскололось", x, y, Вышло.ВЫШЛО);
    }
}
