// «Вектор-3» — завод (23.12.2026): что где стоит — `Дом.Экран.Завод`, модели
// и картинки — `модели/завод/` (`конвейер/завод_кодом.py`, `…_картинки.py`).
// Коробки корпусов, их двери и таблица ворот и бочек — в `Мир.Вектор.cs`.
// Мелкие коробки одного материала сливаются в одну сетку (`Слить`).

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private const string ЗАВОД_GLB = "res://модели/завод/";

    private void Завод_построить(StandardMaterial3D бетон, StandardMaterial3D снег, StandardMaterial3D кирпич, StandardMaterial3D тьма)
    {
        var переплёт = Материал(new Color("#6f746f"), 0.8f);
        var стекло = new StandardMaterial3D { AlbedoColor = new Color("#4a5f66"), Roughness = 0.25f, Metallic = 0.1f };
        var фанера = Материал(new Color("#7d6a4c"), 0.9f);
        var железо = Триплан("res://модели/мебель/generator_engine_dark.jpg", 0.8f, 0.6f);
        var красный = Материал(new Color("#7c2a20"), 0.7f);
        List<(Vector3, Vector3)> рамы = new(), дыры = new(), стёкла = new(), листы = new(), пояса = new(), сугробы = new(),
                                 кладка = new(), ржа = new(), таблички = new();

        foreach (var (номер, где, размер, к) in КОРПУСА)
        {
            // стена с дверью — и, если она не к воротам, ещё та, что к ним: её видит пришедший
            foreach (var лицом in к.Z > 0 ? new[] { к } : new[] { к, Vector3.Back })
            {
                bool с_дверью = лицом == к, по_x = лицом.X != 0;
                var с = new СтенаЦеха(номер, по_x ? размер.Z : размер.X, размер.Y, с_дверью);
                float до_стены = по_x ? размер.X / 2 : размер.Z / 2;
                // «вдоль» растёт вправо для того, кто смотрит на стену
                Vector3 вправо = по_x ? new Vector3(0, 0, -лицом.X) : Vector3.Right;
                Vector3 Т(float вдоль, float y, float от) => ВЕКТОР + где + вправо * вдоль + new Vector3(0, y, 0) + лицом * (до_стены + от);
                Vector3 Р(float ш, float в, float г) => по_x ? new Vector3(г, в, ш) : new Vector3(ш, в, г);

                (float, float)? трубы = null;
                if (по_x && номер is 2 or 4 && по_x)
                {
                    float з = (Завод.ЭСТАКАДА_Z - где.Z) * вправо.Z;
                    трубы = (з - Завод.ТРУБЫ_ПОЛ, з + Завод.ТРУБЫ_ПОЛ);
                }
                foreach (var о in Завод.Окна(с, трубы))
                    Окно_цеха(о, Т, Р, рамы, дыры, стёкла, листы, кладка, пояса, сугробы);

                пояса.Add((Р(с.ширина + 0.1f, 0.5f, 0.1f), Т(0, 0.25f, 0.03f)));              // цоколь
                foreach (float п in Завод.Пилястры(с))
                    if (!с_дверью || номер != Завод.МОЗАИКА_КОРПУС || Math.Abs(п - Завод.МОЗАИКА.x) > Завод.МОЗАИКА.ширина / 2 + 0.2f)
                        пояса.Add((Р(0.34f, размер.Y, 0.12f), Т(п, размер.Y / 2, 0.04f)));
                пояса.Add((Р(с.ширина + 0.5f, 0.3f, 0.36f), Т(0, размер.Y - 0.05f, 0.05f)));   // карниз
                сугробы.Add((Р(с.ширина + 0.44f, 0.14f, 0.34f), Т(0, размер.Y + 0.16f, 0.04f)));

                if (лицом == Vector3.Back)          // цифра одна — к воротам; у двери — табличка
                {
                    var (цy, рост) = Завод.Цифра(с);
                    AddChild(new Label3D
                    {
                        Name = $"цифра_{номер}",
                        Text = номер.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        Font = Стиль.Буквы, FontSize = 160, OutlineSize = 0, PixelSize = рост / (160 * 0.72f),
                        Modulate = new Color("#a9a294"), Shaded = false,
                        Position = Т(0, цy, 0.03f),
                    });
                }
                if (!с_дверью)
                    continue;
                // дверь: рама, козырёк на косынках, табличка над ним
                foreach (float s in new[] { -1f, 1f })
                {
                    ржа.Add((Р(0.12f, 2.32f, 0.2f), Т(s * (Завод.ДВЕРЬ_Ш / 2 + 0.06f), 1.16f, 0.08f)));
                    ржа.Add((Р(0.06f, 0.5f, 0.06f), Т(s * (Завод.ДВЕРЬ_Ш / 2 + 0.2f), Завод.КОЗЫРЁК_Y - 0.2f, 0.12f)));
                }
                ржа.Add((Р(Завод.ДВЕРЬ_Ш + 0.24f, 0.12f, 0.2f), Т(0, 2.26f, 0.08f)));
                пояса.Add((Р(Завод.ДВЕРЬ_Ш + 0.9f, 0.12f, 0.9f), Т(0, Завод.КОЗЫРЁК_Y, 0.45f)));
                сугробы.Add((Р(Завод.ДВЕРЬ_Ш + 0.8f, 0.14f, 0.82f), Т(0, Завод.КОЗЫРЁК_Y + 0.13f, 0.44f)));
                таблички.Add((Р(Завод.ТАБЛИЧКА_Ш, Завод.ТАБЛИЧКА_В, 0.05f), Т(0, Завод.ТАБЛИЧКА_Y, 0.07f)));
                if (номер == Завод.МОЗАИКА_КОРПУС)
                    Мозаика_завода(Т, Р, лицом, пояса);
            }
        }
        foreach (var (номер, x, z) in Завод.ВЫТЯЖКИ)
        {
            var (_, где, размер, _) = Array.Find(КОРПУСА, к => к.номер == номер);
            Вещь_здания("Vent", ВЕКТОР + где + new Vector3(x, размер.Y, z), 0, ЗАВОД_GLB);
        }
        foreach (var в in Завод.ВЕЩИ)
            if (Вещь_здания(в.файл, ВЕКТОР + new Vector3(в.x, 0, в.z), в.рыск, ЗАВОД_GLB) is { } опора)
            {
                Твёрдость_вещи(опора, в.твёрдо.Select(т => (new Vector3(т.x, т.y, т.z), new Vector3(т.ш, т.в, т.г))).ToArray(), в.файл);
                if (в.файл == "HonorBoard")
                    Доска_почёта(опора);
            }
        Лозунг_на_крыше();
        Забор_завода();

        Слить(переплёт, рамы);
        Слить(тьма, дыры);
        Слить(стекло, стёкла);
        Слить(фанера, листы);
        Слить(кирпич, кладка);
        Слить(бетон, пояса);
        Слить(снег, сугробы);
        Слить(железо, ржа);
        Слить(красный, таблички);
    }

    /// <summary>Окно цеха: рама, переплёт в мелкую клетку, стёкла по клеткам — часть выбита.</summary>
    private static void Окно_цеха(ОкноЦеха о, Func<float, float, float, Vector3> Т, Func<float, float, float, Vector3> Р,
                                  List<(Vector3, Vector3)> рамы, List<(Vector3, Vector3)> дыры, List<(Vector3, Vector3)> стёкла,
                                  List<(Vector3, Vector3)> листы, List<(Vector3, Vector3)> кладка, List<(Vector3, Vector3)> пояса,
                                  List<(Vector3, Vector3)> сугробы)
    {
        const float ш = Завод.ОКНО_Ш, в = Завод.ОКНО_В;
        const int КЛЕТОК = 4, РЯДОВ = 3;
        float y = Завод.ОКНО_Y + о.этаж * Завод.ЭТАЖ;
        пояса.Add((Р(ш + 0.24f, 0.09f, 0.2f), Т(о.вдоль, y - в / 2 - 0.045f, 0.06f)));         // подоконник
        сугробы.Add((Р(ш + 0.16f, 0.07f, 0.15f), Т(о.вдоль, y - в / 2 + 0.03f, 0.08f)));
        if (о.вид == ВидОкнаЦеха.ЗАЛОЖЕНО)
        {
            кладка.Add((Р(ш, в, 0.05f), Т(о.вдоль, y, -0.005f)));
            пояса.Add((Р(ш + 0.2f, 0.16f, 0.06f), Т(о.вдоль, y + в / 2 + 0.05f, 0.02f)));
            return;
        }
        дыры.Add((Р(ш, в, 0.03f), Т(о.вдоль, y, 0.005f)));
        foreach (float s in new[] { -1f, 1f })
        {
            рамы.Add((Р(0.08f, в, 0.06f), Т(о.вдоль + s * (ш / 2 - 0.02f), y, 0.03f)));
            рамы.Add((Р(ш, 0.08f, 0.06f), Т(о.вдоль, y + s * (в / 2 - 0.02f), 0.03f)));
        }
        for (int i = 1; i < КЛЕТОК; i++)
            рамы.Add((Р(0.05f, в, 0.03f), Т(о.вдоль - ш / 2 + ш * i / КЛЕТОК, y, 0.035f)));
        for (int j = 1; j < РЯДОВ; j++)
            рамы.Add((Р(ш, 0.05f, 0.03f), Т(о.вдоль, y - в / 2 + в * j / РЯДОВ, 0.035f)));
        if (о.вид == ВидОкнаЦеха.ФАНЕРА)
        {
            листы.Add((Р(ш * 0.52f, в * 0.98f, 0.02f), Т(о.вдоль - ш * 0.22f, y - 0.02f, 0.07f)));
            листы.Add((Р(ш * 0.46f, в * 0.6f, 0.02f), Т(о.вдоль + ш * 0.26f, y - в * 0.18f, 0.075f)));
            return;
        }
        for (int i = 0; i < КЛЕТОК; i++)
            for (int j = 0; j < РЯДОВ; j++)
            {
                int жребий = (i * 7 + j * 5 + (int)((о.вдоль + 20f) * 3f) + о.этаж * 2) % 10;
                if (жребий < (о.вид == ВидОкнаЦеха.РАЗБИТО ? 6 : 1))
                    continue;
                стёкла.Add((Р(ш / КЛЕТОК - 0.05f, в / РЯДОВ - 0.05f, 0.01f),
                            Т(о.вдоль - ш / 2 + ш * (i + 0.5f) / КЛЕТОК, y - в / 2 + в * (j + 0.5f) / РЯДОВ, 0.028f)));
            }
    }

    private void Мозаика_завода(Func<float, float, float, Vector3> Т, Func<float, float, float, Vector3> Р, Vector3 лицом, List<(Vector3, Vector3)> пояса)
    {
        var п = Завод.МОЗАИКА;
        if (!ResourceLoader.Exists(ЗАВОД_GLB + п.картинка + ".jpg"))
            return;
        float yс = п.низ + п.высота / 2;
        AddChild(new MeshInstance3D
        {
            Name = "панно_завода",
            Mesh = new QuadMesh { Size = new Vector2(п.ширина, п.высота) },
            MaterialOverride = new StandardMaterial3D { AlbedoTexture = GD.Load<Texture2D>(ЗАВОД_GLB + п.картинка + ".jpg"), Roughness = 0.7f },
            Position = Т(п.x, yс, 0.04f),
            Rotation = new Vector3(0, Mathf.Atan2(лицом.X, лицом.Z), 0),
        });
        foreach (float s in new[] { -1f, 1f })
        {
            пояса.Add((Р(п.ширина + 0.24f, 0.12f, 0.1f), Т(п.x, yс + s * (п.высота + 0.12f) / 2, 0.05f)));
            пояса.Add((Р(0.12f, п.высота, 0.1f), Т(п.x + s * (п.ширина + 0.12f) / 2, yс, 0.05f)));
        }
    }

    /// <summary>Лист с портретами на щите и заголовок над ним.</summary>
    private static void Доска_почёта(Node3D опора)
    {
        if (ResourceLoader.Exists(ЗАВОД_GLB + "honor.jpg"))
            опора.AddChild(new MeshInstance3D
            {
                Name = "лист_почёта",
                Mesh = new QuadMesh { Size = new Vector2(Завод.ПОЧЁТ_Ш, Завод.ПОЧЁТ_В) },
                MaterialOverride = new StandardMaterial3D { AlbedoTexture = GD.Load<Texture2D>(ЗАВОД_GLB + "honor.jpg"), Roughness = 0.8f },
                Position = new Vector3(0, Завод.ПОЧЁТ_Y, Завод.ПОЧЁТ_Z),
            });
        опора.AddChild(new Label3D
        {
            Text = "ДОСКА ПОЧЁТА", Font = Стиль.Буквы, FontSize = 72, OutlineSize = 0, PixelSize = 0.0036f,
            Modulate = new Color("#e2cf9a"), Shaded = false, Position = new Vector3(0, 2.6f, 0.06f),
        });
    }

    /// <summary>Лозунг на ферме: буквы порознь, одна сорвалась с верхней трубы.</summary>
    private void Лозунг_на_крыше()
    {
        var (_, где, размер, _) = Array.Find(КОРПУСА, к => к.номер == Завод.ЛОЗУНГ_КОРПУС);
        if (Вещь_здания("RoofSign", ВЕКТОР + где + new Vector3(0, размер.Y, размер.Z / 2 - 0.5f), 0, ЗАВОД_GLB) is not { } опора)
            return;
        const int КЕГЛЬ = 160;
        float рост = Завод.ЛОЗУНГ_ВЕРХ - Завод.ЛОЗУНГ_НИЗ - 0.16f, шаг = (Завод.ЛОЗУНГ_Ш - 0.3f) / Завод.ЛОЗУНГ.Length;
        for (int i = 0; i < Завод.ЛОЗУНГ.Length; i++)
        {
            if (Завод.ЛОЗУНГ[i] == ' ')
                continue;
            bool висит = i == Завод.СОРВАЛАСЬ;
            опора.AddChild(new Label3D
            {
                Text = Завод.ЛОЗУНГ[i].ToString(), Font = Стиль.Буквы, FontSize = КЕГЛЬ, OutlineSize = 0, PixelSize = 0.86f * рост / (КЕГЛЬ * 0.72f),
                Modulate = new Color("#a83428"), Shaded = false, DoubleSided = true,
                Position = new Vector3((i - (Завод.ЛОЗУНГ.Length - 1) / 2f) * шаг, (Завод.ЛОЗУНГ_ВЕРХ + Завод.ЛОЗУНГ_НИЗ) / 2 - (висит ? 0.25f : 0f), 0.06f),
                RotationDegrees = new Vector3(0, 0, висит ? Завод.СОРВАЛАСЬ_НА : 0),
            });
        }
    }

    /// <summary>Плиты с ромбами по внутренней стороне забора: твёрдый забор — прежний, плиты — одной пачкой.</summary>
    private void Забор_завода()
    {
        const string ПЛИТА = "res://модели/двор/FencePanel.glb";
        if (!ResourceLoader.Exists(ПЛИТА) || GD.Load<PackedScene>(ПЛИТА)?.Instantiate() is not Node3D сцена)
            return;
        var меш = сцена.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().FirstOrDefault()?.Mesh;
        сцена.QueueFree();
        if (меш is null)
            return;
        var места = Завод.Плиты(ВЕК_Ш, ВЕК_Г);
        var пачка = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = меш, InstanceCount = места.Count };
        for (int i = 0; i < места.Count; i++)
            пачка.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(места[i].рыск)), ВЕКТОР + new Vector3(места[i].x, 0, места[i].z)));
        AddChild(new MultiMeshInstance3D { Name = "забор_завода", Multimesh = пачка });
    }
}
