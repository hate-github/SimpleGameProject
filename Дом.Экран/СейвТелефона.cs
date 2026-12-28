// Что в телефоне героя нажито за эту жизнь — вместе с жизнью в файл (29.12.2026).
//
// Письма начальника, свои ответы, заметки и дневник жили только в памяти: «Продолжить» поднимало утро
// с пустым телефоном, и цель «посмотреть заметки» вела в пустую страницу. Сюда — только словами и числами:
// порядок и вид — дело телефона (`Переписка.Чаты`).

using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Дом.Экран;

public static class СейвТелефона
{
    public sealed record Телефон(List<(string когда, string текст, bool сделано)> заметки, List<Письмо> сценарий,
                                 List<Письмо> своя, List<string> дневник);

    public static JsonObject Сложить(IEnumerable<(string когда, string текст, bool сделано)> заметки, IEnumerable<Письмо> сценарий,
                                     IEnumerable<Письмо> своя, IEnumerable<string> дневник) => new()
    {
        ["заметки"] = new JsonArray(заметки.ToList().Select(з => (JsonNode)new JsonObject
            { ["когда"] = з.когда, ["текст"] = з.текст, ["сделано"] = з.сделано }).ToArray()),
        ["письма"] = Письма(сценарий),
        ["своя"] = Письма(своя),
        ["дневник"] = new JsonArray(дневник.ToList().Select(с => (JsonNode)JsonValue.Create(с)!).ToArray()),
    };

    /// <summary>Старый файл без телефона — пустой телефон, а не беда.</summary>
    public static Телефон Разложить(JsonObject? о) => new(
        Список(о, "заметки").Select(з => (Слово(з, "когда"), Слово(з, "текст"), з["сделано"]?.GetValue<bool>() ?? false)).ToList(),
        Список(о, "письма").Select(Письмо_из).ToList(),
        Список(о, "своя").Select(Письмо_из).ToList(),
        (о?["дневник"] as JsonArray)?.Select(с => с?.GetValue<string>() ?? "").Where(с => с.Length > 0).ToList() ?? new());

    private static JsonArray Письма(IEnumerable<Письмо> письма)
        => new(письма.ToList().Select(п => (JsonNode)new JsonObject
        {
            ["с"] = п.с_кем, ["моё"] = п.моё, ["день"] = п.день, ["час"] = п.час, ["текст"] = п.текст,
            ["дошло"] = п.доставлено, ["видео"] = п.видео, ["прежнее"] = п.прежнее,
        }).ToArray());

    private static Письмо Письмо_из(JsonObject п)
        => new(Слово(п, "с"), п["моё"]?.GetValue<bool>() ?? false, п["день"]?.GetValue<int>() ?? 0, п["час"]?.GetValue<double>() ?? 0,
               Слово(п, "текст"), п["дошло"]?.GetValue<bool>() ?? true, п["видео"]?.GetValue<bool>() ?? false, п["прежнее"]?.GetValue<bool>() ?? false);

    private static IEnumerable<JsonObject> Список(JsonObject? о, string имя)
        => (о?[имя] as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>();

    private static string Слово(JsonObject о, string имя) => о[имя]?.GetValue<string>() ?? "";
}
