// Банкомат в продуктовом (F2 31.12.2026, № 39: «почему до сих пор банкомат привязан к двери подъезда, добавить
// банкомат в магазине»): стоит у стены за кассами, модель — `конвейер/банкомат_кодом.py`. Снимают деньги у него,
// колесом (`ДомУзел.Банкомат.cs`); что туда идут, а не к двери во двор, решает `Дом.Экран.Места`.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Мир
{
    /// <summary>Банкомат под прицелом: снять деньги.</summary>
    public Предмет? Банкомат { get; private set; }

    private StandardMaterial3D? _банкомат_экран;

    private void Банкомат_в_зале()
    {
        Банкомат = null;
        _банкомат_экран = null;
        var (x, z, рыск) = БанкоматГде.В_ЗАЛЕ;
        var где = МАГАЗИН + new Vector3(x, 0, z);
        if (Мебель_в_мир("ATM", null, где, рыск, папка: "res://модели/магазин/") is not { } р || _последняя_мебель is not { } опора)
            return;
        опора.Name = "банкомат";
        // экран светится сам; табло — словом
        foreach (var м in опора.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            for (int i = 0; i < м.Mesh.GetSurfaceCount(); i++)
                if (м.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D { ResourceName: var имя } было && имя.Contains("screen", StringComparison.Ordinal))
                {
                    _банкомат_экран = (StandardMaterial3D)было.Duplicate();
                    _банкомат_экран.EmissionEnabled = true;
                    _банкомат_экран.Emission = new Color("#3f86b8");
                    _банкомат_экран.EmissionEnergyMultiplier = 0.9f;
                    м.SetSurfaceOverrideMaterial(i, _банкомат_экран);
                }
        опора.AddChild(new Label3D
        {
            Name = "банкомат_табло", Text = "БАНКОМАТ", Font = Стиль.Буквы, FontSize = 64, PixelSize = 0.0013f, Modulate = new Color("#f0efe6"),
            OutlineSize = 0, Position = new Vector3(0, 1.535f, р.Size.Z / 2 + 0.002f),
        });
        Банкомат = Предмет.Вокруг(опора, new Aabb(new Vector3(-р.Size.X / 2, 0.6f, -р.Size.Z / 2), new Vector3(р.Size.X, р.Size.Y - 0.6f, р.Size.Z)),
                                  0.04f, "банкомат");
    }

    /// <summary>Работает ли банкомат — экран горит или тёмный.</summary>
    public void Банкомат_вид(bool работает)
    {
        if (_банкомат_экран is not null)
            _банкомат_экран.EmissionEnabled = работает;
    }
}
