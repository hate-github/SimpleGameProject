// Знак схватки (`Дом.Экран.Схватка`): клавиша в кольце, кольцо сжимается — успей. Ни слова: уворот стоит
// с той стороны, куда шагать, и показывает туда; удар и выстрел — мышь с нажатой левой кнопкой.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class СхваткаUI : Control
{
    private Схватка? _с;
    private float _появился, _вспышка;
    private int _номер = -1;
    private bool _вышло;
    private Vector2 _где_был;

    private const float РАДИУС = 40f, ШИРЕ = 78f;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
    }

    public void Показать(Схватка? с)
    {
        _с = с;
        _номер = -1;
        _вспышка = 0f;
        Visible = с is not null;
        QueueRedraw();
    }

    /// <summary>Нажал: вышло — кольцо расходится, нет — гаснет.</summary>
    public void Нажато(bool вышло)
    {
        _вышло = вышло;
        _вспышка = 1f;
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        _вспышка = Mathf.Max(0f, _вспышка - (float)delta * 4.5f);
        if (_с?.Знак is not null)
        {
            if (_номер != _с.номер)
                (_номер, _появился) = (_с.номер, 0f);
            _появился = Mathf.Min(1f, _появился + (float)delta * 9f);
        }
        else if (_вспышка <= 0f && _с?.итог is not null)
            Visible = false;
        QueueRedraw();
    }

    private static Vector2 Где(ЗнакСхватки з, Vector2 размер)
    {
        float м = размер.Y / 720f;
        float вбок = з.шаг != ШагСхватки.УВЕРНУТЬСЯ ? 0f : з.клавиша == Клавиши.ВЛЕВО ? -230f : 230f;
        return new Vector2(размер.X / 2 + вбок * м, размер.Y * (вбок == 0f ? 0.68f : 0.56f));
    }

    public override void _Draw()
    {
        float м = Size.Y / 720f;
        var свет = new Color("#e8dcc0");
        if (_вспышка > 0f)
        {
            float к = 1f - _вспышка;
            if (_вышло)
                DrawArc(_где_был, (РАДИУС + 46f * к) * м, 0, Mathf.Tau, 48, свет with { A = _вспышка }, 5f * м, true);
            else
                DrawCircle(_где_был, РАДИУС * м * _вспышка, new Color(0, 0, 0, 0.5f * _вспышка), true, -1, true);
        }
        if (_с?.Знак is not { } з)
            return;
        var ц = _где_был = Где(з, Size);
        float появился = _появился, r = РАДИУС * м * (0.7f + 0.3f * появился);
        float осталось = (float)_с.Кольцо;
        DrawCircle(ц, r + 3f * м, new Color(0, 0, 0, 0.62f * появился), true, -1, true);
        DrawArc(ц, r, 0, Mathf.Tau, 48, свет with { A = 0.9f * появился }, 3.5f * м, true);
        // кольцо снаружи: сошлось с внутренним — поздно; в конце — в цвет крови
        var цвет = осталось > 0.35f ? свет : new Color("#b8402c");
        DrawArc(ц, r + ШИРЕ * м * осталось, 0, Mathf.Tau, 64, цвет with { A = 0.85f * появился }, (3f + 3f * (1f - осталось)) * м, true);
        if (з.клавиша == Схватка.БИТЬ)
        {
            Мышь(ц, r * 0.62f, свет with { A = появился });
            return;
        }
        string имя = Управление.Имя(з.клавиша);
        var шрифт = GetThemeDefaultFont();
        int кегль = (int)((имя.Length > 2 ? 18 : 34) * м);
        var ш = шрифт.GetStringSize(имя, HorizontalAlignment.Left, -1, кегль);
        DrawString(шрифт, ц + new Vector2(-ш.X / 2, шрифт.GetAscent(кегль) / 2 - 2 * м), имя, HorizontalAlignment.Left, -1, кегль, свет with { A = появился });
        if (з.шаг == ШагСхватки.УВЕРНУТЬСЯ)
        {
            float куда = з.клавиша == Клавиши.ВЛЕВО ? -1f : 1f;
            for (int i = 0; i < 3; i++)
            {
                float x = r + (14f + 15f * i) * м;
                float a = появился * Mathf.Clamp(1.2f - 0.35f * Mathf.PosMod(i - _с.номер - (float)_с.прошло * 7f, 3f), 0.15f, 1f);
                DrawPolyline(new[] { ц + new Vector2(куда * x, -11 * м), ц + new Vector2(куда * (x + 9 * м), 0), ц + new Vector2(куда * x, 11 * м) },
                             свет with { A = a }, 4f * м, true);
            }
        }
    }

    /// <summary>Мышь с нажатой левой кнопкой.</summary>
    private void Мышь(Vector2 ц, float r, Color цвет)
    {
        float ш = r * 0.62f, в = r;
        var контур = new Vector2[33];
        for (int i = 0; i <= 32; i++)
        {
            float а = Mathf.Tau * i / 32;
            контур[i] = ц + new Vector2(Mathf.Cos(а) * ш, Mathf.Sin(а) * в);
        }
        var левая = new List<Vector2> { ц + new Vector2(0, -в * 0.12f) };
        for (int i = 0; i <= 10; i++)
        {
            float а = Mathf.Pi + Mathf.Pi / 2 * i / 10;
            левая.Add(ц + new Vector2(Mathf.Cos(а) * ш, Mathf.Sin(а) * в * (i == 0 ? 0.12f : 1f) - (i == 0 ? в * 0.12f : 0f)));
        }
        DrawColoredPolygon(левая.ToArray(), цвет);
        DrawPolyline(контур, цвет, r * 0.1f, true);
        DrawLine(ц + new Vector2(-ш, -в * 0.12f), ц + new Vector2(ш, -в * 0.12f), цвет, r * 0.08f, true);
        DrawLine(ц + new Vector2(0, -в), ц + new Vector2(0, -в * 0.12f), цвет, r * 0.08f, true);
    }
}
