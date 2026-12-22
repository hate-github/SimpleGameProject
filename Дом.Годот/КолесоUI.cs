// Колесо действий по E (просьба автора 02.12.2026). Правила — `Дом.Экран.Колесо`:
// какой сектор под мышью, как разобрать подсказку на дела. Здесь — рисунок
// и ввод: кольцо секторов вокруг середины экрана, наведённый светлеет,
// под кольцом — что это значит. Щелчок, E или цифра — сделать; Esc, правая
// кнопка или щелчок мимо — закрыть.
//
// Пока колесо открыто, герой стоит (корневой `Мышь()` считает его экраном):
// выбрать дело — не повод терять ход.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class КолесоUI : Control
{
    /// <summary>Сектор и что по нему сделать.</summary>
    public sealed record Дело(ПунктКолеса пункт, System.Action сделать);

    /// <summary>Выбрано дело — до того, как оно сделано (ночь 11.12: рука героя
    /// тянется к тому, что трогают, `ДомУзел.Тянуться_к`).</summary>
    public System.Action<Дело>? Выбрано { get; init; }

    private readonly List<Дело> _дела = new();
    private string _заголовок = "";
    private int _под = -1;
    private bool _сразу;                 // первое дело наведено само (своя дверь)
    private float _раскрыто;              // 0..1 — кольцо разворачивается

    private const float ВНУТРИ = 64, СНАРУЖИ = 196, МЁРТВАЯ = 44, ЗАЗОР = 0.035f;
    private static readonly Color ФОН = new(0.06f, 0.055f, 0.05f, 0.80f);
    private static readonly Color НАВЕДЁН = new(0.78f, 0.62f, 0.36f, 0.92f);
    private static readonly Color КРАЙ = new(0.91f, 0.85f, 0.70f, 0.35f);
    private static readonly Color БУКВЫ = new("#e8e2d0");
    private static readonly Color БУКВЫ_НАВЕДЁН = new("#1c1814");
    private static readonly Color ТУСКЛО = new("#a8a294");
    private static readonly Color ЦЕЛЬ = new("#e8c060");

    public bool открыт => Visible;

    /// <summary>Закрылось — корневому узлу вернуть мышь взгляду.</summary>
    public System.Action Закрыт { get; set; } = () => { };

    public override void _Ready()
    {
        Visible = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
    }

    /// <summary>Открыть колесо над тем, что под прицелом.</summary>
    /// <param name="сразу">Первое дело наведено само: клавиша действия второй раз
    /// делает его, не целясь (своя дверь: E, E — открыл).</param>
    public void Показать(string заголовок, IReadOnlyList<Дело> дела, bool сразу = false)
    {
        _сразу = сразу;
        _дела.Clear();
        _дела.AddRange(дела.Take(Колесо.БОЛЬШЕ_НЕ));
        _заголовок = заголовок;
        _под = сразу ? 0 : -1;
        _раскрыто = 0;
        Visible = true;
        QueueRedraw();
    }

    /// <summary>Мышь — в середину колеса: курсор появляется там, куда смотрел прицел.</summary>
    public void Мышь_в_центр()
    {
        if (Visible)
            GetViewport().WarpMouse(Size / 2);
    }

    public void Убрать()
    {
        if (!Visible)
            return;
        Visible = false;
        Закрыт();
    }

    /// <summary>Проба: навести на сектор, как мышью (только песочница зовёт).</summary>
    public void Навести(int i)
    {
        _под = i < _дела.Count ? i : -1;
        _раскрыто = 1;
        QueueRedraw();
    }

    /// <summary>Проба: выбрать сектор, как щелчком.</summary>
    public void Выбрать_пробой(int i) => Выбрать(i);

    private void Выбрать(int i)
    {
        if (i < 0 || i >= _дела.Count)
            return;
        var дело = _дела[i];
        Звуки.Сыграть(this, "телефон_тап", -16f);
        Visible = false;
        Закрыт();
        Выбрано?.Invoke(дело);
        дело.сделать();
    }

    public override void _Process(double delta)
    {
        if (!Visible || _раскрыто >= 1f)
            return;
        _раскрыто = Mathf.Min(1f, _раскрыто + (float)delta * 9f);
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent e)
    {
        if (!Visible)
            return;
        switch (e)
        {
            case InputEventMouseMotion м:
            {
                var от = м.Position - Size / 2;
                int под = Колесо.Сектор(от.X, от.Y, _дела.Count, МЁРТВАЯ);
                if (под < 0 && _сразу)
                    под = 0;
                // за краем кольца выбор держится: мышь ушла дальше — сектор тот же
                if (под != _под)
                {
                    _под = под;
                    if (под >= 0)
                        Звуки.Сыграть(this, "телефон_тап", -26f);   // наведение — едва слышный щелчок
                    QueueRedraw();
                }
                break;
            }
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }:
                if (_под >= 0)
                    Выбрать(_под);
                else
                    Убрать();
                AcceptEvent();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }:
                Убрать();
                AcceptEvent();
                break;
            // колесом мыши — по секторам, не двигая её (вечер 02.12)
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown or MouseButton.WheelUp } к
                when _дела.Count > 0:
                int шаг = к.ButtonIndex == MouseButton.WheelDown ? 1 : -1;
                _под = _под < 0 ? (шаг > 0 ? 0 : _дела.Count - 1) : (_под + шаг + _дела.Count) % _дела.Count;
                QueueRedraw();
                AcceptEvent();
                break;
        }
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible)
            return;
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            Убрать();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (Управление.Нажато(e, Клавиши.ДЕЙСТВИЕ))
        {
            // E второй раз: сделать наведённое, а если не навели — закрыть
            if (_под >= 0)
                Выбрать(_под);
            else if (_дела.Count == 1)
                Выбрать(0);
            else
                Убрать();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e is InputEventKey { Pressed: true, Echo: false } к)
        {
            int номер = к.Keycode switch
            {
                >= Key.Key1 and <= Key.Key9 => (int)(к.Keycode - Key.Key1),
                >= Key.Kp1 and <= Key.Kp9 => (int)(к.Keycode - Key.Kp1),
                _ => -1,
            };
            if (номер >= 0 && номер < _дела.Count)
            {
                Выбрать(номер);
                GetViewport().SetInputAsHandled();
            }
        }
    }

    // ------------------------------------------------------------ рисунок

    /// <summary>Точка окружности: угол от верха по часовой стрелке (как у `Колесо.Сектор`).</summary>
    private static Vector2 На_круге(Vector2 ц, double угол, float r)
        => ц + new Vector2((float)System.Math.Sin(угол), -(float)System.Math.Cos(угол)) * r;

    public override void _Draw()
    {
        int n = _дела.Count;
        if (n == 0)
            return;
        var ц = Size / 2;
        float м = 0.86f + 0.14f * _раскрыто;
        float внутри = ВНУТРИ * м, снаружи = СНАРУЖИ * м;
        var шрифт = GetThemeDefaultFont();
        // весь экран чуть темнее: колесо читается поверх любого подъезда
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0, 0, 0, 0.22f * _раскрыто));
        double шаг = 2 * System.Math.PI / n;
        for (int i = 0; i < n; i++)
        {
            double середина = Колесо.Середина(i, n);
            double от = середина - шаг / 2 + (n > 1 ? ЗАЗОР : 0);
            double до = середина + шаг / 2 - (n > 1 ? ЗАЗОР : 0);
            int точек = System.Math.Max(6, (int)(32 * шаг / System.Math.PI));
            var многоугольник = new Vector2[(точек + 1) * 2];
            for (int k = 0; k <= точек; k++)
            {
                double у = от + (до - от) * k / точек;
                многоугольник[k] = На_круге(ц, у, снаружи);
                многоугольник[(точек + 1) * 2 - 1 - k] = На_круге(ц, у, внутри);
            }
            bool под = i == _под;
            var цвет = под ? НАВЕДЁН : ФОН;
            DrawColoredPolygon(многоугольник, цвет with { A = цвет.A * _раскрыто });
            // выбранная в телефоне мысль — золотой рамкой (вечер 02.12)
            if (_дела[i].пункт.имя.Contains("← цель", System.StringComparison.Ordinal) && n > 1)
            {
                var рамка = new Vector2[многоугольник.Length + 1];
                многоугольник.CopyTo(рамка, 0);
                рамка[^1] = многоугольник[0];
                DrawPolyline(рамка, ЦЕЛЬ with { A = _раскрыто }, 3f, true);
            }
            if (n == 1)
            {
                // одно дело — целое кольцо, без шва
                DrawArc(ц, снаружи, 0, Mathf.Tau, 64, КРАЙ with { A = КРАЙ.A * _раскрыто }, 1.5f, true);
                DrawArc(ц, внутри, 0, Mathf.Tau, 48, КРАЙ with { A = КРАЙ.A * _раскрыто }, 1.5f, true);
            }
            else
            {
                var контур = new Vector2[многоугольник.Length + 1];
                многоугольник.CopyTo(контур, 0);
                контур[^1] = многоугольник[0];
                DrawPolyline(контур, КРАЙ with { A = КРАЙ.A * _раскрыто }, 1.5f, true);
            }

            // подпись — посередине сектора, в две-три строки
            var где = На_круге(ц, середина, (внутри + снаружи) / 2);
            float ширина = System.Math.Min(150f, n == 1 ? 260f : (float)(шаг * (внутри + снаружи) / 2 * 0.82));
            ширина = System.Math.Max(ширина, 96f);
            const int РАЗМЕР = 16;
            string имя = _дела[i].пункт.имя;
            var размер = шрифт.GetMultilineStringSize(имя, HorizontalAlignment.Center, ширина, РАЗМЕР, 3);
            // значок над подписью (вечер 02.12): по словам дела (`Колесо.Значок`)
            var цвет_букв = (под ? БУКВЫ_НАВЕДЁН : БУКВЫ) with { A = _раскрыто };
            Значок(Колесо.Значок(имя), где + new Vector2(0, -размер.Y / 2 - 6), цвет_букв, под ? НАВЕДЁН : ФОН);
            var верх = где - размер / 2 + new Vector2(0, 12 + шрифт.GetAscent(РАЗМЕР));
            DrawMultilineString(шрифт, new Vector2(где.X - ширина / 2, верх.Y), имя, HorizontalAlignment.Center,
                                ширина, РАЗМЕР, 3, цвет_букв);
            // номер — у внешнего края: цифрой тоже можно
            var номер_где = На_круге(ц, середина, снаружи - 13);
            DrawString(шрифт, номер_где + new Vector2(-4, 5), (i + 1).ToString(), HorizontalAlignment.Left, -1, 12,
                       (под ? БУКВЫ_НАВЕДЁН : ТУСКЛО) with { A = 0.8f * _раскрыто });
        }

        // середина: что это за вещь или кто это
        DrawCircle(ц, внутри - 6, new Color(0.06f, 0.055f, 0.05f, 0.72f * _раскрыто));
        if (_под >= 0)
        {
            // стрелка к наведённому
            var к = На_круге(ц, Колесо.Середина(_под, n), внутри - 12);
            DrawLine(ц, к, НАВЕДЁН with { A = _раскрыто }, 2f, true);
        }
        DrawCircle(ц, 3, БУКВЫ with { A = 0.7f * _раскрыто });

        // заголовок над кольцом
        if (_заголовок.Length > 0)
        {
            const int Р = 19;
            float ш = 560;
            var раз = шрифт.GetMultilineStringSize(_заголовок, HorizontalAlignment.Center, ш, Р, 2);
            var верх = new Vector2(ц.X - ш / 2, ц.Y - снаружи - 18 - раз.Y + шрифт.GetAscent(Р));
            Подложка(new Rect2(ц.X - раз.X / 2 - 12, ц.Y - снаружи - 24 - раз.Y, раз.X + 24, раз.Y + 12));
            DrawMultilineString(шрифт, верх, _заголовок, HorizontalAlignment.Center, ш, Р, 2,
                                БУКВЫ with { A = _раскрыто });
        }

        // под кольцом — что значит наведённое
        string что = _под >= 0 ? Пояснение(_дела[_под].пункт) : "наведи мышь на дело";
        {
            const int Р = 16;
            float ш = 560;
            var раз = шрифт.GetMultilineStringSize(что, HorizontalAlignment.Center, ш, Р, 3);
            float у = ц.Y + снаружи + 22;
            Подложка(new Rect2(ц.X - раз.X / 2 - 12, у - 6, раз.X + 24, раз.Y + 12));
            DrawMultilineString(шрифт, new Vector2(ц.X - ш / 2, у + шрифт.GetAscent(Р)), что,
                                HorizontalAlignment.Center, ш, Р, 3,
                                (_под >= 0 ? БУКВЫ : ТУСКЛО) with { A = _раскрыто });
            string как = $"щелчок, {Управление.В_скобках(Клавиши.ДЕЙСТВИЕ)} или цифра — сделать · колесо мыши — выбрать · [Esc] — отмена";
            DrawString(шрифт, new Vector2(ц.X - 280, у + раз.Y + 30), как, HorizontalAlignment.Center, 560, 13,
                       ТУСКЛО with { A = 0.85f * _раскрыто });
        }
    }

    /// <summary>Значок сектора — линиями и кругами, около 22 точек в поперечнике.</summary>
    private void Значок(string вид, Vector2 ц, Color к, Color фон)
    {
        const float Т = 2f;
        switch (вид)
        {
            case "говорить":        // пузырь с хвостиком
                DrawArc(ц, 9, 0, Mathf.Tau, 20, к, Т, true);
                DrawLine(ц + new Vector2(-4, 8), ц + new Vector2(-8, 13), к, Т, true);
                for (int i = -1; i <= 1; i++)
                    DrawCircle(ц + new Vector2(i * 4, 0), 1.3f, к);
                break;
            case "стук":            // кулак у двери: косяк и три дуги удара
                DrawLine(ц + new Vector2(6, -11), ц + new Vector2(6, 11), к, Т, true);
                for (int i = 0; i < 3; i++)
                    DrawArc(ц + new Vector2(6, 0), 5 + i * 4, Mathf.Pi * 0.75f, Mathf.Pi * 1.25f, 8, к, 1.6f, true);
                break;
            case "слушать":         // ухо
                DrawArc(ц + new Vector2(0, -2), 8, -Mathf.Pi * 1.1f, Mathf.Pi * 0.35f, 16, к, Т, true);
                DrawLine(ц + new Vector2(5, 5), ц + new Vector2(0, 11), к, Т, true);
                DrawArc(ц + new Vector2(0, -2), 3.5f, -Mathf.Pi, 0, 8, к, 1.6f, true);
                break;
            case "глаз":            // глаз
                DrawPolyline(new[] { ц + new Vector2(-11, 0), ц + new Vector2(-4, -6), ц + new Vector2(4, -6), ц + new Vector2(11, 0),
                                     ц + new Vector2(4, 6), ц + new Vector2(-4, 6), ц + new Vector2(-11, 0) }, к, Т, true);
                DrawCircle(ц, 3.2f, к);
                break;
            case "огонь":           // язык пламени
                DrawColoredPolygon(new[] { ц + new Vector2(0, -11), ц + new Vector2(7, 2), ц + new Vector2(4, 9), ц + new Vector2(-4, 9),
                                           ц + new Vector2(-7, 2), ц + new Vector2(-2, -3) }, к);
                DrawCircle(ц + new Vector2(0, 5), 2.5f, фон);
                break;
            case "еда":             // миска с паром
                DrawArc(ц + new Vector2(0, 1), 9, 0, Mathf.Pi, 12, к, Т, true);
                DrawLine(ц + new Vector2(-10, 1), ц + new Vector2(10, 1), к, Т, true);
                for (int i = -1; i <= 1; i++)
                    DrawLine(ц + new Vector2(i * 4, -3), ц + new Vector2(i * 4 + 1.5f, -10), к, 1.5f, true);
                break;
            case "вода":            // капля
                DrawColoredPolygon(new[] { ц + new Vector2(0, -11), ц + new Vector2(6, 1), ц + new Vector2(0, 8), ц + new Vector2(-6, 1) }, к);
                DrawCircle(ц + new Vector2(0, 3), 6, к);
                break;
            case "сон":             // месяц
                DrawCircle(ц, 9, к);
                DrawCircle(ц + new Vector2(4, -3), 8, фон);
                break;
            case "записка":         // листок с загнутым углом
                DrawPolyline(new[] { ц + new Vector2(-7, -10), ц + new Vector2(3, -10), ц + new Vector2(8, -5), ц + new Vector2(8, 10),
                                     ц + new Vector2(-7, 10), ц + new Vector2(-7, -10) }, к, Т, true);
                for (int i = 0; i < 3; i++)
                    DrawLine(ц + new Vector2(-4, -3 + i * 4), ц + new Vector2(5, -3 + i * 4), к, 1.4f, true);
                break;
            case "дорога":          // стрелка вдаль
                DrawLine(ц + new Vector2(-10, 6), ц + new Vector2(8, -6), к, Т, true);
                DrawColoredPolygon(new[] { ц + new Vector2(11, -8), ц + new Vector2(3, -8), ц + new Vector2(9, 0) }, к);
                break;
            case "свет":            // лампочка
                DrawArc(ц + new Vector2(0, -3), 7, 0, Mathf.Tau, 18, к, Т, true);
                DrawLine(ц + new Vector2(-3, 5), ц + new Vector2(3, 5), к, Т, true);
                DrawLine(ц + new Vector2(-2, 9), ц + new Vector2(2, 9), к, Т, true);
                break;
            case "рука":            // ладонь: четыре пальца и большой
                DrawRect(new Rect2(ц.X - 6, ц.Y - 1, 12, 10), к);
                for (int i = 0; i < 4; i++)
                    DrawLine(ц + new Vector2(-5 + i * 3.4f, -1), ц + new Vector2(-5 + i * 3.4f, -10 + (i == 0 || i == 3 ? 2 : 0)), к, 2.2f, true);
                DrawLine(ц + new Vector2(6, 4), ц + new Vector2(10, -1), к, 2.2f, true);
                break;
            default:                // дело: ромб
                DrawColoredPolygon(new[] { ц + new Vector2(0, -8), ц + new Vector2(8, 0), ц + new Vector2(0, 8), ц + new Vector2(-8, 0) }, к);
                break;
        }
    }

    private static string Пояснение(ПунктКолеса п)
        => п.что_это.Length > 0 ? $"{п.имя}: {п.что_это}" : п.имя;

    private void Подложка(Rect2 r)
    {
        var сб = new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.055f, 0.05f, 0.78f * _раскрыто),
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
        };
        DrawStyleBox(сб, r);
    }
}
