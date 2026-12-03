// Сценка мини-игры на экране (просьба автора 03.12.2026: «не полоской,
// в которую надо попасть, а ситуациями»): готовка — `Дом.Экран.Кухня`,
// ремонт и работа руками — `Дом.Экран.Руками`. Что лежит на столе и что
// за кадр случилось — там (без движка, проверяется ботами в консоли);
// здесь — только нарисовать это и отдать мышь полем 1.6 × 1.
//
// Окно висит посередине экрана над шкалой дела (`ДелоUI`), мышь видна.
// Щелчок ловит `ДелоUI._Input` (он же глотает его, чтобы не долетел до мира)
// и отдаёт сюда — `Нажали`; кнопка зажата — спрашивается у `Input` каждый кадр.
//
// Нарисовано простыми фигурами — в том же «шакальном» духе, что и прочий
// интерфейс: клубень эллипсом, кожура пятнами, ломтик — кружком, у которого
// кольцо по краю — цвет нижней стороны (сверху её не видно, а знать, когда
// переворачивать, игроку надо).

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class СитуацияUI : Control
{
    /// <summary>Сколько точек экрана на единицу поля.</summary>
    public const float МАСШТАБ = 400f;
    private const float ОТСТУП = 20f, ШАПКА = 44f, НИЗ = 34f;
    /// <summary>Где на окне начинается поле.</summary>
    private static readonly Vector2 НАЧАЛО = new(ОТСТУП, ШАПКА);
    /// <summary>Размер окна целиком.</summary>
    public static readonly Vector2 РАЗМЕР = new(Этап.ШИРИНА * МАСШТАБ + 2 * ОТСТУП, ШАПКА + МАСШТАБ + НИЗ + 8);

    /// <summary>Что рисуется — сцену ставит и снимает `ДелоUI`.</summary>
    public Сценка? этап;
    private bool _нажали;

    private static readonly Color ФОН = new(0.05f, 0.045f, 0.04f, 0.93f);
    private static readonly Color РАМКА = new("#8a8474");
    private static readonly Color СВЕТЛЫЙ = new("#f4efe2");
    private static readonly Color СЕРЫЙ = new("#a8a294");
    private static readonly Color ВЕСТЬ = new("#e8a070");
    private static readonly Color СТОЛ = new("#5a4530");
    private static readonly Color ДОСКА = new("#a07a4c");
    private static readonly Color ПЛИТА = new("#26272a");
    private static readonly Color МЕТАЛЛ = new("#8d9399");
    private static readonly Color ЧУГУН = new("#2f2f31");

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = РАЗМЕР;
    }

    public override void _Process(double delta)
    {
        if (IsVisibleInTree() && этап is not null)
            QueueRedraw();
    }

    /// <summary>Левая кнопка нажата (ловит `ДелоUI._Input`).</summary>
    public void Нажали() => _нажали = true;

    // ---- рука пробы (только песочница MCP) ----
    // Окно пробы фоновое, настоящую мышь вброшенные события не двигают
    // (корневой вид берёт позицию у системы): проба ведёт руку сама —
    // к цели с заданной скоростью, кадр за кадром, как вела бы мышь.
    private static Vector2? _проба_цель;
    private static Vector2 _проба_рука;
    private static float _проба_скорость;
    private static bool _проба_зажата, _проба_была;
    /// <summary>Где рука в этом кадре (поле) — то, что ушло сценке.</summary>
    private Vector2 _мышь;

    /// <summary>Проба: вести руку к (x, y) поля со скоростью (поле в секунду;
    /// 0 — сразу), кнопка зажата или нет. Вне песочницы — ничего.</summary>
    public static string Проба_рука(float x, float y, bool зажата, float скорость)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (_проба_цель is null || скорость <= 0)
            _проба_рука = new Vector2(x, y);
        _проба_цель = new Vector2(x, y);
        _проба_скорость = скорость;
        _проба_зажата = зажата;
        return $"рука к {x:0.00}, {y:0.00}";
    }

    /// <summary>Мышь за этот кадр — в координатах поля.</summary>
    public Дом.Экран.Ввод Ввод()
    {
        if (_проба_цель is Vector2 цель && Пути.Песочница)
        {
            float шаг = _проба_скорость * (float)GetProcessDeltaTime();
            _проба_рука = _проба_скорость <= 0 ? цель : _проба_рука.MoveToward(цель, шаг);
            bool нажал_ = _проба_зажата && !_проба_была;
            _проба_была = _проба_зажата;
            _нажали = false;
            _мышь = _проба_рука;
            return new Дом.Экран.Ввод(_проба_рука.X, _проба_рука.Y, _проба_зажата, нажал_);
        }
        var м = (GetLocalMousePosition() - НАЧАЛО) / МАСШТАБ;
        _мышь = м;
        bool нажал = _нажали;
        _нажали = false;
        bool зажата = нажал || Input.IsMouseButtonPressed(MouseButton.Left);
        return new Дом.Экран.Ввод(м.X, м.Y, зажата, нажал);
    }

    private static Vector2 Т(float x, float y) => НАЧАЛО + new Vector2(x, y) * МАСШТАБ;
    private static float Р(float r) => r * МАСШТАБ;

    public override void _Draw()
    {
        if (этап is null)
            return;
        var шрифт = GetThemeDefaultFont();
        // окно и поле
        DrawRect(new Rect2(Vector2.Zero, РАЗМЕР), ФОН);
        DrawRect(new Rect2(Vector2.Zero, РАЗМЕР), РАМКА, false, 1f);
        var поле = new Rect2(НАЧАЛО, new Vector2(Этап.ШИРИНА, 1f) * МАСШТАБ);
        bool на_плите = этап is Этап { вид: Дом.Ядро.ЭтапГотовки.ЖАРИТЬ or Дом.Ядро.ЭтапГотовки.ВАРИТЬ or Дом.Ядро.ЭтапГотовки.РАЗБИТЬ };
        DrawRect(поле, этап switch
        {
            Конопатить => new Color("#3d4048"),       // стена у окна
            Гвозди or Пила => new Color("#4a4038"),   // пол, верстак
            Гайки => new Color("#2c2d30"),
            Тащить => new Color("#3a3530"),           // пол квартиры
            Проволока => new Color("#3b3530"),        // порог своей квартиры изнутри
            Перекусить or Сбить => new Color("#433b33"),   // дверь кладовой, крашеные доски
            Отжать о_ => о_.надо < 0.8 ? new Color("#3a342c") : new Color("#2e3236"),
            Гермоштурвал => new Color("#353936"),     // бетон у гермодвери
            Прут => new Color("#1b1c1f"),             // камера изнутри
            Штифты => new Color("#3b3530"),           // дверь квартиры
            Топором => new Color("#2e2a26"),          // пол у ящика
            _ => на_плите ? ПЛИТА : СТОЛ,
        });
        // шапка: что делаем и что случилось
        DrawString(шрифт, new Vector2(ОТСТУП, 30), этап.слово, HorizontalAlignment.Left, -1, 20, СВЕТЛЫЙ);
        if (этап.весть is string весть && этап.весть_ещё > 0)
        {
            var цвет = ВЕСТЬ;
            цвет.A = (float)System.Math.Clamp(этап.весть_ещё / 0.4, 0.0, 1.0);
            DrawString(шрифт, new Vector2(ОТСТУП, 30), весть, HorizontalAlignment.Right, РАЗМЕР.X - 2 * ОТСТУП, 17, цвет);
        }

        string низ = "";
        switch (этап)
        {
            case Чистка ч:
                низ = Чистку(ч);
                break;
            case Резка р:
                низ = Резку(р);
                break;
            case Жарка ж:
                низ = Жарку(ж);
                break;
            case Варка в:
                низ = Варку(в);
                break;
            case Разбить р:
                низ = Яйца(р);
                break;
            case Открыть о:
                низ = Банку(о);
                break;
            case Конопатить к:
                низ = Раму(к);
                break;
            case Гвозди г:
                низ = Гвоздями(г);
                break;
            case Гайки гк:
                низ = Гайками(гк);
                break;
            case Пила п:
                низ = Пилой(п);
                break;
            case Тащить т:
                низ = Волоком(т);
                break;
            case Проволока пр:
                низ = Проволокой(пр);
                break;
            case Перекусить б:
                низ = Болторезом(б);
                break;
            case Сбить м:
                низ = Молотком(м);
                break;
            case Отжать о:
                низ = Монтировкой(о);
                break;
            case Гермоштурвал ш:
                низ = Штурвалом(ш);
                break;
            case Прут п:
                низ = Решёткой(п);
                break;
            case Штифты шт:
                низ = Отмычкой(шт);
                break;
            case Топором тп:
                низ = Топориком(тп);
                break;
        }

        // сколько осталось — тонкой чертой под полем
        float осталось = (float)System.Math.Clamp(1.0 - этап.прошло / этап.срок, 0.0, 1.0);
        DrawRect(new Rect2(НАЧАЛО + new Vector2(0, МАСШТАБ + 3), new Vector2(Этап.ШИРИНА * МАСШТАБ * осталось, 3)),
                 осталось < 0.25f ? ВЕСТЬ : СЕРЫЙ);
        if (низ.Length > 0)
            DrawString(шрифт, new Vector2(ОТСТУП, ШАПКА + МАСШТАБ + 26), низ, HorizontalAlignment.Left, РАЗМЕР.X - 2 * ОТСТУП, 14, СЕРЫЙ);
    }

    // ---- продукты: цвет по тому, что в руках ----

    private static Color Мякоть(string что) => что switch
    {
        _ when что.Contains("картош") => new Color("#ecdfa8"),
        _ when что.Contains("свёкл") => new Color("#8e1f3a"),
        _ when что.Contains("капуст") => new Color("#cfe0a0"),
        _ when что.Contains("лук") => new Color("#efe6ee"),
        _ when что.Contains("морков") => new Color("#e8862a"),
        _ when что.Contains("колбас") => new Color("#c9787a"),
        _ => new Color("#e6d6b0"),
    };

    private static Color Кожура(string что) => что switch
    {
        _ when что.Contains("свёкл") => new Color("#4a2a26"),
        _ when что.Contains("лук") => new Color("#b07a3a"),
        _ when что.Contains("морков") => new Color("#a8551a"),
        _ => new Color("#7d5a32"),
    };

    private static Color Суп(string что) => что switch
    {
        _ when что.Contains("борщ") => new Color("#a3262a"),
        _ when что.Contains("щи") => new Color("#b5b070"),
        _ => new Color("#c9a86a"),
    };

    /// <summary>Эллипс многоугольником.</summary>
    private void Эллипс(Vector2 ц, float rx, float ry, Color цвет, int точек = 40)
    {
        var т = new Vector2[точек];
        for (int i = 0; i < точек; i++)
        {
            float а = i * Mathf.Tau / точек;
            т[i] = ц + new Vector2(Mathf.Cos(а) * rx, Mathf.Sin(а) * ry);
        }
        DrawColoredPolygon(т, цвет);
    }

    /// <summary>Нож: лезвие от острия под углом, рукоять дальше.</summary>
    private void Нож(Vector2 остриё, Vector2 куда, float длина = 70f)
    {
        var н = куда.Normalized();
        var конец = остриё + н * длина;
        DrawLine(остриё, конец, new Color("#c9cdd2"), 5f, true);
        DrawLine(остриё, конец, new Color("#eef0f2"), 1.5f, true);
        DrawLine(конец, конец + н * 42f, new Color("#3a2618"), 9f, true);
    }

    // ---- сцены ----

    private string Чистку(Чистка ч)
    {
        var ц = Т(Чистка.ЦX, Чистка.ЦY);
        // доска под клубнем
        DrawRect(new Rect2(Т(Чистка.ЦX - Чистка.РX - 0.1f, Чистка.ЦY - Чистка.РY - 0.12f),
                           new Vector2(Чистка.РX * 2 + 0.2f, Чистка.РY * 2 + 0.24f) * МАСШТАБ), ДОСКА);
        // очищенный клубень — мякоть, кожура — пятнами поверх (тает, где прошёл нож)
        Эллипс(ц + new Vector2(5, 7), Р(Чистка.РX), Р(Чистка.РY), new Color(0, 0, 0, 0.25f));
        Эллипс(ц, Р(Чистка.РX), Р(Чистка.РY), Мякоть(ч.что));
        var кожура = Кожура(ч.что);
        for (int i = 0; i < ч.пятна.Count; i++)
        {
            if (ч.кожура[i] <= 0)
                continue;
            var (x, y, r) = ч.пятна[i];
            var к = кожура;
            к.A = (float)System.Math.Clamp(0.25 + 0.75 * ч.кожура[i], 0.0, 1.0);
            DrawCircle(Т(x, y), Р(r) * (float)(0.55 + 0.45 * ч.кожура[i]), к);
            // глазок
            DrawCircle(Т(x, y) + new Vector2(3, -2), 2.5f, new Color(0.2f, 0.14f, 0.08f, к.A));
        }
        // очистки — на доске справа, сколько уже снято
        int очисток = (int)(ч.чищено * 10);
        for (int i = 0; i < очисток; i++)
            DrawLine(Т(0.16f + 0.03f * (i % 4), 0.2f + 0.06f * i), Т(0.24f + 0.03f * (i % 4), 0.23f + 0.06f * i), кожура, 6f, true);
        Нож(Т(ч.нож_x, ч.нож_y), new Vector2(1f, -0.6f));
        return $"чисто: {ч.чищено * 100:0}%" + (ч.лишнее > 0.3 ? "  ·  срезано лишнего" : "");
    }

    private string Резку(Резка р)
    {
        float верх = Резка.ЦY - Резка.ВЫС / 2, низ = Резка.ЦY + Резка.ВЫС / 2;
        DrawRect(new Rect2(Т(Резка.ОТ - 0.1f, верх - 0.1f), new Vector2(Резка.ДО - Резка.ОТ + 0.2f, Резка.ВЫС + 0.2f) * МАСШТАБ), ДОСКА);
        // продукт: брусок с закруглёнными концами
        var мякоть = Мякоть(р.что);
        DrawRect(new Rect2(Т(Резка.ОТ, верх), new Vector2(Резка.ДО - Резка.ОТ, Резка.ВЫС) * МАСШТАБ), мякоть);
        DrawCircle(Т(Резка.ОТ, Резка.ЦY), Р(Резка.ВЫС / 2), мякоть);
        DrawCircle(Т(Резка.ДО, Резка.ЦY), Р(Резка.ВЫС / 2), мякоть);
        // капуста — прожилки, свёкла — кольца: чтобы не было похоже на мыло
        if (р.что.Contains("капуст"))
            for (float x = Резка.ОТ; x < Резка.ДО; x += 0.05f)
                DrawLine(Т(x, верх + 0.02f), Т(x + 0.03f, низ - 0.02f), new Color("#a9c27a"), 2f);
        // колбаса — шпик точками и оболочка по краю
        if (р.что.Contains("колбас"))
        {
            // вразброс, но одинаково каждый кадр: сдвиги — от номера точки, не от броска
            int n = 0;
            for (float x = Резка.ОТ + 0.02f; x < Резка.ДО; x += 0.045f)
                for (int k = 0; k < 3; k++, n++)
                {
                    float дx = (n * 37 % 11) / 11f * 0.03f, дy = (n * 53 % 7) / 7f * 0.16f - 0.08f;
                    DrawCircle(Т(x + дx, верх + Резка.ВЫС * (0.25f + 0.25f * k + дy)), 1.6f + n * 29 % 5 * 0.4f, new Color("#f3e6dc"));
                }
            DrawLine(Т(Резка.ОТ, верх), Т(Резка.ДО, верх), new Color("#8a3a3c"), 2f);
            DrawLine(Т(Резка.ОТ, низ), Т(Резка.ДО, низ), new Color("#8a3a3c"), 2f);
        }
        // разметка — куда резать
        for (int i = 0; i < р.метки.Length; i++)
        {
            if (р.точность[i] is not null)
                continue;
            for (float y = верх - 0.04f; y < низ + 0.04f; y += 0.04f)
                DrawLine(Т(р.метки[i], y), Т(р.метки[i], y + 0.022f), new Color(1, 1, 1, 0.55f), 1.5f);
        }
        // разрезы — щелью; кривые — красноватой
        foreach (float x in р.резы)
        {
            bool ровно = false;
            for (int i = 0; i < р.метки.Length; i++)
                if (р.точность[i] is double т && System.Math.Abs(р.метки[i] - x) <= р.допуск * 2 && т > 0.5)
                    ровно = true;
            DrawLine(Т(x, верх - 0.01f), Т(x, низ + 0.01f), ровно ? new Color("#3a2a1a") : new Color("#7a2a1a"), 3f);
        }
        // нож — над продуктом, лезвием вниз
        var остриё = Т(р.нож_x, верх - 0.015f);
        DrawLine(остриё, остриё - new Vector2(0, 90), new Color("#c9cdd2"), 6f);
        DrawLine(остриё - new Vector2(0, 90), остриё - new Vector2(0, 135), new Color("#3a2618"), 10f);
        int отрезано = р.точность.Count(т => т is not null);
        return $"отрезано: {отрезано} из {р.точность.Length}" + (р.мимо > 0 ? $"  ·  мимо: {р.мимо}" : "");
    }

    /// <summary>Цвет стороны ломтика по прожару: сырой — бледный, румяный — золотой,
    /// подгорел — коричневый, сгорел — чёрный.</summary>
    private static Color Прожар(double п, Color сырой)
    {
        var золото = new Color("#d9a441");
        var корка = new Color("#6b3a17");
        var уголь = new Color("#1a1410");
        if (п < Жарка.РУМЯНО)
            return сырой.Lerp(золото, (float)(п / Жарка.РУМЯНО));
        if (п < Жарка.СГОРЕЛО)
            return золото.Lerp(корка, (float)((п - Жарка.РУМЯНО) / (Жарка.СГОРЕЛО - Жарка.РУМЯНО)));
        return корка.Lerp(уголь, (float)System.Math.Clamp((п - Жарка.СГОРЕЛО) / 0.3, 0.0, 1.0));
    }

    private string Жарку(Жарка ж)
    {
        // тарелка, ручка, сковорода
        DrawCircle(Т(Жарка.ТАРЕЛКА_X, Жарка.ТАРЕЛКА_Y), Р(Жарка.ТАРЕЛКА_Р) + 6, new Color("#cfd2d0"));
        DrawCircle(Т(Жарка.ТАРЕЛКА_X, Жарка.ТАРЕЛКА_Y), Р(Жарка.ТАРЕЛКА_Р), new Color("#e9ebe8"));
        var ручка_цвет = ж.снято ? new Color("#7a5a3a") : new Color("#3a2618");
        DrawRect(new Rect2(Т(Жарка.РУЧКА_ОТ, Жарка.ЦY - 0.03f), new Vector2(Жарка.РУЧКА_ДО - Жарка.РУЧКА_ОТ, 0.06f) * МАСШТАБ), ручка_цвет);
        DrawCircle(Т(Жарка.ЦX, Жарка.ЦY), Р(Жарка.Р) + 8, new Color("#46474a"));
        DrawCircle(Т(Жарка.ЦX, Жарка.ЦY), Р(Жарка.Р), ЧУГУН);
        // масло блестит
        DrawCircle(Т(Жарка.ЦX - 0.06f, Жарка.ЦY - 0.05f), Р(Жарка.Р * 0.6f), new Color(0.85f, 0.75f, 0.3f, 0.06f));
        var мышь = _мышь;                     // та же рука, что ведёт сценку
        var под = ж.Под(мышь.X, мышь.Y);
        var сырой = Мякоть(ж.что);
        // гренки — ломтики хлеба, квадратом: кружками на снимке пробы (вечер 03.12)
        // они читались картошкой. Сторона квадрата — внутри круга, по которому
        // ломтик ловится щелчком (`Жарка.Под`)
        bool хлеб = Хлеб(ж.что);
        int горит = 0;
        foreach (var л in ж.ломтики)
        {
            var где = Т(л.x, л.y) + new Vector2(0, -(float)System.Math.Sin(л.подскок / 0.25 * System.Math.PI) * 18f);
            float r = Р(0.05f);
            // кольцо (рамка) — нижняя сторона, середина — верхняя
            if (хлеб)
            {
                float п = r * 0.9f;
                DrawRect(new Rect2(где - new Vector2(п, п), new Vector2(2 * п, 2 * п)), Прожар(л.Снизу, сырой));
                DrawRect(new Rect2(где - new Vector2(п - 5, п - 5), new Vector2(2 * п - 10, 2 * п - 10)), Прожар(л.Сверху, сырой));
            }
            else
            {
                DrawCircle(где, r, Прожар(л.Снизу, сырой));
                DrawCircle(где, r - 5, Прожар(л.Сверху, сырой));
            }
            if (!л.на_тарелке && л.Снизу > Жарка.РУМЯНО + 0.12)
            {
                // дымок над тем, что пора переворачивать
                float д = (float)System.Math.Clamp((л.Снизу - Жарка.РУМЯНО) / 0.4, 0.0, 1.0);
                for (int i = 0; i < 3; i++)
                    DrawCircle(где + new Vector2(-6 + 6 * i, -r - 8 - 7 * i - (float)(Time.GetTicksMsec() % 900) / 90f), 4 + i, new Color(0.7f, 0.7f, 0.7f, 0.35f * д));
            }
            if (!л.на_тарелке && л.Снизу > Жарка.СГОРЕЛО)
                горит++;
            if (ReferenceEquals(л, под))
            {
                var готов = л.Сверху >= Жарка.ГОТОВО && л.Снизу >= Жарка.ГОТОВО ? new Color("#b8e07a") : СВЕТЛЫЙ;
                if (хлеб)
                    DrawRect(new Rect2(где - new Vector2(r * 0.9f + 4, r * 0.9f + 4), new Vector2(2 * (r * 0.9f + 4), 2 * (r * 0.9f + 4))), готов, false, 2f);
                else
                    DrawArc(где, r + 4, 0, Mathf.Tau, 24, готов, 2f);
            }
        }
        if (Жарка.На_ручке(мышь.X, мышь.Y))
            DrawRect(new Rect2(Т(Жарка.РУЧКА_ОТ, Жарка.ЦY - 0.03f), new Vector2(Жарка.РУЧКА_ДО - Жарка.РУЧКА_ОТ, 0.06f) * МАСШТАБ), СВЕТЛЫЙ, false, 2f);
        int на_тарелке = ж.ломтики.Count(л => л.на_тарелке);
        return $"на тарелке: {на_тарелке} из {ж.ломтики.Count}" + (горит > 0 ? $"  ·  горит: {горит}" : "")
               + (хлеб ? "  ·  рамка по краю — низ ломтика" : "  ·  кольцо по краю — низ ломтика");
    }

    /// <summary>Хлеб ли жарят (гренки): ломтик квадратом, а не кружком.</summary>
    private static bool Хлеб(string что)
        => что.Contains("батон", System.StringComparison.Ordinal) || что.Contains("хлеб", System.StringComparison.Ordinal)
           || что.Contains("чёрн", System.StringComparison.Ordinal);

    private string Варку(Варка в)
    {
        var ц = Т(Варка.ЦX, Варка.ЦY);
        // конфорка светится из-под кастрюли
        DrawCircle(ц, Р(Варка.Р) + 22, new Color(0.9f, 0.35f, 0.1f, 0.18f));
        DrawCircle(ц, Р(Варка.Р) + 10, МЕТАЛЛ);
        DrawCircle(ц, Р(Варка.Р), Суп(в.что));
        // пригорает — дно темнеет кольцом по краю
        if (в.пригорает > 0.05)
            DrawArc(ц, Р(Варка.Р) - 6, 0, Mathf.Tau, 48, new Color(0.15f, 0.08f, 0.03f, (float)System.Math.Min(0.85, в.пригорает)), 12f);
        // пузыри кипения
        double т = Time.GetTicksMsec() / 1000.0;
        for (int i = 0; i < 7; i++)
        {
            float а = i * 0.9f + (float)т * 0.3f;
            float rr = Р(Варка.Р) * (0.2f + 0.1f * i);
            float пузырь = 3 + 2 * Mathf.Abs(Mathf.Sin((float)т * 3 + i));
            DrawCircle(ц + new Vector2(Mathf.Cos(а) * rr, Mathf.Sin(а) * rr), пузырь, new Color(1, 1, 1, 0.25f));
        }
        // пена
        foreach (var п in в.пена)
        {
            DrawCircle(Т(п.x, п.y), Р((float)п.размер), new Color("#f2ead8"));
            DrawCircle(Т(п.x, п.y) + new Vector2(-3, -3), Р((float)п.размер) * 0.5f, new Color(1, 1, 1, 0.8f));
        }
        // ложка: черпак в руке, ручка — за край кастрюли
        var л = Т(в.ложка_x, в.ложка_y);
        var от_центра = (л - ц).Length() > 1 ? (л - ц).Normalized() : Vector2.Right;
        DrawLine(л, л + от_центра.Rotated(-0.5f) * 120, new Color("#6b4a2a"), 7f, true);
        DrawCircle(л, 14, в.мешает ? new Color("#c9a060") : new Color("#a37a46"));
        // дно — полоска: сколько осталось до «пригорело»
        var дно = new Rect2(Т(0.08f, 0.86f), new Vector2(0.4f, 0.03f) * МАСШТАБ);
        DrawRect(дно, new Color(0, 0, 0, 0.5f));
        DrawRect(new Rect2(дно.Position, new Vector2(дно.Size.X * (float)System.Math.Clamp(в.пригорает, 0, 1), дно.Size.Y)),
                 new Color(0.9f, 0.4f, 0.15f).Lerp(new Color(0.75f, 0.1f, 0.05f), (float)System.Math.Clamp(в.пригорает, 0, 1)));
        var шрифт = GetThemeDefaultFont();
        DrawString(шрифт, Т(0.08f, 0.84f), "дно", HorizontalAlignment.Left, -1, 13, СЕРЫЙ);
        double пены = в.пена.Sum(п => п.размер) / Варка.УБЕГАЕТ;
        var шапка = new Rect2(Т(0.08f, 0.76f), new Vector2(0.4f, 0.03f) * МАСШТАБ);
        DrawRect(шапка, new Color(0, 0, 0, 0.5f));
        DrawRect(new Rect2(шапка.Position, new Vector2(шапка.Size.X * (float)System.Math.Clamp(пены, 0, 1), шапка.Size.Y)), new Color("#f2ead8"));
        DrawString(шрифт, Т(0.08f, 0.74f), "пена", HorizontalAlignment.Left, -1, 13, СЕРЫЙ);
        return $"снято пены: {в.снято}" + (в.убежало > 0 ? $"  ·  убегало: {в.убежало}" : "") + (в.пригорело > 0 ? $"  ·  пригорало: {в.пригорело}" : "");
    }

    private string Яйца(Разбить р)
    {
        var ц = Т(Разбить.ЦX, Разбить.ЦY);
        DrawCircle(ц, Р(Разбить.Р + Разбить.ОБОД), new Color("#55565a"));
        DrawCircle(ц, Р(Разбить.Р), ЧУГУН);
        foreach (var (x, y, скорлупа) in р.в_сковороде)
        {
            DrawCircle(Т(x, y), 34, new Color("#f6f3ea"));
            DrawCircle(Т(x, y) + new Vector2(4, -3), 13, new Color("#f2b632"));
            if (скорлупа)
                for (int i = 0; i < 4; i++)
                {
                    var о = Т(x, y) + new Vector2(-20 + 13 * i, 18 - 9 * (i % 2));
                    DrawColoredPolygon(new[] { о, о + new Vector2(7, -3), о + new Vector2(3, 6) }, new Color("#e9dcc4"));
                }
        }
        // яйцо в руке; ударил слабо — трещина
        var я = Т(р.яйцо_x, р.яйцо_y);
        if (р.оценки.Count < р.яиц)
        {
            Эллипс(я + new Vector2(3, 4), 20, 26, new Color(0, 0, 0, 0.3f));
            Эллипс(я, 20, 26, new Color("#efe3cc"));
            if (р.слабо > 0)
                DrawPolyline(new[] { я + new Vector2(-12, -2), я + new Vector2(-4, 3), я + new Vector2(3, -3), я + new Vector2(11, 2) },
                             new Color("#7a6a50"), 1.5f);
        }
        // с какой силой рука идёт сейчас — шкала, светлое — в самый раз
        var шкала = new Rect2(Т(0.06f, 0.88f), new Vector2(0.5f, 0.035f) * МАСШТАБ);
        const double ДО = 5.0;
        DrawRect(шкала, new Color(0, 0, 0, 0.5f));
        float от = (float)(р.слабее / ДО), до = (float)System.Math.Min(1.0, р.сильнее / ДО);
        DrawRect(new Rect2(шкала.Position + new Vector2(шкала.Size.X * от, 0), new Vector2(шкала.Size.X * (до - от), шкала.Size.Y)),
                 new Color(0.78f, 0.82f, 0.62f, 0.6f));
        float сейчас = (float)System.Math.Clamp(р.скорость / ДО, 0, 1);
        DrawRect(new Rect2(шкала.Position + new Vector2(шкала.Size.X * сейчас - 1.5f, -3), new Vector2(3, шкала.Size.Y + 6)), СВЕТЛЫЙ);
        var шрифт = GetThemeDefaultFont();
        DrawString(шрифт, Т(0.06f, 0.86f), "сила удара", HorizontalAlignment.Left, -1, 13, СЕРЫЙ);
        return $"разбито: {р.оценки.Count} из {р.яиц}";
    }

    private string Банку(Открыть о)
    {
        var ц = Т(Открыть.ЦX, Открыть.ЦY);
        DrawCircle(ц + new Vector2(6, 8), Р(Открыть.Р) + 6, new Color(0, 0, 0, 0.3f));
        DrawCircle(ц, Р(Открыть.Р) + 6, МЕТАЛЛ);
        DrawCircle(ц, Р(Открыть.Р) - 4, new Color("#b3b8bd"));
        // кольца на крышке
        DrawArc(ц, Р(Открыть.Р) * 0.6f, 0, Mathf.Tau, 40, new Color("#9aa0a6"), 2f);
        DrawArc(ц, Р(Открыть.Р) * 0.35f, 0, Mathf.Tau, 40, new Color("#9aa0a6"), 2f);
        // где вести нож — полоса по ободку
        DrawArc(ц, Р(Открыть.Р), 0, Mathf.Tau, 64, new Color(0.78f, 0.82f, 0.62f, 0.18f), Р(о.полоса) * 2);
        // прорезано — тёмной дугой от начала
        if (!double.IsNaN(о.начало) && о.пройдено > 0.01)
        {
            float а0 = (float)о.начало;
            float длина = (float)System.Math.Min(о.пройдено, Mathf.Tau);
            float в_ту = о.ход >= 0 ? 1f : -1f;          // в какую сторону вёл нож
            DrawArc(ц, Р(Открыть.Р) - 1, а0, а0 + в_ту * длина, 64, new Color("#2a2a2a"), 4f);
        }
        // консервный нож
        var н = Т(о.нож_x, о.нож_y);
        DrawCircle(н, 9, о.режет ? new Color("#e0e4e8") : new Color("#9aa0a6"));
        DrawLine(н, н + new Vector2(70, 50), new Color("#3a2618"), 10f, true);
        double доля = System.Math.Min(1.0, о.пройдено / Открыть.НАДО);
        return $"прорезано: {доля * 100:0}%" + (о.соскочил > 0 ? $"  ·  соскакивал: {о.соскочил}" : "");
    }

    // ---- руками: ремонт и работа ----

    private static readonly Color ДЕРЕВО = new("#8a6a44");
    private static readonly Color ДЕРЕВО_ТЁМНОЕ = new("#5e4630");

    private string Раму(Конопатить к)
    {
        // рама, стекло в инее, за стеклом — метель
        var от = Т(Конопатить.ОТ_X, Конопатить.ОТ_Y);
        var до = Т(Конопатить.ДО_X, Конопатить.ДО_Y);
        DrawRect(new Rect2(от - new Vector2(18, 18), до - от + new Vector2(36, 36)), ДЕРЕВО);
        DrawRect(new Rect2(от, до - от), new Color("#9fb4c8"));
        double т = Time.GetTicksMsec() / 1000.0;
        for (int i = 0; i < 26; i++)
        {
            float x = от.X + (float)((i * 37.7 + т * (20 + i % 5 * 9)) % (до.X - от.X));
            float y = от.Y + (float)((i * 53.1 + т * (55 + i % 7 * 11)) % (до.Y - от.Y));
            DrawCircle(new Vector2(x, y), 2 + i % 3, new Color(1, 1, 1, 0.7f));
        }
        DrawRect(new Rect2(от, до - от), new Color(1, 1, 1, 0.18f));
        float сред = Т((Конопатить.ОТ_X + Конопатить.ДО_X) / 2, 0).X;
        DrawRect(new Rect2(new Vector2(сред - 9, от.Y), new Vector2(18, до.Y - от.Y)), ДЕРЕВО);
        // щели — тёмные, где дует; забитое — серая тряпка
        for (int i = 0; i < к.точки.Count; i++)
        {
            var (x, y, _) = к.точки[i];
            var где = Т(x, y);
            if (к.забито[i])
                DrawCircle(где, 6, new Color("#b8b0a0"));
            else
            {
                DrawCircle(где, 4, new Color("#111318"));
                // дует: снежинки тянет в щель
                float дрожь = (float)System.Math.Sin(т * 9 + i) * 3;
                DrawCircle(где + new Vector2(дрожь, -6), 1.5f, new Color(0.85f, 0.9f, 1f, 0.7f));
            }
        }
        // тряпка в руке
        var р = Т(к.рука_x, к.рука_y);
        Эллипс(р, 16, 11, new Color("#c9c0ae"));
        Эллипс(р + new Vector2(-4, -2), 8, 5, new Color("#e0d8c8"));
        // сколько тряпки осталось
        var шкала = new Rect2(Т(0.06f, 0.9f), new Vector2(0.26f, 0.03f) * МАСШТАБ);
        DrawRect(шкала, new Color(0, 0, 0, 0.5f));
        DrawRect(new Rect2(шкала.Position, new Vector2(шкала.Size.X * (float)к.тряпки, шкала.Size.Y)), new Color("#c9c0ae"));
        DrawString(GetThemeDefaultFont(), Т(0.06f, 0.88f), "тряпки", HorizontalAlignment.Left, -1, 13, СЕРЫЙ);
        return $"заткнуто: {к.доля * 100:0}%";
    }

    private string Гвоздями(Гвозди г)
    {
        // доска (или лист) поперёк, гвозди по меткам
        var лист = г.металл ? new Color("#7d8288") : ДЕРЕВО;
        if (г.ковёр)
        {
            // окно за ковром: рама и тёмное стекло, ковёр прибивают к верхней планке
            DrawRect(new Rect2(Т(0.16f, 0.1f), new Vector2(1.28f, 0.82f) * МАСШТАБ), ДЕРЕВО_ТЁМНОЕ);
            DrawRect(new Rect2(Т(0.22f, 0.16f), new Vector2(1.16f, 0.7f) * МАСШТАБ), new Color("#1d2430"));
            DrawRect(new Rect2(Т(0.22f, Гвозди.ЦY - 0.12f), new Vector2(1.16f, 0.44f) * МАСШТАБ), new Color("#7a2620"));
            DrawRect(new Rect2(Т(0.25f, Гвозди.ЦY - 0.09f), new Vector2(1.10f, 0.38f) * МАСШТАБ), new Color("#c9a25a"), false, 2f);
            for (int i = 0; i < 5; i++)
            {
                var ц = Т(0.36f + 0.22f * i, Гвозди.ЦY + 0.1f);
                DrawColoredPolygon(new[] { ц + new Vector2(0, -22), ц + new Vector2(18, 0), ц + new Vector2(0, 22), ц + new Vector2(-18, 0) },
                                   i % 2 == 0 ? new Color("#1f3b5c") : new Color("#d8c08a"));
            }
        }
        else
            DrawRect(new Rect2(Т(0.22f, Гвозди.ЦY - 0.12f), new Vector2(1.16f, 0.24f) * МАСШТАБ), лист);
        if (!г.металл && !г.ковёр)
            for (int i = 0; i < 5; i++)
                DrawLine(Т(0.22f, Гвозди.ЦY - 0.1f + 0.045f * i), Т(1.38f, Гвозди.ЦY - 0.09f + 0.045f * i), ДЕРЕВО_ТЁМНОЕ, 1.5f);
        for (int i = 0; i < г.гвозди.Length; i++)
        {
            float x = г.гвозди[i];
            float над = 0.1f * (1f - (float)г.вбит[i]);       // сколько торчит
            float крив = г.погнут[i] * 0.012f;
            var шляпка = Т(x + крив, Гвозди.ЦY - над);
            DrawLine(Т(x, Гвозди.ЦY), шляпка, new Color("#b9bdc2"), 3f);
            DrawLine(шляпка - new Vector2(7, 0), шляпка + new Vector2(7, 0), new Color("#d5d9dd"), 4f);
        }
        // молоток — там, куда ведёт дрожащая рука; после удара — в замахе
        var м = Т(г.молот_x, г.молот_y);
        float замах = (float)System.Math.Clamp(г.после_удара / 0.12, 0.0, 1.0);
        var боёк = м - new Vector2(0, 26 * замах);
        DrawLine(боёк + new Vector2(0, -6), боёк + new Vector2(40, -60), ДЕРЕВО_ТЁМНОЕ, 7f, true);
        DrawRect(new Rect2(боёк - new Vector2(16, 12), new Vector2(32, 14)), new Color("#55595e"));
        // куда придётся удар — точка, видно, как рука дрожит
        DrawCircle(м, 3, new Color(1, 1, 1, 0.8f));
        int вбито = г.вбит.Count(в => в >= 1.0);
        return $"вбито: {вбито} из {г.гвозди.Length}" + (г.погнут.Sum() > 0 ? $"  ·  погнул: {г.погнут.Sum()}" : "")
               + (г.мимо > 0 ? $"  ·  мимо: {г.мимо}" : "");
    }

    private string Гайками(Гайки гк)
    {
        // плита корпуса, гайки по кругу
        DrawCircle(Т(0.8f, 0.5f), Р(0.42f), new Color("#3f4246"));
        DrawArc(Т(0.8f, 0.5f), Р(0.42f), 0, Mathf.Tau, 64, new Color("#5a5e63"), 4f);
        var шрифт = GetThemeDefaultFont();
        for (int i = 0; i < гк.гайки.Length; i++)
        {
            var (x, y) = гк.гайки[i];
            var ц = Т(x, y);
            var цвет = гк.сорвана[i] ? new Color("#8a4a3a") : гк.готова[i] ? new Color("#9fb27a") : new Color("#a9aeb3");
            var шесть = new Vector2[6];
            float поворот = (float)(гк.тяга[i] * Mathf.Tau * Гайки.ОБОРОТОВ);
            for (int k = 0; k < 6; k++)
                шесть[k] = ц + Vector2.FromAngle(поворот + k * Mathf.Tau / 6) * 16;
            DrawColoredPolygon(шесть, цвет);
            DrawCircle(ц, 6, new Color("#2a2b2e"));
            // метка «туго» по кругу: дуга до 1 — тянется, окно — светлое, дальше — красное
            float r = 26;
            DrawArc(ц, r, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * (float)System.Math.Min(1.0, гк.тяга[i] / Гайки.СОРВАЛ), 32,
                    гк.тяга[i] > 1.0 + гк.окно ? new Color("#d05a3a") : гк.тяга[i] >= 1.0 ? new Color("#b8e07a") : СВЕТЛЫЙ, 3f);
            float м1 = -Mathf.Pi / 2 + Mathf.Tau * (float)(1.0 / Гайки.СОРВАЛ);
            float м2 = -Mathf.Pi / 2 + Mathf.Tau * (float)System.Math.Min(1.0, (1.0 + гк.окно) / Гайки.СОРВАЛ);
            DrawArc(ц, r + 5, м1, м2, 12, new Color(0.72f, 0.88f, 0.48f, 0.5f), 3f);
        }
        // ключ
        var к = Т(гк.ключ_x, гк.ключ_y);
        DrawLine(к, к + new Vector2(60, 40), new Color("#7d8288"), 8f, true);
        DrawArc(к, 10, 0, Mathf.Tau, 12, new Color("#9aa0a6"), 4f);
        int готово = гк.готова.Count(г => г);
        return $"затянуто: {готово} из {гк.гайки.Length}" + (гк.сорвана.Any(с => с) ? $"  ·  сорвано: {гк.сорвана.Count(с => с)}" : "");
    }

    private string Пилой(Пила п)
    {
        // доска стоит торцом, пропил сверху вниз
        var верх = Т(Пила.ПРОПИЛ_X - 0.32f, Пила.ВЕРХ - 0.02f);
        DrawRect(new Rect2(верх, new Vector2(0.64f, Пила.НИЗ - Пила.ВЕРХ + 0.08f) * МАСШТАБ), ДЕРЕВО);
        for (int i = 0; i < 6; i++)
            DrawLine(Т(Пила.ПРОПИЛ_X - 0.32f, Пила.ВЕРХ + 0.08f * i), Т(Пила.ПРОПИЛ_X + 0.32f, Пила.ВЕРХ + 0.01f + 0.08f * i), ДЕРЕВО_ТЁМНОЕ, 1.5f);
        // разметка карандашом и уже пропиленное
        for (float y = Пила.ВЕРХ; y < Пила.НИЗ; y += 0.03f)
            DrawLine(Т(Пила.ПРОПИЛ_X, y), Т(Пила.ПРОПИЛ_X, y + 0.015f), new Color(0.15f, 0.15f, 0.15f, 0.6f), 1.5f);
        DrawLine(Т(Пила.ПРОПИЛ_X, Пила.ВЕРХ - 0.02f), Т(Пила.ПРОПИЛ_X, п.зуб_y), new Color("#1e1610"), 4f);
        // опилки под доской — сколько пропилено
        for (int i = 0; i < (int)(п.глубина * 24); i++)
            DrawCircle(Т(Пила.ПРОПИЛ_X - 0.1f + 0.009f * (i * 7 % 23), Пила.НИЗ + 0.07f + 0.004f * (i % 5)), 2.5f, new Color("#d9c08a"));
        // пила: полотно поперёк пропила, на высоте руки; зажата — красноватая
        var ц = Т(п.пила_x, п.пила_y);
        var полотно = п.стоит > 0 ? new Color("#c08a80") : new Color("#c9cdd2");
        DrawRect(new Rect2(ц - new Vector2(130, 9), new Vector2(260, 18)), полотно);
        for (int k = 0; k < 26; k++)
        {
            var з = ц + new Vector2(-130 + k * 10, 9);
            DrawColoredPolygon(new[] { з, з + new Vector2(10, 0), з + new Vector2(5, 6) }, полотно);
        }
        DrawRect(new Rect2(ц + new Vector2(130, -16), new Vector2(34, 30)), ДЕРЕВО_ТЁМНОЕ);
        // где должен быть зуб пилы — светлая метка у пропила
        DrawLine(Т(Пила.ПРОПИЛ_X - 0.05f, п.зуб_y), Т(Пила.ПРОПИЛ_X + 0.05f, п.зуб_y), new Color(0.78f, 0.82f, 0.62f, 0.7f), 2f);
        return $"пропилено: {п.глубина * 100:0}%" + (п.зажало > 0 ? $"  ·  зажимало: {п.зажало}" : "");
    }

    private string Волоком(Тащить т)
    {
        // пол досками, дверь слева
        for (int i = 0; i < 8; i++)
            DrawLine(Т(0, 0.3f + 0.1f * i), Т(Сценка.ШИРИНА, 0.3f + 0.1f * i), new Color("#2e2a26"), 2f);
        DrawRect(new Rect2(Т(0.02f, 0.18f), new Vector2(0.16f, 0.66f) * МАСШТАБ), new Color("#6b4a2a"));
        DrawCircle(Т(0.15f, 0.52f), 5, new Color("#c9b070"));
        // след волоком
        DrawLine(Т(т.груз_x, Тащить.ЦY + 0.06f), Т(Тащить.ОТ, Тащить.ЦY + 0.06f), new Color(0, 0, 0, 0.25f), 10f);
        // груз — свёрток в одеяле
        var г = Т(т.груз_x, Тащить.ЦY);
        Эллипс(г + new Vector2(4, 6), 64, 30, new Color(0, 0, 0, 0.3f));
        Эллипс(г, 64, 30, new Color("#5d6b4e"));
        for (int i = -2; i <= 2; i++)
            DrawLine(г + new Vector2(i * 22, -26), г + new Vector2(i * 22 + 6, 26), new Color("#4a563e"), 2f);
        // рука и натянутая верёвка
        var р = Т(т.рука_x, т.рука_y);
        if (т.держит)
            DrawLine(г - new Vector2(60, 0), р, new Color("#b9a27a"), 3f);
        DrawCircle(р, 9, т.держит ? new Color("#e0c8a8") : new Color("#bca88c"));
        // сколько можно уйти вперёд, не сорвав хват
        if (т.держит)
            DrawLine(Т(т.груз_x - т.хват - 0.12f, Тащить.ЦY - 0.14f), Т(т.груз_x, Тащить.ЦY - 0.14f), new Color(0.78f, 0.82f, 0.62f, 0.5f), 3f);
        return $"дотащено: {т.доля * 100:0}%" + (т.сорвалось > 0 ? $"  ·  срывалось: {т.сорвалось}" : "");
    }

    private string Проволокой(Проволока п)
    {
        // порог изнутри: пол, два косяка, гвозди на высоте щиколотки
        DrawRect(new Rect2(Т(0, Проволока.ПОЛ), new Vector2(Сценка.ШИРИНА, 1f - Проволока.ПОЛ) * МАСШТАБ), new Color("#2a2520"));
        DrawLine(Т(0, Проволока.ПОЛ), Т(Сценка.ШИРИНА, Проволока.ПОЛ), new Color("#1c1915"), 3f);
        foreach (float x in new[] { Проволока.ЛЕВЫЙ - 0.09f, Проволока.ПРАВЫЙ + 0.03f })
            DrawRect(new Rect2(Т(x, 0.08f), new Vector2(0.06f, Проволока.ПОЛ - 0.08f) * МАСШТАБ), ДЕРЕВО);
        // где ей лежать: полоса у щиколотки, пока тянешь
        if (!п.дотянул)
            DrawRect(new Rect2(Т(Проволока.ЛЕВЫЙ, Проволока.ВЫСОТА - п.полоса), new Vector2(Проволока.ПРАВЫЙ - Проволока.ЛЕВЫЙ, 2 * п.полоса) * МАСШТАБ),
                     new Color(0.78f, 0.82f, 0.62f, 0.12f));
        var левый = Т(Проволока.ЛЕВЫЙ, Проволока.ВЫСОТА);
        var правый = Т(Проволока.ПРАВЫЙ, Проволока.ВЫСОТА);
        // моток у левого гвоздя
        for (int i = 0; i < 4; i++)
            DrawArc(левый + new Vector2(-14, 18), 10 + i * 2, 0, Mathf.Tau, 18, new Color("#8d9196"), 1.5f);
        var конец = Т(п.конец_x, п.конец_y);
        DrawLine(левый, конец, new Color("#b9bec4"), 2f, true);
        DrawCircle(левый, 5, new Color("#6e7378"));
        DrawCircle(правый, 5, new Color("#6e7378"));
        if (п.дотянул)
        {
            // витки вокруг правого гвоздя и круг, по которому крутить
            DrawArc(правый, 0.1f * МАСШТАБ, 0, Mathf.Tau, 40, new Color(0.78f, 0.82f, 0.62f, 0.35f), 2f);
            float до = (float)System.Math.Min(1.0, п.витков / Проволока.ВИТКОВ);
            DrawArc(правый, 0.1f * МАСШТАБ + 5, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * до, 40, new Color("#b8e07a"), 3f);
            for (int i = 0; i < (int)(п.витков * 3); i++)
                DrawArc(правый, 7 + i * 1.5f, 0, Mathf.Tau, 14, new Color("#b9bec4"), 1.2f);
        }
        // рука
        var р = Т(п.рука_x, п.рука_y);
        DrawCircle(р, 9, п.держит ? new Color("#e0c8a8") : new Color("#bca88c"));
        return п.дотянул
            ? $"витков: {System.Math.Min(п.витков, Проволока.ВИТКОВ):0.0} из {Проволока.ВИТКОВ:0}" + (п.соскочила > 0 ? $"  ·  соскакивала: {п.соскочила}" : "")
            : $"натянуто: {п.натянуто * 100:0}%" + (п.соскочила > 0 ? $"  ·  соскакивала: {п.соскочила}" : "");
    }

    // ---- у замка: взлом ----

    private static readonly Color ЛАТУНЬ = new("#b08d3c");
    private static readonly Color СТАЛЬ = new("#9aa0a6");
    private static readonly Color РЖАВЧИНА = new("#8a4a2a");
    private static readonly Color КРАСНЫЙ = new("#b0302a");
    private static readonly Color ЩЕЛЬ = new("#0c0b0a");

    private static string Срывы(СценкаЗамка с, string как) => с.срывов > 0 ? $"  ·  {как}: {с.срывов}" : "";

    /// <summary>Доски двери — горизонтально, с тёмными швами.</summary>
    private void Доски(Color шов)
    {
        for (int i = 1; i < 8; i++)
            DrawLine(Т(0, 0.125f * i), Т(Сценка.ШИРИНА, 0.125f * i), шов, 2f);
    }

    private string Болторезом(Перекусить б)
    {
        Доски(new Color("#352e28"));
        // проушины: одна на двери, другая на косяке — дужка через обе
        DrawRect(new Rect2(Т(0.58f, 0.17f), new Vector2(0.44f, 0.07f) * МАСШТАБ), new Color("#55595e"));
        DrawCircle(Т(0.62f, 0.205f), 4, new Color("#3a3d40"));
        DrawCircle(Т(0.98f, 0.205f), 4, new Color("#3a3d40"));
        // дужка: дуга сверху, две ноги вниз до корпуса
        var ц = Т((Перекусить.ЛЕВАЯ + Перекусить.ПРАВАЯ) / 2, Перекусить.ВЕРХ);
        float r = Р((Перекусить.ПРАВАЯ - Перекусить.ЛЕВАЯ) / 2);
        DrawArc(ц, r, Mathf.Pi, Mathf.Tau, 24, СТАЛЬ, 9f);
        float рез_y = (Перекусить.ВЕРХ + Перекусить.НИЗ) / 2;
        for (int i = 0; i < 2; i++)
        {
            float x = Перекусить.X_ноги(i);
            var верх = Т(x, Перекусить.ВЕРХ);
            var низ_ = Т(x, Перекусить.НИЗ + 0.01f);
            if (б.Перекушена(i))
            {
                // перекушена — две культи и зазор, концы разошлись
                DrawLine(верх, Т(x, рез_y - 0.025f), СТАЛЬ, 9f);
                DrawLine(Т(x + (i == 0 ? -0.006f : 0.006f), рез_y + 0.025f), низ_, СТАЛЬ, 9f);
            }
            else
            {
                DrawLine(верх, низ_, СТАЛЬ, 9f);
                // надкус — зарубки с двух сторон, тем глубже, чем дальше свели ручки
                float глубина = (float)б.надкус[i] * 4.5f;
                if (глубина > 0.3f)
                {
                    var ц_ = Т(x, рез_y);
                    var тёмн = new Color("#1e1f22");
                    DrawColoredPolygon(new[] { ц_ + new Vector2(-4.5f, -4), ц_ + new Vector2(-4.5f + глубина, 0), ц_ + new Vector2(-4.5f, 4) }, тёмн);
                    DrawColoredPolygon(new[] { ц_ + new Vector2(4.5f, -4), ц_ + new Vector2(4.5f - глубина, 0), ц_ + new Vector2(4.5f, 4) }, тёмн);
                    DrawLine(ц_ + new Vector2(-4.5f + глубина, 0), ц_ + new Vector2(4.5f - глубина, 0), new Color("#e8ecef"), 1f);
                }
            }
        }
        // корпус замка с замочной скважиной
        var корпус = new Rect2(Т(0.64f, Перекусить.НИЗ), new Vector2(0.32f, 0.3f) * МАСШТАБ);
        DrawRect(корпус, ЛАТУНЬ);
        DrawRect(корпус, new Color("#7a5f24"), false, 2f);
        var скв = Т(0.8f, Перекусить.НИЗ + 0.16f);
        DrawCircle(скв, 7, new Color("#2a2418"));
        DrawRect(new Rect2(скв + new Vector2(-3, 0), new Vector2(6, 18)), new Color("#2a2418"));
        // болторез: не взялся — губки за рукой, ручки вниз-влево; взялся —
        // губки держат ногу, где взялись, ручки тянутся к руке и сводятся
        var рука = Т(б.губки_x, б.губки_y);
        var г = б.хват >= 0 ? Т(Перекусить.X_ноги(б.хват), б.хват_y) : рука;
        var вниз = new Vector2(-0.55f, 0.83f);
        if (б.хват >= 0 && (рука - г).Length() > 40)
            вниз = ((рука - г).Normalized() + вниз).Normalized();
        float развод = 0.32f * (1f - б.сведено);
        for (int k = -1; k <= 1; k += 2)
        {
            var д = вниз.Rotated(k * развод);
            var шарнир = г + д * 34;
            DrawLine(г + new Vector2(k * 5, 0), шарнир, new Color("#4a4e52"), 7f, true);
            DrawLine(шарнир, шарнир + д * 120, new Color("#5a5e63"), 6f, true);
            DrawLine(шарнир + д * 120, шарнир + д * 230, КРАСНЫЙ, 9f, true);
        }
        DrawCircle(г, 5, б.хват >= 0 ? new Color("#d8dde2") : new Color("#6a6e72"));
        int перекушено = (б.Перекушена(0) ? 1 : 0) + (б.Перекушена(1) ? 1 : 0);
        return $"перекушено: {перекушено} из 2" + Срывы(б, "соскакивали");
    }

    private string Молотком(Сбить м)
    {
        Доски(new Color("#352e28"));
        // проушина на двери, на ней качается замок
        DrawRect(new Rect2(Т(Сбить.ОСЬ_X - 0.22f, Сбить.ОСЬ_Y - 0.06f), new Vector2(0.44f, 0.08f) * МАСШТАБ), new Color("#55595e"));
        DrawArc(Т(Сбить.ОСЬ_X, Сбить.ОСЬ_Y), 9, 0, Mathf.Tau, 16, new Color("#6a6e72"), 4f);
        // замок повёрнут на угол качания: дужка от оси, корпус ниже
        DrawSetTransform(Т(Сбить.ОСЬ_X, Сбить.ОСЬ_Y), -(float)м.угол, Vector2.One);
        float ноги = Р(0.045f);
        DrawArc(new Vector2(0, Р(0.04f)), ноги, Mathf.Pi, Mathf.Tau, 16, СТАЛЬ, 8f);
        DrawLine(new Vector2(-ноги, Р(0.04f)), new Vector2(-ноги, Р(Сбить.ДО_МЕСТА)), СТАЛЬ, 8f);
        DrawLine(new Vector2(ноги, Р(0.04f)), new Vector2(ноги, Р(Сбить.ДО_МЕСТА)), СТАЛЬ, 8f);
        var корпус = new Rect2(new Vector2(-Р(0.09f), Р(Сбить.ДО_МЕСТА)), new Vector2(Р(0.18f), Р(0.2f)));
        DrawRect(корпус, ЛАТУНЬ);
        DrawRect(корпус, new Color("#7a5f24"), false, 2f);
        // вмятины от удачных ударов — у самого входа дужки
        int ударов = (int)System.Math.Round(м.сбито * Сбить.УДАРОВ);
        for (int i = 0; i < ударов; i++)
            DrawCircle(new Vector2(-Р(0.06f) + i * Р(0.03f), Р(Сбить.ДО_МЕСТА) + 3), 3, new Color("#5c4718"));
        DrawCircle(new Vector2(0, Р(Сбить.ДО_МЕСТА + 0.12f)), 6, new Color("#2a2418"));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        // куда бить — светлое колечко там, где дужка входит в корпус
        var (мx, мy) = м.Место;
        DrawArc(Т(мx, мy), Р(м.окно), 0, Mathf.Tau, 20, new Color(1, 1, 1, 0.45f), 1.5f);
        // молоток — как у гвоздей: после удара — в замахе
        var р = Т(м.молот_x, м.молот_y);
        float замах = (float)System.Math.Clamp(м.после_удара / 0.12, 0.0, 1.0);
        var боёк = р - new Vector2(0, 26 * замах);
        DrawLine(боёк + new Vector2(0, -6), боёк + new Vector2(40, -60), ДЕРЕВО_ТЁМНОЕ, 7f, true);
        DrawRect(new Rect2(боёк - new Vector2(16, 12), new Vector2(32, 14)), new Color("#55595e"));
        DrawCircle(р, 3, new Color(1, 1, 1, 0.8f));
        return $"сбито: {м.сбито * 100:0}%" + Срывы(м, "по корпусу");
    }

    private string Монтировкой(Отжать о)
    {
        bool ящик = о.надо < 0.8;
        // полотно слева от щели, косяк справа; у ящика — доски крышки
        float щель = Р(0.004f + 0.02f * (float)о.отжато);
        var полотно = ящик ? ДЕРЕВО : new Color("#5d6268");
        var косяк = ящик ? ДЕРЕВО_ТЁМНОЕ : new Color("#43474c");
        float гр = Т(Отжать.ЩЕЛЬ_X, 0).X;
        DrawRect(new Rect2(Т(0.08f, Отжать.ВЕРХ - 0.04f), new Vector2(гр - Т(0.08f, 0).X, Р(Отжать.НИЗ - Отжать.ВЕРХ + 0.08f))), полотно);
        DrawRect(new Rect2(new Vector2(гр, Т(0, Отжать.ВЕРХ - 0.04f).Y), new Vector2(Т(1.4f, 0).X - гр, Р(Отжать.НИЗ - Отжать.ВЕРХ + 0.08f))), косяк);
        if (!ящик)
            for (int i = 0; i < 6; i++)
            {
                DrawCircle(Т(0.14f, 0.12f + 0.15f * i), 4, new Color("#7d8288"));
                DrawCircle(Т(0.94f, 0.12f + 0.15f * i), 4, new Color("#7d8288"));
            }
        else
            for (int i = 1; i < 5; i++)
                DrawLine(Т(0.08f, 0.08f + 0.18f * i), Т(Отжать.ЩЕЛЬ_X, 0.08f + 0.18f * i), ДЕРЕВО_ТЁМНОЕ, 2f);
        // щель: шире там, где поддаётся, — туда и ставить остриё
        for (float y = Отжать.ВЕРХ; y < Отжать.НИЗ; y += 0.01f)
        {
            float у_ = (y - о.щель_y) / 0.07f;
            float ш = щель + 7f * Mathf.Exp(-у_ * у_);
            DrawRect(new Rect2(new Vector2(гр - ш / 2, Т(0, y).Y), new Vector2(ш, Р(0.011f))), ЩЕЛЬ);
        }
        // монтировка: в щели — от острия к руке; нет — в руке, остриём вперёд
        var рука = Т(о.рука_x, о.рука_y);
        var остриё = о.в_щели ? Т(Отжать.ЩЕЛЬ_X, о.щель_y) : рука;
        var хвост = о.в_щели ? рука + (рука - остриё).Normalized() * 30 : рука + new Vector2(-Р(0.36f), Р(0.1f));
        if (о.в_щели && (рука - остриё).Length() < 30)
            хвост = остриё + new Vector2(-Р(0.36f), Р(0.06f));
        DrawLine(остриё, хвост, new Color("#7a2a22"), 9f, true);
        DrawLine(остриё, остриё + (хвост - остриё).Normalized() * 18, СТАЛЬ, 9f, true);
        DrawCircle(хвост, 6, new Color("#5a1e18"));
        // докуда тянуть за один упор — бледная черта
        if (о.в_щели)
        {
            float до = о.вставил_x - Отжать.ХОД;
            DrawLine(Т(до, Отжать.ВЕРХ), Т(до, Отжать.НИЗ), new Color(0.78f, 0.82f, 0.62f, 0.25f), 2f);
        }
        return $"отжато: {о.отжато * 100:0}%" + Срывы(о, "соскакивала");
    }

    private string Штурвалом(Гермоштурвал ш)
    {
        // гермодверь: стальной лист с заклёпками по краю
        var дверь = new Rect2(Т(0.38f, 0.04f), new Vector2(0.84f, 0.92f) * МАСШТАБ);
        DrawRect(дверь, new Color("#4d5352"));
        DrawRect(дверь, new Color("#2f3332"), false, 4f);
        for (int i = 0; i < 9; i++)
        {
            DrawCircle(Т(0.42f + 0.095f * i, 0.08f), 3, new Color("#6a706e"));
            DrawCircle(Т(0.42f + 0.095f * i, 0.92f), 3, new Color("#6a706e"));
        }
        var ц = Т(Гермоштурвал.ЦX, Гермоштурвал.ЦY);
        float r = Р(Гермоштурвал.Р);
        // прикипел — ржавый; стронулся — сталь
        var цвет = СТАЛЬ.Lerp(РЖАВЧИНА, 0.75f * (float)ш.прикипел);
        // прикипел: метка люфта на двери — куда ходит красная спица
        if (ш.прикипел > 0)
        {
            float а0 = (float)(ш.покой - Гермоштурвал.ЛЮФТ), а1 = (float)(ш.покой + Гермоштурвал.ЛЮФТ);
            DrawArc(ц, r + 14, а0, а1, 12, new Color(0.9f, 0.78f, 0.55f, 0.5f), 4f);
            DrawLine(ц + Vector2.FromAngle(а0) * (r + 8), ц + Vector2.FromAngle(а0) * (r + 20), new Color(0.9f, 0.78f, 0.55f, 0.8f), 2f);
            DrawLine(ц + Vector2.FromAngle(а1) * (r + 8), ц + Vector2.FromAngle(а1) * (r + 20), new Color(0.9f, 0.78f, 0.55f, 0.8f), 2f);
        }
        else
        {
            // пошёл: стрелка против часовой и сколько уже провёрнуто
            float от = -Mathf.Pi / 2;
            DrawArc(ц, r + 16, от - Mathf.Tau * (float)ш.открыто, от, 48, new Color("#b8e07a"), 4f);
            float а = от - 0.6f;
            var по = new Vector2(Mathf.Sin(а), -Mathf.Cos(а));       // куда — против часовой
            var вбок = Vector2.FromAngle(а);
            var где = ц + вбок * (r + 30);
            DrawArc(ц, r + 30, а, от, 16, new Color(0.9f, 0.9f, 0.85f, 0.5f), 3f);
            DrawColoredPolygon(new[] { где + по * 11, где - по * 5 + вбок * 7, где - по * 5 - вбок * 7 },
                               new Color(0.9f, 0.9f, 0.85f, 0.6f));
        }
        // обод, спицы, ступица
        DrawArc(ц, r, 0, Mathf.Tau, 64, цвет, 12f);
        for (int i = 0; i < Гермоштурвал.СПИЦ; i++)
        {
            var д = Vector2.FromAngle((float)ш.Угол_спицы(i));
            DrawLine(ц + д * Р(0.06f), ц + д * r, i == 0 ? КРАСНЫЙ.Lerp(цвет, 0.3f) : цвет, i == ш.спица ? 9f : 7f);
        }
        DrawCircle(ц, Р(0.065f), цвет.Darkened(0.25f));
        DrawCircle(ц, Р(0.025f), new Color("#2a2c2b"));
        // рука или монтировка между спиц
        var рука = Т(ш.рука_x, ш.рука_y);
        if (!ш.руками)
        {
            // в спицах — рычаг от спицы через руку и дальше; нет — в руке, остриём вверх-вправо
            var остриё = ш.спица >= 0 ? ц + Vector2.FromAngle((float)ш.Угол_спицы(ш.спица)) * Р(0.2f) : рука + new Vector2(Р(0.1f), -Р(0.05f));
            var к_руке = рука - остриё;
            var по = к_руке.Length() > 4 ? к_руке.Normalized()
                     : Vector2.FromAngle((float)ш.Угол_спицы(System.Math.Max(0, ш.спица)) + Mathf.Pi / 2);
            var хвост = остриё + по * System.Math.Max(к_руке.Length() + 20, Р(0.32f));
            DrawLine(остриё, хвост, new Color("#7a2a22"), 9f, true);
            DrawLine(остриё, остриё + по * 16, СТАЛЬ, 9f, true);
        }
        DrawCircle(рука, 9, ш.спица >= 0 ? new Color("#e0c8a8") : new Color("#bca88c"));
        return (ш.прикипел > 0 ? $"прикипел: {ш.прикипел * 100:0}%" : $"провёрнуто: {ш.открыто * 100:0}%")
               + Срывы(ш, ш.руками ? "срывалась рука" : "выскакивала");
    }

    /// <summary>Цилиндр замка в разрезе: штифты в колодцах над скважиной,
    /// черта — где они встают; отмычка из скважины остриём вверх.</summary>
    private string Отмычкой(Штифты ш)
    {
        float низ_колодца = Штифты.СКВАЖИНА_Y - 0.035f;
        const float НИЖНИЙ = 0.13f, ВЕРХНИЙ = 0.11f, ВИДНО = 0.12f;
        // черта — где верх нижнего штифта, поднятого на единицу
        float ЧЕРТА = низ_колодца - ВИДНО - НИЖНИЙ;
        // корпус и цилиндр
        DrawRect(new Rect2(Т(0.22f, 0.12f), new Vector2(1.1f, 0.8f) * МАСШТАБ), new Color("#6b5a3a"));
        DrawRect(new Rect2(Т(0.28f, ЧЕРТА), new Vector2(0.98f, 0.87f - ЧЕРТА) * МАСШТАБ), ЛАТУНЬ);
        // скважина
        DrawRect(new Rect2(Т(0.05f, Штифты.СКВАЖИНА_Y - 0.035f), new Vector2(1.2f, 0.07f) * МАСШТАБ), ЩЕЛЬ);
        // черта — где штифты встают
        for (float x = 0.28f; x < 1.26f; x += 0.03f)
            DrawLine(Т(x, ЧЕРТА), Т(x + 0.015f, ЧЕРТА), new Color(0.95f, 0.92f, 0.7f, 0.7f), 2f);
        for (int i = 0; i < Штифты.ШТИФТОВ; i++)
        {
            float x = Штифты.X_штифта(i);
            DrawRect(new Rect2(Т(x - 0.03f, 0.14f), new Vector2(0.06f, низ_колодца - 0.14f) * МАСШТАБ), new Color("#241f18"));
            float п = (float)ш.подъём[i];
            // туго — дрожит и краснеет: это тот, что держит
            float дрожь = ш.туго && ш.толкаю == i ? Mathf.Sin((float)ш.прошло * 70f) * 2.5f : 0f;
            float низ = низ_колодца - ВИДНО * п;
            var нижний = new Rect2(Т(x - 0.022f, низ - НИЖНИЙ) + new Vector2(дрожь, 0), new Vector2(0.044f, НИЖНИЙ) * МАСШТАБ);
            var верхний = new Rect2(Т(x - 0.022f, низ - НИЖНИЙ - ВЕРХНИЙ) + new Vector2(дрожь, 0), new Vector2(0.044f, ВЕРХНИЙ) * МАСШТАБ);
            DrawRect(нижний, ш.стоит[i] ? new Color("#c9b469") : new Color("#d8c27a"));
            DrawRect(верхний, ш.стоит[i] ? new Color("#7fa06a") : ш.туго && ш.толкаю == i ? new Color("#b06a5a") : СТАЛЬ);
            // пружина — от верхнего штифта до потолка колодца
            float от = низ - НИЖНИЙ - ВЕРХНИЙ, до = 0.15f;
            for (int k = 0; k < 6; k++)
            {
                float y0 = от + (до - от) * k / 6f, y1 = от + (до - от) * (k + 1) / 6f;
                DrawLine(Т(x + (k % 2 == 0 ? -0.018f : 0.018f), y0), Т(x + (k % 2 == 0 ? 0.018f : -0.018f), y1), new Color("#8d9399"), 1.5f);
            }
        }
        // натяжитель — уголком у скважины слева
        DrawLine(Т(0.1f, Штифты.СКВАЖИНА_Y + 0.02f), Т(0.1f, Штифты.СКВАЖИНА_Y + 0.16f), СТАЛЬ, 5f);
        DrawLine(Т(0.1f, Штифты.СКВАЖИНА_Y + 0.02f), Т(0.2f, Штифты.СКВАЖИНА_Y + 0.02f), СТАЛЬ, 5f);
        // отмычка: стержень по дну скважины, остриё — крючок вверх у руки;
        // выше низа штифта оно не проходит (упирается и толкает), мимо
        // штифтов — выше скважины (проба 03.12: остриё протыкало штифт насквозь
        // и торчало над цилиндром)
        float потолок = ш.под >= 0 ? низ_колодца - ВИДНО * (float)ш.подъём[ш.под] : низ_колодца;
        float у = Mathf.Clamp(ш.рука_y, потолок, Штифты.СКВАЖИНА_Y + 0.02f);
        var остриё = Т(ш.рука_x, у);
        var колено = Т(ш.рука_x - 0.03f, Штифты.СКВАЖИНА_Y + 0.015f);
        DrawLine(Т(0.0f, Штифты.СКВАЖИНА_Y + 0.015f), колено, СТАЛЬ, 3f, true);
        DrawLine(колено, остриё, СТАЛЬ, 3f, true);
        DrawCircle(Т(0.0f, Штифты.СКВАЖИНА_Y + 0.01f), 7, new Color("#2a2a2c"));
        return $"встало: {ш.встало} из {Штифты.ШТИФТОВ}" + Срывы(ш, "срывалось");
    }

    /// <summary>Ящик спереди: крышка на гвоздях, щель под ней; топор за рукой,
    /// после удара — лезвием в щели.</summary>
    private string Топориком(Топором т)
    {
        float кр = Топором.КРАЙ_Y;
        // ящик и крышка
        DrawRect(new Rect2(Т(0.22f, кр), new Vector2(1.16f, 0.44f) * МАСШТАБ), ДЕРЕВО);
        for (int i = 1; i < 3; i++)
            DrawLine(Т(0.22f, кр + 0.15f * i), Т(1.38f, кр + 0.15f * i), ДЕРЕВО_ТЁМНОЕ, 2f);
        DrawRect(new Rect2(Т(0.2f, кр - 0.1f), new Vector2(1.2f, 0.1f) * МАСШТАБ), new Color("#9a7a50"));
        DrawLine(Т(0.2f, кр), Т(1.4f, кр), ЩЕЛЬ, 3f);
        for (int i = 0; i < Топором.ГВОЗДЕЙ; i++)
        {
            float x = Топором.X_гвоздя(i);
            if (т.вылез[i])
            {
                // вылез — торчит из крышки кривой
                DrawLine(Т(x, кр - 0.05f), Т(x + 0.02f, кр - 0.16f), СТАЛЬ, 3f);
                DrawCircle(Т(x + 0.02f, кр - 0.16f), 4, new Color("#5a5d60"));
            }
            else
                DrawCircle(Т(x, кр - 0.05f), 5, new Color("#3a3d40"));
        }
        // топор: лезвие у руки, топорище вверх-вправо; только что рубил — лезвие в щели
        bool в_щели = т.после_удара < 0.25;
        var лезвие = в_щели ? Т(т.рубил_x, кр) : Т(т.лезвие_x, т.лезвие_y);
        var топорище = лезвие + new Vector2(Р(0.28f), -Р(0.3f));
        DrawLine(лезвие + new Vector2(Р(0.03f), -Р(0.05f)), топорище, ДЕРЕВО_ТЁМНОЕ, 9f, true);
        DrawColoredPolygon(new[]
        {
            лезвие + new Vector2(-Р(0.05f), 0), лезвие + new Vector2(Р(0.05f), 0),
            лезвие + new Vector2(Р(0.045f), -Р(0.09f)), лезвие + new Vector2(-Р(0.02f), -Р(0.09f)),
        }, СТАЛЬ);
        return $"гвоздей вылезло: {т.вылезло} из {Топором.ГВОЗДЕЙ}" + Срывы(т, "щепки");
    }

    private string Решёткой(Прут п)
    {
        // решётка: поперечины сверху и снизу, прутья; один — шатается
        DrawRect(new Rect2(Т(0.05f, Прут.ВЕРХ - 0.04f), new Vector2(1.5f, 0.04f) * МАСШТАБ), new Color("#55595e"));
        DrawRect(new Rect2(Т(0.05f, Прут.НИЗ), new Vector2(1.5f, 0.06f) * МАСШТАБ), new Color("#6b675f"));   // бетон пола
        var прут = new Color("#6a6e72");
        for (int i = -5; i <= 5; i++)
        {
            if (i == 0)
                continue;
            float x = Прут.X + 0.12f * i;
            if (x > 0.05f && x < 1.55f)
                DrawLine(Т(x, Прут.ВЕРХ), Т(x, Прут.НИЗ + 0.02f), прут, 9f);
        }
        // гнездо: крошка бетона — чем сильнее расшатан, тем больше
        var гнездо = Т(Прут.X, Прут.НИЗ + 0.01f);
        DrawCircle(гнездо, 9 + 5 * (float)п.расшатано, new Color("#2a2826"));
        for (int i = 0; i < (int)(п.расшатано * 14); i++)
            DrawCircle(гнездо + new Vector2(-24 + i * 47 % 48, 8 + i * 5 % 9), 2.5f, new Color("#a09a8c"));
        // тот, что шатается, — рыжий от ржавчины у гнезда: за него и браться
        var низ = Т(Прут.X + (float)п.качка, Прут.НИЗ + 0.02f);
        DrawLine(Т(Прут.X, Прут.ВЕРХ), низ, п.держит ? new Color("#8a8e92") : прут, 10f);
        DrawLine(низ.Lerp(Т(Прут.X, Прут.ВЕРХ), 0.22f), низ, new Color(0.55f, 0.3f, 0.18f, 0.85f), 10f);
        // куда он идёт сейчас — бледная стрелка у низа: толкать туда же
        if (System.Math.Abs(п.скорость_качки) > 0.05)
        {
            float к = System.Math.Sign(п.скорость_качки);
            var от = низ + new Vector2(0, -Р(0.12f));
            DrawLine(от, от + new Vector2(к * 26, 0), new Color(0.78f, 0.82f, 0.62f, 0.45f), 3f);
            DrawColoredPolygon(new[] { от + new Vector2(к * 34, 0), от + new Vector2(к * 24, -6), от + new Vector2(к * 24, 6) },
                               new Color(0.78f, 0.82f, 0.62f, 0.45f));
        }
        // рука: держит — на пруте, нет — где мышь
        var рука = п.держит ? new Vector2(низ.X + (Т(п.рука_x, 0).X - низ.X) * 0.15f, Т(0, п.рука_y).Y) : Т(п.рука_x, п.рука_y);
        DrawCircle(рука, 10, п.держит ? new Color("#e0c8a8") : new Color("#bca88c"));
        return $"расшатано: {п.расшатано * 100:0}%";
    }
}
