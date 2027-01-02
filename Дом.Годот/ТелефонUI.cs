// Телефон (ГДД 19). Четыре приложения: мысли, чат подъезда, заметки
// и сервисы — займы и доставка, пока город живёт обычной жизнью
// (до метели; `ДомУзел.Сервисы`).
//
// Мысли — это вопрос дня: что приходит в голову сделать, по весу, как дом
// его и собрал (порядок не трогается; веса игроку не показывают — F2 31.12, № 35). Мысли одного дела
// с разными целями — одной строкой (автор: «читать долго; нажимаешь
// говорить — там тебе дают варианты, с кем говорить»): «поговорить — с кем
// ▸ 6», нажал — раскрылись цели в том же порядке, по весу. Нажать мысль —
// не сделать её, а узнать, где она делается (`Дом.Экран.Места`): делают
// ногами, у места, клавишей действия. Выбранная мысль закрепляется
// строкой на экране, и у своего места клавиша делает именно её, а не ту,
// что дом взвесил выше. Раньше вопрос дня висел листом поверх подъезда;
// автор попросил убрать его в телефон — это догадки героя, а не приказ.
//
// Чат — общий чат жильцов: он уже есть в симуляции и уже что-то делает
// с домом. Реплика в нём — не украшение, а способ узнать, у кого что есть
// и кто кого боится. Под ним — «написать в чат» (ГДД 14: «игрок выбирает
// тему»): пять тем, у «кто это был?» — кого назвать. Что реплика делает
// с домом — `Дом.Ядро/Петля/ЧатГероя.cs`; когда можно — решает узел.
//
// Заметки — то, что герой записал о людях и местах (ГДД 10) и что
// переносится между жизнями. Разница между вкладками принципиальная:
// чат живёт одну метель и обнуляется вместе с ней, заметки живут дольше
// героя. Поэтому у них разные источники: чат берётся из ленты сеанса,
// заметки — из наследия.
//
// Экран ничего не решает: он берёт готовые записи и кладёт их в столбик.
// Что сказано и кем — решено в `Дом.Ядро/Чат.cs`; что записано и о ком —
// в `Дом.Ядро/Петля`.
//
// Поля ввода нет и не будет: слова — заготовленные (ГДД 14: «реплики
// заготовлены вручную»), выбирается тема. Раньше не было и тем: пока
// в симуляции не было действия «написать в чат», кнопка ничего бы не делала;
// теперь у реплики героя те же последствия, что у соседской (`Чат.Последствия`).
//
// **Телефон в руке** (просьба автора, 28.09.2026: «чтобы доставался телефон,
// а не вылезало окно»). Это не панель в углу, а сам телефон: корпус,
// экран, строка состояния с часами героя; по клавише он выезжает снизу
// справа — как из кармана в правую руку — и уезжает вниз, когда его убрали.
// Пока он в руке, в руке нет ничего другого (`ДомУзел` прячет предмет).
// Что «открыт» — отдельно от того, виден ли: убранный телефон ещё уезжает
// вниз, а мышь и время уже вернулись миру.
//
// **Главный экран со значками** (просьба автора 02.12.2026: «кнопки сверху
// не очень — хочу иконки на экране телефона»). Вкладок сверху больше нет:
// телефон открывается на главном экране — сетка значков (`ЗначокТелефона`),
// нажал — приложение во весь экран, сверху «← назад» и его имя. Фонарик
// и «провести время» — тоже значки: фонарик горит жёлтым, пока включён.
// Непрочитанные сообщения — красный кружок на конверте. Сел телефон — значки
// серые, кроме мыслей: мысли — голова героя, а не приложение.

using Godot;
using Дом.Экран;
using Дом.Ядро;

namespace Дом.Годот;

public partial class ТелефонUI : PanelContainer
{
    private VBoxContainer _мысли = null!;
    private Label _мысли_шапка = null!;
    private Label _как = null!;
    private ВопросИгроку? _вопрос;
    private IReadOnlyList<string> _подсказки = System.Array.Empty<string>();
    private RichTextLabel _чат = null!;
    private VBoxContainer _написать = null!;     // темы — или соседи для «кто это был?»
    private Label _написать_шапка = null!;
    private string? _тема_выбрана;               // тема ждёт, кого назвать

    /// <summary>Почему сейчас не написать в чат — или null, если можно.
    /// Ставится корневым узлом.</summary>
    public System.Func<string?>? Чат_нельзя { get; set; }

    /// <summary>Кого можно назвать в «кто это был?»: id и как его зовёт герой.</summary>
    public System.Func<IReadOnlyList<(string id, string имя)>>? Соседи_дай { get; set; }

    /// <summary>Написать в чат: тема (`ЧатГероя.ТЕМЫ`) и, у подозрения, кого.</summary>
    public System.Action<string, string?>? Написать { get; set; }
    private RichTextLabel _заметки = null!;
    private VBoxContainer _увиденное = null!;   // видел сам, можно записать
    private RichTextLabel _новости = null!;
    private int _новостей = -1;             // сколько новостей нарисовано
    // сообщения — чатами (08.12): поля в `ТелефонUI.Переписка.cs`
    private VBoxContainer? _сервисы;
    private Label _сервисы_шапка = null!;

    /// <summary>Что во вкладке «сервисы»: шапка (деньги, долги, заказ) и строки;
    /// строка без дела — подпись раздела. Ставится корневым узлом.</summary>
    public System.Func<(string шапка, IReadOnlyList<СтрокаОкна> строки)>? Сервисы_дай { get; set; }

    /// <summary>Запись камеры на пролёт (ГДД 15): шапка и строки — или null,
    /// камеры нет, и вкладки не видно. Ставится корневым узлом.</summary>
    public System.Func<(string шапка, IReadOnlyList<Дом.Экран.СтрокаКамеры> строки)?>? Камера_дай { get; set; }
    private RichTextLabel _камера = null!;
    private string? _камера_текст;          // что нарисовано: перерисовывать, только если иное
    private TabContainer _вкладки = null!;
    private Control _главный = null!;          // главный экран — сетка значков
    private HBoxContainer _шапка = null!;      // «← назад» и имя приложения
    private Label _шапка_имя = null!;
    private readonly Dictionary<string, ЗначокТелефона> _значки = new(System.StringComparer.Ordinal);
    private readonly Dictionary<int, string> _имена_страниц = new();
    private Label _время = null!;
    private Label _сеть = null!;
    private bool _был_сел;
    private Tween? _ход;
    private int _показано;                  // сколько реплик чата уже на экране
    private string _заметки_подпись = "";   // что нарисовано в заметках: прежние, свои, вычеркнутые
    private readonly HashSet<string> _раскрыто = new(System.StringComparer.Ordinal);   // какие дела раскрыты

    /// <summary>Как назвать цель мысли — соседа так, как его знает герой;
    /// null — как написал дом. Ставится корневым узлом.</summary>
    public System.Func<object?, string?>? Цель_словами { get; set; }

    /// <summary>Как дело звучит строкой-группой: «поговорить — с кем».</summary>
    private static readonly Dictionary<string, string> ГРУППЫ = new(System.StringComparer.Ordinal)
    {
        ["разговор"] = "поговорить — с кем",
        ["попросить"] = "попросить — у кого",
        ["поделиться"] = "поделиться — с кем",
        ["вернуть"] = "вернуть долг — кому",
        ["обмен"] = "поменяться — с кем",
        ["лечить"] = "полечить — кого",
        ["проведать"] = "проведать — кого",
        ["шепнуть"] = "шепнуть — кому",
        ["подбросить"] = "подбросить — кому",
        ["подкараулить"] = "подкараулить — кого",
        ["позвать"] = "позвать — кого",
        ["отдать_на_ночь"] = "отдать ребёнка на ночь — кому",
        ["отнять"] = "отнять — у кого",
        ["кража_днём"] = "украсть днём — у кого",
        ["кража"] = "украсть — у кого",
        ["обобрать"] = "обобрать — кого",
        ["убить_соседа"] = "убить — кого",
        ["налёт"] = "налёт — на кого",
        ["наблюдение"] = "понаблюдать — за кем",
        ["переехать"] = "переехать — к кому",
        ["выгнать"] = "выгнать — кого",
        ["занять"] = "занять квартиру — какую",
        ["разбор"] = "разобрать — что",
        ["тело"] = "тело — чьё",
        ["вынести"] = "вынести — что",
        ["вылазка"] = "вылазка — куда",
        ["вылазка_двор"] = "вылазка во двор — куда",
        ["вылазка_чужое"] = "вылазка — к чужому",
        ["кладовая"] = "к кладовой — к какой",
        ["вскрыть_кладовую"] = "вскрыть кладовую — какую",
    };

    /// <summary>Откуда брать чат. Ставится корневым узлом.</summary>
    public Сеанс? Сеанс { get; set; }

    /// <summary>Откуда брать заметки: они переживают жизнь.</summary>
    public Наследие? Наследие { get; set; }

    /// <summary>Мысль выбрана: её номер в вопросе и строка «где». Корень
    /// закрепляет её на экране.</summary>
    public System.Action<int, string>? Выбрано { get; set; }

    /// <summary>Часы героя для строки состояния. Ставится корневым узлом.</summary>
    public System.Func<string>? Часы_дай { get; set; }

    /// <summary>Сеть и заряд для строки состояния: «▂▄▆█ 87%». Ставится
    /// корневым узлом (ГДД 19; `Дом.Ядро/Петля/Телефон.cs`).</summary>
    public System.Func<string>? Сеть_дай { get; set; }

    /// <summary>Новости (ГДД 19): до метели — летопись, в метель — события
    /// дня, пока ловит сеть. Ставится корневым узлом (`Дом.Экран.Новости`).</summary>
    public System.Func<IReadOnlyList<Новость>>? Новости_дай { get; set; }

    /// <summary>Письма переписки (`Дом.Экран.Переписка`): мамины, свои, от сценария — по времени.</summary>
    public System.Func<IReadOnlyList<Письмо>>? Сообщения_дай { get; set; }

    /// <summary>Что показать на странице мыслей вместо дел дома; null — дела дома.</summary>
    public System.Func<string?>? Мысли_вместо { get; set; }
    private string? _мысли_вместо;

    /// <summary>Сел ли телефон: тогда остаются только мысли — это голова
    /// героя, а не приложение.</summary>
    public System.Func<bool>? Сел_дай { get; set; }

    /// <summary>Закрыто ли приложение (вид значка) сейчас: в прологе по
    /// сценарию — то, что к сюжету не относится (`ДомУзел.Не_для_пролога`).</summary>
    public System.Func<string, bool>? Закрыто_дай { get; set; }
    private int _было_закрыто;            // какие значки закрыты — битами по порядку

    /// <summary>«Провести время» (ГДД 19): час, заряд — за настроение.
    /// Решает и тратит корневой узел.</summary>
    public System.Action? Провести_время { get; set; }

    /// <summary>Фонарик: включить или выключить — решает корневой узел;
    /// горит ли — спрашивается каждый кадр.</summary>
    public System.Action? Фонарик { get; set; }

    /// <summary>«На себя» (вечер 02.12): фронтальная камера — что видно по лицу
    /// (`Дом.Экран.Отражение`); ставит узел.</summary>
    public System.Action? На_себя { get; set; }
    public System.Func<bool>? Фонарик_горит { get; set; }

    /// <summary>Телефон убран и уехал вниз — корню: вернуть мышь миру.</summary>
    public System.Action? Спрятан { get; set; }

    /// <summary>Телефон в руке. Уезжающий вниз — уже не в руке.</summary>
    public bool открыт { get; private set; }

    /// <summary>Размер телефона — по экрану 1280×800: в правой руке, не на весь экран.</summary>
    public static readonly Vector2 РАЗМЕР = new(340, 640);

    private const float ЕХАТЬ = 0.22f;       // секунд — выехать или уехать

    public override void _Ready()
    {
        Visible = false;
        Size = РАЗМЕР;
        CustomMinimumSize = РАЗМЕР;
        // шрифт экрана мельче, чем у окон: телефон узкий, а строк много
        Theme = new Theme { DefaultFontSize = 14 };
        // корпус: тёмный, скруглённый; сверху динамик, снизу полоска —
        // рисует `_Draw` в полях корпуса
        AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("#131313"),
            BorderColor = new Color("#34322e"),
            BorderWidthLeft = 3, BorderWidthRight = 3, BorderWidthTop = 3, BorderWidthBottom = 3,
            CornerRadiusTopLeft = 34, CornerRadiusTopRight = 34,
            CornerRadiusBottomLeft = 34, CornerRadiusBottomRight = 34,
            ContentMarginLeft = 11, ContentMarginRight = 11,
            ContentMarginTop = 30, ContentMarginBottom = 26,
            ShadowColor = new Color(0, 0, 0, 0.55f),
            ShadowSize = 14,
        });
        var экран = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        экран.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("#1c1b19"),
            CornerRadiusTopLeft = 16, CornerRadiusTopRight = 16,
            CornerRadiusBottomLeft = 16, CornerRadiusBottomRight = 16,
            ContentMarginLeft = 8, ContentMarginRight = 8,
            ContentMarginTop = 6, ContentMarginBottom = 8,
        });
        AddChild(экран);
        var столбец = new VBoxContainer();
        столбец.AddThemeConstantOverride("separation", 4);
        экран.AddChild(столбец);

        // строка состояния: часы героя слева, сеть и заряд справа
        var состояние = new HBoxContainer();
        _время = new Label();
        _время.AddThemeColorOverride("font_color", new Color("#e0dac8"));
        _время.AddThemeFontSizeOverride("font_size", 13);
        состояние.AddChild(_время);
        состояние.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        _сеть = new Label();
        _сеть.AddThemeColorOverride("font_color", new Color("#8e897c"));
        _сеть.AddThemeFontSizeOverride("font_size", 11);
        состояние.AddChild(_сеть);
        столбец.AddChild(состояние);

        // шапка приложения: «← назад» на главный экран и имя; на главном — не видна
        _шапка = new HBoxContainer { Visible = false };
        var назад = new Button { Text = "←", FocusMode = Control.FocusModeEnum.None, Flat = true };
        назад.AddThemeFontSizeOverride("font_size", 18);
        назад.Pressed += Назад;                // из чата — к списку чатов (08.12)
        _шапка.AddChild(назад);
        _шапка_имя = new Label { VerticalAlignment = VerticalAlignment.Center };
        _шапка_имя.AddThemeColorOverride("font_color", new Color("#e8d8a8"));
        _шапка_имя.AddThemeFontSizeOverride("font_size", 15);
        _шапка.AddChild(_шапка_имя);
        столбец.AddChild(_шапка);

        _вкладки = new TabContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            TabsVisible = false,               // ярлыков нет — значки на главном экране
        };
        столбец.AddChild(_вкладки);

        Главный_экран();
        Мысли_страница();
        Чат_страница();
        Заметки_страница();
        Сервисы_страница();
        _новости = Страница("новости");
        Дневник_страница();                  // мысли героя этой жизни (вечер 02.12), по дням
        Сообщения_страница();
        _камера = Страница("камера");
        Звонок_страница();                  // входящий и разговор (03.12)
        _вкладки.SetTabHidden(_камера.GetParent().GetIndex(), true);
        foreach (var (вид, имя) in new[] { ("мысли", "мысли"), ("чат", "чат подъезда"), ("заметки", "заметки"),
                                         ("сервисы", "сервисы"), ("новости", "новости"), ("сообщения", "сообщения"),
                                         ("камера", "камера"), ("дневник", "дневник") })
            _имена_страниц[_вкладки.GetNode(вид).GetIndex()] = имя;
        _вкладки.TabChanged += _ => Шапка_страницы();
    }

    /// <summary>
    /// Главный экран: значки приложений сеткой по три. Приложение — страница
    /// во весь экран; фонарик и «провести время» — действие сразу. Камера
    /// появляется, когда она есть (`Камера_обновить`).
    /// </summary>
    private void Главный_экран()
    {
        var прокрутка = new ScrollContainer
        {
            Name = "главный",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        _вкладки.AddChild(прокрутка);
        _главный = прокрутка;
        var сетка = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        сетка.AddThemeConstantOverride("h_separation", 2);
        сетка.AddThemeConstantOverride("v_separation", 10);
        прокрутка.AddChild(сетка);
        void Значок(string вид, string подпись, string цвет, System.Action нажат)
        {
            var з = new ЗначокТелефона
            {
                Вид = вид, Подпись = подпись, Цвет = new Color(цвет),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            з.Нажат += нажат;
            сетка.AddChild(з);
            _значки[вид] = з;
        }
        void Открыть(string страница) => _вкладки.CurrentTab = _вкладки.GetNode(страница).GetIndex();
        Значок("мысли", "мысли", "#6b5a8e", () => Открыть("мысли"));
        Значок("сообщения", "сообщения", "#3f6fa8", () => Открыть("сообщения"));
        Значок("чат", "чат", "#3d7a5a", () => Открыть("чат"));
        Значок("новости", "новости", "#8e4a3d", () => Открыть("новости"));
        Значок("заметки", "заметки", "#a8863a", () => Открыть("заметки"));
        Значок("дневник", "дневник", "#6e5a4a", () => Открыть("дневник"));
        Значок("сервисы", "сервисы", "#3d6a8e", () => Открыть("сервисы"));
        Значок("камера", "камера", "#5a5a5a", () => Открыть("камера"));
        // развлечения — одна кнопка (ГДД 19); фонарик — свет в темноте
        Значок("время", "провести время", "#8a4f7a", () => Провести_время?.Invoke());
        Значок("фонарик", "фонарик", "#4a4a46", () => Фонарик?.Invoke());
        Значок("на себя", "на себя", "#5a6e82", () => На_себя?.Invoke());
        _значки["камера"].Visible = false;
        _значки["время"].TooltipText = "час в телефоне: настроение лучше, заряд меньше";
        _значки["фонарик"].TooltipText = "свет в темноте: заряд садится быстрее";
        _значки["на себя"].TooltipText = "фронтальная камера — посмотреть на себя";
    }

    /// <summary>Проба: открыть приложение по имени страницы.</summary>
    public void Открыть_страницу(string страница)
    {
        if (_вкладки.HasNode(страница))
            _вкладки.CurrentTab = _вкладки.GetNode(страница).GetIndex();
    }

    /// <summary>На главный экран.</summary>
    public void Домой() => _вкладки.CurrentTab = _главный.GetIndex();

    /// <summary>Шапка приложения: на главном не видна, в приложении — «← имя».</summary>
    private void Шапка_страницы()
    {
        Сообщения_метка();                     // открыл сообщения — прочитано
        int i = _вкладки.CurrentTab;
        _шапка.Visible = i != _главный.GetIndex() && i != _звонок_стр.GetIndex();
        _шапка_имя.Text = _имена_страниц.TryGetValue(i, out var имя) ? имя : "";
    }

    /// <summary>Дневник — мысли героя этой жизни строками (вечер 02.12). Ставится корневым узлом.</summary>
    public System.Func<IReadOnlyList<string>>? Дневник_дай { get; set; }

    /// <summary>Что герой видел сам и ещё не записал: строка и дело по нажатию.</summary>
    public System.Func<IReadOnlyList<(string строка, System.Action записать)>>? Увиденное_дай { get; set; }

    /// <summary>Страница заметок: сверху — увиденное, что можно записать, под ним — записанное.</summary>
    private void Заметки_страница()
    {
        _заметки = Страница("заметки");
        var прокрутка = _заметки.GetParent();
        var столбец = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        столбец.AddThemeConstantOverride("separation", 10);
        прокрутка.AddChild(столбец);
        _увиденное = new VBoxContainer { Visible = false };
        столбец.AddChild(_увиденное);
        _заметки_свои = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _заметки_свои.AddThemeConstantOverride("separation", 6);
        столбец.AddChild(_заметки_свои);
        _заметки.Reparent(столбец);
    }

    private VBoxContainer _заметки_свои = null!;

    /// <summary>Записанное в этой жизни — карточками, как в телефоне: что сделать, под ним число и час, слева клетка
    /// для галочки. Несделанное — сверху, свежее первым; сделанное — ниже, зачёркнуто (F2 29.12, № 19).</summary>
    private void Заметки_карточками(IReadOnlyList<(string когда, string текст, bool сделано)> свои)
    {
        foreach (var к in _заметки_свои.GetChildren())
        {
            _заметки_свои.RemoveChild(к);
            к.QueueFree();
        }
        _заметки_свои.Visible = свои.Count > 0;
        foreach (var (когда, текст, сделано) in свои.Reverse().OrderBy(з => з.сделано ? 1 : 0))
        {
            var карточка = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            карточка.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = new Color(сделано ? "#1b1a17" : "#2a2721"),
                CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
                ContentMarginLeft = 9, ContentMarginRight = 9, ContentMarginTop = 7, ContentMarginBottom = 7,
            });
            var ряд = new HBoxContainer();
            ряд.AddThemeConstantOverride("separation", 9);
            var клетка = new Panel { CustomMinimumSize = new Vector2(15, 15), SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
            клетка.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = new Color(сделано ? "#6d6549" : "#00000000"), BorderColor = new Color(сделано ? "#6d6549" : "#b9a876"),
                BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
                CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomLeft = 3, CornerRadiusBottomRight = 3,
            });
            if (сделано)
            {
                var галка = new Line2D { Points = new Vector2[] { new(3.5f, 7.5f), new(6.5f, 10.5f), new(11.5f, 4.5f) }, Width = 2f, DefaultColor = new Color("#1b1a17") };
                клетка.AddChild(галка);
            }
            ряд.AddChild(клетка);
            var столбик = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            столбик.AddThemeConstantOverride("separation", 1);
            var слова = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                                            MouseFilter = Control.MouseFilterEnum.Ignore };
            слова.AddThemeFontSizeOverride("normal_font_size", 14);
            слова.AppendText(сделано ? $"[color=#8b8472][s]{Экранировать(текст)}[/s][/color]" : $"[color=#ece6d6]{Экранировать(текст)}[/color]");
            столбик.AddChild(слова);
            var число = new Label { Text = когда };
            число.AddThemeFontSizeOverride("font_size", 10);
            число.AddThemeColorOverride("font_color", new Color(сделано ? "#5f5a4c" : "#8e897c"));
            столбик.AddChild(число);
            ряд.AddChild(столбик);
            карточка.AddChild(ряд);
            _заметки_свои.AddChild(карточка);
        }
    }

    private void Увиденное_обновить()
    {
        var видел = Увиденное_дай?.Invoke() ?? System.Array.Empty<(string, System.Action)>();
        foreach (var к in _увиденное.GetChildren())
        {
            _увиденное.RemoveChild(к);
            к.QueueFree();
        }
        _увиденное.Visible = видел.Count > 0;
        if (видел.Count == 0)
            return;
        var шапка = new Label { Text = "видел сам — записать?" };
        шапка.AddThemeColorOverride("font_color", new Color("#8f8872"));
        шапка.AddThemeFontSizeOverride("font_size", 13);
        _увиденное.AddChild(шапка);
        foreach (var (строка, записать) in видел)
        {
            var кнопка = new Button
            {
                Text = $"✎  {строка}", Alignment = HorizontalAlignment.Left, FocusMode = Control.FocusModeEnum.None,
            };
            кнопка.Pressed += () =>
            {
                Звуки.Сыграть(this, "телефон_тап", -16f);
                записать();
            };
            _увиденное.AddChild(кнопка);
        }
    }

    /// <summary>Заметки этой жизни: когда, что, сделано ли (`ДомУзел.Заметки.cs`).
    /// В приложении «заметки» — над записями прежних жизней.</summary>
    public System.Func<IReadOnlyList<(string когда, string текст, bool сделано)>>? Заметки_дай { get; set; }

    /// <summary>Какая страница открыта («сообщения», «заметки»…); убран — пусто.</summary>
    public string Открыта_страница => открыт ? (_вкладки.GetCurrentTabControl()?.Name.ToString() ?? "") : "";
    private RichTextLabel _дневник = null!;
    private int _дневника = -1;
    private Label _дневник_день = null!;
    private Button _дневник_раньше = null!, _дневник_позже = null!;
    private int _дневник_лист = -1;            // какой день открыт; −1 — последний
    private IReadOnlyList<ДневникГероя.ДеньДневника> _дневник_дни = System.Array.Empty<ДневникГероя.ДеньДневника>();

    /// <summary>Дневник: день на лист, дни листаются стрелками, открыт сегодняшний.</summary>
    private void Дневник_страница()
    {
        _дневник = Страница("дневник");
        var прокрутка = _дневник.GetParent();
        прокрутка.RemoveChild(_дневник);
        var столбец = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        прокрутка.AddChild(столбец);
        var ряд = new HBoxContainer();
        Button Стрелка(string знак, int куда)
        {
            var к = new Button { Text = знак, Flat = true, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(34, 0) };
            к.AddThemeFontSizeOverride("font_size", 18);
            к.Pressed += () => Дневник_листать(куда);
            return к;
        }
        _дневник_раньше = Стрелка("‹", -1);
        _дневник_позже = Стрелка("›", 1);
        _дневник_день = new Label { HorizontalAlignment = HorizontalAlignment.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _дневник_день.AddThemeColorOverride("font_color", new Color("#e8d8a8"));
        _дневник_день.AddThemeFontSizeOverride("font_size", 15);
        ряд.AddChild(_дневник_раньше);
        ряд.AddChild(_дневник_день);
        ряд.AddChild(_дневник_позже);
        столбец.AddChild(ряд);
        столбец.AddChild(_дневник);
    }

    private void Дневник_листать(int куда)
    {
        int последний = _дневник_дни.Count - 1;
        int лист = System.Math.Clamp((_дневник_лист < 0 ? последний : _дневник_лист) + куда, 0, System.Math.Max(0, последний));
        _дневник_лист = лист >= последний ? -1 : лист;
        Дневник_нарисовать();
    }

    private void Дневник_нарисовать()
    {
        _дневник.Clear();
        int последний = _дневник_дни.Count - 1, лист = _дневник_лист < 0 ? последний : System.Math.Min(_дневник_лист, последний);
        _дневник_раньше.Disabled = лист <= 0;
        _дневник_позже.Disabled = лист >= последний;
        _дневник_день.Text = лист < 0 ? "" : _дневник_дни[лист].день;
        if (лист < 0)
        {
            _дневник.AppendText("[color=#6f6a5e]пока пусто, мысли приходят сами[/color]");
            return;
        }
        foreach (var (час, строки) in _дневник_дни[лист].часы)
        {
            _дневник.AppendText($"[color=#8a8474]{час}[/color]\n");
            foreach (var (слова, сказали) in строки)
                _дневник.AppendText((сказали ? $"[color=#9fb7c9]{Экранировать(слова)}[/color]" : Экранировать(слова)) + "\n");
        }
    }

    /// <summary>Проба: листать дневник; что на листе.</summary>
    public string Проба_дневник(int куда)
    {
        Дневник_листать(куда);
        return $"дневник: дней {_дневник_дни.Count}, лист «{_дневник_день.Text}», знаков {_дневник.GetParsedText().Length}";
    }

    /// <summary>Ответить маме (ключ из `Мама.ОТВЕТЫ`) — решает корневой узел.</summary>
    public System.Action<string>? Ответить_маме { get; set; }
    public System.Action? Отправить { get; set; }

    /// <summary>«Позвонить маме» — решает и говорит корневой узел.</summary>
    public System.Action? Позвонить { get; set; }

    private void Чат_страница()
    {
        var столбец = new VBoxContainer { Name = "чат" };
        столбец.AddThemeConstantOverride("separation", 4);
        _вкладки.AddChild(столбец);
        var прокрутка = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        столбец.AddChild(прокрутка);
        _чат = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        прокрутка.AddChild(_чат);
        _написать_шапка = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _написать_шапка.AddThemeColorOverride("font_color", new Color("#a8a294"));
        столбец.AddChild(_написать_шапка);
        _написать = new VBoxContainer();
        столбец.AddChild(_написать);
    }

    /// <summary>
    /// Перерисовать «написать»: пять тем — или, когда выбрано «кто это был?»,
    /// кого назвать. Нельзя — строка почему, без кнопок.
    /// </summary>
    public void Написать_обновить()
    {
        if (_написать is null)
            return;
        foreach (var узел in _написать.GetChildren())
        {
            _написать.RemoveChild(узел);
            узел.QueueFree();
        }
        if (Чат_нельзя?.Invoke() is { } нельзя)
        {
            _тема_выбрана = null;
            _написать_шапка.Text = $"написать: {нельзя}";
            return;
        }
        var ряд = new HFlowContainer();
        ряд.AddThemeConstantOverride("h_separation", 4);
        ряд.AddThemeConstantOverride("v_separation", 4);
        _написать.AddChild(ряд);
        Button Кнопка(string текст, System.Action сделать)
        {
            var к = new Button { Text = текст, FocusMode = Control.FocusModeEnum.None };
            к.Pressed += () => сделать();
            ряд.AddChild(к);
            return к;
        }
        if (_тема_выбрана is { } тема)
        {
            _написать_шапка.Text = "кого назвать?";
            foreach (var (id, имя) in Соседи_дай?.Invoke() ?? System.Array.Empty<(string, string)>())
                Кнопка(имя, () =>
                {
                    _тема_выбрана = null;
                    Написать?.Invoke(тема, id);
                    // только «написать»: дом уже живёт написанные минуты,
                    // а чат узел дописал, пока он спал (`Написать_в_чат`)
                    Написать_обновить();
                });
            Кнопка("← назад", () =>
            {
                _тема_выбрана = null;
                Написать_обновить();
            });
            return;
        }
        _написать_шапка.Text = "написать в чат:";
        foreach (var (т, подпись) in ЧатГероя.ТЕМЫ)
            Кнопка(подпись, () =>
            {
                if (string.Equals(т, "подозрение", System.StringComparison.Ordinal))
                {
                    _тема_выбрана = т;
                    Написать_обновить();
                    return;
                }
                Написать?.Invoke(т, null);
                Написать_обновить();
            });
    }

    private void Сервисы_страница()
    {
        var прокрутка = new ScrollContainer
        {
            Name = "сервисы",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        _вкладки.AddChild(прокрутка);
        var столбец = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        столбец.AddThemeConstantOverride("separation", 6);
        прокрутка.AddChild(столбец);
        _сервисы_шапка = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _сервисы_шапка.AddThemeColorOverride("font_color", new Color("#e8d8a8"));
        столбец.AddChild(_сервисы_шапка);
        _сервисы = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _сервисы.AddThemeConstantOverride("separation", 2);
        столбец.AddChild(_сервисы);
    }

    /// <summary>Перерисовать «сервисы»: после каждого нажатия — деньги
    /// и долги меняются.</summary>
    public void Сервисы_обновить()
    {
        if (_сервисы is null)
            return;
        _сервисы_ждут = false;
        Сервисы_нарисовать(Сервисы_дай?.Invoke());
    }

    /// <summary>
    /// Телефон убран: что показали бы сервисы, снимается сейчас, пока дом
    /// спит, а кнопки рисуются, когда телефон достанут (`Дорисовать`) —
    /// из этого же снимка, как рисовались бы сейчас. Замер 09.12: кнопки
    /// сервисов на каждом вопросе дома — 3 мс главного потока.
    /// </summary>
    private void Сервисы_запомнить()
    {
        if (_сервисы is null)
            return;
        _сервисы_дано = Сервисы_дай?.Invoke();
        _сервисы_ждут = true;
    }

    private bool _сервисы_ждут;
    private (string шапка, IReadOnlyList<СтрокаОкна> строки)? _сервисы_дано;

    private void Сервисы_нарисовать((string шапка, IReadOnlyList<СтрокаОкна> строки)? снимок)
    {
        if (_сервисы is null)
            return;
        foreach (var узел in _сервисы.GetChildren())
        {
            _сервисы.RemoveChild(узел);
            узел.QueueFree();
        }
        if (снимок is not { } дано)
        {
            _сервисы_шапка.Text = "сервисов нет";
            return;
        }
        _сервисы_шапка.Text = дано.шапка;
        foreach (var с in дано.строки)
        {
            if (с.сделать is not { } сделать)
            {
                var подпись = new Label { Text = с.текст, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                подпись.AddThemeColorOverride("font_color", new Color("#a8a294"));
                _сервисы.AddChild(подпись);
                continue;
            }
            var кнопка = new Button
            {
                Text = с.текст,
                Disabled = !с.можно,
                Alignment = HorizontalAlignment.Left,
                FocusMode = Control.FocusModeEnum.None,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            кнопка.Pressed += () =>
            {
                сделать();
                Сервисы_обновить();
            };
            _сервисы.AddChild(кнопка);
        }
    }

    private Control _мысли_страница = null!;

    private void Мысли_страница()
    {
        var столбец = new VBoxContainer { Name = "мысли" };
        столбец.AddThemeConstantOverride("separation", 6);
        _вкладки.AddChild(столбец);
        _мысли_страница = столбец;

        _мысли_шапка = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _мысли_шапка.AddThemeColorOverride("font_color", new Color("#a8a294"));
        столбец.AddChild(_мысли_шапка);

        var прокрутка = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        столбец.AddChild(прокрутка);
        _мысли = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _мысли.AddThemeConstantOverride("separation", 2);
        прокрутка.AddChild(_мысли);

        _как = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(0, 46),
        };
        _как.AddThemeColorOverride("font_color", new Color("#e8d8a8"));
        столбец.AddChild(_как);
        Мысли(null, System.Array.Empty<string>());
    }

    /// <summary>
    /// Разложить мысли вопроса дня. <paramref name="как"/> — где делается
    /// каждая, в том же порядке. Другой вопрос или никакого — мыслей нет:
    /// дом либо считает, либо спрашивает то, на что отвечают сейчас.
    /// </summary>
    public void Мысли(ВопросИгроку? в, IReadOnlyList<string> как)
    {
        _вопрос = в;
        _подсказки = как;
        // убранный телефон мысли не раскладывает: разложит `Достать`
        // (`Дорисовать`) — из этого же вопроса. Замер 09.12: кнопки мыслей
        // на каждом вопросе дома — 2.4 мс главного потока
        _мысли_ждут = !Visible;
        if (_мысли_ждут)
            return;
        foreach (var узел in _мысли.GetChildren())
        {
            _мысли.RemoveChild(узел);
            узел.QueueFree();
        }
        _как.Text = "";
        // под сценарием пролога мысль одна — чем занят сейчас (24.12: в день метели
        // уже предлагалась вылазка)
        _мысли_вместо = Мысли_вместо?.Invoke();
        if (_мысли_вместо is string одна)
        {
            _мысли_шапка.Text = одна;
            return;
        }
        if (в is null)
        {
            _мысли_шапка.Text = "время идёт — мысли придут, когда будет пора решать";
            return;
        }
        if (в.вопрос is not (Вопрос.ЧТО_ДЕЛАТЬ or Вопрос.НОЧЬ))
        {
            _мысли_шапка.Text = "сейчас не до раздумий — ответь на то, что спрашивают";
            return;
        }
        // ночь — тоже мысли (`ДомУзел.Сон`): где лечь и чем заняться до утра
        _мысли_шапка.Text = в.вопрос == Вопрос.НОЧЬ
            ? "ночь — спать ложатся в постель; нажми мысль, чтобы понять, где это"
            : в.заголовок.Split('\n')[0] + " — нажми мысль, чтобы понять, где это делается";
        // дела — в порядке их лучшей мысли; мысли внутри — как были, по весу
        var дела = new List<(string ключ, List<int> номера)>();
        for (int i = 0; i < в.варианты.Count; i++)
        {
            string ключ = в.варианты[i].ключ;
            int д = ключ.Length == 0 ? -1 : дела.FindIndex(x => x.ключ == ключ);
            if (д < 0)
                дела.Add((ключ, new List<int> { i }));
            else
                дела[д].номера.Add(i);
        }
        foreach (var (ключ, номера) in дела)
        {
            if (номера.Count == 1)
            {
                Мысль(номера[0], Подпись(в.варианты[номера[0]]), 0);
                continue;
            }
            bool раскрыто = _раскрыто.Contains(ключ);
            var дело = new Button
            {
                Text = $"{(раскрыто ? "▾" : "▸")} {Группа(ключ)} · {номера.Count}",
                Alignment = HorizontalAlignment.Left,
                FocusMode = Control.FocusModeEnum.None,
            };
            дело.AddThemeColorOverride("font_color", new Color("#e8d8a8"));
            дело.Pressed += () =>
            {
                if (!_раскрыто.Remove(ключ))
                    _раскрыто.Add(ключ);
                Мысли(_вопрос, _подсказки);
            };
            _мысли.AddChild(дело);
            if (раскрыто)
                foreach (int i in номера)
                    Мысль(i, "→ " + Цель(в.варианты[i]), 1);
        }
    }

    /// <summary>Кнопка мысли: подпись, отступ под делом.</summary>
    private void Мысль(int номер, string подпись, int отступ)
    {
        var кнопка = new Button
        {
            Text = new string(' ', 6 * отступ) + подпись,
            Alignment = HorizontalAlignment.Left,
            FocusMode = Control.FocusModeEnum.None,
        };
        кнопка.Pressed += () =>
        {
            Звуки.Сыграть(this, "телефон_тап", -16f);
            Выбрать(номер);
        };
        _мысли.AddChild(кнопка);
    }

    private static string Группа(string ключ)
        => ГРУППЫ.TryGetValue(ключ, out var з) ? з : ключ.Replace('_', ' ');

    /// <summary>Мысль строкой: «дело → цель»; цель-соседа — как его знает герой.</summary>
    private string Подпись(ВариантИгроку в)
    {
        if (в.цель is not null && Цель_словами?.Invoke(в.цель) is string цель)
            return $"{в.ключ.Replace('_', ' ')} → {цель}";
        return Разобрать(в.строка).что.Replace('_', ' ');
    }

    /// <summary>Только цель мысли — под строкой дела.</summary>
    private string Цель(ВариантИгроку в)
    {
        if (в.цель is not null && Цель_словами?.Invoke(в.цель) is string цель)
            return цель;
        string что = Разобрать(в.строка).что;
        int i = что.IndexOf("→ ", System.StringComparison.Ordinal);
        return i < 0 ? что : что[(i + 2)..];
    }

    /// <summary>Открыть телефон на мыслях.</summary>
    public void К_мыслям() => _вкладки.CurrentTab = _мысли_страница.GetIndex();

    /// <summary>Перелистнуть на вкладку камеры, если она видна.</summary>
    public void К_камере()
    {
        int i = _камера.GetParent().GetIndex();
        if (!_вкладки.IsTabHidden(i))
            _вкладки.CurrentTab = i;
    }

    /// <summary>Открыта ли вкладка мыслей.</summary>
    public bool на_мыслях => _вкладки.CurrentTab == _мысли_страница.GetIndex();

    // ---- звонок (заметки автора 03.12.2026: «я хочу, чтобы телефон зазвонил,
    // гг взял трубку и текст плавно появлялся; телефон доставался с анимацией,
    // герой брал трубку, после чего прикладывал его к уху») ----
    //
    // Звонит — в кармане: трель, на экране ничего. Взять трубку — одно нажатие
    // (`Ответить`): телефон выезжает в руку с входящим на экране, палец — на
    // «ответить», и он уходит к уху: вверх и вправо, крупнее и темнее, почти
    // за край экрана, — а на экране идут секунды разговора. Слова — окнами
    // разговора (`ПоходUI`, голос в трубке). Отбой — гудки, телефон от уха
    // в руку, «вызов завершён» — и в карман.

    private Control _звонок_стр = null!;
    private Label _звонок_буква = null!, _звонок_кто = null!, _звонок_что = null!;
    private Label _ответить = null!;
    private AudioStreamPlayer? _трель;
    private double _связь;                  // секунд на связи

    /// <summary>Звонит: трель, трубку ещё не взяли.</summary>
    public bool Звонит { get; private set; }

    /// <summary>На связи: телефон у уха.</summary>
    public bool На_связи { get; private set; }

    /// <summary>Берёт трубку: трубку взяли, телефон идёт к уху.</summary>
    public bool Берёт { get; private set; }

    private const float К_УХУ = 0.5f;       // секунд — от руки к уху

    private void Звонок_страница()
    {
        var столбец = new VBoxContainer { Name = "звонок", Alignment = BoxContainer.AlignmentMode.Center };
        столбец.AddThemeConstantOverride("separation", 10);
        _вкладки.AddChild(столбец);
        _звонок_стр = столбец;
        столбец.AddChild(new Control { CustomMinimumSize = new Vector2(0, 50) });
        _звонок_буква = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CustomMinimumSize = new Vector2(96, 96),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
        };
        _звонок_буква.AddThemeStyleboxOverride("normal", new StyleBoxFlat
        {
            BgColor = new Color("#4a5a6e"),
            CornerRadiusTopLeft = 48, CornerRadiusTopRight = 48,
            CornerRadiusBottomLeft = 48, CornerRadiusBottomRight = 48,
        });
        _звонок_буква.AddThemeFontSizeOverride("font_size", 42);
        _звонок_буква.AddThemeColorOverride("font_color", new Color("#e8e2d0"));
        столбец.AddChild(_звонок_буква);
        _звонок_кто = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _звонок_кто.AddThemeFontSizeOverride("font_size", 24);
        _звонок_кто.AddThemeColorOverride("font_color", new Color("#f0e8d8"));
        столбец.AddChild(_звонок_кто);
        _звонок_что = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _звонок_что.AddThemeColorOverride("font_color", new Color("#a8a090"));
        столбец.AddChild(_звонок_что);
        столбец.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        // зелёный круг «ответить» — нажимает его палец героя (`Ответить`), не мышь
        _ответить = new Label
        {
            Text = "✆",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CustomMinimumSize = new Vector2(64, 64),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            PivotOffset = new Vector2(32, 32),
        };
        _ответить.AddThemeStyleboxOverride("normal", new StyleBoxFlat
        {
            BgColor = new Color("#3f8a4f"),
            CornerRadiusTopLeft = 32, CornerRadiusTopRight = 32,
            CornerRadiusBottomLeft = 32, CornerRadiusBottomRight = 32,
        });
        _ответить.AddThemeFontSizeOverride("font_size", 30);
        столбец.AddChild(_ответить);
        столбец.AddChild(new Control { CustomMinimumSize = new Vector2(0, 40) });
    }

    /// <summary>Звонит телефон: трель из кармана, ждём, пока возьмут трубку.</summary>
    public void Входящий(string кто)
    {
        Звонит = true;
        На_связи = false;
        _связь = 0;
        _звонок_кто.Text = кто;
        _звонок_буква.Text = кто.Length > 0 ? кто[..1] : "?";
        _звонок_что.Text = "входящий вызов";
        _ответить.Visible = true;
        _ответить.Scale = Vector2.One;
        if (_трель is null)
        {
            _трель = new AudioStreamPlayer { Bus = Шины.ШАГИ, Name = "трель", VolumeDb = -9f };
            AddChild(_трель);
        }
        if (СвойРингтон.Звонок is { } поток)
        {
            _трель.Stream = поток;
            _трель.VolumeDb = СвойРингтон.Громко;
            _трель.Play();
        }
    }

    /// <summary>
    /// Звонит сам герой (сценарий: «звонок» с «сам»; заметки автора 04.12 —
    /// «позвонить маме и спросить»): телефон в руку, на экране — кому
    /// и «вызов…», к уху, длинные гудки, ответили — на связи.
    /// </summary>
    public void Исходящий(string кто, double гудков_секунд = 2.6)
    {
        if (Звонит || Берёт || На_связи)
            return;
        Берёт = true;
        _связь = 0;
        _звонок_кто.Text = кто;
        _звонок_буква.Text = кто.Length > 0 ? кто[..1] : "?";
        _звонок_что.Text = "вызов…";
        _ответить.Visible = false;
        _вкладки.CurrentTab = _звонок_стр.GetIndex();
        Достать();
        _ход!.TweenInterval(0.35);
        _ход.TweenCallback(Callable.From(() =>
        {
            Звуки.Сыграть(this, "телефон_тап", -12f);
            PivotOffset = РАЗМЕР / 2;
        }));
        var экран = GetViewportRect().Size;
        var ухо = new Vector2(экран.X - РАЗМЕР.X * 0.5f, экран.Y * 0.02f);
        _ход.TweenProperty(this, "position", ухо, К_УХУ).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _ход.Parallel().TweenProperty(this, "rotation", 0.3f, К_УХУ);
        _ход.Parallel().TweenProperty(this, "scale", new Vector2(1.3f, 1.3f), К_УХУ);
        _ход.Parallel().TweenProperty(this, "modulate", new Color(0.62f, 0.6f, 0.58f), К_УХУ);
        _ход.TweenCallback(Callable.From(() =>
        {
            if (_трель is null)
            {
                _трель = new AudioStreamPlayer { Bus = Шины.ШАГИ, Name = "трель", VolumeDb = -9f };
                AddChild(_трель);
            }
            if (Звуки.Взять("гудки", петля: true) is { } гудки)
            {
                _трель.Stream = гудки;
                _трель.VolumeDb = -9f;
                _трель.Play();
            }
        }));
        _ход.TweenInterval(гудков_секунд);
        _ход.TweenCallback(Callable.From(() =>
        {
            _трель?.Stop();
            _звонок_что.Text = "00:00";
            Берёт = false;
            На_связи = true;
        }));
    }

    /// <summary>
    /// Взять трубку: телефон в руку, входящий на экране, касание «ответить» —
    /// и к уху. На связи — когда дошёл до уха; <paramref name="у_уха"/> — тогда же.
    /// </summary>
    public void Ответить(System.Action? у_уха = null)
    {
        if (!Звонит)
            return;
        Звонит = false;
        Берёт = true;
        _вкладки.CurrentTab = _звонок_стр.GetIndex();
        Достать();
        _ход!.TweenInterval(0.55);
        _ход.TweenCallback(Callable.From(() =>
        {
            _трель?.Stop();
            Звуки.Сыграть(this, "телефон_тап", -12f);
            _ответить.Visible = false;
            _звонок_что.Text = "00:00";
            PivotOffset = РАЗМЕР / 2;
        }));
        var экран = GetViewportRect().Size;
        var ухо = new Vector2(экран.X - РАЗМЕР.X * 0.5f, экран.Y * 0.02f);
        _ход.TweenProperty(this, "position", ухо, К_УХУ).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _ход.Parallel().TweenProperty(this, "rotation", 0.3f, К_УХУ);
        _ход.Parallel().TweenProperty(this, "scale", new Vector2(1.3f, 1.3f), К_УХУ);
        _ход.Parallel().TweenProperty(this, "modulate", new Color(0.62f, 0.6f, 0.58f), К_УХУ);
        _ход.TweenCallback(Callable.From(() =>
        {
            Берёт = false;
            На_связи = true;
            у_уха?.Invoke();
        }));
    }

    /// <summary>Отбой: гудки, телефон от уха в руку, «вызов завершён» — и в карман.</summary>
    public void Отбой()
    {
        if (!На_связи)
            return;
        На_связи = false;
        Звуки.Сыграть(this, "отбой", -18f);
        int с = (int)_связь;
        _звонок_что.Text = $"вызов завершён · {с / 60:00}:{с % 60:00}";
        _ход?.Kill();
        var экран = GetViewportRect().Size;
        float x = экран.X - РАЗМЕР.X - Mathf.Max(24f, экран.X * 0.09f);
        var в_руке = new Vector2(x, экран.Y - РАЗМЕР.Y - 14f);
        _ход = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _ход.TweenProperty(this, "position", в_руке, К_УХУ);
        _ход.Parallel().TweenProperty(this, "rotation", 0f, К_УХУ);
        _ход.Parallel().TweenProperty(this, "scale", Vector2.One, К_УХУ);
        _ход.Parallel().TweenProperty(this, "modulate", Colors.White, К_УХУ);
        _ход.TweenInterval(0.8);
        _ход.TweenCallback(Callable.From(() =>
        {
            Домой();
            Спрятать();
        }));
    }

    /// <summary>Звонок оборван: новая жизнь, выход в меню — без гудков и дороги.</summary>
    private void Звонок_сбросить()
    {
        Звонит = false;
        Берёт = false;
        На_связи = false;
        _трель?.Stop();
        Rotation = 0f;
        Scale = Vector2.One;
        Modulate = Colors.White;
    }

    private bool _мысли_ждут;

    /// <summary>
    /// Что отложено, пока телефон был убран (ночь 09.12): мысли вопроса
    /// и кнопки сервисов — из того, что запомнили на вопросе. Телефон
    /// становится видимым только здесь (`Достать`), поэтому показанное
    /// всегда дорисовано.
    /// </summary>
    private void Дорисовать()
    {
        if (_мысли_ждут || Мысли_вместо?.Invoke() != _мысли_вместо)
            Мысли(_вопрос, _подсказки);
        if (_сервисы_ждут && _сервисы is not null)
        {
            _сервисы_ждут = false;
            Сервисы_нарисовать(_сервисы_дано);
        }
        if (_сообщения_ждут)
            Сообщения_нарисовать();
    }

    /// <summary>Достать телефон: выезжает снизу в правую руку.</summary>
    public void Достать()
    {
        if (!Звонит && !На_связи)       // от уха — ровно в руку
        {
            Rotation = 0f;
            Scale = Vector2.One;
            Modulate = Colors.White;
        }
        if (!открыт)
            Звуки.Сыграть(this, "телефон_достать", -14f);    // ночь 02.12, блок 33
        открыт = true;
        _ход?.Kill();
        var экран = GetViewportRect().Size;
        Size = РАЗМЕР;
        float x = экран.X - РАЗМЕР.X - Mathf.Max(24f, экран.X * 0.09f);
        float в_руке = экран.Y - РАЗМЕР.Y - 14f;
        if (!Visible)
            Position = new Vector2(x, экран.Y + 16f);
        Position = Position with { X = x };
        Visible = true;
        Дорисовать();
        Часы();
        Написать_обновить();
        _ход = CreateTween().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        _ход.TweenProperty(this, "position:y", в_руке, ЕХАТЬ);
    }

    /// <summary>Убрать телефон: уезжает вниз; <paramref name="сразу"/> —
    /// без дороги (другой экран поверх).</summary>
    public void Спрятать(bool сразу = false)
    {
        // звонит или у уха — убирает его только отбой; сразу — обрывает звонок
        if (!сразу && (Звонит || Берёт || На_связи))
            return;
        if (сразу)
            Звонок_сбросить();
        if (!открыт && !Visible)
            return;
        if (открыт && !сразу)
            Звуки.Сыграть(this, "телефон_достать", -18f);
        открыт = false;
        _ход?.Kill();
        if (сразу)
        {
            Visible = false;
            Спрятан?.Invoke();
            return;
        }
        var экран = GetViewportRect().Size;
        _ход = CreateTween().SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
        _ход.TweenProperty(this, "position:y", экран.Y + 16f, ЕХАТЬ);
        _ход.TweenCallback(Callable.From(() =>
        {
            if (!открыт)
                Visible = false;
            Спрятан?.Invoke();
        }));
    }

    public override void _Process(double delta)
    {
        if (На_связи)
        {
            _связь += delta;
            int с = (int)_связь;
            _звонок_что.Text = $"{с / 60:00}:{с % 60:00}";
        }
        // «ответить» пульсирует, пока телефон в руке и звонок не принят
        if (_ответить.Visible && Visible)
        {
            float п = 1f + 0.08f * Mathf.Abs(Mathf.Sin((float)Time.GetTicksMsec() / 1000f * 6f));
            _ответить.Scale = new Vector2(п, п);
        }
        if (!Visible)
            return;
        Часы();
        // Подпись с переносом строк, пока её ширина ещё ноль, просит высоту
        // в строку на слово, и корпус вырастает под неё — а сам потом не
        // сжимается (проба: 1808 точек вместо 640). Каждый кадр — свой
        // размер; меньше настоящего минимума Godot всё равно не даст
        if (Size != РАЗМЕР)
            Size = РАЗМЕР;
    }

    private void Часы()
    {
        _время.Text = Часы_дай?.Invoke() ?? "";
        _сеть.Text = Сеть_дай?.Invoke() ?? "";
        // сел — вкладки приложений прячутся, остаются мысли; зарядился — назад
        bool сел = Сел_дай?.Invoke() == true;
        _значки["фонарик"].Горит = Фонарик_горит?.Invoke() == true;
        // пролог по сценарию: приложения не к сюжету серые (просьба автора 03.12)
        bool Закрыто(string вид) => Закрыто_дай?.Invoke(вид) == true;
        int закрыто = 0, бит = 1;
        foreach (string вид in _значки.Keys)
        {
            if (Закрыто(вид))
                закрыто |= бит;
            бит <<= 1;
        }
        if (сел == _был_сел && закрыто == _было_закрыто)
            return;
        _был_сел = сел;
        _было_закрыто = закрыто;
        string открыта = _вкладки.GetCurrentTabControl()?.Name.ToString() ?? "";
        // сел — приложения серые и закрыты, остаются мысли; зарядился — назад
        foreach (var (вид, з) in _значки)
            з.Можно = (!сел || вид == "мысли") && !Закрыто(вид);
        for (int i = 0; i < _вкладки.GetTabCount(); i++)
            if (i != _главный.GetIndex() && i != _мысли_страница.GetIndex())
                _вкладки.SetTabHidden(i, сел || Закрыто(_вкладки.GetTabControl(i).Name.ToString()));
        // камеры нет — её страницы не видно и с зарядом
        _вкладки.SetTabHidden(_камера.GetParent().GetIndex(), сел || _камера_текст is null);
        if (сел && _вкладки.CurrentTab != _мысли_страница.GetIndex() || Закрыто(открыта))
            Домой();
    }

    /// <summary>
    /// Вкладка камеры: запись за два дня, свежее сверху, у своей двери —
    /// ярче. Камеры нет — вкладка спрятана. Перерисовывается целиком, когда
    /// запись иная: строк немного, а «и сейчас там» меняется само.
    /// </summary>
    private void Камера_обновить()
    {
        var з = Камера_дай?.Invoke();
        string? текст = null;
        if (з is var (шапка, строки))
        {
            var т = new System.Text.StringBuilder();
            т.Append($"[color=#8e897c]{Экранировать(шапка)}[/color]\n");
            if (строки.Count == 0)
                т.Append("\nНа записи пусто: у дверей этажа никто не стоял.\n");
            int? день = null;
            foreach (var с in строки)
            {
                if (с.день != день)
                {
                    т.Append($"\n[color=#6f6a5e]день {с.день}[/color]\n");
                    день = с.день;
                }
                т.Append(с.у_своей ? $"[color=#e8c27a]{Экранировать(с.текст)}[/color]\n" : $"{Экранировать(с.текст)}\n");
            }
            текст = т.ToString();
        }
        if (текст == _камера_текст)
            return;
        bool была = _камера_текст is not null;
        _камера_текст = текст;
        _камера.Clear();
        if (текст is not null)
            _камера.AppendText(текст);
        if (была != (текст is not null))
        {
            int i = _камера.GetParent().GetIndex();
            _вкладки.SetTabHidden(i, текст is null || _был_сел);
            _значки["камера"].Visible = текст is not null;
            if (текст is null && _вкладки.CurrentTab == i)
                Домой();
        }
    }

    /// <summary>Динамик сверху и полоска снизу — в полях корпуса.</summary>
    public override void _Draw()
    {
        var тёмное = new Color("#2a2826");
        var динамик = new StyleBoxFlat { BgColor = тёмное };
        динамик.SetCornerRadiusAll(3);
        динамик.Draw(GetCanvasItem(), new Rect2(Size.X / 2 - 34, 13, 68, 6));
        var полоска = new StyleBoxFlat { BgColor = new Color("#4a4740") };
        полоска.SetCornerRadiusAll(2);
        полоска.Draw(GetCanvasItem(), new Rect2(Size.X / 2 - 44, Size.Y - 15, 88, 4));
    }

    private void Выбрать(int i)
    {
        if (_вопрос is null || i >= _вопрос.варианты.Count)
            return;
        string что = Подпись(_вопрос.варианты[i]);
        string где = i < _подсказки.Count ? _подсказки[i] : "";
        _как.Text = $"{что}: {где} — {Управление.В_скобках(Клавиши.ДЕЙСТВИЕ)}";
        Выбрано?.Invoke(i, $"{что} — {где}");
    }

    /// <summary>Строка варианта — «что», вес и разложение через пробелы;
    /// мысли нужны первые два.</summary>
    private static (string что, string вес) Разобрать(string строка)
    {
        var части = строка.Split("  ", System.StringSplitOptions.RemoveEmptyEntries
                                       | System.StringSplitOptions.TrimEntries);
        return (части.Length > 0 ? части[0] : строка, части.Length > 1 ? части[1] : "");
    }


    private RichTextLabel Страница(string имя)
    {
        var прокрутка = new ScrollContainer
        {
            Name = имя,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        _вкладки.AddChild(прокрутка);
        var текст = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        прокрутка.AddChild(текст);
        return текст;
    }

    /// <summary>
    /// Дописать то, что пришло с прошлого раза.
    ///
    /// Именно дописать, а не перерисовать: перерисовка каждый кадр теряет
    /// место прокрутки под рукой у читающего.
    /// </summary>
    public void Обновить()
    {
        long т = Куски.Начать();
        // убранный телефон: сервисы — снимок данных сейчас (дом спит),
        // кнопки — когда достанут; «написать» `Достать` рисует и так
        if (Visible)
            Сервисы_обновить();
        else
            Сервисы_запомнить();
        т = Куски.Отметить(т, "телефон: сервисы");
        Камера_обновить();
        т = Куски.Отметить(т, "телефон: камера");
        if (Visible)
            Написать_обновить();
        т = Куски.Отметить(т, "телефон: написать");
        if (Сеанс is not null)
        {
            // только новые строки чата, а не копия всего чата на каждом вопросе
            // дома: лента растёт с днями (ночь 09.12, Б15); `всего` — сколько
            // строк чата сейчас
            var новые = Сеанс.Вида_с(ВидСтроки.ЧАТ, _показано, out int всего);
            if (всего < _показано)      // новая жизнь — новая метель
            {
                _чат.Clear();
                _показано = 0;
                новые = Сеанс.Вида_с(ВидСтроки.ЧАТ, 0, out всего);
            }
            for (int к = 0; к < новые.Count; к++, _показано++)
            {
                var с = новые[к];
                // «  [чат] Толик: замёрз» → «Толик: замёрз»: скобки нужны
                // консоли, чтобы строка не терялась среди прочих, а здесь
                // весь экран и так про чат
                // его глазами: незнакомый — «сосед из кв.N» (`Сеанс.Его_глазами`)
                string текст = с.ДляГероя.Replace("  [чат] ", "",
                                                  System.StringComparison.Ordinal);
                _чат.AppendText($"[color=#6f6a5e]день {с.день}[/color]  "
                                + $"{Экранировать(текст)}\n");
            }
        }

        // Новости — целиком, когда их стало больше: их мало, и последняя
        // строка («сети нет») меняет смысл всей ленты
        // дневник — мысли героя этой жизни; целиком, когда их стало больше
        if (Дневник_дай?.Invoke() is { } дневник && дневник.Count != _дневника)
        {
            if (дневник.Count < _дневника)
                _дневник_лист = -1;                       // новая жизнь — с последнего дня
            _дневник_дни = ДневникГероя.По_дням(дневник);
            _дневника = дневник.Count;
            Дневник_нарисовать();
        }
        if (Новости_дай?.Invoke() is { } новости && новости.Count != _новостей)
        {
            _новости.Clear();
            foreach (var н in новости)
                _новости.AppendText($"[color=#6f6a5e]{Дом.Экран.Календарь.Дата(н.день)}[/color]  "
                                    + $"{Экранировать(н.текст)}\n");
            _новостей = новости.Count;
        }
        т = Куски.Отметить(т, "телефон: чат, дневник, новости");
        // сообщения — чатами, тоже целиком: новая жизнь начинает их с пустого
        Сообщения_обновить();
        т = Куски.Отметить(т, "телефон: сообщения");

        // Заметки перерисовываются целиком, а не дописываются. Дописывать
        // их нельзя: список обрезается с начала (`записей_помнить`), и после
        // обрезки счётчик показывал бы уже на другие записи — молча
        // и незаметно. Их две сотни, и рисуются они не каждый кадр,
        // а когда дом задал вопрос
        // свои — сверху: записанное в этой жизни, сделанное зачёркнуто
        Увиденное_обновить();
        var свои = Заметки_дай?.Invoke() ?? System.Array.Empty<(string когда, string текст, bool сделано)>();
        string подпись = $"{Наследие?.записи.Count ?? -1}|{свои.Count}|{свои.Count(з => з.сделано)}|{свои.LastOrDefault().текст}";   // заметку о соседе дописывают (`ДомУзел.Расписание.cs`)
        if (подпись != _заметки_подпись)
        {
            _заметки.Clear();
            Заметки_карточками(свои);
            if (Наследие is not null)
                foreach (var з in Наследие.записи)
                    _заметки.AppendText(
                        $"[color=#6f6a5e]жизнь {з.жизнь}, день {з.день}[/color]  "
                        + $"{Экранировать(з.текст)}\n");
            _заметки_подпись = подпись;
        }
        Куски.Отметить(т, "телефон: заметки");
    }

    /// <summary>Квадратная скобка в BBCode — начало тега, а в тексте она
    /// встречается.</summary>
    private static string Экранировать(string s)
        => s.Replace("[", "[lb]", System.StringComparison.Ordinal);
}
