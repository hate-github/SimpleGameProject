// Соседи — какими их рассказал автор (истории 26–28.12.2026).
//
// `npcs.json` сверен с прототипом: правка имени, жадности или стартового
// доверия там увела бы эталон. Поэтому поправки лежат в `data/соседи_игры.json`
// и накладываются, когда дом собирает игра, — в `Банда.Заселить`, одним местом:
// и новая жизнь, и поднятая из сохранения, и прогоны игры в консоли идут через
// него. Прогон без игрока этого файла не читает.
//
// Наложение по полям: объект («черты», «доверие_старт») — внутрь, null убирает
// поле (доверия нет — значит не знакомы), прочее — целиком. Id прежние: «валя» —
// Зоя, «тамара» — Галина; имя для глаз — поле «коротко» и его падежи.
//
// Кто читает `npcs.json` мимо дома (подстановки сценария `{имя:id}`), берёт
// жильцов тоже отсюда — `Поправить`, иначе в сценах звали бы старым именем.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Дом.Ядро;

public static class СоседиИгры
{
    public const string ФАЙЛ = "соседи_игры.json";

    /// <summary>Наложить поправки на разобранный `npcs.json` — на месте. Нет файла
    /// (папка с одной только бандой в проверках) — дом как есть; незнакомый id — ошибка.</summary>
    public static void Поправить(JsonObject дом, string каталог)
    {
        string путь = Path.Combine(каталог, ФАЙЛ);
        if (!File.Exists(путь))
            return;
        var жильцы = дом["жильцы"]!.AsArray();
        foreach (var (id, что) in JsonNode.Parse(File.ReadAllText(путь))!["жильцы"]!.AsObject())
        {
            var ж = жильцы.FirstOrDefault(ж => string.Equals(ж!["id"]!.GetValue<string>(), id, StringComparison.Ordinal))
                    ?? throw new InvalidDataException($"{ФАЙЛ}: «{id}» — такого жильца нет");
            Наложить(ж.AsObject(), что!.AsObject(), id);
        }
    }

    /// <summary>Поднять снимок дома, но звать соседей по нынешним данным: имя, его падежи и
    /// занятие лежат и в снимке, и жизнь, начатая до переименования, вернула бы «Тамару».
    /// Доверие и нрав — из снимка: их человек нажил.</summary>
    public static void Поднять(House h, JsonObject снимок)
    {
        var зовут = h.people.Значения
            .Select(p => (p.id, p.name, p.@short, p.role, p.gen, p.dat, p.acc, p.ins)).ToList();
        Сохранение.загрузить(снимок, h);
        foreach (var и in зовут)
            if (h.get(и.id) is NPC p)
                (p.name, p.@short, p.role, p.gen, p.dat, p.acc, p.ins)
                    = (и.name, и.@short, и.role, и.gen, и.dat, и.acc, и.ins);
    }

    private static void Наложить(JsonObject на, JsonObject что, string где)
    {
        foreach (var (поле, значение) in что)
        {
            if (значение is null)
            {
                if (!на.Remove(поле))
                    throw new InvalidDataException($"{ФАЙЛ}: {где}: «{поле}» убирать нечего");
            }
            else if (значение is JsonObject внутрь && на[поле] is JsonObject было)
                Наложить(было, внутрь, $"{где}.{поле}");
            else
                на[поле] = значение.DeepClone();
        }
    }
}
