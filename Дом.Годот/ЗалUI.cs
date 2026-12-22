// Слова зала на экране (22.12.2026): голос глаза — под ним, ниже середины
// и своим шрифтом: сверху строка закрывала ему бровь; мысль героя — снизу, как
// мысли на ходу; что сказать — строками под вопросом. Темнота поверх мира — здесь же: в зале закрывают и открывают глаза.
//
// Шрифт глаза — моноширинный, машинописный, больше нигде в игре его нет: по нему
// его потом и узнают (сюжет автора: «шрифт у человека будет такой же как и у
// глаза-сущности»). Берётся из системы: файла шрифта у нас нет.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ЗалUI : Control
{
    private ColorRect _тьма = null!;
    private Label _глаз = null!, _мысль = null!, _жми = null!;
    private VBoxContainer _выбор = null!;
    private System.Action<int>? _выбрал;
    private float _тьма_цель, _тьма_скорость = 1f;
    private float _печать = -1f;
    private double _держит;
    private Label? _пишет;
    private double _знаков;
    private Настроение? _чем;                       // с каким лицом говорит глаз; у мысли — null
    private int _сказано;                           // сколько знаков уже прозвучало
    private float _молчит;                          // дух переводит: на точке и запятой
    private readonly AudioStreamPlayer[] _голос = new AudioStreamPlayer[3];
    private int _чей_черёд;

    /// <summary>Шрифт глаза — и администратора, когда дойдёт до него.</summary>
    public static readonly Font ШРИФТ = new SystemFont
    {
        FontNames = new[] { "Courier New", "Liberation Mono", "DejaVu Sans Mono", "monospace" },
        FontWeight = 700,
    };

    /// <summary>Открыт выбор: нужна мышь, герой стоит.</summary>
    public bool Выбирает => _выбор.Visible || Пишет;

    /// <summary>Набирает слово: буквы — полю, а не залу.</summary>
    public bool Пишет => _поле_слова.Visible;
    /// <summary>Идут титры.</summary>
    public bool Титры_идут => _титры.Visible;
    /// <summary>Чужой голос на экране (телефон): чьей записью он бубнит; null — не чужой.</summary>
    public string? Голосит => _печать >= 0f && ReferenceEquals(_пишет, _мысль) ? _чужой : null;

    /// <summary>Строка печатается или дочитывается.</summary>
    public bool Говорит => _печать >= 0f || _держит > 0;

    /// <summary>Глаз говорит — гул зала гуще; герой думает — слышен голос мысли.</summary>
    public bool Говорит_глаз => _печать >= 0f && ReferenceEquals(_пишет, _глаз);
    public bool Печатает_мысль => _печать >= 0f && ReferenceEquals(_пишет, _мысль) && _чужой is null;

    /// <summary>Проба: выбрать ответ, как мышью.</summary>
    public void Ответить(int номер) => Выбрать(номер);

    /// <summary>Совсем темно — или совсем бело: мира не видно.</summary>
    public bool Темно => _тьма.Color.A > 0.995f;

    /// <summary>Темнота сошла совсем.</summary>
    public bool Светло => _тьма.Color.A < 0.005f;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _тьма = new ColorRect { Color = new Color(0, 0, 0, 0), MouseFilter = MouseFilterEnum.Ignore };
        _тьма.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_тьма);
        _глаз = Строка(new Color("#f0dfbd"), 30, 0.12f, 0.88f, 0.68f);
        _глаз.AddThemeFontOverride("font", ШРИФТ);
        _глаз.AddThemeConstantOverride("outline_size", 9);
        // чёрная полоса под словами: пол под глазом светлый, буквы на нём тонут
        Подложка.Дать(_глаз, 0.86f);
        _мысль = Строка(new Color("#d9cfb8"), 20, 0.2f, 0.8f, 0.80f);
        _жми = Строка(new Color("#e8e2d0"), 18, 0.25f, 0.75f, 0.60f);
        Подложка.Дать(_жми, 0.6f);
        Подложка.Дать(_мысль, 0.5f);
        _выбор = new VBoxContainer { Visible = false };
        _выбор.AddThemeConstantOverride("separation", 8);
        _выбор.SetAnchorsPreset(LayoutPreset.FullRect);
        _выбор.AnchorLeft = 0.30f;
        _выбор.AnchorRight = 0.70f;
        // растёт от низа вверх: шесть вопросов к глазу за нижний край не уходят
        _выбор.AnchorTop = _выбор.AnchorBottom = 0.965f;
        _выбор.GrowVertical = GrowDirection.Begin;
        AddChild(_выбор);
        Слово_построить();
        Титры_построить();
        // слог длиннее, чем промежуток до следующего: хвосты ложатся внахлёст
        for (int i = 0; i < _голос.Length; i++)
            AddChild(_голос[i] = new AudioStreamPlayer { Bus = Шины.ШАГИ, Name = $"голос_глаза{i}" });
        Visible = false;
    }

    private Label Строка(Color цвет, int размер, float слева, float справа, float сверху)
    {
        var л = new СтрокаНаФоне
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
            AnchorLeft = слева, AnchorRight = справа, AnchorTop = сверху, AnchorBottom = сверху,
            // переносы считаются по целой строке: слово не перескакивает, пока печатается
            VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping,
        };
        л.AddThemeColorOverride("font_color", цвет);
        л.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.92f));
        л.AddThemeConstantOverride("outline_size", 6);
        л.AddThemeFontSizeOverride("font_size", размер);
        AddChild(л);
        return л;
    }

    /// <summary>Экран темнеет или светлеет за <paramref name="секунд"/>; ноль — сразу.</summary>
    public void Тьма(bool да, float секунд)
    {
        _тьма_цель = да ? 1f : 0f;
        _тьма_скорость = секунд > 0f ? 1f / секунд : 0f;
        if (секунд <= 0f)
            _тьма.Color = _цвет with { A = _тьма_цель };
        if (да && _тьма.Color.A < 0.02f || да && секунд <= 0f)
            Цвет(Colors.Black);
    }

    /// <summary>Всё заливает светом за <paramref name="секунд"/>; гаснет он той же
    /// `Тьма(false)` — белым, каким пришёл.</summary>
    public void Засветить(float секунд)
    {
        Тьма(true, секунд);
        Цвет(new Color("#fff6e2"));
    }

    private Color _цвет = Colors.Black;

    private void Цвет(Color к)
    {
        _цвет = к;
        _тьма.Color = к with { A = _тьма.Color.A };
    }

    /// <summary>Глаз говорит — с этим лицом: от него и темп, и голос.</summary>
    public void Глаз(string что, Настроение чем)
    {
        Печатать(_глаз, что, ГолосГлаза.Печать(чем));
        _чем = чем;
    }

    public void Мысль(string что) => Печатать(_мысль, "— " + что, Зал.ПЕЧАТЬ_МЫСЛИ);

    /// <summary>Говорит кто-то третий — мама в телефоне: строка его, тире уже в ней.</summary>
    public void Голос(string что, string запись)
    {
        Печатать(_мысль, что, Зал.ПЕЧАТЬ_МЫСЛИ);
        _чужой = запись;
    }

    private string? _чужой;

    private void Печатать(Label куда, string что, double знаков)
    {
        _глаз.Text = "";
        _мысль.Text = "";
        куда.Text = что;
        куда.VisibleCharacters = 0;
        _пишет = куда;
        _знаков = знаков;
        _печать = 0f;
        _чем = null;
        _чужой = null;
        _сказано = 0;
        _молчит = 0f;
        _держит = Зал.Дочитать(что);
    }

    /// <summary>Клавиша действия: допечатать, а допечатано — дальше.</summary>
    public void Поторопить()
    {
        if (Титры_идут)
        {
            _титры_t = Mathf.Max(_титры_t, _титры_готовы);
            return;
        }
        if (_печать >= 0f && _пишет is { } л)
        {
            л.VisibleCharacters = -1;
            _печать = -1f;
        }
        else
            _держит = 0;
    }

    /// <summary>Подсказка под прицелом или просьба нажать клавишу.</summary>
    public void Жми(string что) => _жми.Text = что;

    public void Молчать()
    {
        _глаз.Text = "";
        _мысль.Text = "";
        _печать = -1f;
        _держит = 0;
        _пишет = null;
    }

    public void Спросить(IReadOnlyList<string> что, System.Action<int> выбрал)
    {
        foreach (var н in _выбор.GetChildren())
        {
            _выбор.RemoveChild(н);
            н.QueueFree();
        }
        _выбрал = выбрал;
        if (что.Count > 4)
            Молчать();                      // длинный список встаёт на место строки
        for (int i = 0; i < что.Count; i++)
        {
            int номер = i;
            var к = new Button { Text = $"{i + 1}.  {что[i]}", FocusMode = FocusModeEnum.None, Alignment = HorizontalAlignment.Left };
            к.AddThemeFontSizeOverride("font_size", 20);
            к.Pressed += () => Выбрать(номер);
            _выбор.AddChild(к);
        }
        _выбор.Visible = true;
    }

    private void Выбрать(int номер)
    {
        if (!_выбор.Visible)
            return;
        _выбор.Visible = false;
        _выбрал?.Invoke(номер);
    }

    /// <summary>Цифра — ответ с этим номером. True — съели клавишу.</summary>
    public bool Цифра(InputEvent e)
    {
        if (!Выбирает || e is not InputEventKey { Pressed: true, Echo: false } к)
            return false;
        int n = к.PhysicalKeycode is >= Key.Key1 and <= Key.Key9 ? (int)(к.PhysicalKeycode - Key.Key1)   // клавиша: номер ответа, как в окнах разговора
              : к.PhysicalKeycode is >= Key.Kp1 and <= Key.Kp9 ? (int)(к.PhysicalKeycode - Key.Kp1) : -1;
        if (n < 0 || n >= _выбор.GetChildCount())
            return false;
        Выбрать(n);
        return true;
    }

    public void Убрать()
    {
        Молчать();
        Жми("");
        _выбор.Visible = false;
        _выбрал = null;
        _поле_слова.Visible = false;
        _титры.Visible = false;
        _музыка?.Stop();
        Цвет(Colors.Black);
        Visible = false;
    }

    /// <summary>Кадр: темнота, печать, сколько ещё держать строку.</summary>
    public void Кадр(double dt)
    {
        if (_тьма_скорость > 0f)
            _тьма.Color = _цвет with { A = Mathf.MoveToward(_тьма.Color.A, _тьма_цель, (float)dt * _тьма_скорость) };
        Титры_кадр((float)dt);
        Подложка.По_тексту(_глаз, Size.X * 0.74f, Size.X / 2, Size.Y * 0.67f);
        Подложка.По_тексту(_мысль, Size.X * 0.6f, Size.X / 2, Size.Y * 0.80f);
        Подложка.По_тексту(_жми, Size.X * 0.5f, Size.X / 2, Size.Y * 0.57f);
        if (_печать >= 0f && _пишет is { } л)
        {
            if (_молчит > 0f)
                _молчит -= (float)dt;
            else
                _печать += (float)(dt * _знаков);
            if (_чем is { } чем)
                Проговорить(л.Text, чем);
            if (_печать >= л.Text.Length)
            {
                л.VisibleCharacters = -1;
                _печать = -1f;
            }
            else
                л.VisibleCharacters = (int)_печать;
        }
        else if (_держит > 0)
            _держит -= dt;                  // строка остаётся до следующей: вопрос глаза виден, пока отвечают
    }

    /// <summary>Напечатанное — вслух: слог на гласной, вдох на точке. За кадр —
    /// не больше одного слога: на просадке кадров слоги не ложатся аккордом.</summary>
    private void Проговорить(string текст, Настроение чем)
    {
        bool звучал = false;
        for (; _сказано < Mathf.Min((int)_печать, текст.Length); _сказано++)
        {
            if (!звучал && ГолосГлаза.На_знаке(текст, _сказано, чем) is { } с && Звуки.Взять(с.запись) is { } поток)
            {
                var г = _голос[_чей_черёд++ % _голос.Length];
                г.Stream = поток;
                г.PitchScale = с.высота;
                г.VolumeDb = с.дб;
                г.Play();
                Слогов++;
                звучал = true;
            }
            if (ГолосГлаза.Пауза(текст, _сказано) is > 0f and var п)
            {
                _молчит = п;
                _печать = ++_сказано;               // печать встала здесь же
                break;
            }
        }
    }

    /// <summary>Проба: сколько слогов прозвучало за зал.</summary>
    public int Слогов { get; private set; }

    /// <summary>Проба: что на экране словами.</summary>
    public string Сейчас()
        => $"глаз «{_глаз.Text}», мысль «{_мысль.Text}», жми «{_жми.Text}», тьма {_тьма.Color.A:0.00}, "
           + $"слогов {Слогов}, "
           + (Титры_идут ? $"титры {_титры_t:0.0}: {string.Join(" | ", _титры.GetChildren().OfType<Label>().Select(л => $"{л.Text}@{л.Modulate.A:0.0}"))}, " : "")
           + (Пишет ? "просит слово" : Выбирает ? "выбор: " + string.Join(" / ", _выбор.GetChildren().OfType<Button>().Select(к => к.Text)) : "без выбора");
}
