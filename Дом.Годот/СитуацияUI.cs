// Сцена мини-игры готовки на экране (просьба автора 03.12.2026: «не полоской,
// в которую надо попасть, а ситуациями»). Что лежит на столе и что за кадр
// случилось — `Дом.Экран.Кухня` (без движка, проверяется ботами в консоли);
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
    public Этап? этап;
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

    /// <summary>Мышь за этот кадр — в координатах поля.</summary>
    public Дом.Экран.Ввод Ввод()
    {
        var м = (GetLocalMousePosition() - НАЧАЛО) / МАСШТАБ;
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
        bool на_плите = этап.вид is Дом.Ядро.ЭтапГотовки.ЖАРИТЬ or Дом.Ядро.ЭтапГотовки.ВАРИТЬ or Дом.Ядро.ЭтапГотовки.РАЗБИТЬ;
        DrawRect(поле, на_плите ? ПЛИТА : СТОЛ);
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
        var мышь = (GetLocalMousePosition() - НАЧАЛО) / МАСШТАБ;
        var под = ж.Под(мышь.X, мышь.Y);
        var сырой = Мякоть(ж.что);
        int горит = 0;
        foreach (var л in ж.ломтики)
        {
            var где = Т(л.x, л.y) + new Vector2(0, -(float)System.Math.Sin(л.подскок / 0.25 * System.Math.PI) * 18f);
            float r = Р(0.05f);
            // кольцо — нижняя сторона, середина — верхняя
            DrawCircle(где, r, Прожар(л.Снизу, сырой));
            DrawCircle(где, r - 5, Прожар(л.Сверху, сырой));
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
                DrawArc(где, r + 4, 0, Mathf.Tau, 24, л.Сверху >= Жарка.ГОТОВО && л.Снизу >= Жарка.ГОТОВО ? new Color("#b8e07a") : СВЕТЛЫЙ, 2f);
        }
        if (Жарка.На_ручке(мышь.X, мышь.Y))
            DrawRect(new Rect2(Т(Жарка.РУЧКА_ОТ, Жарка.ЦY - 0.03f), new Vector2(Жарка.РУЧКА_ДО - Жарка.РУЧКА_ОТ, 0.06f) * МАСШТАБ), СВЕТЛЫЙ, false, 2f);
        int на_тарелке = ж.ломтики.Count(л => л.на_тарелке);
        return $"на тарелке: {на_тарелке} из {ж.ломтики.Count}" + (горит > 0 ? $"  ·  горит: {горит}" : "")
               + "  ·  кольцо по краю — низ ломтика";
    }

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
}
