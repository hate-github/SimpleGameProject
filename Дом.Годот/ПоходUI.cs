// Окна похода: ворота в город (куда пойти) и прилавок магазина (что купить).
//
// Решают не окна. Куда можно и сколько часов — `Округа.Нельзя`
// и `Округа.Часы_дороги`; цена, склад и кошелёк — `Магазин`. Окно
// показывает строки, которые ему дали, и зовёт то, что ему дали. Как
// верстак: закрывается клавишей действия или Esc.
//
// **Разговор** (24.12.2026; прежнюю чёрную полосу с фотографией автор
// не принял и выбрал «пузырь у головы»). Окно с собеседником — беседа
// у двери, рассказ знатока, прилавок с продавщицей — стоит поверх мира без
// плашек: что он сказал — в пузыре у его головы (`ПузырьUI`), ответы — словами
// героя слева внизу, над ними — что герой видит и думает. Что вслух, а что нет,
// решает `Дом.Экран.Пузырь`. Собеседника не видно (трубка, дверь) — пузырь
// без хвоста и подписан. Ответы лежат на полосах туши, растущих из левой рамки,
// выбранный — под стрелкой (26.12, `СтолбецОтветов`): клавиша действия берёт его,
// а уходят ответом «отойти» — он в том же столбце последним — или Esc.
//
// **Голос и печать** (заметки автора 03.12.2026: «текст плавно появлялся»,
// «добавь звук для разговоров»). Пока печатается строка собеседника, под неё
// бубнит голос (`Дом.Экран.Голоса`: чей — по лицу или словом шага сценария;
// ремарка и слова героя — молча). Ответы встают, когда реплика допечатана:
// сперва слушают, потом отвечают; клавиша действия — допечатать сразу.
// Разговором бывает и окно без лица (`разговором`): голос в трубке, выбор
// в сценарии.

using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

/// <summary>Строка окна: что написано, можно ли нажать и что при нажатии;
/// <paramref name="уйти"/> — этим ответом уходят (в разговоре он тише прочих).</summary>
/// <param name="внизу">под прочими, не листается и без цифры: «заплатить» у прилавка — всегда на виду, но ни
/// цифрой соседней строки, ни стрелкой после взятого товара его не нажать</param>
/// <param name="ключ">чья это строка: взял — и стрелка осталась на ней, а не прыгнула наверх</param>
public sealed record СтрокаОкна(string текст, bool можно, System.Action? сделать, bool уйти = false,
                                bool внизу = false, string? ключ = null);

public partial class ПоходUI : PanelContainer
{
    private Label _заголовок = null!, _текст = null!, _весть = null!;
    private СтолбецОтветов _строки = null!;
    private Button _закрыть = null!;
    private bool _без_выхода;      // окно ждёт ответа: не отойти ни кнопкой, ни E, ни Esc
    private System.Func<IReadOnlyList<СтрокаОкна>> _строки_дай = () => System.Array.Empty<СтрокаОкна>();
    private System.Func<string> _текст_дай = () => "";

    // посередине: прокрутка со столбцом
    private Control _середина = null!;
    private VBoxContainer _столбец = null!;
    // разговор: пузырь у головы и слева внизу — что видно, ответы, весть
    private Control _низ_слой = null!;
    private VBoxContainer _низ = null!;
    private ScrollContainer _низ_строки = null!;
    private VBoxContainer _внизу = null!;            // строка, что не листается: «заплатить»
    private ПузырьUI _пузырь = null!;
    private Label _рядом = null!;              // что герой видит и думает — над ответами
    private IReadOnlyList<Кусок> _куски = System.Array.Empty<Кусок>();
    private string? _лицо;
    private StyleBoxFlat _фон = null!;
    private bool _разговор;
    private readonly List<Button> _ответы = new();   // кнопки по номерам — для цифр
    private int _с_цифрой;                           // сколько первых из них цифрой и берут
    private string? _ключ;                           // на чьей строке стрелка (`СтрокаОкна.ключ`)

    // Реплики печатаются по буквам (живая беседа, 02.12.2026): в разговоре
    // новое в ленте проявляется, как его говорят, а не всё разом. Сколько
    // знаков уже видно и с какой скоростью; −1 — видно всё.
    private float _видно = -1;
    private const float ЗНАКОВ_В_СЕКУНДУ = 75f;
    private float _знаков = ЗНАКОВ_В_СЕКУНДУ;  // у окна своя скорость: сценарий говорит медленнее

    // голос собеседника — пока печатается его строка (`Дом.Экран.Голоса`)
    private string _голос = "";               // запись голоса этого окна; пусто — молча
    private Тембр? _тембр;                    // чьим тоном звучат слоги; нет — молча
    private Слоги? _слоги;
    private const float ГРОМКОСТЬ_ГОЛОСА = -6f;

    /// <summary>Лицо в окне → запись голоса (узел: жилец — по полу и возрасту).</summary>
    public System.Func<string?, string>? Голос_дай { get; set; }

    /// <summary>Лицо в окне → что по нему видно («губы потрескались») или пусто.</summary>
    public System.Func<string, string>? Вид_дай { get; set; }

    /// <summary>Где на экране голова собеседника (узел, каждый кадр); null — не видно.</summary>
    public (Vector2 где, float р)? Голова { set => _пузырь.Голова = value; }

    /// <summary>С какого знака печатать новый текст: прежний текст — уже сказан.
    /// Лента сдвинулась (старые строки ушли за «…») — ищется последняя прежняя
    /// строка; не нашлась — текст новый целиком.</summary>
    public static int Новое_с(string было, string стало)
    {
        if (было.Length == 0)
            return 0;
        if (стало.StartsWith(было, System.StringComparison.Ordinal))
            return было.Length;
        string хвост = было[(было.LastIndexOf('\n') + 1)..];
        if (хвост.Length < 4)
            return 0;
        int i = стало.LastIndexOf(хвост, System.StringComparison.Ordinal);
        return i < 0 ? 0 : i + хвост.Length;
    }

    private static readonly Color ТЕМНО = new(0.07f, 0.065f, 0.06f, 0.92f);
    private static readonly Color МИР_ВИДНО = new(0.07f, 0.065f, 0.06f, 0f);

    public bool открыт => Visible;

    /// <summary>Чьё лицо в открытом окне (id соседа, продавца) — или null.</summary>
    public string? Лицо => Visible ? _лицо : null;

    /// <summary>Закрывает его только ответ (сценарий, поборы).</summary>
    public bool Без_выхода => _без_выхода;
    /// <summary>Заголовок открытого окна (пробы).</summary>
    public string Заголовок => _заголовок.Text;

    /// <summary>Верх ответов разговора внизу экрана — или null, если окно
    /// закрыто или стоит посередине. Весть о поступке кладётся над ним: прежде
    /// она ложилась на ответы 1–2 (проба соседей подряд, ночь 03.12).</summary>
    public float? Верх_полосы => Visible && _низ_слой.Visible ? _низ.Position.Y : null;

    /// <summary>Столбец окна посередине (своя дверь, полка, печь) на экране —
    /// или null: окно закрыто или это полоса разговора внизу. Весть о поступке
    /// ложилась на его строки (проба ловушки, вечер 03.12: плашка «у порога
    /// сработала ловушка…» закрыла «взвести ловушку снова»).</summary>
    public Rect2? Столбец_посередине => Visible && !_низ_слой.Visible ? _столбец.GetGlobalRect() : null;

    /// <summary>Закрыли — корневому узлу надо вернуть мышь и ходьбу.</summary>
    public System.Action Закрыт { get; set; } = () => { };

    public override void _Ready()
    {
        Visible = false;
        SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _фон = new StyleBoxFlat { BgColor = ТЕМНО };
        AddThemeStyleboxOverride("panel", _фон);
        // не влезло в экран — листается (`Прокрутка`)
        var центр = Прокрутка.По_центру(this);
        _середина = (Control)центр.GetParent();
        _столбец = new VBoxContainer { CustomMinimumSize = new Vector2(620, 0) };
        _столбец.AddThemeConstantOverride("separation", 12);
        центр.AddChild(_столбец);

        _заголовок = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        Стиль.Заголовком(_заголовок, 26);
        _заголовок.AddThemeColorOverride("font_color", new Color("#e8e2d0"));
        _столбец.AddChild(_заголовок);

        _текст = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _текст.AddThemeColorOverride("font_color", new Color("#b8b0a0"));
        _столбец.AddChild(_текст);

        _строки = new СтолбецОтветов { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _строки.AddThemeConstantOverride("separation", 4);
        _столбец.AddChild(_строки);

        _весть = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _весть.AddThemeColorOverride("font_color", new Color("#d8b070"));
        _столбец.AddChild(_весть);

        _закрыть = new Button { Text = "Отойти  [Esc]" };
        _закрыть.Pressed += Убрать;
        _столбец.AddChild(_закрыть);

        // ---- разговор ----
        _низ_слой = new Control { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_низ_слой);
        _пузырь = new ПузырьUI();
        _низ_слой.AddChild(_пузырь);
        _низ = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _низ.AddThemeConstantOverride("separation", 6);
        _низ_слой.AddChild(_низ);
        _рядом = new Label { MouseFilter = MouseFilterEnum.Ignore };
        _низ.AddChild(_рядом);
        _низ_строки = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _низ.AddChild(_низ_строки);
        _внизу = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _низ.AddChild(_внизу);
    }

    /// <summary>Показать окно: заголовок, строки (их просят заново после
    /// каждого нажатия — склад и кошелёк меняются) и текст над ними.
    /// <paramref name="лицо"/> — с кем разговор (id жильца или «продавщица»):
    /// окно встаёт разговором поверх мира. <paramref name="без_выхода"/> —
    /// закрывает окно только ответ (сценарий пролога: отошёл — и окно встало бы снова).
    /// <paramref name="разговором"/> — разговором и без лица; <paramref name="голос"/> —
    /// запись голоса (пусто — молча; не задан — по лицу); <paramref name="знаков"/> —
    /// скорость печати, знаков в секунду (ноль — обычная); <paramref name="говорит"/> — чей тон, если лица не видно
    /// (за дверью).</summary>
    public void Показать(string заголовок, System.Func<string> текст,
                         System.Func<IReadOnlyList<СтрокаОкна>> строки, string? лицо = null,
                         bool без_выхода = false, bool разговором = false, string? голос = null,
                         float знаков = 0f, Control? лист = null, string? говорит = null)
    {
        _голос = голос ?? Голос_дай?.Invoke(лицо) ?? "";
        _тембр = РечьСоседа.Чей(говорит ?? лицо ?? заголовок, _голос);
        _знаков = знаков > 0f ? знаков : ЗНАКОВ_В_СЕКУНДУ;
        _без_выхода = без_выхода;
        _закрыть.Visible = !без_выхода;
        _заголовок.Text = заголовок;
        _текст_дай = текст;
        _строки_дай = строки;
        Весть("");
        _ключ = null;
        _лицо = лицо;
        _текст.Text = "";                      // новое окно — реплика с начала
        Разговором(лицо is not null || разговором);
        На_листе(лист);
        Visible = true;
        Разложить();
    }

    private Control? _лист;                   // итог дня рисованным листом (`ЛистДняUI`)

    /// <summary>Вместо заголовка и текста — рисованный лист; null — прежний убрать.</summary>
    private void На_листе(Control? лист)
    {
        _лист?.QueueFree();
        _лист = лист;
        _заголовок.Visible = лист is null;
        if (лист is null)
            return;
        _текст.Visible = false;
        _закрыть.Visible = false;               // лист закрывает «дальше», E и Esc
        _столбец.AddChild(лист);
        _столбец.MoveChild(лист, 0);
    }

    /// <summary>Сказать под строками, чем кончилось нажатие.</summary>
    public void Весть(string что)
    {
        _весть.Text = что;
        _весть.Visible = что.Length > 0;
        if (_разговор)
            Стиль.Над_ответами(_весть, Mathf.RoundToInt(_кегль * 0.9f), ВЕСТЬ, Слева, Ширина_ответов);
    }

    /// <summary>Переставить строки и весть: к ответам разговора или в столбец посередине.</summary>
    private void Разговором(bool да)
    {
        _разговор = да;
        if (да)
        {
            В(_строки, _низ_строки);
            В(_весть, _низ);
            _низ.MoveChild(_внизу, -1);             // «в списке: …», а под ним — «заплатить»
        }
        else
        {
            var по_порядку = new Control[] { _заголовок, _текст, _строки, _весть, _закрыть };
            for (int i = 0; i < по_порядку.Length; i++)
                В(по_порядку[i], _столбец, i);
        }
        _весть.HorizontalAlignment = да ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        _текст.Visible = !да;
        _середина.Visible = !да;
        _низ_слой.Visible = да;
        _фон.BgColor = да ? МИР_ВИДНО : ТЕМНО;
    }

    private static void В(Control что, Control куда, int место = -1)
    {
        if (что.GetParent() != куда)
        {
            что.GetParent()?.RemoveChild(что);
            куда.AddChild(что);
        }
        if (место >= 0)
            куда.MoveChild(что, место);
    }

    private static readonly Color ВЕСТЬ = new("#d8b070");
    private int _кегль = 20;

    private void Разложить()
    {
        _строки.Сначала();
        foreach (var узел in _строки.GetChildren())
        {
            _строки.RemoveChild(узел);
            узел.QueueFree();
        }
        string было = Visible && _разговор ? _текст.Text : "";
        _текст.Text = _текст_дай();
        // в разговоре новое печатается по буквам; в прочих окнах — сразу
        if (_разговор && _текст.Text != было)
        {
            _видно = Новое_с(было, _текст.Text);
            _слоги?.Сначала((int)_видно);
            _куски = Пузырь.Разобрать(_текст.Text);
            _пузырь.Сказать(Пузырь.Вслух(_куски), _заголовок.Text);
        }
        // ответы — когда реплика допечатана: сперва слушают, потом отвечают
        _низ_строки.Visible = !_разговор || _видно < 0;
        _ответы.Clear();
        // чего сделать нельзя, того и не предлагают (№ 26 27.12): остаётся сказанное (без дела) и то, что можно
        IReadOnlyList<СтрокаОкна> все = _строки_дай().Where(с => с.можно || с.сделать is null).ToArray();
        // «Отойти [Esc]» под списком уже есть — той же строкой в списке не повторять
        if (!_разговор && _закрыть.Visible)
            все = все.Where(с => с.текст != "отойти").ToArray();
        // нет среди ответов своего «отойти» — вот оно
        if (_разговор && !_без_выхода && !все.Any(с => с.уйти || Пузырь.Уйти(с.текст)))
            все = все.Append(new СтрокаОкна("отойти", true, Убрать, уйти: true)).ToArray();
        int кегль = _кегль = Стиль.Кегль_разговора(Size.Y, все.Count);
        все = все.OrderBy(с => с.внизу).ToArray();           // стрелкой до неё — последней
        foreach (var узел in _внизу.GetChildren())
        {
            _внизу.RemoveChild(узел);
            узел.QueueFree();
        }
        if (_разговор)
        {
            string вид = _лицо is not null ? Вид_дай?.Invoke(_лицо) ?? "" : "";
            string рядом = Пузырь.Рядом(_куски);
            _рядом.Text = рядом.Length > 0 && вид.Length > 0 ? рядом + "\n" + вид : рядом + вид;
            Стиль.Над_ответами(_рядом, Mathf.RoundToInt(кегль * 0.9f), Стиль.СВЕТЛО, Слева, Ширина_ответов);
            Весть(_весть.Text);
            Напечатать();
        }
        else
        {
            _весть.RemoveThemeFontSizeOverride("font_size");
            _весть.RemoveThemeStyleboxOverride("normal");
            _весть.GetNodeOrNull("тушь")?.Free();
        }
        _строки.AddThemeConstantOverride("separation", _разговор ? 3 : 4);
        int номер = 0, стать = -1, первая = -1, снизу = 0;
        foreach (var с in все)
        {
            if (с.сделать is null)
            {
                var надпись = new Label { Text = с.текст };
                if (с.внизу && с.текст.Length == 0)         // платить не за что: место под строку
                {
                    _внизу.AddChild(new Control { CustomMinimumSize = new Vector2(0, кегль * 2.1f), MouseFilter = MouseFilterEnum.Ignore });
                    надпись.Free();
                    continue;
                }
                if (_разговор)
                    Стиль.Над_ответами(надпись, Mathf.RoundToInt(кегль * 0.9f), new Color("#a89e88"), Слева, Ширина_ответов);
                else
                    надпись.AddThemeColorOverride("font_color", new Color("#8a8474"));
                (с.внизу && _разговор ? _внизу : _строки).AddChild(надпись);
                continue;
            }
            var к = new Button
            {
                Text = с.текст,
                Alignment = HorizontalAlignment.Left,
                Disabled = !с.можно,
            };
            // в разговоре ответы — с цифрой, которой их выбирают, и под стрелкой
            if (_разговор)
                _строки.Ответ(к, с.внизу ? "" : Пузырь.Цифра_ответа(_ответы.Count), с.внизу ? Mathf.RoundToInt(кегль * 1.2f) : кегль, Слева, Ширина_ответов,
                              с.уйти || Пузырь.Уйти(с.текст), с.внизу ? _внизу : null);
            else
            {
                // под листом ответ один — «дальше»; закрывает его и клавиша действия
                if (_лист is not null)
                    Стиль.Дальше(к, Управление.Имя(Клавиши.ДЕЙСТВИЕ));
                _строки.AddChild(к);
            }
            _ответы.Add(к);
            if (с.внизу)
                снизу++;
            else if (первая < 0 && с.можно)
                первая = номер;
            if (с.ключ is not null && с.ключ == _ключ && с.можно)
                стать = номер;
            номер++;
            var дело = с.сделать;
            string? ключ = с.ключ;
            к.Pressed += () =>
            {
                _ключ = ключ;
                дело();
                if (Visible)
                    Разложить();
            };
        }
        _с_цифрой = _ответы.Count - снизу;
        if (стать >= 0 || снизу > 0)
            _строки.Встать(стать >= 0 ? стать : первая);
    }

    private float Ширина_ответов => Mathf.Max(360, Size.X * 0.34f);
    private float Слева => Стиль.Слева(Size.X);

    /// <summary>Шире слов: справа ещё рваный конец туши и место, куда вытягивается выбранный.</summary>
    private float Ширина_туши => Слева + Ширина_ответов + _кегль * 1.6f + 60;

    /// <summary>Показать столько слов, сколько уже сказано: в пузыре и над ответами.</summary>
    private void Напечатать()
    {
        int видно = _видно < 0 ? int.MaxValue : (int)_видно;
        _пузырь.Печать(_видно < 0 ? -1 : Пузырь.Вслух(_куски, видно).Length);
        _рядом.VisibleCharacters = _видно < 0 ? -1 : Пузырь.Рядом(_куски, видно).Length;
        _рядом.Visible = _рядом.Text.Length > 0;
        // реплика ещё печатается, а до скобок не дошла — туши нет, только место под неё:
        // у левого края стоял пустой чёрный обрывок (проход 27.12.2026)
        _рядом.SelfModulate = _рядом.VisibleCharacters == 0 ? Colors.Transparent : Colors.White;
    }

    /// <summary>Ответы — слева внизу; строк много — листаются, а блок не выше
    /// половины экрана с небольшим.</summary>
    public override void _Process(double delta)
    {
        if (_видно >= 0)
        {
            _видно += (float)delta * _знаков;
            if (!Visible || _видно >= _текст.Text.Length)
            {
                _видно = -1;
                _низ_строки.Visible = true;
            }
            if (_разговор)
                Напечатать();
        }
        Голос_кадр(delta);
        if (!Visible || !_разговор)
            return;
        var экран = Size;
        _низ_строки.CustomMinimumSize = new Vector2(Ширина_туши, Mathf.Min(экран.Y * 0.52f, _строки.GetCombinedMinimumSize().Y));
        float высота = _низ.GetCombinedMinimumSize().Y;
        _низ.Size = new Vector2(Ширина_туши, высота);
        _низ.Position = new Vector2(0, экран.Y * 0.93f - высота);
        _пузырь.Низ = _низ.Position.Y;
    }

    /// <summary>Голос собеседника: слог на каждой напечатанной гласной его строки (`РечьСоседа`); ремарка и слова героя —
    /// молча.</summary>
    private void Голос_кадр(double delta)
    {
        bool говорит = Visible && _видно >= 0 && _голос.Length > 0
                       && Голоса.Говорит(Голоса.Строка_у(_текст.Text, (int)_видно));
        Говорит_собеседник = говорит;
        Сказано = говорит ? ЖестСлов.Сказано(_текст.Text, (int)_видно) : "";
        if (!Visible || _видно < 0 || _тембр is not { } тембр)
            return;
        if (_слоги is null)
            AddChild(_слоги = new Слоги(ГРОМКОСТЬ_ГОЛОСА) { Name = "голос" });
        _слоги.Кадр(_текст.Text, (int)_видно, тембр, delta, знак => Голоса.Говорит(Голоса.Строка_у(_текст.Text, знак)));
    }

    /// <summary>Сколько слогов прозвучало (проба).</summary>
    public int Слогов => _слоги?.Прозвучало ?? 0;

    /// <summary>Сколько знаков реплики напечатано; допечатана — все.</summary>
    public int Напечатано => _видно < 0 ? int.MaxValue : (int)_видно;

    /// <summary>Печатается ли ещё реплика.</summary>
    public bool Печатает => Visible && _видно >= 0;

    /// <summary>Звучит ли сейчас голос собеседника — печатается его реплика,
    /// а не ремарка и не слова героя: тогда его фигура кивает (`Сосед3D.Слушает_героя`).</summary>
    public bool Говорит_собеседник { get; private set; }

    /// <summary>Сколько строки собеседник уже сказал — по этим словам его тело
    /// делает жест (`Сосед3D.Жест_слов`).</summary>
    public string Сказано { get; private set; } = "";

    /// <summary>Допечатать сразу: клавиша действия, пока строка идёт.</summary>
    public void Допечатать()
    {
        if (_видно >= 0)
            _видно = _текст.Text.Length;
    }

    public void Убрать()
    {
        if (!Visible)
            return;
        Visible = false;
        _видно = -1;
        _слоги?.Стоп();
        Закрыт();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!Visible)
            return;
        // строка ещё печатается — клавиша действия или пробел допечатывает, а не закрывает
        if (_видно >= 0 && (Управление.Нажато(e, Клавиши.ДЕЙСТВИЕ) || ЗалUI.Торопят(e)))
        {
            Допечатать();
            AcceptEvent();
            return;
        }
        // стрелка по ответам и клавиша действия — взять тот, что под ней
        if (_разговор && _строки.Ввод(e))
        {
            AcceptEvent();
            return;
        }
        if (!_без_выхода && (Управление.Нажато(e, Клавиши.ДЕЙСТВИЕ)
            || e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }))
        {
            Убрать();
            AcceptEvent();
            return;
        }
        // в разговоре — цифра: ответ с этим номером; повтор клавиши отбрасывается
        if (_разговор && e is InputEventKey { Pressed: true, Echo: false } к)
        {
            int номер = к.Keycode switch
            {
                >= Key.Key0 and <= Key.Key9 => (int)(к.Keycode - Key.Key0),
                >= Key.Kp0 and <= Key.Kp9 => (int)(к.Keycode - Key.Kp0),
                _ => -1,
            };
            номер = номер < 0 ? -1 : Пузырь.Ответ_цифры(номер);
            if (номер >= 0 && номер < _с_цифрой && !_ответы[номер].Disabled && _видно < 0)
            {
                _ответы[номер].EmitSignal(BaseButton.SignalName.Pressed);
                AcceptEvent();
            }
        }
    }

    /// <summary>Проба: что в пузыре, где он и видна ли голова.</summary>
    public string Проба_пузырь() => _пузырь.Проба();

    /// <summary>Проба (только песочница): виден ли ответ <paramref name="i"/>
    /// (реплика допечатана, не серый) — и нажать его, если <paramref name="нажать"/>.</summary>
    public string Проба_ответ(int i, bool нажать)
    {
        if (!Пути.Песочница)
            return "не песочница";
        if (!Visible || i < 0 || i >= _ответы.Count)
            return $"нет ответа {i}: ответов {_ответы.Count}, окно {(Visible ? "открыто" : "закрыто")}";
        if (_видно >= 0 || _ответы[i].Disabled)
            return $"ответ {i} не виден: {(_видно >= 0 ? "печатается" : "серый")}";
        if (нажать)
            _ответы[i].EmitSignal(BaseButton.SignalName.Pressed);
        return $"{(нажать ? "ответил" : "видно")} {i}: {_ответы[i].Text}";
    }
}
