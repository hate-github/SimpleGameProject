// Надписи баллончиком (26.12.2026, F2 № 51: «как будто из баллончика с краской должно быть»). Текст
// и картинка — `data/граффити.json`, рисует `конвейер/граффити_кодом.py`; здесь — сколько краски на метр.

using System.Text.Json.Nodes;

namespace Дом.Экран;

public static class Граффити
{
    /// <summary>Клеток в прописной букве и точек картинки на клетку — как в `граффити_кодом.py`.</summary>
    public const float КЛЕТОК = 8f, ТОЧЕК = 22f;

    public sealed record Надпись(string файл, string текст, string ниже);

    public static IReadOnlyList<Надпись> Прочитать(string папка_данных)
        => ((JsonArray)JsonNode.Parse(File.ReadAllText(Path.Combine(папка_данных, "граффити.json")))!["надписи"]!)
            .Select(н => new Надпись(н!["файл"]!.GetValue<string>(), н["текст"]!.GetValue<string>(),
                                     н["ниже"]?["текст"]?.GetValue<string>() ?? "")).ToList();

    /// <summary>Сколько метров в точке картинки, если прописная буква — <paramref name="буква"/> м.</summary>
    public static float Метров_в_точке(float буква) => буква / (КЛЕТОК * ТОЧЕК);
}
