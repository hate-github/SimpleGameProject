// Ворота склада «Вектора» (25.12.2026, раздел 6.1 плана мини-игр): корпус 2 заперт цепью.
// Створки и цепь — те же модели, что в сценке болтореза (`СитуацияUI.Замки.cs`), и висят той же
// раскладкой (`ВещиНаДоске.Цепь`): что игрок перекусил, то и видел на воротах. Открыл — створок
// нет, за ними тёмный проём двери.

using System.Linq;
using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    private Node3D? _ворота_склада;

    /// <summary>Цепь цела — створки на месте; перекушена — проём открыт.</summary>
    public void Ворота_склада(bool открыты)
    {
        if (_ворота_склада is { } в)
            в.Visible = !открыты;
    }

    /// <summary>Створки по проёму двери корпуса, лицом туда же, куда дверь.</summary>
    private void Ворота_склада_построить(Vector3 у_двери, Vector3 к_площадке)
    {
        static Mesh? Меш_файла(string путь)
        {
            if (!ResourceLoader.Exists(путь) || GD.Load<PackedScene>(путь)?.Instantiate() is not Node3D сцена)
                return null;
            var меш = (сцена as MeshInstance3D ?? сцена.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().FirstOrDefault())?.Mesh;
            сцена.QueueFree();
            return меш;
        }
        static Vector3 В(System.Numerics.Vector3 в) => new(в.X, в.Y, в.Z);
        static Transform3D Т(ВещиНаДоске.Место м) => new(new Basis(В(м.X), В(м.Y), В(м.Z)), В(м.начало));
        if (Меш_файла(ВещиНаДоске.СТВОРКИ) is not { } створки || Меш_файла(ВещиНаДоске.ПОЛЗВЕНА) is not { } половина
            || Меш_файла(ВещиНаДоске.ДУЖКА) is not { } дужка || Меш_файла(ВещиНаДоске.ЗАМОК) is not { } корпус)
        {
            GD.PrintErr("нет моделей ворот склада");
            return;
        }
        var ворота = new Node3D
        {
            Name = "ворота_склада",
            Position = у_двери + к_площадке * 0.075f,
            Rotation = new Vector3(0, Mathf.Atan2(к_площадке.X, к_площадке.Z), 0),
        };
        void Повесить(Mesh меш, ВещиНаДоске.Место? где)
        {
            if (где is { } м)
                ворота.AddChild(new MeshInstance3D { Mesh = меш, Transform = Т(м) });
        }
        Повесить(створки, ВещиНаДоске.Как_есть(0.8f, 0.5f, 0f));
        var (звенья, замок) = ВещиНаДоске.Цепь(new Перекусить("", Перекусить.Что.ЦЕПЬ, 1, 1.0));
        var половины = ВещиНаДоске.Половины(звенья);
        var пачка = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = половина, InstanceCount = половины.Count };
        for (int i = 0; i < половины.Count; i++)
            пачка.SetInstanceTransform(i, Т(половины[i]));
        ворота.AddChild(new MultiMeshInstance3D { Multimesh = пачка });
        float м_ = ВещиНаДоске.ЗАМОК_ЦЕПИ_М;
        Повесить(дужка, ВещиНаДоске.Как_есть(замок.X, замок.Y, ВещиНаДоске.ЦЕПЬ_H, м: м_));
        var р = корпус.GetAabb();
        static System.Numerics.Vector3 Н(Vector3 в) => new(в.X, в.Y, в.Z);
        Повесить(корпус, ВещиНаДоске.Корпус_замка(new ВещиНаДоске.Рамка(Н(р.Position), Н(р.End)), замок.X, замок.Y, ВещиНаДоске.ЦЕПЬ_H, м: м_));
        AddChild(ворота);
        _ворота_склада = ворота;
    }
}
