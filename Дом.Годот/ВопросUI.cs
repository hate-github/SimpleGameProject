// Окно вопроса: то, что дом спрашивает здесь и сейчас.
//
// Правило одно для всех (ГДД 13): игроку показываются те же оценённые
// варианты, что видит NPC, и в том же порядке. Поэтому здесь нельзя
// три вещи, и они названы в навыке прямо: не решать за игрока,
// не фильтровать варианты, не сортировать их иначе.
//
// Порядок особенно: он приходит из ядра по убыванию веса, и номер варианта
// значит то же самое, что в консоли. Пересортировать список «поудобнее» —
// значит поменять игру, не заметив этого. Вес показывается: объяснение
// решения — часть игры, а не отладка.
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
// **Лицо** (просьба автора 01.10.2026: «при диалоге — окно, как на
// скриншоте, но в стиле игры»). Есть собеседник и у него есть лицо
// (`ПортретUI`, `data/лица.json`) — окно становится разговором: слева
// лицо в рамке, справа кто и что говорит, ниже ответы, и стоит оно внизу
// экрана, чтобы сосед в дверях оставался виден. Сверху — тонкая полоса
// цвета вести: так разговор отличается от вопроса без собеседника, который
// по-прежнему посередине.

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
    private VBoxContainer _кнопки = null!;
    private ПортретUI _портрет = null!;
    private StyleBoxFlat _рамка = null!, _рамка_разговора = null!;
    private bool _разговор;
    private System.Action<int>? _ответить;
    private ВопросИгроку? _текущий;

    private const int ВЫСОТА_КНОПКИ = 34;

    /// <summary>Открыто ли окно: пока открыто, герой стоит и мышь свободна.</summary>
    public bool Развёрнут => Visible;

    /// <summary>С кем вопрос, пока окно открыто: гость у двери, просящий,
    /// зовущий — он стоит и смотрит на героя, как собеседник беседы.</summary>
    public string? Лицо => Visible ? _текущий?.с_кем : null;

    /// <summary>Верх полосы разговора — или null: закрыто или вопрос посередине.</summary>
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
        // разговор: та же рамка, плотнее, и полоса цвета вести сверху
        _рамка_разговора = (StyleBoxFlat)_рамка.Duplicate();
        _рамка_разговора.BgColor = new Color(0.06f, 0.055f, 0.05f, 0.97f);
        _рамка_разговора.BorderColor = new Color("#d8b070");
        _рамка_разговора.BorderWidthTop = 3;
        _рамка_разговора.BorderWidthLeft = 0;
        _рамка_разговора.BorderWidthRight = 0;
        _рамка_разговора.BorderWidthBottom = 0;
        _рамка_разговора.ContentMarginTop = 14;
        AddThemeStyleboxOverride("panel", _рамка);

        var ряд = new HBoxContainer();
        ряд.AddThemeConstantOverride("separation", 18);
        AddChild(ряд);
        _портрет = new ПортретUI();
        ряд.AddChild(_портрет);
        var столбец = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        столбец.AddThemeConstantOverride("separation", 8);
        ряд.AddChild(столбец);

        _заголовок = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _заголовок.AddThemeFontSizeOverride("font_size", 20);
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

        _кнопки = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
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
        // есть собеседник с лицом — это разговор: лицо слева, окно внизу
        // нет у него портрета — всё равно разговор: полосой внизу, чтобы видеть его самого
        _разговор = Visible && (_портрет.Показать(в.с_кем) || в.с_кем is not null);
        AddThemeStyleboxOverride("panel", _разговор ? _рамка_разговора : _рамка);
        Разложить();
    }

    public void Убрать()
    {
        Visible = false;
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
        _что.Text = сцена?.что ?? "";
        _что.Visible = _что.Text.Length > 0;
        _мысль.Text = сцена?.мысль is { } мысль ? $"— {мысль}" : "";
        _мысль.Visible = _мысль.Text.Length > 0;
        _подвал.Text = $"день {_текущий.день} · ответ — щелчком или цифрой";
        for (int i = 0; i < _текущий.варианты.Count; i++)
        {
            int номер = i;                         // замыкание берёт копию
            string строка = сцена is not null && i < сцена.ответы.Count
                ? сцена.ответы[i] : _текущий.варианты[i].строка;
            var кнопка = new Button
            {
                Text = i < 10 ? $"{i}.  {строка}" : $"     {строка}",
                Alignment = HorizontalAlignment.Left,
                FocusMode = FocusModeEnum.None,
                CustomMinimumSize = new Vector2(0, ВЫСОТА_КНОПКИ - 2),
            };
            кнопка.Pressed += () => _ответить?.Invoke(номер);
            _кнопки.AddChild(кнопка);
        }
        Лечь();
    }

    /// <summary>Посередине экрана, а разговор — внизу и шире; высота —
    /// по числу вариантов, но не выше экрана.</summary>
    private void Лечь()
    {
        var экран = GetParentControl()?.Size ?? GetViewportRect().Size;
        int строк = _кнопки.GetChildCount();
        float ширина = _разговор ? Mathf.Min(1000, экран.X * 0.8f) : Mathf.Min(760, экран.X * 0.62f);
        float список = Mathf.Min(экран.Y * (_разговор ? 0.42f : 0.6f), строк * ВЫСОТА_КНОПКИ);
        _окно.CustomMinimumSize = new Vector2(0, список);
        float высота = Mathf.Min(экран.Y - 80, GetCombinedMinimumSize().Y);
        Size = new Vector2(ширина, высота);
        Position = new Vector2((экран.X - ширина) / 2,
                               _разговор ? экран.Y - высота - 28 : (экран.Y - высота) / 2);
    }

    private double _жизнь;                    // дыхание портрета (вечер 02.12)

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        Лечь();
        // лицо того, кто у двери, еле заметно дышит — как в окне беседы (`ПоходUI`)
        if (_разговор)
        {
            _жизнь += delta;
            _портрет.PivotOffset = _портрет.Size / 2;
            float дыхание = 1f + 0.008f * Mathf.Sin((float)_жизнь * 1.6f);
            _портрет.Scale = new Vector2(дыхание, дыхание);
        }
    }

    /// <summary>Убрать кнопки. `QueueFree` снимает узел не сразу, поэтому
    /// его сначала отцепляют: иначе раскладка успевает посчитать высоту
    /// вместе с теми кнопками, которых уже нет.</summary>
    private void Очистить()
    {
        foreach (var узел in _кнопки.GetChildren())
        {
            _кнопки.RemoveChild(узел);
            узел.QueueFree();
        }
    }

    /// <summary>Цифра — вариант. Повтор клавиши отбрасывается.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (!Visible || _текущий is null || e is not InputEventKey к
            || !к.Pressed || к.Echo)
            return;
        int номер = к.Keycode switch
        {
            >= Key.Key0 and <= Key.Key9 => (int)(к.Keycode - Key.Key0),
            >= Key.Kp0 and <= Key.Kp9 => (int)(к.Keycode - Key.Kp0),
            _ => -1,
        };
        if (номер >= 0 && номер < _текущий.варианты.Count)
        {
            _ответить?.Invoke(номер);
            AcceptEvent();
        }
    }
}
