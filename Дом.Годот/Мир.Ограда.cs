// Ограда зданий похода и улица за ней (23.12.2026): что где — `Дом.Экран.Ограда`.
// Твёрдый забор — прежние коробки (`Мир.Строения.cs`), плиты — вид, одной пачкой.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Плиты, створки, граница и улица; <paramref name="О"/> — точка по осям здания.</summary>
    private void Ограда_построить(string здание, Func<float, float, float, Vector3> О, float дш, float дз, float дп, StandardMaterial3D снег)
    {
        if (ResourceLoader.Exists(ДВОР_GLB + "FencePanel.glb") && GD.Load<PackedScene>(ДВОР_GLB + "FencePanel.glb")?.Instantiate() is Node3D сцена)
        {
            var меш = сцена.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().FirstOrDefault()?.Mesh;
            сцена.QueueFree();
            var места = Ограда.Плиты(дш, дз, дп);
            var пачка = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = меш, InstanceCount = места.Count };
            for (int i = 0; i < места.Count; i++)
                пачка.SetInstanceTransform(i, new Transform3D(
                    new Basis(Vector3.Up, Mathf.DegToRad(места[i].рыск)) * Basis.FromScale(new Vector3(места[i].ширина / Ограда.ПЛИТА, 1, 1)),
                    О(места[i].x, 0, места[i].z)));
            AddChild(new MultiMeshInstance3D { Name = "ограда_" + здание, Multimesh = пачка });
        }
        foreach (var (x, z, рыск) in Ограда.СТВОРКИ)
            if (Вещь_здания("GateLeaf", О(x, 0, дп + z), рыск, ВЕКТОР_МОДЕЛИ) is { } створка)
                Твёрдость_вещи(створка, new[] { (new Vector3(-0.035f, 1.1f, 0), new Vector3(Ограда.СТВОРКА, 2.2f, 0.06f)) }, "створка");
        Незримо(new Vector3(2 * Ограда.ПРОЁМ, 2.6f, 0.1f), О(0, 1.3f, дп + Ограда.ГРАНИЦА));
        Улица_напротив(здание, О, дп, земля: 1f, снег);
    }

    /// <summary>Улица за воротами: видна, но уходят домой по [E], а не пешком в пустоту.
    /// <paramref name="земля"/> — где от забора кончается твёрдая земля места.</summary>
    private void Улица_напротив(string здание, Func<float, float, float, Vector3> О, float дп, float земля, StandardMaterial3D снег)
    {
        // встык с землёй двора и вровень с ней: ступенька в сантиметр у калитки обводилась тушью
        Меш(снег, new Vector3(150, 0.1f, 70), О(0, -0.05f, дп + земля + 35f));
        int n = 0;
        foreach (var д in Ограда.Напротив(здание))
        {
            var узел = new Node3D { Name = $"напротив_{здание}{n}", Position = О(д.x, 0, дп + д.z), RotationDegrees = new Vector3(0, д.рыск, 0) };
            AddChild(узел);
            Дальний_дом(узел, $"напротив_{здание}{n++}", new Vector3(д.ш, д.в, д.г), в_летописи: false);   // `Мир.Панельки.cs`
        }
        foreach (var (x, z) in Ограда.ФОНАРИ)
            Вещь_здания("lamp_post", О(x, 0, дп + z), 180f, ДВОР_GLB);
    }
}
