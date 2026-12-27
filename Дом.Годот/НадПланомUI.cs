// Меню над призраком укрепления (F2 27.12.2026, № 37: «красивая менюшка, примерно такая же, как с чашами
// на острове, с материалами и временем»). Та же корка, что у чаш (`ЧашаUI`), но край холодный — цвета
// призрака; вместо углей — доски и листы: сколько нужно, столько значков, те, что есть, — в цвете.
// Что написано — `Дом.Экран.МенюПлана`.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class НадПланомUI : Control
{
    private static readonly Color ТУСКЛО = new("#a89a80"), СВЕТЛО = new("#f0dfbd"), ПУСТО = new("#4a3a30"), НЕТ = new("#d2664e");
    public static readonly Color ЦВЕТ = new("#7fc4e8");
    private const float ШИРИНА = 480f, ПОЛЕ = 30f;

    private readonly ПлашкаUI _плашка = new() { Плотно = 0.90f };
    private readonly Control _рисунок = new() { MouseFilter = MouseFilterEnum.Ignore };
    private МенюПлана? _меню, _на_листе;
    private string _клавиша = "", _клавиша_на_листе = "";
    private float _мера_на_листе, _видно;
    private Vector2 _где;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_плашка);
        _рисунок.Draw += () => Рисовать(_рисунок);
        AddChild(_рисунок);
        _плашка.Visible = _рисунок.Visible = false;
    }

    private float Мера => Mathf.Max(Size.Y / 1080f, 0.62f);

    /// <summary>Кадр: меню — null, под прицелом места нет. <paramref name="клавиша"/> — чем делать, пусто — нельзя.</summary>
    public void Кадр(МенюПлана? меню, Vector2 над, string клавиша, float dt)
    {
        if (меню is null && _видно <= 0f)
            return;
        if (меню is not null)
        {
            if (_меню?.id != меню.id)
                (_видно, _где) = (0f, над);
            (_меню, _клавиша) = (меню, клавиша);
            _где = _где.Lerp(над, 1f - Mathf.Exp(-dt * 14f));
        }
        _видно = Mathf.MoveToward(_видно, меню is null ? 0f : 1f, dt * 6f);
        if (_видно <= 0f)
        {
            _плашка.Visible = _рисунок.Visible = false;
            return;
        }
        Поставить(_меню!, _где, _видно, dt);
    }

    /// <summary>Прогреть в темноте: шейдер корки и буквы — почти прозрачным (`ЧашаUI.Прогреть`).</summary>
    public void Прогреть(МенюПлана? м)
    {
        if (м is null)
            (_видно, _плашка.Visible, _рисунок.Visible) = (0f, false, false);
        else
            Поставить(м, Size / 2, 0.012f, 0f);
    }

    private static float Высота(МенюПлана м)
        => 172f + (м.досок > 0 ? 40f : 0f) + (м.железа > 0 ? 40f : 0f) + (м.чем.Count > 0 ? 40f : 0f) + 40f;

    private void Поставить(МенюПлана м, Vector2 где, float видно, float dt)
    {
        float мера = Мера;
        var размер = new Vector2(ШИРИНА, Высота(м)) * мера;
        var угол = new Vector2(Mathf.Clamp(где.X - размер.X / 2, 20 * мера, Size.X - размер.X - 20 * мера),
                               Mathf.Clamp(где.Y - размер.Y - 18 * мера + (1f - видно) * 26f * мера, 20 * мера, Size.Y - размер.Y - 20 * мера));
        _плашка.Вид(new ПлашкаСлов(6f, 0.55f, м.можно ? 3.4f : 1.6f, 0f, 0f, 0f, 0f, м.можно ? 0.7f : 0.35f, ЦВЕТ.R, ЦВЕТ.G, ЦВЕТ.B));
        _плашка.Visible = _рисунок.Visible = true;
        _плашка.Обнять(new Rect2(угол, размер), мера, видно, dt);
        _рисунок.Modulate = new Color(1, 1, 1, видно);
        _рисунок.Position = угол.Round();
        _рисунок.Size = размер;
        if (_на_листе is null || !_на_листе.То_же(м) || _мера_на_листе != мера || _клавиша_на_листе != _клавиша)
        {
            (_на_листе, _мера_на_листе, _клавиша_на_листе) = (м, мера, _клавиша);
            _рисунок.QueueRedraw();
        }
    }

    private void Рисовать(Control л)
    {
        if (_на_листе is not { } м)
            return;
        float k = Мера, лево = ПОЛЕ * k, право = (ШИРИНА - ПОЛЕ) * k, y = 48 * k;
        var (буквы, слова) = (Стиль.Буквы, ThemeDB.FallbackFont);

        void Слово(string что, float x, float низ, int кегль, Color цвет, Font шрифт, bool справа = false)
        {
            int к = Mathf.RoundToInt(кегль * k);
            float ш = справа ? шрифт.GetStringSize(что, HorizontalAlignment.Left, -1, к).X : 0f;
            var где = new Vector2(x - ш, низ);
            л.DrawStringOutline(шрифт, где, что, HorizontalAlignment.Left, -1, к, Mathf.RoundToInt(5 * k), new Color(0, 0, 0, 0.85f));
            л.DrawString(шрифт, где, что, HorizontalAlignment.Left, -1, к, цвет);
        }

        Слово(м.имя, лево, y, буквы.GetStringSize(м.имя, HorizontalAlignment.Left, -1, 34).X > ШИРИНА - 2 * ПОЛЕ ? 27 : 34, СВЕТЛО, буквы);
        y += 30 * k;
        Слово(м.место, лево, y, 19, ТУСКЛО, слова);
        y += 34 * k;
        // длинное — мельче, а не за край
        float тесно = (ШИРИНА - 2 * ПОЛЕ) / Mathf.Max(1f, слова.GetStringSize(м.даст, HorizontalAlignment.Left, -1, 22).X);
        Слово(м.даст, лево, y, Mathf.Clamp(Mathf.FloorToInt(22 * тесно), 16, 22), ЦВЕТ.Lerp(Colors.White, 0.45f), слова);
        y += 22 * k;
        // черта: слева и справа гаснет
        for (int i = 0; i < 12; i++)
            л.DrawLine(new Vector2(Mathf.Lerp(лево, право, i / 12f), y), new Vector2(Mathf.Lerp(лево, право, (i + 1) / 12f), y),
                       new Color(ЦВЕТ, 0.12f + 0.5f * Mathf.Sin((i + 0.5f) / 12f * Mathf.Pi)), 2f * k);
        y += 36 * k;

        void Запас(string что, double нужно, double есть, bool железо)
        {
            if (нужно <= 0)
                return;
            Слово(что, лево, y, 22, СВЕТЛО, слова);
            for (int i = 0; i < (int)System.Math.Ceiling(нужно); i++)
                Значок(л, new Vector2(лево + (112 + i * 42) * k, y - 8 * k), k, i + 1 <= есть + 1e-9, железо);
            bool хватает = есть >= нужно - 1e-9;
            Слово(хватает ? "есть" : $"есть {Дом.Ядро.Текст.G(System.Math.Floor(есть * 10) / 10)}", право, y, 20, хватает ? ТУСКЛО : НЕТ, слова, справа: true);
            y += 40 * k;
        }
        Запас("доски", м.досок, м.досок_есть, железо: false);
        Запас("железо", м.железа, м.железа_есть, железо: true);
        if (м.чем.Count > 0)
        {
            Слово("чем", лево, y, 22, СВЕТЛО, слова);
            float x = лево + 112 * k;
            bool первый = true;
            foreach (var и in м.чем)
            {
                string слово = (первый ? "" : "или ") + и.слово;
                Слово(слово, x, y, 22, и.есть ? ЦВЕТ.Lerp(Colors.White, 0.35f) : м.чем.Any(ч => ч.есть) ? ТУСКЛО : НЕТ, слова);
                x += слова.GetStringSize(слово + "  ", HorizontalAlignment.Left, -1, Mathf.RoundToInt(22 * k)).X;
                первый = false;
            }
            y += 40 * k;
        }
        // часы: кружок со стрелками
        var ц = new Vector2(лево + 10 * k, y - 8 * k);
        л.DrawArc(ц, 10 * k, 0, Mathf.Tau, 20, ТУСКЛО, 2.2f * k, true);
        л.DrawLine(ц, ц + new Vector2(0, -7 * k), ТУСКЛО, 2.2f * k, true);
        л.DrawLine(ц, ц + new Vector2(5 * k, 2 * k), ТУСКЛО, 2.2f * k, true);
        Слово($"≈{Дом.Ядро.Текст.G(м.часов)} ч", лево + 32 * k, y, 22, СВЕТЛО, слова);
        if (_клавиша_на_листе.Length > 0)
            Слово(_клавиша_на_листе, право, y, 22, СВЕТЛО, слова, справа: true);
    }

    /// <summary>Доска с торцом или лист с бортиком; нет — одним контуром.</summary>
    private static void Значок(Control л, Vector2 где, float k, bool есть, bool железо)
    {
        var край = железо
            ? new[] { new Vector2(-14, -9), new Vector2(13, -11), new Vector2(15, 9), new Vector2(-12, 11) }
            : new[] { new Vector2(-16, 1), new Vector2(13, -9), new Vector2(17, -2), new Vector2(-12, 9) };
        var т = System.Array.ConvertAll(край, в => где + в * k);
        var цвет = железо ? new Color("#9aa3ab") : new Color("#b98a52");
        л.DrawColoredPolygon(т, есть ? цвет : new Color(0, 0, 0, 0.55f));
        var контур = new[] { т[0], т[1], т[2], т[3], т[0] };
        л.DrawPolyline(контур, есть ? цвет.Darkened(0.55f) : ПУСТО.Lightened(0.15f), 2f * k, true);
        if (!есть)
            return;
        if (железо)
            foreach (var угол in new[] { new Vector2(-9, -5), new Vector2(9, -7), new Vector2(11, 5), new Vector2(-8, 7) })
                л.DrawCircle(где + угол * k, 1.7f * k, цвет.Darkened(0.5f));
        else
            foreach (float d in new[] { -1.5f, 2.5f })
                л.DrawLine(где + new Vector2(-12, 2 + d) * k, где + new Vector2(12, -6 + d) * k, цвет.Darkened(0.3f), 1.2f * k, true);
    }
}
