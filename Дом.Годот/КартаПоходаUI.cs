// Карта вместо полоски дороги (правка автора 23.12.2026). Лист — печатный план
// района, старый и сложенный вчетверо (`карта/лист.png`, рисует
// `конвейер/карта_кодом.py`; 24.12: «антуражней, под стать игре»); поверх — рука
// героя: подписи мест, о которых он знает, путь красным карандашом по улицам,
// пройденное — гуще, и канцелярская кнопка идёт по нему. Что где лежит —
// `Дом.Экран.КартаПохода`; доля дороги — у шкалы дела (`ДелоUI.доля`), сама шкала
// под картой не видна.
//
// С 01.01.2027 лист лежит под наклоном и дома на нём объёмные (автор: «сделаем ее 3D»): их снимает `МакетКарты`, а здесь
// всё, что поверх, — рука героя, — ложится по тому же наклону (`Дом.Экран.НаклонКарты`). Страница двора — ровно, как была.

using System.Linq;
using Godot;
using Дом.Экран;
using Точка = Дом.Экран.КартаПохода.Точка;

namespace Дом.Годот;

public partial class КартаПоходаUI : Control
{
    private const string ПАПКА = "res://карта/";
    /// <summary>Стол под листом.</summary>
    public static readonly Color СТОЛ = new(0.025f, 0.024f, 0.027f);

    private static readonly Color ТУШЬ = new("#2b2620"), КРАСНЫЙ = new("#a3271d"), РУЧКА = new("#22284a");
    private static readonly Dictionary<string, Texture2D?> _листы = new(System.StringComparer.Ordinal);

    private static Texture2D? Лист(string имя)
    {
        if (!_листы.TryGetValue(имя, out var т))
            _листы[имя] = т = ResourceLoader.Exists(ПАПКА + имя + ".png") ? GD.Load<Texture2D>(ПАПКА + имя + ".png") : null;
        return т;
    }

    private IReadOnlyList<Точка> _путь = System.Array.Empty<Точка>();
    private IReadOnlyList<(Точка от, Точка до, double доля)> _штрихи = System.Array.Empty<(Точка, Точка, double)>();
    private IReadOnlyList<(КартаПохода.Место место, КартаПохода.Знание знание)> _места = System.Array.Empty<(КартаПохода.Место, КартаПохода.Знание)>();
    private string _слово = "", _внизу = "";
    private double _от, _до, _доля, _качка;

    /// <summary>Куда идём (id похода) — для проб.</summary>
    public string куда { get; private set; } = "";

    /// <summary>Сколько пути от дома пройдено — для проб.</summary>
    public double где => _от + (_до - _от) * _доля;

    public override void _Ready()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var стол = new ColorRect { Color = СТОЛ, MouseFilter = MouseFilterEnum.Ignore, ShowBehindParent = true };
        AddChild(стол);
        стол.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_макет);
        Resized += () => { if (Visible) Снять_макет(); };
    }

    private readonly МакетКарты _макет = new();
    private НаклонКарты _наклон;

    /// <summary>Доля экрана под листом; ниже — слова.</summary>
    private const float КАРТА = 0.90f;

    /// <summary>Поставить лист под этот экран, выкрасить дома по отметкам и снять макет.</summary>
    private void Снять_макет()
    {
        _наклон = НаклонКарты.Подогнать(Size.X, Size.Y * КАРТА);
        _макет.Снять(_наклон, д => _дома.FirstOrDefault(х => д.место == $"{х.квартал}/{х.номер}") is { } х ? (х.вид, х.есть.Count + х.помню.Count > 0) : (null, false));
        QueueRedraw();
    }

    /// <summary>Развернуть: путь к месту <paramref name="id"/>, метка идёт от доли
    /// <paramref name="от"/> до <paramref name="до"/> (домой — от единицы к нулю).</summary>
    public void Показать(string id, string слово, string внизу, double от, double до,
                         IReadOnlyList<(КартаПохода.Место, КартаПохода.Знание)> места, string? из = null)
    {
        листом = false;
        куда = id;
        _путь = КартаПохода.Путь(id, из);          // от нового жилья — от него (`Дом.Ядро.Жильё`)
        if (_путь.Count < 2)
            return;
        _штрихи = КартаПохода.Пунктир(_путь);
        _места = места;
        (_слово, _внизу, _от, _до, _доля) = (слово, внизу, от, до, 0);
        Visible = true;
        Снять_макет();
    }

    public void Убрать()
    {
        Visible = false;
        куда = "";
        листом = false;
        (_внизу_выбора, _выбран) = (null, -1);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    // ---------- лист в руках: без дороги, с отметками героя ----------

    private string _квартал_имя = "";
    private IReadOnlyList<ДомЛиста> _двор = System.Array.Empty<ДомЛиста>();
    private readonly HashSet<string> _кварталы = new(System.StringComparer.Ordinal);
    private static readonly Color КАРАНДАШ = new("#7b7568"), СТРАНИЦА = new("#e4dcc4");
    private static readonly Font ПОЧЕРК = new SystemFont { FontNames = new[] { "Segoe Print", "Comic Sans MS" }, FontWeight = 700 };

    /// <summary>Карту держат в руках (взяли из ниши), а не идут по ней.</summary>
    public bool листом { get; private set; }

    /// <summary>Щёлкнули по отмеченному кварталу.</summary>
    public System.Action<string>? Выбран { get; set; }

    /// <summary>Развернуть карту из ниши: места, кварталы с отметками и страница одного из них.</summary>
    public void Показать_лист(IReadOnlyList<(КартаПохода.Место, КартаПохода.Знание)> места, IReadOnlyList<string> кварталы,
                              IReadOnlyList<ДомНаКарте> дома, string имя, IReadOnlyList<ДомЛиста> двор, string внизу)
    {
        листом = true;
        куда = "";
        _путь = System.Array.Empty<Точка>();
        (_места, _квартал_имя, _двор, _дома, _слово, _внизу) = (места, имя, двор, дома, "", внизу);
        (_пункты, _внизу_выбора, _выбран) = (System.Array.Empty<ДорогаНаКарте>(), null, -1);
        _кварталы.Clear();
        _кварталы.UnionWith(кварталы);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = true;
        Снять_макет();
    }

    public override void _GuiInput(InputEvent e)
    {
        if (выбирают)
        {
            Выбор_мышью(e);
            return;
        }
        if (!листом || e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } щ || _м <= 0)
            return;
        foreach (string к in _кварталы)
            if ((КартаПохода.Обвод(к).центр - _наклон.Лист(щ.Position.X, щ.Position.Y)).Длина < КартаПохода.Обвод(к).ш)
            {
                Выбран?.Invoke(к);
                break;
            }
    }

    private const float СТР_X = 93, СТР_Y = 9, СТР_Ш = 63, СТР_В = 92;

    private void Почерком(string текст, float x, float y, float кегль, Color цвет, float ширина = -1)
        => DrawString(ПОЧЕРК, Т(new Точка(x, y)), текст, HorizontalAlignment.Left, ширина < 0 ? -1 : ширина * М(new Точка(x, y)),
                      Mathf.Max(8, Mathf.RoundToInt(кегль * М(new Точка(x, y)))), цвет);

    private void Черта(float x0, float y0, float x1, float y1, Color цвет, float толщина = 0.28f)
        => DrawLine(Т(new Точка(x0, y0)), Т(new Точка(x1, y1)), цвет, толщина * М(new Точка(x0, y0)), true);

    private void Рамка(float x0, float y0, float x1, float y1, Color цвет, float толщина = 0.28f)
    {
        // от руки: углы чуть не сходятся
        Черта(x0 - 0.3f, y0, x1 + 0.2f, y0 + 0.15f, цвет, толщина);
        Черта(x1, y0 - 0.2f, x1 + 0.1f, y1 + 0.3f, цвет, толщина);
        Черта(x1 + 0.3f, y1, x0 - 0.1f, y1 - 0.15f, цвет, толщина);
        Черта(x0, y1 + 0.2f, x0 + 0.1f, y0 - 0.3f, цвет, толщина);
    }

    /// <summary>Страница из тетради: двор планом и дома, куда входят, — квартирами.</summary>
    private void Страница_квартала()
    {
        var угол = Т(new Точка(СТР_X, СТР_Y));
        var размер = new Vector2(СТР_Ш, СТР_В) * _м;
        DrawRect(new Rect2(угол + Vector2.One * 0.9f * _м, размер), new Color(0, 0, 0, 0.4f));
        DrawRect(new Rect2(угол, размер), СТРАНИЦА);
        for (float д = 3.2f; д < СТР_В; д += 3.2f)
            Черта(СТР_X, СТР_Y + д, СТР_X + СТР_Ш, СТР_Y + д, new Color(0.36f, 0.5f, 0.62f, 0.16f), 0.1f);
        for (float д = 3.2f; д < СТР_Ш; д += 3.2f)
            Черта(СТР_X + д, СТР_Y, СТР_X + д, СТР_Y + СТР_В, new Color(0.36f, 0.5f, 0.62f, 0.16f), 0.1f);
        Почерком(_квартал_имя, СТР_X + 4, СТР_Y + 6.2f, 4.0f, РУЧКА);
        Черта(СТР_X + 4, СТР_Y + 7.4f, СТР_X + 26, СТР_Y + 7.1f, РУЧКА);

        // двор сверху: первый дом — напротив, вход внизу
        const float К = 0.72f;
        float cx = СТР_X + СТР_Ш / 2, cy = СТР_Y + 15;
        foreach (var м in ПланДвора.Места(_двор.Count))
        {
            var с = ПланДвора.След(м);
            float край = ПланДвора.БОК + ПланДвора.ВГЛУБЬ;
            var (x0, x1) = (cx + Mathf.Max(с.x0, -край) * К, cx + Mathf.Min(с.x1, край) * К);
            var (y0, y1) = (cy + с.z0 * К, cy + с.z1 * К);
            var дом = _двор[м.номер - 1].сам;
            var цвет = дом.прошлое ? КАРАНДАШ : РУЧКА;
            Рамка(x0, y0, x1, y1, цвет, 0.34f);
            var (сx, сy) = ((x0 + x1) / 2, (y0 + y1) / 2);
            Почерком(м.номер.ToString(System.Globalization.CultureInfo.InvariantCulture), сx - 0.9f, сy + 1.2f, 3.2f, цвет);
            if (дом.слово.Length == 0)
                continue;
            for (float д = 0.12f; д < 1f; д += 0.22f)               // закрыт — заштрихован
                Черта(x0, y0 + (y1 - y0) * д, x1, Mathf.Max(y0, y0 + (y1 - y0) * д - (x1 - x0) * 0.6f), new Color(цвет, 0.35f), 0.2f);
            // справа — вплотную к своей стене: короткое слово липло к слову дома напротив
            float слово_ш = ПОЧЕРК.GetStringSize(дом.слово, fontSize: Mathf.Max(8, Mathf.RoundToInt(2.3f * _м))).X / _м;
            Почерком(дом.слово, м.x < 0 ? x1 + 0.6f : x0 - 0.6f - слово_ш, сy + 1.0f, 2.3f, цвет);
        }

        // дома, в которые входят: лицом, квартиры по этажам
        var входят = _двор.Where(д => д.квартиры.Any(к => !к.Пусто)).ToList();
        bool раньше = _двор.Any(д => д.сам.прошлое || д.квартиры.Any(к => к.прошлое));
        float верх = cy + ПланДвора.ДЛИНА * К + 5, ширина = Mathf.Min(27.5f, (СТР_Ш - 6) / Mathf.Max(1, входят.Count) - 2);
        for (int i = 0; i < входят.Count; i++)
        {
            float x = СТР_X + 3 + i * (ширина + 2.5f), ряд = 9.6f, полш = ширина / 2;
            Почерком($"дом {входят[i].номер}", x, верх - 1, 2.6f, РУЧКА);
            int этажей = входят[i].квартиры.Count / 2;
            foreach (var кв in входят[i].квартиры)
            {
                int этаж = (кв.номер + 1) / 2;
                float x0 = x + (кв.номер % 2 == 0 ? полш : 0), y0 = верх + (этажей - этаж) * ряд;
                var цвет = кв.прошлое ? КАРАНДАШ : РУЧКА;
                Рамка(x0, y0, x0 + полш, y0 + ряд, new Color(РУЧКА, 0.55f), 0.2f);
                Почерком(кв.номер.ToString(System.Globalization.CultureInfo.InvariantCulture), x0 + 0.5f, y0 + 2.2f, 1.9f, new Color(РУЧКА, 0.7f));
                if (кв.обыскано > 0 && кв.обыскано < кв.всего)
                    Почерком($"{кв.обыскано}/{кв.всего}", x0 + полш - (кв.всего > 9 ? 4.9f : 3.4f), y0 + 2.2f, 1.7f, РУЧКА);
                if (кв.вычеркнуто)
                {
                    Черта(x0 + 1.2f, y0 + 1.4f, x0 + полш - 1.4f, y0 + ряд - 1.1f, КРАСНЫЙ, 0.4f);
                    Черта(x0 + полш - 1.6f, y0 + 1.2f, x0 + 1.4f, y0 + ряд - 1.4f, КРАСНЫЙ, 0.4f);
                    continue;
                }
                float y = y0 + 4.3f;
                if (кв.слово.Length > 0)
                {
                    Почерком(кв.слово, x0 + 0.8f, y, 2.0f, цвет);
                    y += 1.9f;
                }
                foreach (string р in ЛистГорода.Лежит(new[] { кв }).Take(кв.слово.Length > 0 ? 2 : 3))   // что, но не сколько
                {
                    Почерком(Дом.Ядро.Припасы.Имя(р), x0 + 0.8f, y, 1.9f, цвет, полш - 1);
                    y += 1.85f;
                }
            }
        }
        if (раньше)
            Почерком("карандашом — что было раньше", СТР_X + 4, СТР_Y + СТР_В - 1.6f, 1.8f, КАРАНДАШ);
    }

    /// <summary>Доля дороги — каждым кадром, пока она идёт.</summary>
    public void Идёт(double доля, double delta)
    {
        _доля = доля;
        _качка += delta;
        QueueRedraw();
    }

    // лист: посередине экрана, с полями; единица листа — _м точек
    private float _м;
    private Vector2 _угол;

    // ровно, без наклона: страница двора и клочок у дома — бумага перед глазами, а не на листе
    private bool _ровно;

    /// <summary>Где на экране точка листа, поднятая на <paramref name="высота"/>.</summary>
    private Vector2 Т(Точка т, float высота = 0f)
        => _ровно ? _угол + new Vector2(т.x, т.y) * _м : _наклон.Экран(т, высота) is var (x, y) ? new Vector2(x, y) : default;

    /// <summary>Сколько точек экрана в единице листа у этой точки: ближний край крупнее.</summary>
    private float М(Точка т, float высота = 0f) => _ровно ? _м : _наклон.Мера(т, высота);

    /// <summary>Рисовать ровно: ноль — в <paramref name="угол"/>, единица — <paramref name="м"/> точек.</summary>
    private void Ровно(Vector2 угол, float м, System.Action рисовать)
    {
        var было = (_ровно, _угол, _м);
        (_ровно, _угол, _м) = (true, угол, м);
        рисовать();
        (_ровно, _угол, _м) = было;
    }

    /// <summary>Точек листа-картинки на единицу карты (`К` конвейера).</summary>
    private const float ТОЧЕК = 12f;

    /// <summary>Подпись рукой: картинка серединой в точке; нет файла — шрифтом.
    /// <paramref name="над"/> — выше крыши этой высоты: подпись стоит над домом, а не лежит на листе.</summary>
    private void Слово(string имя, string запасное, Точка где, float над = 0f)
    {
        float м = М(где, над);
        var середина = Т(где, над) - new Vector2(0, над > 0 ? 1.9f * м : 0f);
        if (Лист(имя) is { } т)
        {
            var р = т.GetSize() / ТОЧЕК * м;
            DrawTextureRect(т, new Rect2(середина - р / 2, р), false);
            return;
        }
        int к = Mathf.Max(8, Mathf.RoundToInt(3.4f * м));
        DrawString(ThemeDB.FallbackFont, середина - new Vector2(20 * м, -1.2f * м), запасное, HorizontalAlignment.Center, 40 * м, к, ТУШЬ);
    }

    /// <summary>Самая высокая крыша места.</summary>
    private float Крыша(string место) => _макет.дома.Where(д => д.место == место).Select(д => д.верх).DefaultIfEmpty(0f).Max();

    /// <summary>Обведено от руки: полтора оборота, второй мимо первого.</summary>
    private void Обвести(Точка где, float ш, float в, Color цвет, float толщина, int зерно)
    {
        var т = new Vector2[52];
        for (int i = 0; i < т.Length; i++)
        {
            float у = зерно * 1.3f + i * 0.18f, д = 1f + 0.06f * Mathf.Sin(у * 2.3f + зерно) + 0.05f * i / т.Length;
            т[i] = Т(new Точка(где.x + Mathf.Cos(у) * ш * д, где.y + Mathf.Sin(у) * в * д));
        }
        this.Ломаная(т, цвет, толщина * М(где));
    }

    public override void _Draw()
    {
        if (_путь.Count < 2 && !листом)
            return;
        _м = Mathf.Min(Size.X * 0.94f / КартаПохода.ШИРИНА, Size.Y * 0.86f / КартаПохода.ВЫСОТА);
        var лист = new Vector2(КартаПохода.ШИРИНА, КартаПохода.ВЫСОТА) * _м;
        _угол = new Vector2((Size.X - лист.X) / 2, (Size.Y - лист.Y) * 0.32f);
        float низ = Size.Y * КАРТА;                    // сам лист с домами — под этим рисунком (`МакетКарты`)

        // места: чего герой не знает, того на листе нет
        foreach (var (м, знание) in _места)
        {
            if (!КартаПохода.Подписано(м.id, знание, куда))
                continue;
            if (КартаПохода.Круг(знание) is > 0 and var круг)
            {
                Обвести(м.где, круг, круг * 0.85f, new Color(КРАСНЫЙ, 0.8f), 0.4f, 3);
                Слово("бункер_где", "бункер где-то тут", м.где);
                continue;
            }
            if (м.id == куда && !листом)
                Обвести(КартаПохода.Обвод(м.id).центр, КартаПохода.Обвод(м.id).ш, КартаПохода.Обвод(м.id).в, new Color(КРАСНЫЙ, 0.9f), 0.5f, м.id.Length);
            else if (м.id == "бункер")
                Обвести(м.центр, 2.2f, 1.8f, РУЧКА, 0.35f, 2);
            // чья подпись была над зданием на листе, та и стоит над ним; прочие лежат сбоку
            if (м.подпись_где.y < -2f)
                Слово(м.id, м.подпись, new Точка(м.центр.x + м.подпись_где.x, м.центр.y), Крыша(м.id));
            else
                Слово(м.id, м.подпись, м.центр + м.подпись_где);
        }
        Обвести(КартаПохода.ДОМ, 4.4f, 3.0f, РУЧКА, 0.4f, 5);
        Слово("дом", "дом", КартаПохода.ДОМ, Крыша("дом"));

        if (выбирают)
            Кружки_на_листе();
        Дома_на_листе();
        if (выбирают)
        {
            Выбор_на_листе(низ);
            return;
        }
        if (листом)
        {
            foreach (var (т, ш, в) in _кварталы.Select(КартаПохода.Обвод))
                Обвести(т, ш, в, РУЧКА, 0.45f, 4);
            if (_двор.Count > 0)
                Ровно(_угол, _м, Страница_квартала);
            Посередине(_внизу, низ + 7.0f * _м, 3.0f, new Color("#a9a290"));
            return;
        }

        // путь карандашом: впереди — бледно, пройденное — густо; нажим гуляет
        double сейчас = где;
        Штрихи((доля, _) => КартаПохода.Прошёл(доля, сейчас, _от, _до));

        // канцелярская кнопка — где он сейчас; на ходу чуть подпрыгивает
        var тут = КартаПохода.На(_путь, сейчас);
        var метка = Т(тут);
        float е = М(тут), скок = Mathf.Abs(Mathf.Sin((float)_качка * 5f)) * 0.7f * е;
        // булавка стоит в листе: ножка, головка и тень от неё
        var верх = метка - new Vector2(0, 3.4f * е + скок);
        this.Круг(метка + new Vector2(1.6f * е + скок * 0.6f, -0.7f * е), 1.2f * е, new Color(0, 0, 0, 0.3f));
        DrawLine(метка, верх, ТУШЬ, 0.42f * е, true);
        this.Круг(верх, 1.95f * е, ТУШЬ);
        this.Круг(верх, 1.62f * е, new Color("#c23a2a"));
        this.Круг(верх - new Vector2(0.2f, 0.25f) * е, 0.95f * е, new Color("#d9604a"));
        this.Круг(верх - new Vector2(0.55f, 0.6f) * е, 0.35f * е, new Color("#f3d9c8"));

        Посередине(_слово, низ + 5.4f * _м, 4.0f, new Color("#e8e2d0"));
        Посередине(_внизу, низ + 9.8f * _м, 3.0f, new Color("#a9a290"));
    }

    private void Штрихи(System.Func<double, int, bool> прошёл_ли)
    {
        int н = 0;
        foreach (var (от, до, доля) in _штрихи)
        {
            bool прошёл = прошёл_ли(доля, н);
            float нажим = 1f + 0.22f * Mathf.Sin(н * 2.1f) + 0.12f * Mathf.Sin(н * 5.3f);
            var вбок = new Vector2(Mathf.Sin(н * 1.7f), Mathf.Cos(н++ * 2.9f)) * 0.14f * М(от);
            DrawLine(Т(от) + вбок, Т(до) - вбок, прошёл ? КРАСНЫЙ : new Color(КРАСНЫЙ, листом ? 0.75f : 0.45f), (прошёл ? 0.95f : 0.62f) * нажим * М(от), true);
        }
    }

    private void Посередине(string текст, float y, float кегль, Color цвет)
    {
        if (текст.Length == 0)
            return;
        int к = Mathf.Max(10, Mathf.RoundToInt(кегль * _м));
        DrawString(ThemeDB.FallbackFont, new Vector2(0, y), текст, HorizontalAlignment.Center, Size.X, к, цвет);
    }
}
