// Значок приложения на главном экране телефона (просьба автора 02.12.2026:
// «кнопки сверху не очень, хочу иконки на экране телефона»).
//
// Рисуется кодом — скруглённый квадрат своего цвета и простая картинка
// линиями и кругами: облачко мысли, пузырь чата, блокнот, карта, газета,
// конверт, камера, игра, фонарик. Под ним — подпись, в углу — красный кружок
// с числом непрочитанного. Нажатие — щелчок мыши; наведение — чуть светлее.

using Godot;

namespace Дом.Годот;

public partial class ЗначокТелефона : Control
{
    public string Вид { get; set; } = "";
    public string Подпись { get; set; } = "";
    public Color Цвет { get; set; } = new("#555");

    /// <summary>Число в красном кружке; ноль — кружка нет.</summary>
    public int Метка
    {
        get => _метка;
        set { if (_метка != value) { _метка = value; QueueRedraw(); } }
    }

    /// <summary>Горит (фонарик включён) — значок светлый.</summary>
    public bool Горит
    {
        get => _горит;
        set { if (_горит != value) { _горит = value; QueueRedraw(); } }
    }

    /// <summary>Можно ли нажать: сел телефон — серым.</summary>
    public bool Можно
    {
        get => _можно;
        set { if (_можно != value) { _можно = value; QueueRedraw(); } }
    }

    public event System.Action? Нажат;

    private int _метка;
    private bool _горит, _можно = true, _под;
    private const float СТОРОНА = 56;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(84, 84);
        MouseFilter = MouseFilterEnum.Stop;
        MouseEntered += () => { _под = true; QueueRedraw(); };
        MouseExited += () => { _под = false; QueueRedraw(); };
        TooltipText = Подпись;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && _можно)
        {
            Звуки.Сыграть(this, "телефон_тап", -16f);
            Нажат?.Invoke();
            AcceptEvent();
        }
    }

    public override void _Draw()
    {
        var шрифт = GetThemeDefaultFont();
        float x0 = (Size.X - СТОРОНА) / 2, y0 = 4;
        var к = new Rect2(x0, y0, СТОРОНА, СТОРОНА);
        var цвет = _горит ? new Color("#e8c060") : Цвет;
        if (!_можно)
            цвет = цвет.Lerp(new Color("#3a3936"), 0.75f);
        else if (_под)
            цвет = цвет.Lightened(0.15f);
        var фон = new StyleBoxFlat { BgColor = цвет, ShadowColor = new Color(0, 0, 0, 0.35f), ShadowSize = 3 };
        фон.SetCornerRadiusAll(14);
        DrawStyleBox(фон, к);
        var белый = _можно ? new Color(1, 1, 1, 0.92f) : new Color(1, 1, 1, 0.35f);
        var ц = к.GetCenter();
        Картинка(ц, белый, цвет);

        // подпись
        const int Р = 12;
        var размер = шрифт.GetStringSize(Подпись, HorizontalAlignment.Center, -1, Р);
        DrawString(шрифт, new Vector2((Size.X - размер.X) / 2, y0 + СТОРОНА + 16), Подпись,
                   HorizontalAlignment.Left, -1, Р, _можно ? new Color("#e0dac8") : new Color("#6f6a5e"));

        // непрочитанное — красный кружок в углу
        if (_метка > 0 && _можно)
        {
            var где = new Vector2(x0 + СТОРОНА - 4, y0 + 4);
            DrawCircle(где, 10, new Color("#d8402e"));
            string ч = _метка > 9 ? "9+" : _метка.ToString();
            var р = шрифт.GetStringSize(ч, HorizontalAlignment.Center, -1, 11);
            DrawString(шрифт, где + new Vector2(-р.X / 2, 4), ч, HorizontalAlignment.Left, -1, 11, Colors.White);
        }
    }

    /// <summary>Картинка значка — линиями и кругами, по виду.</summary>
    private void Картинка(Vector2 ц, Color б, Color фон)
    {
        switch (Вид)
        {
            case "мысли":       // облачко мысли и два пузырька
                DrawCircle(ц + new Vector2(-7, -2), 9, б);
                DrawCircle(ц + new Vector2(5, -5), 10, б);
                DrawCircle(ц + new Vector2(10, 3), 7, б);
                DrawCircle(ц + new Vector2(-1, 4), 8, б);
                DrawCircle(ц + new Vector2(-12, 13), 3, б);
                DrawCircle(ц + new Vector2(-17, 18), 2, б);
                break;
            case "чат":         // пузырь с хвостиком и тремя точками
            {
                var п = new StyleBoxFlat { BgColor = б };
                п.SetCornerRadiusAll(8);
                DrawStyleBox(п, new Rect2(ц.X - 17, ц.Y - 13, 34, 23));
                DrawColoredPolygon(new[] { ц + new Vector2(-10, 9), ц + new Vector2(-14, 17), ц + new Vector2(-2, 9) }, б);
                for (int i = -1; i <= 1; i++)
                    DrawCircle(ц + new Vector2(i * 8, -1.5f), 2.4f, фон);
                break;
            }
            case "дневник":     // книжка с закладкой
            {
                DrawRect(new Rect2(ц.X - 13, ц.Y - 16, 26, 32), б);
                DrawRect(new Rect2(ц.X - 13, ц.Y - 16, 5, 32), б.Darkened(0.25f));
                DrawColoredPolygon(new[] { ц + new Vector2(5, -16), ц + new Vector2(10, -16), ц + new Vector2(10, -4), ц + new Vector2(7.5f, -7), ц + new Vector2(5, -4) }, new Color("#c84a3a"));
                break;
            }
            case "заметки":     // блокнот с линейками
                DrawRect(new Rect2(ц.X - 13, ц.Y - 17, 26, 34), б);
                for (int i = 0; i < 4; i++)
                    DrawLine(new Vector2(ц.X - 9, ц.Y - 9 + i * 7), new Vector2(ц.X + 9, ц.Y - 9 + i * 7), фон, 2);
                for (int i = 0; i < 4; i++)
                    DrawCircle(new Vector2(ц.X - 8 + i * 5.5f, ц.Y - 17), 1.8f, фон);
                break;
            case "сервисы":     // банковская карта
                DrawRect(new Rect2(ц.X - 18, ц.Y - 12, 36, 24), б);
                DrawRect(new Rect2(ц.X - 18, ц.Y - 6, 36, 5), фон);
                DrawRect(new Rect2(ц.X - 13, ц.Y + 4, 10, 3), фон);
                break;
            case "новости":     // газета: заголовок, колонки
                DrawRect(new Rect2(ц.X - 16, ц.Y - 15, 32, 30), б);
                DrawRect(new Rect2(ц.X - 12, ц.Y - 11, 24, 5), фон);
                DrawRect(new Rect2(ц.X - 12, ц.Y - 3, 10, 9), фон);
                for (int i = 0; i < 3; i++)
                    DrawLine(new Vector2(ц.X + 1, ц.Y - 2 + i * 4), new Vector2(ц.X + 12, ц.Y - 2 + i * 4), фон, 1.6f);
                DrawLine(new Vector2(ц.X - 12, ц.Y + 10), new Vector2(ц.X + 12, ц.Y + 10), фон, 1.6f);
                break;
            case "сообщения":   // конверт
                DrawRect(new Rect2(ц.X - 17, ц.Y - 12, 34, 24), б);
                DrawPolyline(new[] { ц + new Vector2(-17, -12), ц + new Vector2(0, 2), ц + new Vector2(17, -12) }, фон, 2.5f, true);
                break;
            case "камера":      // корпус и объектив
            {
                var п = new StyleBoxFlat { BgColor = б };
                п.SetCornerRadiusAll(4);
                DrawStyleBox(п, new Rect2(ц.X - 18, ц.Y - 10, 36, 24));
                DrawRect(new Rect2(ц.X - 7, ц.Y - 15, 14, 6), б);
                DrawCircle(ц + new Vector2(0, 2), 8, фон);
                DrawCircle(ц + new Vector2(0, 2), 4.5f, б);
                break;
            }
            case "время":       // джойстик: корпус и кнопки
            {
                var п = new StyleBoxFlat { BgColor = б };
                п.SetCornerRadiusAll(9);
                DrawStyleBox(п, new Rect2(ц.X - 19, ц.Y - 10, 38, 20));
                DrawRect(new Rect2(ц.X - 12, ц.Y - 1.5f, 10, 3), фон);
                DrawRect(new Rect2(ц.X - 8.5f, ц.Y - 5, 3, 10), фон);
                DrawCircle(ц + new Vector2(8, -3), 2.6f, фон);
                DrawCircle(ц + new Vector2(12, 2), 2.6f, фон);
                break;
            }
            case "фонарик":     // корпус, головка и луч
                DrawRect(new Rect2(ц.X - 4, ц.Y + 2, 8, 16), б);
                DrawColoredPolygon(new[] { ц + new Vector2(-4, 2), ц + new Vector2(-8, -6), ц + new Vector2(8, -6), ц + new Vector2(4, 2) }, б);
                var луч = _горит ? б : б with { A = б.A * 0.55f };
                DrawLine(ц + new Vector2(0, -10), ц + new Vector2(0, -19), луч, 2.5f);
                DrawLine(ц + new Vector2(-6, -9), ц + new Vector2(-12, -16), луч, 2.5f);
                DrawLine(ц + new Vector2(6, -9), ц + new Vector2(12, -16), луч, 2.5f);
                break;
            case "на себя":     // фронтальная камера: голова и плечи в рамке видоискателя
            {
                DrawCircle(ц + new Vector2(0, -5), 7, б);
                DrawColoredPolygon(new[] { ц + new Vector2(-13, 15), ц + new Vector2(-10, 6), ц + new Vector2(0, 3),
                                           ц + new Vector2(10, 6), ц + new Vector2(13, 15) }, б);
                foreach (var (x, y) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                {
                    var у = ц + new Vector2(x * 18, y * 17);
                    DrawLine(у, у + new Vector2(-x * 6, 0), б, 2);
                    DrawLine(у, у + new Vector2(0, -y * 6), б, 2);
                }
                break;
            }
            default:
                DrawCircle(ц, 10, б);
                break;
        }
    }
}
