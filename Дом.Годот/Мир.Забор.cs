// Улица с забором по дороге из магазина (F2 № 38, 26.12.2026). Что где — `Дом.Экран.УлицаЗабора`.
// Стоит, только пока герой по ней идёт: строится под картой похода, сносится, когда он уже во дворе.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private static readonly Vector3 ЗАБОР = new(0, 0, -600);
    private const string ДОМ_УЛИЦЫ = "улица_забора", КРАСКА_ЗАБОРА = "#a3140c";
    private const float ПОБЕЛКА = 1.9f;
    private Node3D? _улица_забора;

    /// <summary>Точка улицы: x вдоль забора, z от него.</summary>
    public static Vector3 У_забора(float x, float z, float y = 0f) => ЗАБОР + new Vector3(x, y, z);

    public Vector3 Надпись_где => У_забора(УлицаЗабора.НАДПИСЬ_X, 0, УлицаЗабора.ВЗГЛЯД_Y);

    public void Забор_построить()
    {
        Забор_убрать();
        int было = GetChildCount();
        var снег = Триплан("res://модели/двор/car_snow_snow.jpg", 1.5f, 1.0f);
        // пол под ногами ровный; снег сеткой — только вид, и тротуар в ней вровень с полом
        Коробка(снег, new Vector3(190, 0.4f, 110), У_забора(0, 0, -0.2f));
        AddChild(new MeshInstance3D
        {
            Name = "снег_улицы", MaterialOverride = снег, Position = У_забора(0, 10, -0.05f),
            Mesh = Снег_сеткой(150, 70, new Vector2(100, 20), (x, z) => УлицаЗабора.Снег(x, z + 10), 0),
        });
        Плиты_улицы();
        foreach (var (файл, x, z, рыск) in УлицаЗабора.ВЕЩИ)
            Вещь_здания(файл, У_забора(x, z), рыск, ДВОР_GLB);
        int n = 0;
        foreach (var (x, z, высота) in УлицаЗабора.ДЕРЕВЬЯ)
            Модель("res://модели/деревья_мёртвые.fbx", У_забора(x, z), поворот: x * 23 % 360, высота: высота, какое: n++ % 3);
        n = 0;
        foreach (var д in УлицаЗабора.ДОМА)
        {
            var узел = new Node3D { Name = $"дом_улицы{n}", Position = У_забора(д.x, д.z), RotationDegrees = new Vector3(0, д.рыск, 0) };
            AddChild(узел);
            Дальний_дом(узел, ДОМ_УЛИЦЫ + n++, new Vector3(д.ш, д.в, д.г), в_летописи: false);
        }
        Огни_по_ночи(_ночь_города < 0 ? 0 : _ночь_города, заново: true);
        // с тротуара не сходят
        foreach (float z in new[] { УлицаЗабора.ТРОПА - УлицаЗабора.ПОЛТРОПЫ - 0.4f, УлицаЗабора.ТРОПА + УлицаЗабора.ПОЛТРОПЫ + 0.4f })
            Незримо(new Vector3(40, 4, 0.2f), У_забора(0, z, 2));
        foreach (float x in new[] { УлицаЗабора.ПРИШЁЛ - 1.2f, УлицаЗабора.УШЁЛ + 1.6f })
            Незримо(new Vector3(0.2f, 4, 4), У_забора(x, УлицаЗабора.ТРОПА, 2));
        // всё новое — под один узел: снести разом
        _улица_забора = new Node3D { Name = "улица_забора" };
        var новые = GetChildren().Skip(было).ToList();
        AddChild(_улица_забора);
        foreach (var у in новые)
            у.Reparent(_улица_забора);
    }

    private void Плиты_улицы()
    {
        if (!ResourceLoader.Exists(ДВОР_GLB + "FencePanel.glb") || GD.Load<PackedScene>(ДВОР_GLB + "FencePanel.glb")?.Instantiate() is not Node3D сцена)
            return;
        var меш = сцена.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().FirstOrDefault()?.Mesh?.Duplicate() as Mesh;
        сцена.QueueFree();
        if (меш is null)
            return;
        // забор побелён: на сером бетоне в тени краски не видно
        for (int с = 0; с < меш.GetSurfaceCount(); с++)
            if (меш.SurfaceGetMaterial(с)?.Duplicate() is StandardMaterial3D бетон)
            {
                бетон.AlbedoColor = new Color(ПОБЕЛКА, ПОБЕЛКА, ПОБЕЛКА * 0.97f);
                меш.SurfaceSetMaterial(с, бетон);
            }
        var картинка = Краска_картинка(УлицаЗабора.НАДПИСЬ);
        float м = Граффити.Метров_в_точке(УлицаЗабора.БУКВА);
        var р = картинка is null ? Vector2.Zero : new Vector2(картинка.GetWidth(), картинка.GetHeight()) * м;
        var плиты = УлицаЗабора.Плиты(р.X).ToList();
        Transform3D Где((float x, float ширина, bool) п)
            => new(Basis.FromScale(new Vector3(п.ширина / Ограда.ПЛИТА, 1, 1)), У_забора(п.x, 0));
        var голые = плиты.Where(п => !п.под_надписью).ToList();
        var пачка = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = меш, InstanceCount = голые.Count };
        for (int i = 0; i < голые.Count; i++)
            пачка.SetInstanceTransform(i, Где(голые[i]));
        AddChild(new MultiMeshInstance3D { Name = "забор_улицы", Multimesh = пачка });
        var краска = картинка is null ? null
            : Струя(картинка, КРАСКА_ЗАБОРА, new Vector2(ЗАБОР.X + УлицаЗабора.НАДПИСЬ_X - р.X / 2, УлицаЗабора.НАДПИСЬ_ВЕРХ), р, по_миру: true);
        foreach (var п in плиты.Where(п => п.под_надписью))
            AddChild(new MeshInstance3D { Name = "плита_с_надписью", Mesh = меш, Transform = Где(п), MaterialOverlay = краска });
    }

    public void Забор_убрать()
    {
        if (_улица_забора is { } у && IsInstanceValid(у))
            у.QueueFree();
        _улица_забора = null;
        _огни_города.RemoveAll(о => о.место.StartsWith(ДОМ_УЛИЦЫ, StringComparison.Ordinal));
    }
}
