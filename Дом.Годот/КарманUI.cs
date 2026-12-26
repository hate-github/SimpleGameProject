// Окно вещей (ГДД 9; заново — 27.12.2026, замечание автора № 4: «стилизовать меню типо окошко
// с тарой и окошко кармана вне времени, также не понимаю как из рюкзака положить в карман»).
//
// Слева — тара, что в руке или за спиной, справа — карман вне времени; у своей полки перед ними
// стоит полка, у холодильника — холодильник. Внизу — что в руках и при себе. Всё лежит ячейками
// с картинками; переложить можно мышью (зажать и вести) или кнопкой внизу — где бы ни стоял.
// Полка — только у самой полки. Что где лежит и куда можно — `Дом.Экран.Окошки`, само
// перекладывание — `Дом.Ядро.Перекладывание`, рисунки — `ОкошкоUI`, ячейка — `ВещицаUI`.
//
// Время стоит (ГДД 9: «в инвентаре и меню время стоит») — два условия, и оба держит этот экран:
//   · открыться он может, только пока дом спит на вопросе: в любой другой момент поток дома
//     считает, и экран лез бы в шкаф из-под руки у считающего;
//   · пока он открыт, мир на паузе: герой не идёт, шкалы не бегут.
// Руки при этом не бесплатны: закрылось окно — рука повторяет то, что сделано, в живом мире
// (`Ушло`, узел): вещь, взятая из руки, исчезает у всех на глазах, а из пакета — рука вошла
// и вышла пустой. Об этой разнице экран молчит — догадается сам (правило автора 26.12).
//
// Кармана в первой жизни нет (`Карман.Есть`; автор 04.12: «персонаж о нём ничего не знает»):
// клавиша не открывает ничего, а у полки экран — просто полка, и ни слова о кармане.
//
// У полки экран — ещё и место мыслей: быт, одежда, генератор делаются отсюда кнопками.
//
// Открывает экран корневой узел, а не своя клавиша: он знает, не идёт ли долгое дело и не открыто
// ли другое окно. Сам экран ловит только то, чем его закрывают.

using Godot;
using Дом.Экран;
using Дом.Ядро;

namespace Дом.Годот;

public partial class КарманUI : Control
{
    private const float ВЕРХ = 58, РУКИ = 160, НИЗ = 118, МЕЖДУ = 26;

    private readonly Dictionary<Лежит, ОкошкоUI> _окошки = new();
    private readonly List<ВещицаUI> _ячейки = new();
    private HBoxContainer _порядки = null!;
    private Button _порядок_кнопка = null!;
    private VBoxContainer _тары = null!;            // пока тара пуста — какую взять
    private ScrollContainer _мысли_лист = null!;
    private VBoxContainer _мысли = null!;
    private Control _полоса = null!;                // внизу: что выбрано и что с ним сделать
    private TextureRect _картинка = null!;
    private Label _имя = null!, _слова = null!;
    private HFlowContainer _дела_ряд = null!;
    private Button _закрыть = null!;
    private ИконкиЕды _иконки = null!;
    private КарточкаЕды _карточка = null!;
    private Control _покров = null!;
    private readonly СжатиеUI _сжатие = new();

    private Вещица? _выбрана;
    private string _весть = "";
    private Тара _тара = Тара.РЮКЗАК;               // какую возьмёт, пока ничего не несёт
    private ПорядокЕды _порядок = ПорядокЕды.ИМЯ;   // как разложены ячейки (ГДД 9)
    private string _найти = "";                     // что ищут
    private IReadOnlyList<(string что, System.Action сделать)> _дела = System.Array.Empty<(string, System.Action)>();

    /// <summary>Откуда брать. Ставится корневым узлом.</summary>
    public Сеанс? Сеанс { get; set; }

    /// <summary>Каталог инструментов — чтобы звать их по имени.</summary>
    public System.Func<Инструменты> Каталог { get; set; } = () => Инструменты.НИКАКИХ;

    /// <summary>Ручки петли — сколько места где.</summary>
    public System.Func<РучкиПетли?> Ручки { get; set; } = () => null;

    /// <summary>Можно ли открыться: дом спит на вопросе.</summary>
    public System.Func<bool> МожноОткрыть { get; set; } = () => false;

    /// <summary>Можно ли нести из дома: в прологе первой жизни припасы нужны его шагам.</summary>
    public System.Func<bool> Сборы { get; set; } = () => true;

    /// <summary>Сидит ли герой (на стуле, табурете) — поел сидя, `Продукты.Поел_сидя`.</summary>
    public System.Func<bool> Сидит { get; set; } = () => false;

    /// <summary>Сказать герою, почему не открылось.</summary>
    public System.Action<string> Сказать { get; set; } = _ => { };

    /// <summary>Открылся или закрылся: корневому узлу — отпустить мышь,
    /// остановить героя, показать полку заново.</summary>
    public System.Action Сменился { get; set; } = () => { };

    /// <summary>Вещь ушла в карман вне времени: какая и на виду ли (`Перекладывание.На_виду`).
    /// Рука повторит это в живом мире, когда окно закроют.</summary>
    public System.Action<Вещица, bool> Ушло { get; set; } = (_, _) => { };

    /// <summary>Открыт ли сейчас.</summary>
    public bool открыт => Visible;

    /// <summary>Открыт ли у полки: только тогда видна полка.</summary>
    public bool у_полки { get; private set; }

    /// <summary>У холодильника: то же, что у полки, но только скоропортящееся
    /// (`ВидЕды.холод`) — ни припасов, ни инструментов.</summary>
    public bool у_холодильника { get; private set; }

    public override void _Ready()
    {
        Visible = false;
        // живёт и на паузе: пока он открыт, время стоит, а кнопки нажимаются
        ProcessMode = ProcessModeEnum.Always;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        foreach (var где in new[] { Лежит.ПОЛКА, Лежит.ТАРА, Лежит.КАРМАН, Лежит.ПРИ_СЕБЕ })
        {
            var о = new ОкошкоUI(где);
            о.Примет = я => Можно(я.в, о.где);
            о.Бросили = я => Переложить(я.в, о.где, всё: false);
            _окошки[где] = о;
            AddChild(о);
        }

        // ГДД 9: «список с поиском и сортировкой (вес, имя, категория, свежесть)»
        _порядки = new HBoxContainer();
        _порядки.AddThemeConstantOverride("separation", 14);
        AddChild(_порядки);
        _порядок_кнопка = new Button { FocusMode = FocusModeEnum.None };
        Стиль.Словом(_порядок_кнопка, 19);
        _порядок_кнопка.Pressed += () =>
        {
            _порядок = (ПорядокЕды)(((int)_порядок + 1) % System.Enum.GetValues<ПорядокЕды>().Length);
            Обновить();
        };
        _порядки.AddChild(_порядок_кнопка);
        var найти = new LineEdit { PlaceholderText = "найти…", CustomMinimumSize = new Vector2(190, 0), ClearButtonEnabled = true };
        var бумага = new StyleBoxFlat { BgColor = Стиль.БУМАГА, ContentMarginLeft = 10, ContentMarginRight = 8, ContentMarginTop = 4, ContentMarginBottom = 4, Skew = new Vector2(0.06f, 0) };
        найти.AddThemeStyleboxOverride("normal", бумага);
        найти.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        найти.AddThemeColorOverride("font_color", Стиль.ЧЕРНИЛА);
        найти.AddThemeColorOverride("font_placeholder_color", Стиль.ЧЕРНИЛА with { A = 0.55f });
        найти.AddThemeColorOverride("caret_color", Стиль.КРАСНОЕ);
        найти.TextChanged += т =>
        {
            _найти = т;
            Обновить();
        };
        _порядки.AddChild(найти);

        _тары = new VBoxContainer();
        _тары.AddThemeConstantOverride("separation", 4);
        AddChild(_тары);

        _мысли_лист = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(_мысли_лист);
        _мысли = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _мысли.AddThemeConstantOverride("separation", 0);
        _мысли_лист.AddChild(_мысли);

        _полоса = new Control { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_полоса);
        _полоса.AddChild(new ТушьUI { Зерно = 23, Хвост = 4 });
        _картинка = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Material = ВещицаUI.Материал(),
            Position = new Vector2(22, 8), Size = new Vector2(96, 96), StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _полоса.AddChild(_картинка);
        _имя = new Label { Position = new Vector2(134, 8), MouseFilter = MouseFilterEnum.Ignore };
        Стиль.Заголовком(_имя, 25);
        _имя.AddThemeColorOverride("font_color", Стиль.СВЕТЛО);
        _полоса.AddChild(_имя);
        _слова = new Label
        {
            Position = new Vector2(134, 42), AutowrapMode = TextServer.AutowrapMode.WordSmart, ClipText = true,
            VerticalAlignment = VerticalAlignment.Top, MouseFilter = MouseFilterEnum.Ignore,
        };
        _слова.AddThemeFontSizeOverride("font_size", 15);
        _слова.AddThemeColorOverride("font_color", new Color("#c8c2b0"));
        _полоса.AddChild(_слова);
        _дела_ряд = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.End };
        _дела_ряд.AddThemeConstantOverride("h_separation", 2);
        _дела_ряд.AddThemeConstantOverride("v_separation", 2);
        _полоса.AddChild(_дела_ряд);

        _закрыть = new Button();
        _закрыть.Pressed += Убрать;
        AddChild(_закрыть);

        _иконки = new ИконкиЕды();
        AddChild(_иконки);

        // карточка — поверх всего, на затемнении: нажал мимо — закрылась
        _покров = new Control { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        _покров.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_покров);
        var тень = new ColorRect { Color = new Color(0, 0, 0, 0.6f), MouseFilter = MouseFilterEnum.Stop };
        тень.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        тень.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                _карточка.Убрать();
        };
        _покров.AddChild(тень);
        var по_центру = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        по_центру.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _покров.AddChild(по_центру);
        _карточка = new КарточкаЕды { Закрыта = () => _покров.Visible = false };
        по_центру.AddChild(_карточка);
        AddChild(_сжатие);                  // ушло в карман — видно, как (№ 48)
        Resized += () =>
        {
            if (Visible)
                Разложить();
        };
    }

    /// <summary>
    /// Открыть. <paramref name="у_полки"/> — открыт у своей полки: тогда видна и она,
    /// а <paramref name="дела"/> — мысли, которые делаются у полки (что и как сделать).
    /// </summary>
    public void Показать(bool у_полки = false,
                         IReadOnlyList<(string что, System.Action сделать)>? дела = null,
                         bool холодильник = false)
    {
        // на паузе, которую держит не он (настройки), не открывается:
        // закрываясь, он снял бы чужую паузу
        if (Visible || Сеанс is null || GetTree().Paused)
            return;
        if (!МожноОткрыть())
        {
            Сказать("погоди немного");
            return;
        }
        // кармана нет (первая жизнь, ГДД 9: «доступное со второй жизни») —
        // по клавише не открывается ничего: экран клавиши — карман, и герой
        // о нём не знает. У полки — экран полки, о кармане ни слова
        if (Сеанс.я.карман is null && !у_полки)
            return;
        this.у_полки = у_полки;
        у_холодильника = у_полки && холодильник;
        _выбрана = null;
        _весть = "";
        _дела = дела ?? System.Array.Empty<(string, System.Action)>();
        Visible = true;
        GetTree().Paused = true;
        // клавишу назначает игрок — кнопка зовёт её по имени
        foreach (var у in _закрыть.GetChildren())
        {
            _закрыть.RemoveChild(у);
            у.QueueFree();
        }
        _закрыть.Text = у_холодильника ? "закрыть холодильник" : у_полки ? "отойти от полки" : "закрыть";
        Стиль.Дальше(_закрыть, Управление.Имя(у_полки ? Клавиши.ДЕЙСТВИЕ : Клавиши.КАРМАН), 23);
        Обновить();
        Сменился();
    }

    public void Убрать()
    {
        if (!Visible)
            return;
        Visible = false;
        GetTree().Paused = false;
        _карточка.Убрать();
        _дела = System.Array.Empty<(string, System.Action)>();
        Сменился();
    }

    /// <summary>Тянут вещь — выбор тары уходит из-под неё: он лежит посреди пустого рюкзака и ловил бы её на себя.</summary>
    public override void _Notification(int what)
    {
        if (_тары is not null && (long)what is NotificationDragBegin or NotificationDragEnd)
            _тары.Visible = what == NotificationDragEnd;
    }

    public override void _Draw()
    {
        // мир за окном виден, но стоит: темнота и редкая штриховка тушью поверх
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.03f, 0.028f, 0.026f, 0.80f));
        for (float x = -Size.Y; x < Size.X; x += 26)
        {
            float к = КрайТуши.Рвань(x * 0.013f, 3);
            DrawLine(new Vector2(x + Size.Y * (0.62f + 0.2f * к), Size.Y * (0.38f - 0.2f * к)), new Vector2(x, Size.Y), new Color(0, 0, 0, 0.22f), 2.2f + 2 * к, true);
        }
    }

    // ------------------------------------------------------------ что где лежит

    private Раскладка Раскладка_()
        => new(у_полки, у_холодильника, Сборы(), Сеанс?.я.ноша?.тара ?? _тара);

    private double Порция() => Сеанс is null ? 45.0 : Действия.порция(Сеанс.дом, Сеанс.я, Сеанс.дом.B);

    private bool Можно(Вещица в, Лежит куда)
        => Сеанс is { } с && Окошки.Можно(в, куда, с.я, Каталог(), Раскладка_());

    private void Обновить()
    {
        if (Сеанс is not { } сеанс || Ручки() is not { } ручки)
            return;
        var я = сеанс.я;
        var каталог = Каталог();
        var р = Раскладка_();
        // еда вещами сводится с числами дома, пока он спит: экран открыт только тогда
        Продукты.У(я)?.Сверить(сеанс.дом, я);
        _ячейки.Clear();
        _порядок_кнопка.Text = "порядок: " + Инвентарь.Словом(_порядок);

        var стоят = Окошки.Стоят(я, р);
        foreach (var (где, о) in _окошки)
        {
            о.Visible = где == Лежит.ПРИ_СЕБЕ ? !у_холодильника : стоят.Contains(где);
            if (!о.Visible)
                continue;
            var ячейки = new List<ВещицаUI>();
            foreach (var в in Окошки.Вещи(я, где, каталог, Порция(), у_холодильника, _порядок, где == Лежит.ПРИ_СЕБЕ ? null : _найти))
                ячейки.Add(new ВещицаUI(в, _иконки.Дай(в)) { Выбрали = Выбрать });
            _ячейки.AddRange(ячейки);
            switch (где)
            {
                case Лежит.ПОЛКА:
                    о.Показать(у_холодильника ? ОкошкоUI.Вид.ХОЛОДИЛЬНИК : ОкошкоUI.Вид.ПОЛКА, у_холодильника ? "холодильник" : "полка", "", default, ячейки);
                    break;
                case Лежит.ТАРА:
                    double в_таре = я.ноша?.занято ?? 0.0, мест = (я.ноша ?? new Ноша()).мест(р.тара, ручки);
                    о.Показать(р.тара switch { Тара.ПАКЕТ => ОкошкоUI.Вид.ПАКЕТ, Тара.СУМКА => ОкошкоUI.Вид.СУМКА, _ => ОкошкоUI.Вид.РЮКЗАК },
                               р.тара.Текст(), Окошки.Занято(в_таре, мест), Окошки.Засечки(в_таре, мест), ячейки);
                    break;
                case Лежит.КАРМАН when я.карман is { } карман:
                    о.Показать(ОкошкоUI.Вид.КАРМАН, "карман вне времени", Окошки.Занято(карман.занято, карман.предел),
                               Окошки.Засечки(карман.занято, карман.предел), ячейки);
                    break;
                case Лежит.ПРИ_СЕБЕ:
                    о.Показать(ОкошкоUI.Вид.ПРИ_СЕБЕ, "в руках и при себе", "", default, ячейки);
                    break;
            }
        }

        Чистить(_тары);
        if (стоят.Contains(Лежит.ТАРА) && !Окошки.Тара_занята(я))
            foreach (var т in Тары.ВСЕ)
            {
                var какая = т;
                var к = new Button { Text = $"{т.Текст()} — {Окошки.Число((я.ноша ?? new Ноша()).мест(т, ручки))}", FocusMode = FocusModeEnum.None };
                Стиль.Словом(к, 19);
                if (т == _тара)
                    к.AddThemeColorOverride("font_color", new Color("#e2745f"));
                к.Pressed += () =>
                {
                    _тара = какая;
                    Обновить();
                };
                _тары.AddChild(к);
            }

        Чистить(_мысли);
        foreach (var (что, сделать) in _дела)
        {
            var к = new Button { Text = что, FocusMode = FocusModeEnum.None };
            Стиль.Словом(к, 20);
            var дело = сделать;
            // сначала закрыться: пока экран открыт, дому не отвечают
            к.Pressed += () =>
            {
                Убрать();
                дело();
            };
            _мысли.AddChild(к);
        }

        // выбранное — найти заново: стопка могла стать меньше, банка — початой, вещь — уйти в другое окошко
        Показать_выбранное(_выбрана is { } была
            ? _ячейки.FirstOrDefault(я_ => я_.в.где == была.где && я_.в.ключ == была.ключ)
              ?? _ячейки.FirstOrDefault(я_ => я_.в.где == была.где && была.еда is { } е && я_.в.еда?.вид == е.вид)
              ?? _ячейки.FirstOrDefault(я_ => я_.в.ключ == была.ключ)
            : null);
        Разложить();
    }

    private static void Чистить(Node где)
    {
        foreach (var узел in где.GetChildren())
        {
            где.RemoveChild(узел);
            узел.QueueFree();
        }
    }

    /// <summary>Расставить по экрану: окошки рядом по середине, под ними руки и мысли, внизу — выбранное.</summary>
    private void Разложить()
    {
        float ш = Size.X, в = Size.Y;
        var стоят = new[] { Лежит.ПОЛКА, Лежит.ТАРА, Лежит.КАРМАН }.Where(г => _окошки[г].Visible).ToList();
        bool руки = _окошки[Лежит.ПРИ_СЕБЕ].Visible, мысли = _дела.Count > 0;
        float снизу = НИЗ + 14 + (руки || мысли ? РУКИ + 10 : 0);
        float высота = Mathf.Min(в - ВЕРХ - снизу, 620);
        // полка — шире: на ней больше; одна она не растягивается во весь экран
        float Доля(Лежит г) => г == Лежит.ПОЛКА ? 1.3f : 1f;
        float место = Mathf.Min(ш - 60 - МЕЖДУ * (стоят.Count - 1), стоят.Sum(г => Доля(г) * 520));
        float x = (ш - место - МЕЖДУ * (стоят.Count - 1)) / 2, доли = Mathf.Max(0.01f, стоят.Sum(Доля));
        foreach (var г in стоят)
        {
            var о = _окошки[г];
            float широко = место * Доля(г) / доли;
            о.Position = new Vector2(x, ВЕРХ);
            о.Size = new Vector2(широко, высота);
            if (г == Лежит.ТАРА)
            {
                _тары.Size = _тары.GetCombinedMinimumSize();
                _тары.Position = new Vector2(x + (широко - _тары.Size.X) / 2, ВЕРХ + высота * 0.56f - _тары.Size.Y / 2);
            }
            x += широко + МЕЖДУ;
        }
        float y = ВЕРХ + высота + 10;
        _окошки[Лежит.ПРИ_СЕБЕ].Position = new Vector2(30, y);
        _окошки[Лежит.ПРИ_СЕБЕ].Size = new Vector2(мысли ? ш * 0.52f : ш - 60, РУКИ);
        _мысли_лист.Visible = мысли;
        _мысли_лист.Position = new Vector2(руки ? 30 + ш * 0.52f + 24 : 30, y);
        _мысли_лист.Size = new Vector2(ш - _мысли_лист.Position.X - 30, РУКИ);
        _порядки.Position = new Vector2(30, 12);
        _закрыть.Size = _закрыть.GetCombinedMinimumSize();
        _закрыть.Position = new Vector2(ш - _закрыть.Size.X - 30, 10);
        _полоса.Position = new Vector2(0, в - НИЗ - 6);
        _полоса.Size = new Vector2(ш - 24, НИЗ);
        float дела = Mathf.Min(ш * 0.46f, 620);
        _слова.Size = new Vector2(_полоса.Size.X - 134 - дела - 40, НИЗ - 50);
        _дела_ряд.Position = new Vector2(_полоса.Size.X - дела - 30, 14);
        _дела_ряд.Size = new Vector2(дела, НИЗ - 24);
    }

    // ------------------------------------------------------------ выбранное

    private void Выбрать(ВещицаUI я)
    {
        _весть = "";
        Показать_выбранное(я);
    }

    private void Показать_выбранное(ВещицаUI? я)
    {
        _выбрана = я?.в;
        foreach (var другая in _ячейки)
            другая.Выбрана = другая == я;
        Чистить(_дела_ряд);
        _полоса.Visible = я is not null || _весть.Length > 0;
        _картинка.Texture = я is null ? null : _иконки.Дай(я.в);
        _имя.Text = я is null ? _весть : я.в.имя + (я.в.счёт.Length > 0 ? "  " + я.в.счёт : "");
        _слова.Text = я is null ? "" : _весть.Length > 0 ? _весть : я.в.описание;
        _слова.AddThemeColorOverride("font_color", _весть.Length > 0 ? new Color("#e2b070") : new Color("#c8c2b0"));
        if (я is null || Сеанс is not { } сеанс)
            return;
        var в = я.в;
        foreach (var д in Окошки.Дела(в, сеанс.я, Каталог(), Раскладка_()))
        {
            var дело = д;
            Кнопка(д.слово, () => Сделать(в, дело));
        }
        if (в.еда is { } еда)
            Кнопка("рассмотреть", () =>
            {
                _покров.Visible = true;
                _карточка.Показать(еда, System.Array.Empty<(string, System.Action)>());
            });
    }

    private void Кнопка(string слово, System.Action сделать)
    {
        var к = new Button { Text = слово, FocusMode = FocusModeEnum.None };
        Стиль.Словом(к, 21);
        к.Pressed += сделать;
        _дела_ряд.AddChild(к);
    }

    private void Сделать(Вещица в, ДелоВещицы дело)
    {
        if (дело.куда is Лежит куда)
        {
            Переложить(в, куда, дело.всё);
            return;
        }
        if (Сеанс is not { } сеанс)
            return;
        if (дело.дело == Окошки.СЪЕСТЬ && Продукты.У(сеанс.я) is { } продукты && в.еда is { } е && продукты.Найти(е.номера[0]) is { } вещь)
        {
            Съесть(вещь);
            return;
        }
        if (сеанс.я.снаряжение is not { } с)
            return;
        _весть = (дело.дело == Окошки.В_РУКИ ? с.Достать(в.ключ, сеанс.я, Каталог()) : с.Убрать(Каталог())) ?? "";
        Обновить();
    }

    // ------------------------------------------------------------ переложить

    private void Переложить(Вещица в, Лежит куда, bool всё)
    {
        if (Сеанс is not { } сеанс || Ручки() is not { } ручки || !Можно(в, куда))
            return;
        var я = сеанс.я;
        var р = Раскладка_();
        bool дома = у_полки;
        string? почему = "этого уже нет";
        int ушло = 0;
        switch (в.род)
        {
            case РодВещицы.РЕСУРС:
                var легло = Перекладывание.Ресурс(я, в.ключ, всё ? в.всего : в.одна, в.где, куда, р.тара, ручки, дома);
                почему = легло.почему;
                ушло = легло.сколько > 0 ? 1 : 0;
                break;
            case РодВещицы.ИНСТРУМЕНТ:
                почему = Перекладывание.Инструмент(я, в.ключ, в.где, куда, Каталог(), ручки);
                ушло = почему is null ? 1 : 0;
                break;
            case РодВещицы.ЕДА when Продукты.У(я) is { } продукты && в.еда is { } е:
                foreach (int номер in всё ? е.номера : е.номера.Take(1))
                    if (продукты.Найти(номер) is { } вещь)
                    {
                        почему = продукты.Переложить(я, вещь, куда, р.тара, ручки, дома);
                        if (почему is not null)
                            break;
                        ушло++;
                    }
                break;
        }
        _весть = почему ?? "";
        if (ушло > 0)
        {
            if (куда == Лежит.КАРМАН)
            {
                _сжатие.Здесь();
                Ушло(в, Перекладывание.На_виду(в.где, куда));
            }
            // выбрано по-прежнему то, что перекладывали: осталось — здесь, ушло всё — там, куда ушло
            _выбрана = в;
        }
        Обновить();
    }

    // ------------------------------------------------------------ съесть

    /// <summary>Проба (зовёт узел, только песочница): съесть первую вещь с полки или из ноши (задано — этого вида).</summary>
    public string Проба_съесть(string вид = "")
    {
        if (Сеанс is null || Продукты.У(Сеанс.я) is not { } продукты)
            return "съел: еды нет";
        var вещь = продукты.В(МестоЕды.ПОЛКА).Concat(продукты.В(МестоЕды.НОША)).FirstOrDefault(п => вид.Length == 0 || п.вид == вид);
        if (вещь is null)
            return "съел: на полке пусто";
        double было = Сеанс.я.mood;
        Сеанс.я.satiety = Math.Min(Сеанс.я.satiety, 40.0);
        Съесть(вещь);
        return $"съел: {_весть} | настроение {Текст.G(было)} → {Текст.G(Сеанс.я.mood)}";
    }

    /// <summary>Проба: переложить первую ячейку, чьё имя содержит это, — словом кнопки.</summary>
    public string Проба_переложить(string имя, string слово)
    {
        if (!Visible || Сеанс is null)
            return "окно закрыто";
        слово = слово.Replace('_', ' ');
        var я = _ячейки.FirstOrDefault(я_ => я_.в.имя.Contains(имя, StringComparison.OrdinalIgnoreCase)
                                             && Окошки.Дела(я_.в, Сеанс.я, Каталог(), Раскладка_()).Any(д => д.слово == слово));
        if (я is null)
            return $"нет «{имя}» с делом «{слово}»; есть: " + string.Join("; ", _ячейки.Select(я_ => $"{я_.в.где} {я_.в.имя} {я_.в.счёт}"));
        Выбрать(я);
        Сделать(я.в, Окошки.Дела(я.в, Сеанс.я, Каталог(), Раскладка_()).First(д => д.слово == слово));
        return _весть.Length > 0 ? _весть : "переложил";
    }

    private void Съесть(Продукт вещь)
    {
        if (Сеанс is null || Продукты.У(Сеанс.я) is not { } продукты)
            return;
        var вид = продукты.Вид(вещь);
        string имя = вид.имя;
        bool закрыта = !вещь.открыт;
        var с = продукты.Съесть(Сеанс.дом, Сеанс.я, вещь);
        bool сидя = Сидит() && Ручки() is { } р && Продукты.Поел_сидя(Сеанс.я, с, р);
        // закрытую банку открыли, овощ порезали, газировку выпили — и съели
        if (с.почему is null)
            Звуки.Своё(this, Слух.Съел(вид, закрыта, (int)(GD.Randi() % 6)));
        _весть = с.почему ?? (с.отравился
            ? $"{имя}: {Род.Глагол(Сеанс.я.sex, "съел")} — и сразу {Род.Глагол(Сеанс.я.sex, "понял")}, что зря. Мутит; сытости вдвое меньше, пить хочется"
            : $"{имя}: {Род.Глагол(Сеанс.я.sex, "съел")} {(Math.Abs(с.единиц - продукты.Вид(вещь).единиц) < 1e-6 ? "всё" : "сколько влезло")} — "
              + $"сытость +{Текст.G(Math.Round(с.сытости))}"
              + (с.настроения > 0.05 ? ", и на душе чуть легче" : "")
              + (сидя ? "; сидя, за столом — почти как раньше" : ""));
        Обновить();
    }

    /// <summary>Открытый экран закрывают клавиша кармана и Esc, у полки —
    /// и клавиша действия. Открывает его корневой узел. Повтор клавиши
    /// отбрасывается — зажатая иначе мигала бы экраном.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (!Visible)
            return;
        // Esc при карточке закрывает карточку, а не весь экран
        if (_карточка.Visible && e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            _карточка.Убрать();
            AcceptEvent();
            return;
        }
        if (Управление.Нажато(e, Клавиши.КАРМАН)
            || e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }
            || (у_полки && Управление.Нажато(e, Клавиши.ДЕЙСТВИЕ)))
        {
            Убрать();
            AcceptEvent();
        }
    }
}
