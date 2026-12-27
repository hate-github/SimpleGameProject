// Окно вопроса: то, что дом спрашивает здесь и сейчас.
//
// Правило одно для всех (ГДД 13): игроку показываются те же оценённые
// варианты, что видит NPC, и в том же порядке. Поэтому здесь нельзя
// три вещи, и они названы в навыке прямо: не решать за игрока,
// не фильтровать варианты, не сортировать их иначе.
//
// Порядок особенно: он приходит из ядра по убыванию веса, и номер варианта
// значит то же самое, что в консоли. Пересортировать список «поудобнее» —
// значит поменять игру, не заметив этого. Весов у ответов нет (26.12):
// в разговоре «наговорить · 0.00» — чужая бухгалтерия; они остались в телефоне.
//
// ----------------------------------------------------------------------
//
// **Вопроса дня здесь нет.** Это мысли героя о том, что делать, и лежат
// они в телефоне (`ТелефонUI`, вкладка «мысли»): нажать мысль — узнать,
// где она делается, а сделать — подойти туда и нажать клавишу действия
// (`Дом.Экран.Места`). Первые версии держали вопрос дня листом в углу —
// десять строк поверх подъезда, с цифрами, — и автор попросил убрать его
// с экрана: лист закрывал полподъезда и читался приказом, а это догадки.
//
// Здесь остаются вопросы-ситуации: стучат в дверь, зовут на вылазку,
// просят поделиться, спрашивает собрание. На них отвечают сейчас,
// и приходят они окном посередине: мышь свободна, герой стоит.
//
// **Ночи здесь тоже нет** (просьба автора, 28.09.2026): окном «спать»
// нажималось где угодно. Ночь — мысли в телефоне, как день: спать —
// в постели, дежурить — на площадке (`ДомУзел.Сон`).
// Номер — цифрой или щелчком.
//
// Повтор клавиши (<c>Echo</c>) отбрасывается, и это не мелочь: зажатый
// на полсекунды «0» однажды ответил за игрока на дюжину вопросов подряд.
// Один вопрос — одно нажатие.
//
// **Кто и о чём.** Первое окно показывало заголовок вопроса — «день 3,
// Оксана: соврать» — и под ним «соврать» и «сказать правду»: с кем
// разговор и о чём, понять было нельзя. Теперь сверху — кто перед тобой
// («Лида, кв.9»), под ним — что происходит и о чём спрашивают, а ответы
// подписаны словами (`Дом.Экран.Разговор`). Порядок и вес — прежние.
//
// **Собеседник** (24.12.2026; прежнюю чёрную полосу с фотографией автор
// не принял). Есть с кем говорить — вопрос стоит, как беседа (`ПоходUI`):
// поверх мира, слева внизу, и человек виден целиком; ответы — на той же туши
// и под той же стрелкой (`СтолбецОтветов`). Вопрос без собеседника — по-прежнему
// посередине.
//
// **Поверх вопроса открыли окно** (каким тоном соврать, беседа) — вопрос
// уступает ему место: лежат они в одном углу, и слова ложились друг на друга
// (автор 26.12, «меню прошлое не исчезло»). Окно закрыли без ответа — вопрос
// на месте. За этим следит он сам (`Уступить`): новое окно узлу не вспоминать.

using Godot;
using Дом.Экран;
using Дом.Ядро;

namespace Дом.Годот;

public partial class ВопросUI : PanelContainer
{
    private Label _заголовок = null!;
    private Label _что = null!;
    private Label _мысль = null!;
    private Label _подвал = null!;
    private Сцена? _сцена;
    private ScrollContainer _окно = null!;
    private СтолбецОтветов _кнопки = null!;
    private StyleBoxFlat _рамка = null!;
    private readonly StyleBoxEmpty _без_рамки = new();
    private bool _разговор;
    private System.Action<int>? _ответить;
    private ВопросИгроку? _текущий;

    private const int ВЫСОТА_КНОПКИ = 34;

    /// <summary>Открыто ли окно: пока открыто, герой стоит и мышь свободна.</summary>
    public bool Развёрнут => Visible;

    /// <summary>Вопрос задан и ждёт ответа — виден он или уступил место окну.</summary>
    public bool Стоит => Visible || _под_окном;

    /// <summary>Открыто ли окно, которому вопрос уступает место.</summary>
    public System.Func<bool>? Занято { get; set; }
    private bool _под_окном;

    /// <summary>С кем вопрос, пока окно открыто: гость у двери, просящий,
    /// зовущий — он стоит и смотрит на героя, как собеседник беседы.</summary>
    public string? Лицо => Visible ? _текущий?.с_кем : null;

    /// <summary>Верх слов разговора — или null: закрыто или вопрос посередине.</summary>
    public float? Верх_полосы => Visible && _разговор ? Position.Y : null;

    public ВопросИгроку? текущий => _текущий;

    public override void _Ready()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;
        _рамка = new StyleBoxFlat
        {
            BgColor = new Color(0.07f, 0.065f, 0.06f, 0.94f),
            BorderColor = new Color("#8a8474"),
            BorderWidthTop = 1,
            BorderWidthBottom = 1,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            ContentMarginLeft = 16,
            ContentMarginRight = 16,
            ContentMarginTop = 12,
            ContentMarginBottom = 12,
        };
        AddThemeStyleboxOverride("panel", _рамка);

        var столбец = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        столбец.AddThemeConstantOverride("separation", 8);
        AddChild(столбец);

        _заголовок = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        Стиль.Заголовком(_заголовок, 24);
        _заголовок.AddThemeColorOverride("font_color", new Color("#e8e2d0"));
        столбец.AddChild(_заголовок);

        _что = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _что.AddThemeFontSizeOverride("font_size", 16);
        _что.AddThemeColorOverride("font_color", new Color("#e8d8a8"));
        столбец.AddChild(_что);
        // что герой помнит о нём из прошлых жизней (ГДД 10) — своей строкой
        _мысль = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _мысль.AddThemeFontSizeOverride("font_size", 15);
        _мысль.AddThemeColorOverride("font_color", new Color("#b9a4c8"));
        столбец.AddChild(_мысль);

        // Список прокручивается, а не растёт без предела: ночью вариантов
        // бывает по два на соседа
        _окно = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        столбец.AddChild(_окно);

        // вопрос приходит сам, посреди чужого дела: клавиша, нажатая не ему, не ответ
        _кнопки = new СтолбецОтветов { SizeFlagsHorizontal = SizeFlags.ExpandFill, Не_сразу = 0.9 };
        _кнопки.AddThemeConstantOverride("separation", 2);
        _окно.AddChild(_кнопки);

        _подвал = new Label();
        _подвал.AddThemeFontSizeOverride("font_size", 12);
        _подвал.AddThemeColorOverride("font_color", new Color("#8a8474"));
        столбец.AddChild(_подвал);
    }

    /// <summary>Показать вопрос со словами к нему (<paramref name="сцена"/>
    /// считается, пока дом спит). Вопрос дня не показывается: он в телефоне.</summary>
    public void Показать(ВопросИгроку в, Сцена сцена, System.Action<int> ответить)
    {
        _текущий = в;
        _сцена = сцена;
        _ответить = ответить;
        Visible = в.вопрос is not (Вопрос.ЧТО_ДЕЛАТЬ or Вопрос.НОЧЬ);
        _разговор = Visible && в.с_кем is not null;
        AddThemeStyleboxOverride("panel", _разговор ? _без_рамки : _рамка);
        _под_окном = false;
        Разложить();
        Уступить();
    }

    /// <summary>Поверх открыли окно — спрятаться; закрыли — вернуться на место.</summary>
    private void Уступить()
    {
        bool под = Стоит && Занято?.Invoke() == true;
        if (под == _под_окном)
            return;
        _под_окном = под;
        Visible = !под;
        if (Visible)
            Разложить();
    }

    public void Убрать()
    {
        Visible = false;
        _под_окном = false;
        _разговор = false;
        _текущий = null;
        _сцена = null;
        _ответить = null;
        Очистить();
    }

    /// <summary>Разложить заново — после настроек.</summary>
    public void Переписать()
    {
        if (Visible)
            Разложить();
    }

    private void Разложить()
    {
        Очистить();
        if (_текущий is null || !Visible)
            return;
        var сцена = _сцена;
        _заголовок.Text = сцена is { кто.Length: > 0 } ? сцена.кто : _текущий.заголовок;
        _что.Text = сцена?.что is { Length: > 0 } что ? char.ToUpperInvariant(что[0]) + что[1..] : "";
        _что.Visible = _что.Text.Length > 0;
        _мысль.Text = сцена?.мысль is { } мысль ? $"— {мысль}" : "";
        _мысль.Visible = _мысль.Text.Length > 0;
        // в разговоре — только слова: кто это, видно самому, и имя уже в них
        _заголовок.Visible = !_разговор;
        _подвал.Visible = !_разговор;
        int кегль = _разговор ? Стиль.Кегль_разговора(Экран.Y, _текущий.варианты.Count) : 16;
        foreach (var (л, цвет) in new[] { (_что, new Color(_разговор ? "#ece4cf" : "#e8d8a8")), (_мысль, new Color("#b9a4c8")) })
        {
            if (_разговор)
                Стиль.Над_ответами(л, кегль, цвет, Стиль.Слева(Экран.X), Слов);
            else
            {
                л.AddThemeFontSizeOverride("font_size", кегль);
                л.AddThemeColorOverride("font_color", цвет);
                л.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                л.SizeFlagsHorizontal = SizeFlags.Fill;
                л.RemoveThemeStyleboxOverride("normal");
                л.GetNodeOrNull("тушь")?.Free();
            }
        }
        _подвал.Text = $"день {_текущий.день} · ответ — щелчком или цифрой";
        for (int i = 0; i < _текущий.варианты.Count; i++)
        {
            int номер = i;                         // замыкание берёт копию
            if (сцена?.нельзя.Contains(i) == true)
                continue;                          // дать нечего — и ответа нет (`Разговор.Нечем`)
            string строка = сцена is not null && i < сцена.ответы.Count
                ? сцена.ответы[i] : _текущий.варианты[i].строка;
            var кнопка = new Button
            {
                Text = _разговор ? строка : i < 10 ? $"{i}.  {строка}" : $"     {строка}",
                Alignment = HorizontalAlignment.Left,
                FocusMode = FocusModeEnum.None,
                CustomMinimumSize = new Vector2(0, ВЫСОТА_КНОПКИ - 2),
            };
            if (_разговор)
            {
                кнопка.CustomMinimumSize = Vector2.Zero;
                _кнопки.Ответ(кнопка, Пузырь.Цифра_ответа(i), кегль, Стиль.Слева(Экран.X), Слов, тихо: false);
            }
            else
                _кнопки.AddChild(кнопка);
            кнопка.Pressed += () => _ответить?.Invoke(номер);
        }
        Лечь();
    }

    private Vector2 Экран => GetParentControl()?.Size ?? GetViewportRect().Size;

    /// <summary>Шире этого слова разговора не идут — переносятся.</summary>
    private float Слов => Mathf.Max(360, Экран.X * 0.34f);

    private float Ширина => _разговор ? Стиль.Слева(Экран.X) + Слов + 110 : Mathf.Min(760, Экран.X * 0.62f);

    /// <summary>Посередине экрана, а разговор — слева внизу; высота —
    /// по числу вариантов, но не выше экрана.</summary>
    private void Лечь()
    {
        var экран = Экран;
        float ширина = Ширина;
        float список = _разговор ? Mathf.Min(экран.Y * 0.52f, _кнопки.GetCombinedMinimumSize().Y)
                                 : Mathf.Min(экран.Y * 0.6f, _кнопки.GetChildCount() * ВЫСОТА_КНОПКИ);
        _окно.CustomMinimumSize = new Vector2(0, список);
        float высота = Mathf.Min(экран.Y - 80, GetCombinedMinimumSize().Y);
        Size = new Vector2(ширина, высота);
        Position = _разговор ? new Vector2(0, экран.Y * 0.93f - высота)
                             : new Vector2((экран.X - ширина) / 2, (экран.Y - высота) / 2);
    }

    public override void _Process(double delta)
    {
        Уступить();
        if (!Visible)
            return;
        Лечь();
    }

    /// <summary>Убрать кнопки. `QueueFree` снимает узел не сразу, поэтому
    /// его сначала отцепляют: иначе раскладка успевает посчитать высоту
    /// вместе с теми кнопками, которых уже нет.</summary>
    private void Очистить()
    {
        _кнопки.Сначала();
        foreach (var узел in _кнопки.GetChildren())
        {
            _кнопки.RemoveChild(узел);
            узел.QueueFree();
        }
    }

    /// <summary>Цифра — вариант. Повтор клавиши отбрасывается.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (!Visible || _текущий is null || e is not InputEventKey к)
            return;
        if (_разговор && _кнопки.Ввод(e))
        {
            AcceptEvent();
            return;
        }
        if (!к.Pressed || к.Echo)
            return;
        int номер = к.Keycode switch
        {
            >= Key.Key0 and <= Key.Key9 => (int)(к.Keycode - Key.Key0),
            >= Key.Kp0 and <= Key.Kp9 => (int)(к.Keycode - Key.Kp0),
            _ => -1,
        };
        if (_разговор && номер >= 0)
            номер = Пузырь.Ответ_цифры(номер);
        if (номер >= 0 && номер < _текущий.варианты.Count)
        {
            _ответить?.Invoke(номер);
            AcceptEvent();
        }
    }
}
