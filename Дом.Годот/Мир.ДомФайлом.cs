// Дом одним файлом (замечание автора 29.11.2026: «мне не нравится, как ты
// построил дом блочной конструкцией — сделай сплошным файлом»).
//
// Здание — подвал, подъезд, двадцать квартир снаружи, крыша, соседние
// секции — больше не ставится коробками из `локация.tscn`: шестьсот коробок
// внахлёст давали швы, мерцание совпавших граней и один серый цвет на всё,
// а раскладка прятала щели (в сантиметр между шахтой и квартирами — на всю
// высоту дома). Его собирает `конвейер/дом.py` в Blender: коробки сплавлены
// точно, в сетки по группам, с текстурами — `модели/дом/дом.glb`
// (и `дом.blend` для правки руками — в `референсы/модели/дом/`).
//
// Объект файла называется `<группа>|<часть>`: `шахта|стены`, `квартира7|стекло`,
// `вид_подвал|стены`. Группа — та же, что в сцене: свою квартиру мир
// пропускает (на её месте интерьер), соседние секции красит летопись.
// `вид_` — только для глаза, без твёрдости. Твёрдость — из самой сетки,
// по поверхности на материал: снег под ногами звучит снегом, доски — деревом.
//
// Двор (земля, сугробы, валы, гаражи) остался коробками сцены — он живой:
// под гаражами вырезается яма, гаражей столько, сколько в данных.
// Гнёзда (двери, лампы, марши…) — по-прежнему точки сцены.
//
// Нет файла — дом ставится коробками, как раньше.

using Godot;

namespace Дом.Годот;

public partial class Мир
{
    private const string ДОМ_МОДЕЛЬ = "res://модели/дом/дом.glb";

    /// <summary>Группы сцены, которые теперь в файле дома.</summary>
    private static bool В_файле_дома(string группа)
        => группа is "шахта" or "подвал" or "крыша"
           || группа.StartsWith("секция", StringComparison.Ordinal)
           || группа.StartsWith("квартира", StringComparison.Ordinal);

    /// <summary>Есть ли файл дома — тогда здание ставится им.</summary>
    private static bool Дом_файлом => ResourceLoader.Exists(ДОМ_МОДЕЛЬ);

    /// <summary>
    /// Поставить здание из файла: сетки — как есть (вершины уже в осях
    /// мира), твёрдость — по поверхности; группу <paramref name="без"/>
    /// пропустить.
    /// </summary>
    private void Дом_из_файла(string? без)
    {
        if (GD.Load<PackedScene>(ДОМ_МОДЕЛЬ)?.Instantiate() is not Node3D сцена)
        {
            GD.PrintErr($"нет дома {ДОМ_МОДЕЛЬ}");
            return;
        }
        int сеток = 0, тел = 0;
        foreach (var н in сцена.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)н;
            string имя = mi.Name.ToString();
            // `<группа>|<часть>`; черту импорт может заменить на «_» — принимаем обе
            var разбор = ИМЯ_ЧАСТИ.Match(имя);
            if (!разбор.Success || mi.Mesh is not { } меш)
                continue;
            bool вид = разбор.Groups[1].Success;
            string группа = разбор.Groups[2].Value;
            string часть = разбор.Groups[3].Value;
            if (группа == без)
                continue;
            // меш — на чистый узел, со всей цепочкой преобразований файла
            var где = Transform3D.Identity;
            for (Node? у = mi; у is not null && у != сцена; у = у.GetParent())
                if (у is Node3D у3)
                    где = у3.Transform * где;
            var копия = new MeshInstance3D { Mesh = меш, Transform = где, Name = имя };
            AddChild(копия);
            сеток++;
            if (группа.StartsWith("секция", StringComparison.Ordinal))
                К_месту(группа, копия, окно: часть == "стекло");
            // окна подъезда — под свой иней (`Мир.Иней_подъезда`)
            if (группа == "шахта" && часть == "стекло")
                копия.MaterialOverlay = Иней_подъезда_вещество();
            // стекло квартиры светится вечером, если там есть свет (`Мир.Окна.cs`)
            if (часть == "стекло" && группа.StartsWith("квартира", StringComparison.Ordinal)
                && int.TryParse(группа["квартира".Length..], out int кв))
                Окно_квартиры(кв, копия);
            // рамы квартиры уходят при разборе (ГДД 15: «сначала рамы, потом дверь»)
            if (часть == "рамы" && группа.StartsWith("квартира", StringComparison.Ordinal)
                && int.TryParse(группа["квартира".Length..], out int кв_рам))
                _рамы_квартир[кв_рам] = копия;
            if (вид)
                continue;
            for (int i = 0; i < меш.GetSurfaceCount(); i++)
            {
                var форма = Форма(меш, i);
                if (форма is null)
                    continue;
                var тело = new StaticBody3D { Transform = где, Name = $"{имя}#{i}" };
                тело.AddChild(new CollisionShape3D { Shape = форма });
                string мат = меш.SurfaceGetMaterial(i)?.ResourceName ?? "";
                Поверхность.Пометить(тело, мат switch
                {
                    "snow" => Поверхность.СНЕГ,
                    "boards" => Поверхность.ДЕРЕВО,
                    _ => Поверхность.БЕТОН,
                });
                AddChild(тело);
                тел++;
            }
        }
        сцена.QueueFree();
        GD.Print($"{ДОМ_МОДЕЛЬ}: сеток {сеток}, твёрдых поверхностей {тел}");
    }

    private static readonly System.Text.RegularExpressions.Regex ИМЯ_ЧАСТИ =
        new(@"^(вид_)?(.+?)[|_](стены|стекло|перила|рамы)$");

    /// <summary>Твёрдость одной поверхности сетки — её же треугольники.</summary>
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
