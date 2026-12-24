// Школа и больница (заметки автора 03.12: «заброшенную школу — там можно
// будет разбирать кабинеты на доски — и больницу тоже»; план ночи 03.12,
// блок 6). Здание с коридором: кабинеты по одну его сторону, вход посередине
// фасада, двор за забором из плит, калитка — дорога домой. Какие кабинеты —
// из данных (`мир.json`, «здания»): мир строит столько комнат, сколько их
// там, и обставляет по «обстановке»; подсказки и дела у дверей — узел
// (`ДомУзел.Строения.cs`), счёт — `Дом.Ядро.Строение`.
//
// Света в здании нет: только из окон кабинетов и коридора — днём сумрак,
// разглядеть можно. Внутри метели нет (`ВСтроении` вычитается из двора),
// во дворе — та же, что дома. Этажи выше первого — только фасад: внутрь
// не ходят, лестницы нет.
//
// Разобранное убывает в мире: у каждого кабинета список частей обстановки
// (парта со стульями, шкаф, стеллаж), и `Обставить` прячет их долю по тому,
// сколько раз кабинет уже разбирали; сложенное у стены — штабель досок.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    // где стоят здания: далеко от двора и от прочих мест походов; здание,
    // которого здесь нет, встаёт в ряд за ними
    private static readonly IReadOnlyDictionary<string, Vector3> СТРОЕНИЯ_ГДЕ =
        new Dictionary<string, Vector3>(StringComparer.Ordinal)
        {
            ["школа"] = new(-300, 0, 300),
            ["больница"] = new(300, 0, -300),
            [Дом.Экран.СкладЖД.ID] = new(600, 0, 0),
        };

    private const float СТР_КОМНАТА = 6.0f;      // кабинет вдоль коридора
    private const float СТР_ГЛУБИНА = 6.0f;      // кабинет от коридора к окнам
    private const float СТР_КОРИДОР = 2.6f;
    private const float СТР_ЭТАЖ = 3.2f;
    private const int СТР_ЭТАЖЕЙ = 3;            // снаружи; внутри — только первый
    private const float СТР_ПАНЕЛЬ = 1.4f;       // крашеный низ стен
    private const float СТР_ДВОР = 7.0f;         // от фасада до забора
    private const float СТР_ПРОЁМ = 1.0f;        // дверной проём кабинета
    private const float СТР_ВХОД = 1.6f;         // вход с улицы

    /// <summary>Двери и обстановка кабинетов — по зданию и номеру: у каждого
    /// кабинета два предмета, проём из коридора и сама обстановка внутри.</summary>
    public IReadOnlyDictionary<(string здание, int номер), List<Предмет>> Комнаты_строений => _комнаты_строений;
    private readonly Dictionary<(string, int), List<Предмет>> _комнаты_строений = new();

    /// <summary>Калитки дворов зданий — дорога домой.</summary>
    public IReadOnlyDictionary<string, Предмет> Калитки_строений => _калитки_строений;
    private readonly Dictionary<string, Предмет> _калитки_строений = new(StringComparer.Ordinal);

    // габариты первого этажа (метели нет), точки прихода, части обстановки
    private readonly Dictionary<string, Aabb> _внутри_строений = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Vector3> _вход_строений = new(StringComparer.Ordinal);
    private readonly Dictionary<(string, int), List<Node3D>> _обстановка = new();
    private readonly Dictionary<(string, int), Node3D> _штабеля = new();

    /// <summary>Где встаёт пришедший к зданию: у калитки, лицом к фасаду.</summary>
    public Vector3 Вход_строения(string здание)
        => _вход_строений.TryGetValue(здание, out var где) ? где : У_ворот;

    /// <summary>Он ли внутри здания похода — под крышей первого этажа.</summary>
    public bool ВСтроении(Vector3 где) => _внутри_строений.Values.Any(г => г.HasPoint(где));


    /// <summary>
    /// Поставить здания походов по данным (`Летопись.здания`). Зовёт
    /// `Построить` после прочих мест; данных нет — нет и зданий.
    /// </summary>
    private void Строения_построить()
    {
        _комнаты_строений.Clear();
        _калитки_строений.Clear();
        _внутри_строений.Clear();
        Город_убрать();                     // чужой дом — из прежней жизни (`Мир.Город.cs`)
        _вход_строений.Clear();
        _обстановка.Clear();
        _штабеля.Clear();
        int запасных = 0;
        foreach (var д in Строения_данные.OrderBy(д => д.id, StringComparer.Ordinal))
        {
            var где = СТРОЕНИЯ_ГДЕ.TryGetValue(д.id, out var г) ? г : new Vector3(-600 + 120 * запасных++, 0, -600);
            if (д.id == Дом.Экран.СкладЖД.ID)      // не коридор с кабинетами: своя постройка (`Мир.СкладЖД.cs`)
                СкладЖД_построить(д, где);
            else
                Строение_построить(д, где);
        }
    }

    /// <summary>Данные зданий — узел кладёт их до `Построить`.</summary>
    public IReadOnlyList<Дом.Ядро.ДанныеСтроения> Строения_данные { get; set; } = System.Array.Empty<Дом.Ядро.ДанныеСтроения>();

    private void Строение_построить(Дом.Ядро.ДанныеСтроения д, Vector3 Б)
    {
        string здание = д.id;
        bool больница = здание == "больница";
        bool пепелище = д.пепелище;          // соседний подъезд — дом как наш, только выгорел
        int n = д.комнаты.Count;
        float L = n * СТР_КОМНАТА;
        float ш = L / 2;
        float зад = -СТР_ГЛУБИНА, перёд = СТР_КОРИДОР;
        float высота = СТР_ЭТАЖ * СТР_ЭТАЖЕЙ;
        Vector3 О(float x, float y, float z) => Б + new Vector3(x, y, z);

        var снег = Триплан("res://модели/двор/car_snow_snow.jpg", 1.5f, 1.0f);
        var бетон = Триплан("res://модели/двор/lamp_post_concrete.jpg", 1.5f);
        var фасад = больница || пепелище ? Триплан("res://модели/дом/дом_facade.jpg", 3.0f)
                             : Триплан("res://модели/дом/отделка/brick.jpg", 0.65f);
        var побелка = Триплан("res://модели/дом/дом_ceiling.jpg", 1.5f);
        var низ = больница ? Триплан("res://модели/дом/дом_tile.jpg", 0.6f, 0.6f)
                           : Материал(new Color("#3d6656"), 0.85f);
        var черта = Материал(new Color("#22302a"), 0.9f);
        var пол = больница ? Триплан("res://модели/дом/дом_tile.jpg", 0.6f, 0.6f)
                           : Триплан("res://модели/дом/отделка/floor_wood.jpg", 1.2f);
        var тьма = Материал(new Color("#141414"), 1.0f);
        var рама = Материал(new Color("#8a8a84"), 0.8f);
        var светлое = new StandardMaterial3D
        {
            AlbedoColor = new Color("#c4d0da"),
            Roughness = 0.4f,
            EmissionEnabled = true,
            Emission = new Color("#8c9cac"),
            EmissionEnergyMultiplier = 0.55f,
        };
        var косяк = Материал(new Color("#4a3a2c"), 0.85f);
        if (пепелище)                       // выгорело: стены, пол и окна в саже
            foreach (var м in new[] { побелка, низ, пол, косяк, светлое })
                Закоптить(м);
        if (пепелище)                       // снаружи серее, чем внутри: чёрное — языки над окнами
            Закоптить(фасад, 0.4f);

        // ---- двор: снег, забор из плит, калитка ----
        float дз = зад - 3.0f, дп = перёд + СТР_ДВОР, дш = ш + 4.0f;
        var земля = Коробка(снег, new Vector3(2 * дш + 2, 0.4f, дп - дз + 2), О(0, -0.2f, (дз + дп) / 2));
        Поверхность.Пометить(земля, Поверхность.СНЕГ);
        Коробка(бетон, new Vector3(2 * дш, 2.2f, 0.2f), О(0, 1.1f, дз));
        Коробка(бетон, new Vector3(0.2f, 2.2f, дп - дз), О(-дш, 1.1f, (дз + дп) / 2));
        Коробка(бетон, new Vector3(0.2f, 2.2f, дп - дз), О(дш, 1.1f, (дз + дп) / 2));
        Коробка(бетон, new Vector3(дш - 1.0f, 2.2f, 0.2f), О(-(дш + 1.0f) / 2, 1.1f, дп));
        Коробка(бетон, new Vector3(дш - 1.0f, 2.2f, 0.2f), О((дш + 1.0f) / 2, 1.1f, дп));
        Ограда_построить(здание, О, дш, дз, дп, снег);   // плиты с ромбами, створки, улица (`Мир.Ограда.cs`)
        var калитка = Предмет.Вокруг(this, new Aabb(О(-1.0f, 0, дп - Дом.Экран.Ограда.ОБЛАСТЬ), new Vector3(2.0f, 2.2f, 0.8f)),
                                     0.05f, $"калитка_{здание}");
        _калитки_строений[здание] = калитка;
        _вход_строений[здание] = О(0, 0.1f, дп - 1.6f);
        for (int i = 0; i < 6; i++)          // сугробы вдоль забора
        {
            var куча = Меш(снег, Vector3.One, О(-дш + 2.5f + i * (2 * дш - 5) / 5, 0.2f, дп - 0.7f + (i % 2) * 0.2f));
            куча.Mesh = Сугроб_сетка(new Vector3(3.6f, 0.6f + 0.12f * (i % 3), 1.7f), false, куча.Position);
        }

        // ---- пол, потолок первого этажа, крыша ----
        Коробка(пол, new Vector3(L + 0.4f, 0.2f, перёд - зад + 0.4f), О(0, -0.09f, (зад + перёд) / 2));
        Коробка(побелка, new Vector3(L + 0.4f, 0.2f, перёд - зад + 0.4f), О(0, СТР_ЭТАЖ + 0.1f, (зад + перёд) / 2));
        Коробка(бетон, new Vector3(L + 0.8f, 0.3f, перёд - зад + 0.8f), О(0, высота + 0.15f, (зад + перёд) / 2));

        // ---- наружные стены: фасад с входом, торцы, задняя ----
        Коробка(фасад, new Vector3(ш - СТР_ВХОД / 2 + 0.2f, высота, 0.2f), О(-(ш + 0.2f + СТР_ВХОД / 2) / 2, высота / 2, перёд + 0.1f));
        Коробка(фасад, new Vector3(ш - СТР_ВХОД / 2 + 0.2f, высота, 0.2f), О((ш + 0.2f + СТР_ВХОД / 2) / 2, высота / 2, перёд + 0.1f));
        Коробка(фасад, new Vector3(СТР_ВХОД, высота - 2.3f, 0.2f), О(0, (высота + 2.3f) / 2, перёд + 0.1f));
        Коробка(фасад, new Vector3(L + 0.4f, высота, 0.2f), О(0, высота / 2, зад - 0.1f));
        Коробка(фасад, new Vector3(0.2f, высота, перёд - зад), О(-ш - 0.1f, высота / 2, (зад + перёд) / 2));
        Коробка(фасад, new Vector3(0.2f, высота, перёд - зад), О(ш + 0.1f, высота / 2, (зад + перёд) / 2));
        Меш(побелка, new Vector3(СТР_ВХОД, СТР_ЭТАЖ - 2.3f, 0.02f), О(0, (СТР_ЭТАЖ + 2.3f) / 2, перёд - 0.01f));
        // створка, висящая на одной петле
        var створка = Меш(косяк, new Vector3(0.75f, 2.2f, 0.05f), О(-СТР_ВХОД / 2 - 0.05f, 1.1f, перёд + 0.6f));
        створка.Rotation = new Vector3(0, Mathf.DegToRad(-70), 0.06f);

        // облицовка изнутри: крашеный низ, побелка выше, черта между ними
        void Полоса_x(float x0, float x1, float z, float к)
        {
            float дл = x1 - x0, x = (x0 + x1) / 2;
            Меш(низ, new Vector3(дл, СТР_ПАНЕЛЬ, 0.02f), О(x, СТР_ПАНЕЛЬ / 2, z + к * 0.01f));
            Меш(побелка, new Vector3(дл, СТР_ЭТАЖ - СТР_ПАНЕЛЬ, 0.02f), О(x, (СТР_ЭТАЖ + СТР_ПАНЕЛЬ) / 2, z + к * 0.01f));
            Меш(черта, new Vector3(дл, 0.04f, 0.03f), О(x, СТР_ПАНЕЛЬ, z + к * 0.015f));
        }
        void Полоса_z(float z0, float z1, float x, float к)
        {
            float дл = z1 - z0, z = (z0 + z1) / 2;
            Меш(низ, new Vector3(0.02f, СТР_ПАНЕЛЬ, дл), О(x + к * 0.01f, СТР_ПАНЕЛЬ / 2, z));
            Меш(побелка, new Vector3(0.02f, СТР_ЭТАЖ - СТР_ПАНЕЛЬ, дл), О(x + к * 0.01f, (СТР_ЭТАЖ + СТР_ПАНЕЛЬ) / 2, z));
            Меш(черта, new Vector3(0.03f, 0.04f, дл), О(x + к * 0.015f, СТР_ПАНЕЛЬ, z));
        }
        Полоса_x(-ш, -СТР_ВХОД / 2, перёд, -1);
        Полоса_x(СТР_ВХОД / 2, ш, перёд, -1);
        Полоса_x(-ш, ш, зад, 1);
        Полоса_z(зад, перёд, -ш, 1);
        Полоса_z(зад, перёд, ш, -1);

        // внутренние стены — двухцветные целиком: коридорная с проёмами, перегородки
        void Стена(Vector3 размер, Vector3 где)
        {
            Коробка(низ, размер with { Y = СТР_ПАНЕЛЬ }, где with { Y = СТР_ПАНЕЛЬ / 2 });
            Коробка(побелка, размер with { Y = СТР_ЭТАЖ - СТР_ПАНЕЛЬ }, где with { Y = (СТР_ЭТАЖ + СТР_ПАНЕЛЬ) / 2 });
            Меш(черта, размер with { Y = 0.04f, X = размер.X + 0.03f, Z = размер.Z + 0.03f }, где with { Y = СТР_ПАНЕЛЬ });
        }
        float x_от = -ш;
        for (int i = 0; i < n; i++)
        {
            float xi = -ш + СТР_КОМНАТА * (i + 0.5f);
            Стена(new Vector3(xi - СТР_ПРОЁМ / 2 - x_от, 0, 0.2f), О((x_от + xi - СТР_ПРОЁМ / 2) / 2, 0, 0));
            x_от = xi + СТР_ПРОЁМ / 2;
            Коробка(побелка, new Vector3(СТР_ПРОЁМ, СТР_ЭТАЖ - 2.1f, 0.2f), О(xi, (СТР_ЭТАЖ + 2.1f) / 2, 0));
            // косяки проёма
            Меш(косяк, new Vector3(0.08f, 2.1f, 0.24f), О(xi - СТР_ПРОЁМ / 2 - 0.04f, 1.05f, 0));
            Меш(косяк, new Vector3(0.08f, 2.1f, 0.24f), О(xi + СТР_ПРОЁМ / 2 + 0.04f, 1.05f, 0));
            Меш(косяк, new Vector3(СТР_ПРОЁМ + 0.16f, 0.08f, 0.24f), О(xi, 2.14f, 0));
            if (i > 0)
                Стена(new Vector3(0.2f, 0, СТР_ГЛУБИНА), О(-ш + СТР_КОМНАТА * i, 0, зад / 2));
        }
        Стена(new Vector3(ш - x_от, 0, 0.2f), О((x_от + ш) / 2, 0, 0));

        // ---- окна: снаружи тёмные, изнутри — светлые от снега ----
        void Окно(float x, float y, float z, float наружу, bool внутри)
        {
            Меш(рама, new Vector3(1.4f, 1.6f, 0.03f), О(x, y, z + наружу * 0.12f));
            Меш(тьма, new Vector3(1.2f, 1.4f, 0.03f), О(x, y, z + наружу * 0.135f));
            if (внутри)
            {
                Меш(рама, new Vector3(1.4f, 1.6f, 0.02f), О(x, y, z - наружу * 0.125f));
                Меш(светлое, new Vector3(1.2f, 1.4f, 0.02f), О(x, y, z - наружу * 0.135f));
            }
        }
        // фасад — своим файлом (`Мир.Фасады.cs`); здесь его окна изнутри, первый этаж
        Фасад_построить(д, (x, y, z) => О(x, y, перёд + 0.2f + z), ш, бетон, рама, тьма);
        foreach (var о in Дом.Экран.Фасады.Окна(здание, ш, 1, пепелище))
        {
            Меш(рама, new Vector3(1.4f, 1.6f, 0.02f), О(о.x, Дом.Экран.Фасады.ОКНО_Y, перёд - 0.025f));
            Меш(светлое, new Vector3(1.2f, 1.4f, 0.02f), О(о.x, Дом.Экран.Фасады.ОКНО_Y, перёд - 0.035f));
        }
        for (int i = 0; i < n; i++)
        {
            float xi = -ш + СТР_КОМНАТА * (i + 0.5f);
            for (int э = 0; э < СТР_ЭТАЖЕЙ; э++)
            {
                Окно(xi - 1.4f, 1.65f + э * СТР_ЭТАЖ, зад - 0.1f, -1, э == 0);
                Окно(xi + 1.4f, 1.65f + э * СТР_ЭТАЖ, зад - 0.1f, -1, э == 0);
            }
        }

        if (больница)          // красный крест между окнами над козырьком
        {
            var красный = Материал(new Color("#a02424"), 0.7f);
            Меш(красный, new Vector3(0.7f, 0.2f, 0.04f), О(0.5f, 4.85f, перёд + 0.22f));
            Меш(красный, new Vector3(0.2f, 0.7f, 0.04f), О(0.5f, 4.85f, перёд + 0.22f));
        }

        // ---- кабинеты: таблички, предметы, обстановка, свет ----
        for (int i = 0; i < n; i++)
        {
            var к = д.комнаты[i];
            float xi = -ш + СТР_КОМНАТА * (i + 0.5f);
            Меш(Материал(new Color("#e4e0d4"), 0.9f), new Vector3(0.62f, 0.22f, 0.02f), О(xi + СТР_ПРОЁМ / 2 + 0.5f, 1.75f, 0.115f));
            // кегль — по ширине самого длинного слова, мерянной тем же шрифтом,
            // каким рисует Label3D (темы у проекта нет — запасной): «ИНФЕКЦИОННОЕ»
            // рвалось посреди слова и в 36, и в 25 по счёту букв (пробы 04.12)
            // и по высоте: строк не больше, чем влезает в табличку (0.22 м — 73 точки
            // при 0.003) — «квартира, где начался пожар» вылезала за неё (проба 04.12)
            string надпись = (к.табличка ?? к.имя).ToUpperInvariant();
            string длинное = надпись.Split(' ').OrderByDescending(x => x.Length).First();
            int кегль = 36;
            while (кегль > 12 && (ThemeDB.FallbackFont.GetStringSize(длинное, HorizontalAlignment.Left, -1, кегль).X > 176
                   || ThemeDB.FallbackFont.GetMultilineStringSize(надпись, HorizontalAlignment.Left, 176, кегль).Y > 70))
                кегль--;
            AddChild(new Label3D
            {
                Text = надпись,
                FontSize = кегль,
                OutlineSize = 0,
                PixelSize = 0.003f,
                Modulate = new Color("#2a2622"),
                Position = О(xi + СТР_ПРОЁМ / 2 + 0.5f, 1.75f, 0.13f),
                Width = 190,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Shaded = true,
            });
            int номер = к.номер;
            var проём = Предмет.Вокруг(this, new Aabb(О(xi - 0.6f, 0, -0.35f), new Vector3(1.2f, 2.1f, 0.7f)),
                                      0.02f, $"кабинет_{здание}_{номер}");
            var части = new List<Node3D>();
            var центр = О(xi, 0, зад / 2);
            Обставить(к.обстановка, центр, части);
            var внутри = Предмет.Вокруг(this, new Aabb(центр + new Vector3(-2.7f, 0, -2.7f), new Vector3(5.4f, 2.2f, 4.4f)),
                                       0.02f, $"обстановка_{здание}_{номер}");
            _комнаты_строений[(здание, номер)] = new List<Предмет> { проём, внутри };
            _обстановка[(здание, номер)] = части;
            _штабеля[(здание, номер)] = Штабель(центр + new Vector3(1.9f, 0, 2.35f));
            AddChild(new OmniLight3D
            {
                Position = центр + new Vector3(0, пепелище ? 2.0f : 2.3f, пепелище ? -0.6f : -2.3f),
                LightColor = больница ? new Color("#bccac4") : new Color("#b4c2d2"),
                LightEnergy = пепелище ? 1.7f : 0.75f,     // стёкол нет — снег светит прямо в комнату
                OmniRange = пепелище ? 8.0f : 6.5f,
            });
            if (к.обстановка == "пепел")    // огонь выбил стёкла, и под окна намело: снег с гарью
                foreach (float сторона in new[] { -1.4f, 1.4f })
                {
                    var намело = Меш(Материал(new Color("#6f757b"), 1.0f), Vector3.One, центр + new Vector3(сторона, -0.02f, -2.75f));
                    намело.Mesh = new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 12, Rings = 6 };
                    намело.Scale = new Vector3(1.7f, 0.55f + 0.14f * ((i + (сторона > 0 ? 1 : 0)) % 3), 1.2f);
                }
        }
        for (int i = -1; i <= 1; i++)        // коридор: свет из кабинетов и окон
            AddChild(new OmniLight3D
            {
                Position = О(i * ш / 2, 2.6f, перёд / 2),
                LightColor = new Color("#9aa6b2"),
                LightEnergy = пепелище ? 0.8f : 0.35f,
                OmniRange = 7.0f,
            });
        _внутри_строений[здание] = new Aabb(О(-ш - 0.2f, -1.0f, зад - 0.2f),
                                            new Vector3(L + 0.4f, СТР_ЭТАЖ + 1.5f, перёд - зад + 0.4f));
    }

    /// <summary>Штабель досок у стены кабинета: сложенное, что не влезло в тару.</summary>
    private Node3D Штабель(Vector3 где)
    {
        var г = new Node3D { Position = где, Visible = false };
        AddChild(г);
        var доска = Материал(new Color("#8a6f50"), 0.85f);
        for (int i = 0; i < 6; i++)
            г.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(1.6f, 0.04f, 0.14f) },
                MaterialOverride = доска,
                Position = new Vector3(0, 0.02f + (i / 2) * 0.045f, (i % 2) * 0.16f - 0.08f),
                Rotation = new Vector3(0, (i % 3) * 0.05f, 0),
            });
        return г;
    }

    /// <summary>
    /// Показать кабинет, каков он теперь: из <paramref name="раз"/> разборов
    /// сделано <paramref name="разобрано"/> — та же доля частей обстановки
    /// убрана (невидима и без твёрдости); <paramref name="сложено"/> — штабель
    /// у стены. Узел зовёт, когда герой пришёл и после каждого разбора.
    /// </summary>
    public void Обставить(string здание, int номер, int разобрано, int раз, bool сложено)
    {
        if (_обстановка.TryGetValue((здание, номер), out var части) && раз > 0)
        {
            int убрать = (int)Math.Ceiling(части.Count * Math.Clamp((double)разобрано / раз, 0.0, 1.0));
            for (int i = 0; i < части.Count; i++)
            {
                bool есть = i >= убрать;
                части[i].Visible = есть;
                части[i].ProcessMode = есть ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
            }
        }
        if (_штабеля.TryGetValue((здание, номер), out var штабель))
            штабель.Visible = сложено;
    }

    /// <summary>Сколько частей обстановки у кабинета видно (для проб).</summary>
    public int Видно_обстановки(string здание, int номер)
        => _обстановка.TryGetValue((здание, номер), out var ч) ? ч.Count(x => x.Visible) : -1;

    // ------------------------------------------------------------ обстановка

    /// <summary>
    /// Обставить кабинет по <paramref name="вид"/> (`мир.json`, «обстановка»).
    /// Кабинет — 6 × 6 м, <paramref name="центр"/> — его середина на полу;
    /// окна — к −Z, коридор — к +Z, проём посередине коридорной стены.
    /// Части, которые разбирают (парта со стульями, шкаф, стеллаж), — каждая
    /// своим узлом в <paramref name="части"/>: `Обставить` прячет их по одной.
    /// Неизвестный вид — пустой кабинет (раздел сверяет данные со списком).
    /// </summary>
    private void Обставить(string вид, Vector3 центр, List<Node3D> части)
    {
        var дерево = Триплан("res://модели/мебель/table_veneer.jpg", 0.8f, 0.7f);
        var тёмное = Материал(new Color("#4e3d2c"), 0.85f);
        var металл = new StandardMaterial3D { AlbedoColor = new Color("#8f969b"), Metallic = 0.55f, Roughness = 0.45f };
        var бельё = Материал(new Color("#d6d6cc"), 0.95f);
        Color[] пёстрое = { new("#7a2e24"), new("#2e4a6e"), new("#6e6230"), new("#2f5e3c"), new("#5a3a6a"), new("#8a6a3a") };

        // часть обстановки: свой узел, в нём твёрдое и видимое
        Node3D Часть(float x, float z, float поворот = 0)
        {
            var г = new Node3D { Position = центр + new Vector3(x, 0, z), Rotation = new Vector3(0, поворот, 0) };
            AddChild(г);
            части.Add(г);
            return г;
        }
        static void Т(Node3D г, StandardMaterial3D м, Vector3 размер, Vector3 где)
        {
            var тело = new StaticBody3D { Position = где };
            тело.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, MaterialOverride = м });
            тело.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = размер } });
            г.AddChild(тело);
        }
        static void В(Node3D г, StandardMaterial3D м, Vector3 размер, Vector3 где, float наклон = 0)
            => г.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = размер },
                MaterialOverride = м,
                Position = где,
                Rotation = new Vector3(наклон, 0, 0),
            });
        // постоянное (доска на стене, раздача) — прямо в мир, не разбирается
        void Стоит(StandardMaterial3D м, Vector3 размер, Vector3 где) => Меш(м, размер, центр + где);

        switch (вид)
        {
            case "парты":
            {
                // доска на левой перегородке, учительский стол, парты в три ряда
                Стоит(Материал(new Color("#24382c"), 0.9f), new Vector3(0.04f, 1.1f, 2.4f), new Vector3(-2.88f, 1.55f, -0.5f));
                Стоит(тёмное, new Vector3(0.08f, 0.05f, 2.4f), new Vector3(-2.84f, 0.98f, -0.5f));
                var стол = Часть(-2.0f, -0.5f);
                Т(стол, дерево, new Vector3(0.7f, 0.76f, 1.3f), new Vector3(0, 0.38f, 0));
                foreach (float x in new[] { -0.9f, 0.5f, 1.9f })
                    foreach (float z in new[] { -1.7f, 0.3f })
                    {
                        var п = Часть(x, z);
                        Т(п, дерево, new Vector3(0.55f, 0.05f, 1.2f), new Vector3(0, 0.74f, 0));
                        В(п, тёмное, new Vector3(0.03f, 0.42f, 1.2f), new Vector3(-0.26f, 0.5f, 0));
                        В(п, металл, new Vector3(0.5f, 0.7f, 0.04f), new Vector3(0, 0.36f, -0.58f));
                        В(п, металл, new Vector3(0.5f, 0.7f, 0.04f), new Vector3(0, 0.36f, 0.58f));
                        foreach (float с in new[] { -0.3f, 0.3f })
                        {
                            В(п, дерево, new Vector3(0.38f, 0.04f, 0.38f), new Vector3(0.55f, 0.44f, с));
                            В(п, дерево, new Vector3(0.03f, 0.36f, 0.38f), new Vector3(0.74f, 0.64f, с));
                            В(п, металл, new Vector3(0.34f, 0.42f, 0.03f), new Vector3(0.55f, 0.21f, с));
                        }
                    }
                var шкаф = Часть(1.7f, 2.6f);
                Т(шкаф, дерево, new Vector3(2.2f, 1.9f, 0.42f), new Vector3(0, 0.95f, 0));
                for (int i = 0; i < 8; i++)
                    В(шкаф, Материал(пёстрое[i % пёстрое.Length].Lightened(0.3f), 0.3f), new Vector3(0.11f, 0.2f, 0.11f),
                      new Vector3(-0.9f + i * 0.25f, 2.0f, 0));
                break;
            }
            case "верстаки":
            {
                Стоит(тёмное, new Vector3(0.03f, 1.0f, 2.0f), new Vector3(-2.88f, 1.5f, -0.6f));     // щит под инструмент
                for (int i = 0; i < 5; i++)
                    Стоит(металл, new Vector3(0.04f, 0.4f, 0.06f), new Vector3(-2.85f, 1.55f, -1.4f + i * 0.4f));
                foreach (float z in new[] { -1.9f, -0.2f, 1.5f })
                {
                    var в = Часть(0.2f, z);
                    Т(в, дерево, new Vector3(2.2f, 0.85f, 0.8f), new Vector3(0, 0.425f, 0));
                    В(в, металл, new Vector3(0.18f, 0.14f, 0.22f), new Vector3(0.8f, 0.92f, 0.25f));
                    В(в, металл, new Vector3(0.18f, 0.14f, 0.22f), new Vector3(-0.8f, 0.92f, 0.25f));
                }
                var станок = Часть(2.3f, -1.2f);
                Т(станок, металл, new Vector3(0.7f, 1.1f, 1.5f), new Vector3(0, 0.55f, 0));
                break;
            }
            case "спортзал":
            {
                // шведская стенка у окон, скамейки, маты, щит с кольцом
                for (int с = 0; с < 4; с++)
                {
                    var ст = Часть(-2.0f + с * 1.0f, -2.82f);
                    В(ст, дерево, new Vector3(0.06f, 2.6f, 0.06f), new Vector3(-0.42f, 1.3f, 0));
                    В(ст, дерево, new Vector3(0.06f, 2.6f, 0.06f), new Vector3(0.42f, 1.3f, 0));
                    for (int р = 0; р < 10; р++)
                        В(ст, дерево, new Vector3(0.84f, 0.035f, 0.035f), new Vector3(0, 0.2f + р * 0.25f, 0));
                }
                foreach (float x in new[] { -2.6f, 2.6f })
                {
                    var л = Часть(x, 0.2f);
                    Т(л, дерево, new Vector3(0.3f, 0.32f, 3.0f), new Vector3(0, 0.16f, 0));
                }
                var маты = Часть(0.2f, 1.2f);
                Т(маты, Материал(new Color("#34506e"), 0.9f), new Vector3(1.0f, 0.24f, 2.0f), new Vector3(0, 0.12f, 0));
                Стоит(бельё, new Vector3(0.03f, 0.9f, 1.2f), new Vector3(2.86f, 2.6f, 0.2f));
                Стоит(Материал(new Color("#b04a2a"), 0.6f), new Vector3(0.4f, 0.02f, 0.4f), new Vector3(2.6f, 2.3f, 0.2f));
                break;
            }
            case "столы":
            {
                Стоит(металл, new Vector3(0.6f, 0.9f, 4.0f), new Vector3(2.6f, 0.45f, -0.6f));        // раздача
                for (int i = 0; i < 3; i++)
                    Стоит(металл, new Vector3(0.36f, 0.3f, 0.36f), new Vector3(2.6f, 1.05f, -2.0f + i * 1.0f));
                foreach (float z in new[] { -1.6f, 0.6f })
                {
                    var с = Часть(-0.5f, z);
                    Т(с, дерево, new Vector3(3.6f, 0.06f, 0.8f), new Vector3(0, 0.75f, 0));
                    В(с, металл, new Vector3(0.05f, 0.72f, 0.6f), new Vector3(-1.6f, 0.36f, 0));
                    В(с, металл, new Vector3(0.05f, 0.72f, 0.6f), new Vector3(1.6f, 0.36f, 0));
                    var л1 = Часть(-0.5f, z - 0.6f);
                    Т(л1, дерево, new Vector3(3.6f, 0.05f, 0.3f), new Vector3(0, 0.45f, 0));
                    var л2 = Часть(-0.5f, z + 0.6f, 0.05f);
                    В(л2, дерево, new Vector3(3.6f, 0.05f, 0.3f), new Vector3(0, 0.15f, 0), 1.2f);   // опрокинута
                }
                break;
            }
            case "стеллажи":
            {
                int ряд = 0;
                foreach (float x in new[] { -1.6f, 0.0f, 1.6f })
                {
                    var ст = Часть(x, -0.8f);
                    ряд++;
                    Т(ст, тёмное, new Vector3(0.42f, 2.2f, 3.0f), new Vector3(0, 1.1f, 0));
                    for (int п = 0; п < 4; п++)
                        for (int с = 0; с < 2; с++)
                            В(ст, Материал(пёстрое[(п * 2 + с + ряд) % пёстрое.Length], 0.9f),
                              new Vector3(0.46f, 0.24f, 1.4f), new Vector3(0, 0.35f + п * 0.5f, -0.72f + с * 1.44f));
                }
                for (int i = 0; i < 7; i++)          // книги на полу
                    Стоит(Материал(пёстрое[i % пёстрое.Length], 0.9f), new Vector3(0.2f, 0.04f, 0.28f),
                          new Vector3(-2.0f + i * 0.6f, 0.02f, 1.4f + (i % 2) * 0.3f));
                var кафедра = Часть(-2.2f, 2.2f);
                Т(кафедра, дерево, new Vector3(1.2f, 0.95f, 0.6f), new Vector3(0, 0.475f, 0));
                break;
            }
            case "каталки":
            {
                var стойка = Часть(-1.5f, 1.6f);
                Т(стойка, дерево, new Vector3(2.4f, 1.1f, 0.55f), new Vector3(0, 0.55f, 0));
                В(стойка, бельё, new Vector3(0.45f, 0.03f, 0.32f), new Vector3(0.4f, 1.12f, 0));      // журнал
                foreach (float x in new[] { 0.9f, 2.2f })
                {
                    var кт = Часть(x, -0.8f);
                    В(кт, металл, new Vector3(0.7f, 0.05f, 1.9f), new Vector3(0, 0.8f, 0));
                    В(кт, бельё, new Vector3(0.64f, 0.08f, 1.84f), new Vector3(0, 0.86f, 0));
                    В(кт, металл, new Vector3(0.6f, 0.78f, 0.04f), new Vector3(0, 0.4f, -0.85f));
                    В(кт, металл, new Vector3(0.6f, 0.78f, 0.04f), new Vector3(0, 0.4f, 0.85f));
                }
                for (int i = 0; i < 4; i++)          // стулья вдоль окон
                {
                    var с = Часть(-2.4f + i * 0.6f, -2.6f);
                    В(с, Материал(new Color("#4a5a6a"), 0.8f), new Vector3(0.45f, 0.05f, 0.42f), new Vector3(0, 0.45f, 0));
                    В(с, Материал(new Color("#4a5a6a"), 0.8f), new Vector3(0.45f, 0.45f, 0.04f), new Vector3(0, 0.7f, -0.2f));
                }
                break;
            }
            case "аптека":
            {
                foreach (var (x, z, д_x, д_z) in new[] { (-1.0f, -2.75f, 3.6f, 0.4f), (-2.75f, 0.0f, 0.4f, 3.2f) })
                {
                    var ш = Часть(x, z);
                    Т(ш, бельё, new Vector3(д_x, 2.0f, д_z), new Vector3(0, 1.0f, 0));
                    for (int i = 0; i < 6; i++)
                        В(ш, Материал(пёстрое[i % пёстрое.Length].Lightened(0.45f), 0.8f),
                          new Vector3(Math.Min(д_x, 0.5f) - 0.06f, 0.18f, Math.Min(д_z, 0.5f) - 0.06f),
                          new Vector3(д_x > д_z ? -1.5f + i * 0.6f : 0, 2.1f, д_z > д_x ? -1.3f + i * 0.5f : 0));
                }
                var прилавок = Часть(0.8f, 1.2f);
                Т(прилавок, бельё, new Vector3(3.0f, 1.0f, 0.5f), new Vector3(0, 0.5f, 0));
                for (int i = 0; i < 7; i++)          // погнутая решётка окошка
                    В(прилавок, металл, new Vector3(0.025f, 0.9f, 0.025f), new Vector3(-0.6f + i * 0.2f, 1.45f, 0), i == 3 ? 0.4f : 0);
                break;
            }
            case "койки":
            {
                var плёнка = new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.75f, 0.82f, 0.86f, 0.35f),
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                };
                foreach (float x in new[] { -2.1f, -0.7f, 0.7f, 2.1f })
                {
                    var к = Часть(x, -1.6f);
                    В(к, металл, new Vector3(0.8f, 0.05f, 2.0f), new Vector3(0, 0.55f, 0));
                    В(к, бельё, new Vector3(0.76f, 0.12f, 1.9f), new Vector3(0, 0.63f, 0));
                    В(к, металл, new Vector3(0.8f, 0.9f, 0.04f), new Vector3(0, 0.45f, -1.0f));
                    В(к, металл, new Vector3(0.8f, 0.6f, 0.04f), new Vector3(0, 0.3f, 1.0f));
                    var т = Часть(x + 0.45f, -2.4f);
                    Т(т, бельё, new Vector3(0.35f, 0.55f, 0.35f), new Vector3(0, 0.275f, 0));
                }
                foreach (float x in new[] { -1.4f, 0.0f, 1.4f })   // плёнка между койками, сорванная — косо
                    Стоит(плёнка, new Vector3(0.02f, 1.8f, 1.9f), new Vector3(x, 1.2f, -1.4f));
                break;
            }
            case "операционная":
            {
                var стол = Часть(0.0f, -0.8f);
                Т(стол, металл, new Vector3(0.5f, 0.8f, 0.5f), new Vector3(0, 0.4f, 0));
                В(стол, металл, new Vector3(0.7f, 0.08f, 2.0f), new Vector3(0, 0.84f, 0));
                Стоит(металл, new Vector3(0.05f, 0.6f, 0.05f), new Vector3(0, 2.9f, -0.8f));
                AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.3f, BottomRadius = 0.45f, Height = 0.18f, RadialSegments = 16 },
                    MaterialOverride = бельё,
                    Position = центр + new Vector3(0, 2.55f, -0.8f),
                });
                var тележка = Часть(1.4f, -0.4f);
                Т(тележка, металл, new Vector3(0.6f, 0.85f, 0.4f), new Vector3(0, 0.425f, 0));
                var шкаф = Часть(-2.6f, -1.0f);
                Т(шкаф, бельё, new Vector3(0.45f, 1.9f, 1.4f), new Vector3(0, 0.95f, 0));
                for (int i = 0; i < 6; i++)          // бинты и осколки на полу
                    Стоит(бельё, new Vector3(0.12f, 0.03f, 0.08f), new Vector3(-1.2f + i * 0.45f, 0.015f, 1.2f + (i % 3) * 0.2f));
                break;
            }
            case "морг":
            {
                // стена холодильных камер у окон, два стола, один под простынёй
                for (int р = 0; р < 3; р++)
                    for (int с = 0; с < 4; с++)
                    {
                        Стоит(металл, new Vector3(0.6f, 0.6f, 0.04f), new Vector3(-1.95f + с * 0.68f, 0.5f + р * 0.68f, -2.86f));
                        Стоит(тёмное, new Vector3(0.12f, 0.04f, 0.05f), new Vector3(-1.75f + с * 0.68f, 0.5f + р * 0.68f, -2.83f));
                    }
                foreach (float x in new[] { -1.0f, 1.2f })
                {
                    var с = Часть(x, 0.4f);
                    Т(с, металл, new Vector3(0.8f, 0.85f, 2.0f), new Vector3(0, 0.425f, 0));
                }
                Стоит(бельё, new Vector3(0.55f, 0.22f, 1.75f), new Vector3(-1.0f, 0.96f, 0.4f));
                break;
            }
            case "пепел":
            {
                // выгорело: железная кровать без матраса, чёрный холодильник у окна,
                // балки с потолка поперёк пола и вывернутые доски — их и разбирают
                var уголь = Материал(new Color("#161514"), 1.0f);
                var зола = Материал(new Color("#55514b"), 1.0f);
                var ржавое = new StandardMaterial3D { AlbedoColor = new Color("#3b2b23"), Metallic = 0.35f, Roughness = 0.85f };
                Стоит(ржавое, new Vector3(0.9f, 0.04f, 1.9f), new Vector3(-2.1f, 0.42f, -1.7f));      // сетка кровати
                Стоит(ржавое, new Vector3(0.9f, 0.55f, 0.04f), new Vector3(-2.1f, 0.67f, -2.65f));     // спинка
                foreach (float x in new[] { -2.52f, -1.68f })
                    foreach (float z in new[] { -2.62f, -0.78f })
                        Стоит(ржавое, new Vector3(0.04f, 0.42f, 0.04f), new Vector3(x, 0.21f, z));
                Стоит(уголь, new Vector3(0.6f, 1.45f, 0.6f), new Vector3(2.35f, 0.725f, -2.5f));      // холодильник
                for (int i = 0; i < 3; i++)
                {
                    var балка = Часть(-0.8f + i * 1.0f, 0.4f - i * 0.4f, 0.35f - i * 0.5f);
                    В(балка, уголь, new Vector3(0.18f, 0.16f, 3.0f), new Vector3(0, 0.08f + i * 0.03f, 0), i == 1 ? 0.12f : 0.0f);
                }
                var доски = Часть(1.1f, 1.7f, 0.2f);
                В(доски, уголь, new Vector3(1.6f, 0.04f, 0.8f), new Vector3(0, 0.22f, 0), 0.4f);
                for (int i = 0; i < 4; i++)                                                            // зола кучками
                    Стоит(зола, new Vector3(0.7f - i * 0.1f, 0.06f, 0.45f), new Vector3(-1.5f + i * 1.0f, 0.03f, 1.1f - (i % 2) * 1.7f));
                break;
            }
            // клети склада у железной дороги: что где — `Дом.Экран.СкладЖД.Обстановка`
            case "весовая":
            case "ящики":
            case "катушки":
            case "инструменталка":
            case "груз":
                Клеть_обставить(вид, центр, части);
                break;
            case "копоть":
            {
                // огонь не дошёл, дошёл дым: всё на месте и всё серое — диван, шкаф, стол
                var серое = Материал(new Color("#3c3a37"), 0.95f);
                var ткань = Материал(new Color("#4a4440"), 1.0f);
                Стоит(ткань, new Vector3(2.0f, 0.45f, 0.85f), new Vector3(-1.4f, 0.225f, -2.4f));      // диван у окна
                Стоит(ткань, new Vector3(2.0f, 0.5f, 0.2f), new Vector3(-1.4f, 0.7f, -2.75f));
                var шкаф = Часть(2.5f, -1.2f);
                Т(шкаф, серое, new Vector3(0.6f, 2.0f, 1.2f), new Vector3(0, 1.0f, 0));
                var стол = Часть(0.4f, 0.6f);
                Т(стол, серое, new Vector3(1.2f, 0.06f, 0.8f), new Vector3(0, 0.74f, 0));
                foreach (float x in new[] { -0.55f, 0.55f })
                    foreach (float z in new[] { -0.35f, 0.35f })
                        В(стол, серое, new Vector3(0.05f, 0.72f, 0.05f), new Vector3(x, 0.36f, z));
                Стоит(Материал(new Color("#2a2826"), 1.0f), new Vector3(2.4f, 0.01f, 1.8f), new Vector3(0.2f, 0.005f, 0.4f));   // ковёр в саже
                break;
            }
        }
    }

    /// <summary>Сажа: цвет материала и свечение окна темнее (пепелище).</summary>
    private static void Закоптить(StandardMaterial3D м, float сажа = 0.55f)
    {
        м.AlbedoColor = м.AlbedoColor.Darkened(сажа);
        if (м.EmissionEnabled)
            м.Emission = м.Emission.Darkened(сажа);
    }

    /// <summary>Виды обстановки, которые мир умеет ставить (раздел сверяет
    /// данные с этим списком; новый вид — новый `case` выше).</summary>
    public static readonly IReadOnlyList<string> ОБСТАНОВКИ = new[]
    {
        "парты", "верстаки", "спортзал", "столы", "стеллажи", "каталки", "аптека", "койки", "операционная", "морг", "пепел", "копоть",
        "весовая", "ящики", "катушки", "инструменталка", "груз",
    };
}
