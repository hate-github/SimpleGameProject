// Сообщения — мессенджером (08.12.2026, `ошибки.docx` автора: «переписку
// в телефоне как в мессенджере: профили, нажимаешь на профиль — открывается
// переписка (есть мама, но нет начальника)»). Правило — `Дом.Экран/Переписка.cs`,
// письма — от узла (`ДомУзел.Мама.cs`, `Сообщения_дай`).
//
// Приложение «сообщения» открывается списком чатов: кружок с буквой, имя,
// время последнего письма, его начало и красная метка новых. Мама и начальник
// в списке всегда, даже без писем; кто ещё писал (сценарий шлёт «от») —
// тоже. Нажал — чат во всё приложение: письма пузырями (свои справа,
// синие; чужие слева), день — разделителем, под своим недошедшим —
// «не доставлено»; у мамы внизу — три ответа и «позвонить маме». «←»
// в шапке из чата ведёт к списку, из списка — на главный экран. Открытый
// чат прочитан; метка на конверте — сумма новых по всем чатам.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class ТелефонUI
{
    private VBoxContainer _сообщения_стр = null!;      // страница приложения
    private ScrollContainer _чаты_прокрутка = null!;
    private VBoxContainer _чаты = null!;               // список чатов
    private VBoxContainer _беседа = null!;             // открытый чат: письма и низ
    private ScrollContainer _беседа_прокрутка = null!;
    private VBoxContainer _беседа_письма = null!;
    private VBoxContainer _беседа_низ = null!;         // у мамы — ответы и «позвонить»
    private string? _чат_открыт;
    private readonly Dictionary<string, int> _видел = new(System.StringComparer.Ordinal);
    private IReadOnlyList<Письмо> _письма = System.Array.Empty<Письмо>();
    private string _письма_знак = "-";

    /// <summary>Самое широкое письмо — доля ширины экрана телефона.</summary>
    private const float ПУЗЫРЬ_ШИРЕ = 205f;

    /// <summary>Открытый чат (ключ) — или null: список.</summary>
    public string? Чат_открыт => _чат_открыт;

    /// <summary>«Сообщения»: список чатов и открытый чат — одна страница, видно одно.</summary>
    private void Сообщения_страница()
    {
        _сообщения_стр = new VBoxContainer { Name = "сообщения" };
        var столбец = _сообщения_стр;
        столбец.AddThemeConstantOverride("separation", 4);
        _вкладки.AddChild(столбец);

        _чаты_прокрутка = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        _чаты = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _чаты.AddThemeConstantOverride("separation", 3);
        _чаты_прокрутка.AddChild(_чаты);
        столбец.AddChild(_чаты_прокрутка);

        _беседа = new VBoxContainer { Visible = false, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _беседа.AddThemeConstantOverride("separation", 4);
        _беседа_прокрутка = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        _беседа_письма = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _беседа_письма.AddThemeConstantOverride("separation", 4);
        _беседа_прокрутка.AddChild(_беседа_письма);
        _беседа.AddChild(_беседа_прокрутка);
        _беседа_низ = new VBoxContainer();
        _беседа_низ.AddThemeConstantOverride("separation", 4);
        _беседа.AddChild(_беседа_низ);
        столбец.AddChild(_беседа);

        // у мамы: ответить (вечер 02.12; три слова — до метели дойдут, в метель — нет)
        // и позвонить (блок 55)
        var ответы = new HFlowContainer();
        ответы.AddThemeConstantOverride("h_separation", 4);
        ответы.AddThemeConstantOverride("v_separation", 4);
        foreach (var (ключ, слова) in Мама.ОТВЕТЫ)
        {
            string к_ = ключ;
            var к = new Button
            {
                Text = слова.Split('.')[0],          // слова героя — без кавычек, как всюду (№ 18)
                FocusMode = Control.FocusModeEnum.None,
                TooltipText = "ответить маме",
            };
            к.AddThemeFontSizeOverride("font_size", 12);
            к.Pressed += () => Ответить_маме?.Invoke(к_);
            ответы.AddChild(к);
        }
        _беседа_низ.AddChild(ответы);
        var позвонить = new Button
        {
            Text = "позвонить маме",
            FocusMode = Control.FocusModeEnum.None,
        };
        позвонить.Pressed += () => Позвонить?.Invoke();
        _беседа_низ.AddChild(позвонить);

        // письмо, набранное сценарием: строка с текстом и «отправить» — под письмами
        _набрано_ряд = new HBoxContainer { Name = "набрано", Visible = false };
        _набрано_ряд.AddThemeConstantOverride("separation", 4);
        var поле = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        поле.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("#1c1a17"),
            CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10,
            CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10,
            ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 6, ContentMarginBottom = 6,
        });
        _набрано_слова = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _набрано_слова.AddThemeFontSizeOverride("font_size", 13);
        _набрано_слова.AddThemeColorOverride("font_color", new Color("#ece6d6"));
        поле.AddChild(_набрано_слова);
        _набрано_ряд.AddChild(поле);
        var отправить = new Button
        {
            Name = "отправить",
            Text = "отправить",
            FocusMode = Control.FocusModeEnum.None,
            SizeFlagsVertical = Control.SizeFlags.ShrinkEnd,
        };
        отправить.AddThemeFontSizeOverride("font_size", 13);
        отправить.Pressed += () => Отправить?.Invoke();
        _набрано_ряд.AddChild(отправить);
        _беседа.AddChild(_набрано_ряд);

        // ушёл со страницы — чат закрыт: вернулся — список
        _вкладки.TabChanged += _ =>
        {
            if (_вкладки.CurrentTab != _сообщения_стр.GetIndex() && _чат_открыт is not null)
                Чат_закрыть();
            Сообщения_метка();
        };
        Чаты_нарисовать();
    }

    /// <summary>Шапка и метка: в чате — его имя; в списке — «сообщения •N»,
    /// пока есть новые; на конверте главного экрана — красный кружок.</summary>
    private void Сообщения_метка()
    {
        int i = _сообщения_стр.GetIndex();
        if (_чат_открыт is { } к && _вкладки.CurrentTab == i && Visible)
            _видел[к] = _письма.Count(п => п.с_кем == к);
        int новых = Переписка.Новых(Переписка.Чаты(_письма, _видел));
        _имена_страниц[i] = _чат_открыт is { } открыт ? Переписка.Имя(открыт)
                          : новых > 0 ? $"сообщения •{новых}" : "сообщения";
        if (_значки.TryGetValue("сообщения", out var конверт))
            конверт.Метка = новых;
        if (_вкладки.CurrentTab == i)
            _шапка_имя.Text = _имена_страниц[i];
    }

    /// <summary>Письма от узла: перерисовать, если изменились (новая жизнь
    /// начинает с пустого — и «видел» с нуля).</summary>
    private void Сообщения_обновить()
    {
        if (Сообщения_дай?.Invoke() is not { } письма)
            return;
        string знак = письма.Count + "|" + (письма.Count > 0 ? письма[^1].текст + письма[^1].час : "");
        if (знак == _письма_знак)
            return;
        if (письма.Count < _письма.Count)
            _видел.Clear();                     // новая жизнь — с пустого
        _письма = письма;
        _письма_знак = знак;
        // в кармане — только метка на конверте; строки чатов — когда достанут
        // (`Дорисовать`): письмо мамы на вопросе дома стоило кадру до 11 мс
        // (ночь 09.12, замер кусков кадра)
        _сообщения_ждут = !Visible;
        if (!_сообщения_ждут)
            Сообщения_нарисовать();
        Сообщения_метка();
    }

    private bool _сообщения_ждут;

    private void Сообщения_нарисовать()
    {
        _сообщения_ждут = false;
        Чаты_нарисовать();
        if (_чат_открыт is { } к)
            Беседу_нарисовать(к);
    }

    /// <summary>«←» в шапке: из чата — к списку, иначе — на главный экран.</summary>
    private void Назад()
    {
        if (_чат_открыт is not null && _вкладки.CurrentTab == _сообщения_стр.GetIndex())
        {
            Чат_закрыть();
            return;
        }
        Домой();
    }

    private HBoxContainer _набрано_ряд = null!;
    private Label _набрано_слова = null!;
    private (string кому, string текст)? _набрано;

    /// <summary>Письмо, набранное сценарием (кому и что) — или null: нет его.</summary>
    public void Набрано((string кому, string текст)? письмо)
    {
        if (_набрано == письмо)
            return;
        _набрано = письмо;
        Набрано_показать();
    }

    private void Набрано_показать()
    {
        bool тут = _набрано is { } н && _чат_открыт == Переписка.Ключ(н.кому);
        _набрано_ряд.Visible = тут;
        if (тут)
            _набрано_слова.Text = _набрано!.Value.текст;
    }

    /// <summary>Открыть чат самому (шаг сценария «телефон»).</summary>
    public void Открыть_чат(string к)
    {
        _вкладки.CurrentTab = _сообщения_стр.GetIndex();
        Чат_открыть(к);
    }

    private void Чат_открыть(string к)
    {
        _чат_открыт = к;
        _чаты_прокрутка.Visible = false;
        _беседа.Visible = true;
        _беседа_низ.Visible = к == Переписка.МАМА;
        Набрано_показать();
        Беседу_нарисовать(к);
        Сообщения_метка();                      // открыл — прочитано
        Чаты_нарисовать();
    }

    private void Чат_закрыть()
    {
        _чат_открыт = null;
        _беседа.Visible = false;
        _чаты_прокрутка.Visible = true;
        Чаты_нарисовать();
        Сообщения_метка();
    }

    /// <summary>Список чатов строками: аватар, имя, время, начало письма, метка новых.</summary>
    private void Чаты_нарисовать()
    {
        foreach (var р in _чаты.GetChildren())
            р.QueueFree();
        foreach (var ч in Переписка.Чаты(_письма, _видел))
            _чаты.AddChild(Строка_чата(ч));
    }

    private Control Строка_чата(ЧатТелефона ч)
    {
        var кнопка = new Button
        {
            Name = "чат_" + ч.с_кем,
            FocusMode = Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0, 52),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        foreach (var (стиль, цвет) in new[] { ("normal", "#24221f"), ("hover", "#2f2c28"), ("pressed", "#383430"), ("focus", "#24221f") })
            кнопка.AddThemeStyleboxOverride(стиль, new StyleBoxFlat
            {
                BgColor = new Color(цвет),
                CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
                CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
            });
        string к = ч.с_кем;
        кнопка.Pressed += () => Чат_открыть(к);

        var ряд = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        ряд.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        ряд.OffsetLeft = 7;
        ряд.OffsetRight = -7;
        ряд.OffsetTop = 4;
        ряд.OffsetBottom = -4;
        ряд.AddThemeConstantOverride("separation", 8);
        кнопка.AddChild(ряд);

        ряд.AddChild(Аватар(ч));
        var текст = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        текст.AddThemeConstantOverride("separation", 0);
        var верх = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var имя = new Label { Text = ч.имя, MouseFilter = Control.MouseFilterEnum.Ignore };
        имя.AddThemeColorOverride("font_color", new Color("#e8d8a8"));
        имя.AddThemeFontSizeOverride("font_size", 14);
        верх.AddChild(имя);
        верх.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        if (ч.последнее is { } п)
        {
            var когда = new Label { Text = Переписка.Когда(п.день, п.час), MouseFilter = Control.MouseFilterEnum.Ignore };
            когда.AddThemeColorOverride("font_color", new Color("#8e897c"));
            когда.AddThemeFontSizeOverride("font_size", 10);
            верх.AddChild(когда);
        }
        текст.AddChild(верх);
        var низ = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var начало = new Label
        {
            Text = Переписка.Превью(ч),
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        начало.AddThemeColorOverride("font_color", new Color(ч.последнее is null ? "#6f6a5e" : "#b5ad9a"));
        начало.AddThemeFontSizeOverride("font_size", 12);
        низ.AddChild(начало);
        if (ч.новых > 0)
        {
            var метка = new Label
            {
                Text = ч.новых.ToString(),
                HorizontalAlignment = HorizontalAlignment.Center,
                CustomMinimumSize = new Vector2(18, 18),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            метка.AddThemeFontSizeOverride("font_size", 11);
            метка.AddThemeColorOverride("font_color", Colors.White);
            метка.AddThemeStyleboxOverride("normal", new StyleBoxFlat
            {
                BgColor = new Color("#c0392b"),
                CornerRadiusTopLeft = 9, CornerRadiusTopRight = 9,
                CornerRadiusBottomLeft = 9, CornerRadiusBottomRight = 9,
            });
            низ.AddChild(метка);
        }
        текст.AddChild(низ);
        ряд.AddChild(текст);
        return кнопка;
    }

    /// <summary>Кружок с первой буквой — цвет от имени, без броска.</summary>
    private static Control Аватар(ЧатТелефона ч)
    {
        string[] цвета = { "#5b7fa6", "#8a5a7a", "#5f8a5a", "#a6805b", "#6f6aa6", "#a65b5b" };
        int h = 0;
        foreach (char c in ч.с_кем)
            h = h * 31 + c;
        var круг = new PanelContainer
        {
            CustomMinimumSize = new Vector2(36, 36),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        круг.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(ч.с_кем == Переписка.МАМА ? "#a65b7a" : цвета[(h & 0x7fffffff) % цвета.Length]),
            CornerRadiusTopLeft = 18, CornerRadiusTopRight = 18,
            CornerRadiusBottomLeft = 18, CornerRadiusBottomRight = 18,
        });
        var буква = new Label
        {
            Text = ч.имя.Length > 0 ? ч.имя[..1] : "?",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        буква.AddThemeFontSizeOverride("font_size", 16);
        буква.AddThemeColorOverride("font_color", Colors.White);
        круг.AddChild(буква);
        return круг;
    }

    /// <summary>Письма чата пузырями, день — разделителем; прокрутка — к последнему.</summary>
    private void Беседу_нарисовать(string к)
    {
        foreach (var р in _беседа_письма.GetChildren())
            р.QueueFree();
        var письма = Переписка.Чаты(_письма, _видел).FirstOrDefault(ч => ч.с_кем == к)?.письма ?? System.Array.Empty<Письмо>();
        if (письма.Count == 0)
        {
            var пусто = new Label { Text = "сообщений нет", HorizontalAlignment = HorizontalAlignment.Center };
            пусто.AddThemeColorOverride("font_color", new Color("#6f6a5e"));
            _беседа_письма.AddChild(пусто);
        }
        int? день = null;
        foreach (var п in письма)
        {
            if (п.день != день)
            {
                день = п.день;
                var д = new Label { Text = Переписка.Когда(п.день, п.час).Split(", ")[0], HorizontalAlignment = HorizontalAlignment.Center };
                д.AddThemeColorOverride("font_color", new Color("#8e897c"));
                д.AddThemeFontSizeOverride("font_size", 10);
                _беседа_письма.AddChild(д);
            }
            _беседа_письма.AddChild(Пузырь(п));
        }
        Вниз_беседы();
    }

    private Control Пузырь(Письмо п)
    {
        var ряд = new HBoxContainer();
        var пузырь = new PanelContainer();
        пузырь.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(п.моё ? "#2f5a8f" : "#34312b"),
            CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10,
            CornerRadiusBottomLeft = п.моё ? 10 : 3, CornerRadiusBottomRight = п.моё ? 3 : 10,
            ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 5, ContentMarginBottom = 4,
        });
        var столбик = new VBoxContainer();
        столбик.AddThemeConstantOverride("separation", 1);
        var слова = new Label { Text = п.текст, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        слова.AddThemeFontSizeOverride("font_size", 13);
        слова.AddThemeColorOverride("font_color", new Color("#ece6d6"));
        // ширина — по словам, не шире ПУЗЫРЬ_ШИРЕ: короткое письмо — короткий пузырь
        var шрифт = GetThemeFont("font", "Label");
        float ширина = шрифт.GetStringSize(п.текст, HorizontalAlignment.Left, -1, 13).X + 2;
        слова.CustomMinimumSize = new Vector2(Mathf.Clamp(ширина, 40f, ПУЗЫРЬ_ШИРЕ), 0);
        if (п.видео)
            столбик.AddChild(new Крутилка());        // видео вместо слов: крутится и не грузится
        столбик.AddChild(слова);
        слова.Visible = !п.видео;
        var когда = new Label { Text = Переписка.Подпись(п), HorizontalAlignment = HorizontalAlignment.Right };
        когда.AddThemeFontSizeOverride("font_size", 10);
        когда.AddThemeColorOverride("font_color", new Color(п.моё && !п.доставлено ? "#e0907a" : "#a9a290"));
        столбик.AddChild(когда);
        пузырь.AddChild(столбик);
        var пусто = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        if (п.моё)
        {
            ряд.AddChild(пусто);
            ряд.AddChild(пузырь);
        }
        else
        {
            ряд.AddChild(пузырь);
            ряд.AddChild(пусто);
        }
        return ряд;
    }

    /// <summary>Прокрутить к последнему письму — когда раскладка посчитана.</summary>
    private async void Вниз_беседы()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (IsInstanceValid(_беседа_прокрутка))
            _беседа_прокрутка.ScrollVertical = (int)_беседа_прокрутка.GetVScrollBar().MaxValue;
    }

    /// <summary>Проба (только песочница): «список» — чаты строками; «открыть:ключ»;
    /// «назад»; «что» — открытый чат и сколько в нём писем.</summary>
    public string Проба_переписка(string что)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (что.StartsWith("открыть:", System.StringComparison.Ordinal))
        {
            _вкладки.CurrentTab = _сообщения_стр.GetIndex();
            Чат_открыть(что["открыть:".Length..]);
        }
        else if (что == "назад")
            Назад();
        var чаты = Переписка.Чаты(_письма, _видел);
        return $"чат {(_чат_открыт ?? "—")}, шапка «{_шапка_имя.Text}», строк в чате {_беседа_письма.GetChildren().Count(н => !н.IsQueuedForDeletion())}; "
               + string.Join(" | ", чаты.Select(ч => $"{ч.имя} ({ч.новых}): {Переписка.Превью(ч)}"));
    }
}
