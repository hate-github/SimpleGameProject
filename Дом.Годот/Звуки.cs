// Записанные звуки: где лежат, по чему идёт человек, как звучит шаг
// и на какой шине громкости звучит что (`Шины`, канал настроек).
//
// Записи автора лежат в `звуки/` (что откуда — `звуки/ЧИТАЙ.md`, какие
// есть — закрытый список `Дом.Экран.Слух.ЗАПИСИ`). Они нарочно понижены
// до 8–16 кГц: ретро здесь не в одной картинке.
//
// Шаг — это **один** шаг: у каждой записи удар в середине, до него
// тишина. Поэтому ходьба не крутит запись по кругу, а бьёт по шагу
// на каждые полметра с лишним пути, с места удара и с чуть другой
// высотой — так два одинаковых шага подряд не звучат одинаково.
//
// По чему идёт человек, говорит тело под ногами: мир помечает его
// (`Поверхность.Пометить`), а без пометки поверхность читается по имени
// коробки сцены. Снег — двор и сугробы; бетон — подъезд, подвал,
// пол гаража; дерево — пол своей квартиры и настил в гараже.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public static class Звуки
{
    private static readonly Dictionary<string, AudioStream?> _кэш = new(StringComparer.Ordinal);

    /// <summary>Запись по имени файла без расширения. Нет файла — null и строка
    /// в лог: без звука игра идёт дальше.</summary>
    public static AudioStream? Взять(string имя, bool петля = false)
    {
        // звуки кодом — WAV в своей папке (`Слух.КОДОМ`)
        string путь = Дом.Экран.Слух.КОДОМ.Contains(имя) ? $"res://звуки/код/{имя}.wav" : $"res://звуки/{имя}.mp3";
        if (!_кэш.TryGetValue(путь, out var поток))
        {
            long т = Куски.Начать();
            поток = ResourceLoader.Exists(путь) ? GD.Load<AudioStream>(путь) : null;
            Куски.Отметить(т, "звук с диска");
            if (поток is null)
                GD.PrintErr($"нет звука {путь}");
            _кэш[путь] = поток;
        }
        // Петлёй записи ставятся здесь, а не в настройках импорта: файлы
        // импорта в репозиторий не входят. Одна и та же запись петлёй
        // и не петлёй не бывает — вьюга, лампа и кипение только петлёй.
        if (петля && поток is AudioStreamMP3 mp3)
            mp3.Loop = true;
        // WAV петлёй — от начала до конца: файл и сделан петлёй
        if (петля && поток is AudioStreamWav wav && wav.LoopMode == AudioStreamWav.LoopModeEnum.Disabled)
        {
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wav.LoopBegin = 0;
            wav.LoopEnd = (int)(wav.GetLength() * wav.MixRate);
        }
        return поток;
    }

    /// <summary>Прочесть с диска заранее: первое чтение записи — рывок кадра.</summary>
    public static void Впрок(IEnumerable<string> имена)
    {
        foreach (string имя in имена)
            Взять(имя);
    }

    /// <summary>
    /// Разовый звук без места — то, что делает сам герой (перезарядка,
    /// топор, жарка на его печке, нож по овощу): слышно ровно так же,
    /// где бы ни стоял слушающий. Шина — «шаги и вещи». Длинную запись
    /// (<paramref name="секунд"/> больше нуля) играет куском со случайного
    /// места и гасит к концу куска. <paramref name="разброс"/> больше нуля —
    /// высота наугад в его пределах (звуки сценок, `Сок.РАЗБРОС`).
    /// </summary>
    public static AudioStreamPlayer? Сыграть(Node куда, string имя, float громкость = 0f, float секунд = 0f, float разброс = 0f)
    {
        if (Взять(имя) is not { } поток)
            return null;
        var п = new AudioStreamPlayer { Stream = поток, VolumeDb = громкость, Bus = Шины.ШАГИ, Name = "звук_" + имя };
        // разброс высоты (звуки сценок, `Сок.РАЗБРОС`): повтор не одинаковый
        if (разброс > 0f)
            п.PitchScale = 1f + (float)GD.RandRange(-разброс, разброс);
        куда.AddChild(п);
        Пустить(п, поток, громкость, секунд);
        return п;
    }

    /// <summary>Звук, что играет сценка сейчас, — один на все её события.</summary>
    private static AudioStreamPlayer? _сценка;
    private static int _сценка_n;

    /// <summary>
    /// Событие сценки — одним звуком (24.12, автор: «удары накладываются друг на
    /// друга»): новый обрывает хвост прежнего, а запись-серия играет не целиком,
    /// а одним ударом (`Дом.Экран.Удары`).
    /// </summary>
    public static void Сценкой(Node куда, (string запись, float дб, float секунд) з)
    {
        if (GodotObject.IsInstanceValid(_сценка) && _сценка!.IsInsideTree())
        {
            var прежний = _сценка;
            var тише = прежний.CreateTween();
            тише.TweenProperty(прежний, "volume_db", -60f, 0.03);
            тише.TweenCallback(Callable.From(прежний.QueueFree));
        }
        _сценка = null;
        if (Удары.Один(з.запись, _сценка_n++, з.секунд) is not { } удар)
        {
            _сценка = Сыграть(куда, з.запись, з.дб, з.секунд, Сок.РАЗБРОС);
            return;
        }
        if (Взять(з.запись) is not { } поток)
            return;
        var п = new AudioStreamPlayer
        {
            Stream = поток, VolumeDb = з.дб, Bus = Шины.ШАГИ, Name = "звук_" + з.запись,
            PitchScale = 1f + (float)GD.RandRange(-Сок.РАЗБРОС, Сок.РАЗБРОС),
        };
        куда.AddChild(п);
        п.Play((float)удар.с);
        var гаснет = п.CreateTween();
        гаснет.TweenInterval(System.Math.Max(0.05, удар.длина - 0.06));
        гаснет.TweenProperty(п, "volume_db", з.дб - 50f, 0.06);
        гаснет.TweenCallback(Callable.From(п.QueueFree));
        _сценка = п;
    }

    /// <summary>Пустить звук: целиком — и убрать, когда кончится; куском —
    /// со случайного места, погасить за полсекунды до конца куска.</summary>
    public static void Пустить(Node п, AudioStream поток, float громкость, float секунд)
    {
        double длина = поток.GetLength();
        if (секунд <= 0f || длина <= секунд + 0.5)
        {
            п.Connect("finished", Callable.From(п.QueueFree));
            п.Call("play", 0.0f);
            return;
        }
        float откуда = (float)GD.RandRange(0.0, длина - секунд - 0.2);
        п.Call("play", откуда);
        var гаснет = п.CreateTween();
        гаснет.TweenInterval(System.Math.Max(0.1, секунд - 0.5));
        гаснет.TweenProperty(п, "volume_db", громкость - 40f, 0.5);
        гаснет.TweenCallback(Callable.From(п.QueueFree));
    }

    /// <summary>Свои отзвуки (`Дом.Экран.Слух`: съел, попил) — без места,
    /// каждый через свою задержку.</summary>
    public static void Своё(Node куда, IReadOnlyList<Отзвук> отзвуки)
    {
        foreach (var о in отзвуки)
        {
            var это = о;
            if (это.через <= 0)
                Сыграть(куда, это.запись, это.дб, это.секунд);
            else
                куда.GetTree().CreateTimer(это.через).Timeout += () =>
                {
                    if (GodotObject.IsInstanceValid(куда))
                        Сыграть(куда, это.запись, это.дб, это.секунд);
                };
        }
    }

    /// <summary>
    /// Источник звука в точке мира. Затухание — движка: это вещь рядом
    /// с героем, а не звук, громкость которого считает дом.
    ///
    /// Петля — это фон (лампа, кипение, огонь), разовый звук — шаги и вещи;
    /// так звук и попадает на шину своего канала громкости. Фон не замирает,
    /// пока открыты настройки: там его и крутят, и крутить надо на слух.
    /// </summary>
    public static AudioStreamPlayer3D Точка(Node куда, string имя, Vector3 где,
                                            float громкость = 0f, float размер = 2f,
                                            float дальше_не = 25f, bool петля = false)
    {
        var п = new AudioStreamPlayer3D
        {
            Stream = Взять(имя, петля),
            Position = где,
            VolumeDb = громкость,
            UnitSize = размер,
            MaxDistance = дальше_не,
            Name = "звук_" + имя,
            Bus = петля ? Шины.ФОН : Шины.ШАГИ,
            AreaMask = 1u | Шины.СЛОЙ_ЭХА,          // на лестнице — с эхом
        };
        if (петля)
            п.ProcessMode = Node.ProcessModeEnum.Always;
        куда.AddChild(п);
        if (!петля)
        {
            СловоЗвука.Показать(п, имя, громкость);          // рисованный вид: слово у звука
            За_стену(п, громкость);
        }
        return п;
    }

    /// <summary>Разовый звук за стеной или на другом этаже — на глухую шину
    /// (`Дом.Экран.Воздух.Глухо`). Стена — твердь мира на прямой от глаз; у самого
    /// источника — не в счёт: стук звучит у полотна двери. Двери своим слоем
    /// лучу не видны — сквозь свою дверь слышно ясно.</summary>
    private static void За_стену(AudioStreamPlayer3D п, float громкость)
    {
        if (!п.IsInsideTree() || п.GetViewport()?.GetCamera3D() is not { } глаза)
            return;
        Vector3 от = глаза.GlobalPosition, до = п.GlobalPosition, путь = до - от;
        float д = путь.Length();
        bool стена = false;
        if (д is > 1f and < 45f)
            стена = п.GetWorld3D().DirectSpaceState.IntersectRay(
                PhysicsRayQueryParameters3D.Create(от, до - путь / д * 0.45f, 1u)).Count > 0;
        if (Воздух.Глухо(стена, путь.Y, громкость))
            п.Bus = Шины.ЗА_СТЕНОЙ;
    }
}

/// <summary>
/// Шины громкости. Источник выбирает шину по тому, что он такое: метель,
/// шаги и вещи, фон, музыка. Ползунков в настройках меньше (25.12): «звуки»
/// двигают три шины разом и поровну — соотношение внутри то же. Что у каждого
/// канала есть шины, сверяет консоль (раздел «настройки») — по строкам ниже.
/// </summary>
public static class Шины
{
    public const string ОБЩАЯ = "Master";
    // имя старое: шину завёл ещё ЗвукUI, и на ней стоят «стены» —
    // фильтр низких частот, которым дома глушится метель
    public const string МЕТЕЛЬ = "Ветер";
    public const string ШАГИ = "Шаги";
    public const string ФОН = "Фон";
    public const string МУЗЫКА = "Музыка";      // `Музыкант`: своя громкость в настройках

    /// <summary>Эхо подъезда (ночь 02.12, блок 31): реверберация бетонной клетки.
    /// Не канал громкости, а «хвост», под тем же ползунком «звуки»: в него звук отдаёт часть себя, пока
    /// звучит на лестнице (`Мир.Эхо_подъезда`).</summary>
    public const string ЭХО = "Эхо";

    /// <summary>Глухая шина (22.12): звук за стеной и на другом этаже — низ без
    /// верха и тише. Отдаёт в «шаги и вещи», поэтому громкость у неё та же.</summary>
    public const string ЗА_СТЕНОЙ = "За стеной";

    /// <summary>Динамик приёмника (26.12): всё, что он говорит и поёт, — без низа и верха; за стеной верх ниже (`Динамик`).
    /// Отдаёт в «фон», громкость у неё та же.</summary>
    public const string ПРИЁМНИК = "Приёмник";

    /// <summary>Слой области эха: свой, чтобы прицел героя (луч видит области
    /// на первом слое) её не задевал. Источники слушают его маской.</summary>
    public const uint СЛОЙ_ЭХА = 1u << 19;

    /// <summary>Шины канала из настроек.</summary>
    public static string[] Канала(string канал) => канал switch
    {
        Громкость.ОБЩАЯ => new[] { ОБЩАЯ },
        Громкость.МУЗЫКА => new[] { МУЗЫКА },
        Громкость.ЗВУКИ => new[] { МЕТЕЛЬ, ШАГИ, ФОН },
        _ => throw new ArgumentException($"у канала «{канал}» нет шины"),
    };

    /// <summary>Завести шины, которых ещё нет. Зовётся до первого звука:
    /// источник, чья шина не заведена, играет в общую — мимо своей громкости.</summary>
    public static void Завести()
    {
        foreach (var имя in new[] { МЕТЕЛЬ, ШАГИ, ФОН, МУЗЫКА })
        {
            if (AudioServer.GetBusIndex(имя) >= 0)
                continue;
            AudioServer.AddBus();
            int шина = AudioServer.BusCount - 1;
            AudioServer.SetBusName(шина, имя);
            AudioServer.SetBusSend(шина, ОБЩАЯ);
            if (имя == МЕТЕЛЬ)
                AudioServer.AddBusEffect(шина, new AudioEffectLowPassFilter
                {
                    CutoffHz = ЗвукUI.ЧАСТОТА_ДОМА,
                });
            // и на музыке: на улице в метель она глуше (`Музыка.Срез`); открыта — фильтр выключен
            if (имя == МУЗЫКА)
            {
                AudioServer.AddBusEffect(шина, new AudioEffectLowPassFilter { CutoffHz = Музыка.СРЕЗ_ОТКРЫТ });
                AudioServer.SetBusEffectEnabled(шина, 0, false);
            }
        }
        if (AudioServer.GetBusIndex(ЭХО) < 0)
        {
            AudioServer.AddBus();
            int эхо = AudioServer.BusCount - 1;
            AudioServer.SetBusName(эхо, ЭХО);
            // в «шаги и вещи», а не сразу в общую: иначе ползунок «звуки» хвоста не трогает — звонок в тихом подъезде гремел
            // одним эхом (F2 01.01, № 26)
            AudioServer.SetBusSend(эхо, ШАГИ);
            AudioServer.AddBusEffect(эхо, new AudioEffectReverb
            {
                RoomSize = 0.62f, Damping = 0.45f, Spread = 0.8f, Hipass = 0.15f, Dry = 0f, Wet = 0.9f,
            });
        }
        Завести_глухую();
        if (AudioServer.GetBusIndex(ПРИЁМНИК) < 0)
        {
            AudioServer.AddBus();
            int динамик = AudioServer.BusCount - 1;
            AudioServer.SetBusName(динамик, ПРИЁМНИК);
            AudioServer.SetBusSend(динамик, ФОН);
            AudioServer.AddBusEffect(динамик, new AudioEffectHighPassFilter { CutoffHz = 330f });
            AudioServer.AddBusEffect(динамик, new AudioEffectLowPassFilter { CutoffHz = Радио.СРЕЗ });
        }
    }

    /// <summary>Глухая шина и ограничитель на общей: выстрел поверх вьюги и музыки
    /// не должен хрипеть.</summary>
    private static void Завести_глухую()
    {
        if (AudioServer.GetBusIndex(ЗА_СТЕНОЙ) >= 0)
            return;
        AudioServer.AddBus();
        int ш = AudioServer.BusCount - 1;
        AudioServer.SetBusName(ш, ЗА_СТЕНОЙ);
        AudioServer.SetBusSend(ш, ШАГИ);
        AudioServer.SetBusVolumeDb(ш, -4f);
        AudioServer.AddBusEffect(ш, new AudioEffectLowPassFilter { CutoffHz = 850f });
        AudioServer.AddBusEffect(AudioServer.GetBusIndex(ОБЩАЯ), new AudioEffectHardLimiter { CeilingDb = -0.5f });
    }

    /// <summary>Верх голоса приёмника (`Радио.Срез`): за стеной он глухой.</summary>
    public static AudioEffectLowPassFilter Динамик()
    {
        Завести();
        return (AudioEffectLowPassFilter)AudioServer.GetBusEffect(AudioServer.GetBusIndex(ПРИЁМНИК), 1);
    }

    /// <summary>Стены: фильтр низких частот на шине метели.</summary>
    public static AudioEffectLowPassFilter Стены()
    {
        Завести();
        return (AudioEffectLowPassFilter)AudioServer.GetBusEffect(
            AudioServer.GetBusIndex(МЕТЕЛЬ), 0);
    }

    /// <summary>Громкость каналов из настроек. Ноль — не «очень тихо»,
    /// а выключенная шина.</summary>
    public static void Применить(Настройки н)
    {
        Завести();
        foreach (var (к, имя) in Громкость.ВСЕ.SelectMany(к => Канала(к.ключ).Select(ш => (к, ш))))
        {
            int шина = AudioServer.GetBusIndex(имя);
            double доля = н.Уровень(к.ключ);
            AudioServer.SetBusVolumeDb(шина, (float)Громкость.Децибелы(доля));
            AudioServer.SetBusMute(шина, доля <= Громкость.ТИШЕ_НЕКУДА);
        }
    }
}

/// <summary>По чему идёт человек.</summary>
public static class Поверхность
{
    public const string СНЕГ = "снег";
    public const string БЕТОН = "бетон";
    public const string ДЕРЕВО = "дерево";

    // Ключ метаданных — латиницей: другие Godot не принимает
    // («Invalid metadata identifier»), и пометка молча не ставится.
    private const string КЛЮЧ = "surface";
    // тот же ключ движку — один на всю игру: строка приводится к `StringName`
    // молча, новым объектом с финализатором на каждый вызов, а `Чья` зовут
    // каждый тик физики героя (ночь 09.12, Б10: 480 Б на вопрос)
    private static readonly StringName КЛЮЧ_ИМЯ = КЛЮЧ;

    /// <summary>Поверхность коробки сцены — по началу её имени.</summary>
    public static string ПоИмени(string имя)
    {
        if (имя.StartsWith("снег", StringComparison.Ordinal)
            || имя.StartsWith("пол_крыльцо", StringComparison.Ordinal)   // утоптанный пятачок
            || имя.StartsWith("сугроб", StringComparison.Ordinal))
            return СНЕГ;
        if (имя.StartsWith("доска", StringComparison.Ordinal))
            return ДЕРЕВО;
        return БЕТОН;
    }

    public static void Пометить(Node тело, string что) => тело.SetMeta(КЛЮЧ_ИМЯ, что);

    /// <summary>По чему стоит тот, кто стоит на этом теле.</summary>
    public static string Чья(GodotObject? тело)
    {
        if (тело is not Node узел)
            return БЕТОН;
        return узел.HasMeta(КЛЮЧ_ИМЯ) ? узел.GetMeta(КЛЮЧ_ИМЯ).AsString()
                                  : ПоИмени(узел.Name.ToString());
    }
}
