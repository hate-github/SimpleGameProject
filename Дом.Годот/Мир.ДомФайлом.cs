// Дом одним файлом (замечание автора 29.11.2026: «мне не нравится, как ты построил дом блочной конструкцией — сделай сплошным файлом»;
// с 30.12 — дом по чертежу 1-464, пять подъездов).
//
// Сетки — `модели/дом/дом.glb`, опись к ним — `дом.json`; пишут их `конвейер/дом_по_чертежу.py` (DOM_IGRA=1) и `дом_игре.py`. Узел
// описи: группа, часть, подъезд, этаж. Группы: `шахта`, `подвал`, `фасад`, `крыша`, `стук` (кусок стены, что можно выбить), `секция0…3`
// (чужие подъезды: их красит летопись), `квартира1…20` — только стёкла и рамы: сами квартиры — заготовками (`Мир.Квартира`,
// `Мир.УСоседа.cs`). Части: `стены` и `стекло` твёрдые, `рамы`, `перила` и `вещи` — нет; твёрдое у вещей — коробками описи.
//
// Краска в файле голая: картинку даёт сама игра по пути из описи, и вторых копий текстур нет.
//
// Чужие подъезды внутри — по зонам: видно ту, где герой, и соседние этажи, а со двора — только первый этаж за открытой дверью
// (`Мир.ДомВокруг.cs`). Двор (земля, сугробы, валы, гаражи) — коробками сцены: он живой. Гнёзда (двери, лампы, марши…) — точки сцены.

using System.Text.Json;
using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string ДОМ_МОДЕЛЬ = "res://модели/дом/дом.glb", ДОМ_ОПИСЬ = "res://модели/дом/дом.json";

    /// <summary>Группы сцены, которые стоят файлом дома: их коробки в сцене — план для проверок.</summary>
    private static bool В_файле_дома(string группа)
        => группа is "шахта" or "подвал" or "крыша"
           || группа.StartsWith("секция", StringComparison.Ordinal)
           || группа.StartsWith("квартира", StringComparison.Ordinal);

    // зоны чужих подъездов и подвала: (подъезд, этаж) — что в них видно
    private readonly Dictionary<(int подъезд, int этаж), List<Node3D>> _зоны = new();
    private Дом.Экран.ЧужиеПодъезды.Где _зона_была;

    // куски, которыми ведает сосед за стеной и пролом (`Мир.ЗаСтеной.cs`)
    private readonly Dictionary<string, Node3D> _куски_дома = new(StringComparer.Ordinal);
    private JsonDocument? _опись_дома;

    /// <summary>Поставить здание: сетки, их краски и твёрдость, двери и лестницы чужих подъездов.</summary>
    private void Дом_из_файла()
    {
        _зоны.Clear();
        _куски_дома.Clear();
        _зона_была = new(99, 99, false);
        _опись_дома?.Dispose();
        if (GD.Load<PackedScene>(ДОМ_МОДЕЛЬ)?.Instantiate() is not Node3D сцена || !Godot.FileAccess.FileExists(ДОМ_ОПИСЬ))
        {
            GD.PrintErr($"нет дома {ДОМ_МОДЕЛЬ} или его описи");
            return;
        }
        _опись_дома = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(ДОМ_ОПИСЬ));
        var опись = _опись_дома.RootElement;
        var краски = опись.GetProperty("краски").EnumerateObject()
                          .ToDictionary(к => к.Name, к =>
                          {
                              Загрузка.Пульс("краска дома");          // их две сотни, и у каждой картинка с диска
                              return Краска_дома(к.Value);
                          }, StringComparer.Ordinal);
        var узлы = сцена.FindChildren("n*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()
                        .ToDictionary(м => м.Name.ToString(), StringComparer.Ordinal);
        int сеток = 0, тел = 0;
        foreach (var у in опись.GetProperty("узлы").EnumerateArray())
        {
            if (!узлы.TryGetValue(у.GetProperty("узел").GetString()!, out var м) || м.Mesh is not { } меш)
                continue;
            string группа = у.GetProperty("группа").GetString()!, часть = у.GetProperty("часть").GetString()!;
            var где = м.Position;
            м.GetParent().RemoveChild(м);
            м.Owner = null;
            м.Name = $"{группа}_{часть}";
            for (int i = 0; i < меш.GetSurfaceCount(); i++)
                if (краски.TryGetValue(меш.SurfaceGetMaterial(i)?.ResourceName ?? "", out var краска))
                    м.SetSurfaceOverrideMaterial(i, краска);
            AddChild(м, forceReadableName: true);
            м.Position = где;
            сеток++;
            Узел_дома(м, группа, часть, у.GetProperty("подъезд").GetInt32(), у.GetProperty("этаж").GetInt32());
            if (часть is not ("стены" or "стекло"))
                continue;
            for (int i = 0; i < меш.GetSurfaceCount(); i++)
            {
                if (Форма(меш, i) is not { } форма)
                    continue;
                var тело = new StaticBody3D { Name = $"{м.Name}_{i}" };
                тело.AddChild(new CollisionShape3D { Shape = форма });
                string картинка = м.GetSurfaceOverrideMaterial(i) is { } к ? к.ResourceName : "";
                Поверхность.Пометить(тело, картинка switch
                {
                    "снег" => Поверхность.СНЕГ,
                    "доски" => Поверхность.ДЕРЕВО,
                    _ => Поверхность.БЕТОН,
                });
                м.AddChild(тело);
                тел++;
            }
        }
        сцена.QueueFree();
        Чужие_подъезды(опись);                 // `Мир.ДомВокруг.cs`
        GD.Print($"{ДОМ_МОДЕЛЬ}: сеток {сеток}, твёрдых поверхностей {тел}");
    }

    /// <summary>Кому отдать узел дома: летописи, окнам квартир, инею подъезда, зоне.</summary>
    private void Узел_дома(MeshInstance3D м, string группа, string часть, int подъезд, int этаж)
    {
        if (часть == "сам" || группа == "стук")
            _куски_дома[группа] = м;
        else if (группа.StartsWith("секция", StringComparison.Ordinal))
        {
            if (часть is "стены" or "стекло")
                К_месту(группа, м, окно: часть == "стекло");
        }
        else if (группа == "подвал")
            м.Layers = СЛОЙ_ПОДВАЛА;                               // свои лампы (`Мир.Отделка.cs`)
        else if (группа == "шахта" && часть == "стекло")
            м.MaterialOverlay = Иней_подъезда_вещество();          // стекло лестницы метёт инеем (`Мир.Иней.cs`)
        else if (группа.StartsWith("квартира", StringComparison.Ordinal) && int.TryParse(группа["квартира".Length..], out int кв))
        {
            if (часть == "стекло")
                Окно_квартиры(кв, м);          // светится изнутри по вечерам (`Мир.Окна.cs`)
            else if (часть == "рамы")
                _рамы_квартир[кв] = м;         // разобранная — без рам
        }
        if (группа != "внутри")
            return;
        if (!_зоны.TryGetValue((подъезд, этаж), out var зона))
            _зоны[(подъезд, этаж)] = зона = new();
        зона.Add(м);
        м.Visible = false;
    }

    /// <summary>Краска по описи: картинка игры или цвет. Имя — для того, что под ногами.</summary>
    private static StandardMaterial3D Краска_дома(JsonElement к)
    {
        string картинка = к.GetProperty("картинка").GetString() ?? "";
        var цвет = к.GetProperty("цвет").EnumerateArray().Select(v => v.GetSingle()).ToArray();
        bool снег = картинка.EndsWith("дом_snow.jpg", StringComparison.Ordinal), стекло = картинка.Contains("glass", StringComparison.Ordinal);
        var м = new StandardMaterial3D
        {
            ResourceName = снег ? "снег" : картинка.EndsWith("дом_boards.jpg", StringComparison.Ordinal) ? "доски" : "",
            AlbedoColor = снег ? new Color("#b4bcc2") : new Color(цвет[0], цвет[1], цвет[2], цвет[3]),
            Roughness = стекло ? 0.4f : 0.92f,
            VertexColorUseAsAlbedo = к.GetProperty("вершины").GetBoolean(),
            VertexColorIsSrgb = true,
        };
        if (картинка.Length > 0 && !снег)
        {
            if (ResourceLoader.Exists(картинка))
                м.AlbedoTexture = GD.Load<Texture2D>(картинка);
            else
                GD.PrintErr($"дом: нет картинки {картинка}");
        }
        if (к.GetProperty("прозрачная").GetBoolean())
            м.Transparency = цвет[3] < 0.99f ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.AlphaScissor;
        return м;
    }

    /// <summary>Твёрдость одной поверхности сетки: треугольники, как видно.</summary>
    private static ConcavePolygonShape3D? Форма(Mesh меш, int поверхность)
    {
        var массивы = меш.SurfaceGetArrays(поверхность);
        var вершины = массивы[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var номера = массивы[(int)Mesh.ArrayType.Index].AsInt32Array();
        if (вершины.Length == 0)
            return null;
        var грани = номера.Length > 0 ? номера.Select(k => вершины[k]).ToArray() : вершины;
        return new ConcavePolygonShape3D { Data = грани, BackfaceCollision = true };
    }
}
