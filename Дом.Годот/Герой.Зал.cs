// Герой в зале между жизнями (`ДомУзел.Зал.cs`): угли в горсти и коробок в руке —
// у камеры справа, кистью с рукавом, как снежок; и «смотреть можно, идти нельзя».

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Герой
{
	/// <summary>Головой вертит, но с места не сходит (лежит и слушает).</summary>
	public bool Без_шага { get; set; }

	private Node3D? _горсть;
	private int _углей;

	/// <summary>Больше горкой в горсть не ложится: дальше их видно только жаром.</summary>
	public const int УГЛЕЙ_ВИДНО = 46;

	/// <summary>Сколько углей в горсти; ноль — руки нет.</summary>
	public int Угли
	{
		get => _углей;
		set
		{
			if (value == _углей)
				return;
			_углей = value;
			_горсть?.QueueFree();
			_горсть = null;
			if (value <= 0)
				return;
			_горсть = Рука_зала("угли");
			// тлеют вразнобой: одинаковые сливаются в один комок
			var жар = new[] { Зал3D.Уголь_горит(0.95f), Зал3D.Уголь_горит(0.22f), Зал3D.Уголь_горит(0.55f), Зал3D.Уголь_горит(0.06f) };
			int сколько = Mathf.Min(value, УГЛЕЙ_ВИДНО);
			// горка: снизу кольцами, сверху по одному — как насыпали, без случайности
			for (int i = 0; i < сколько; i++)
			{
				float доля = (i + 0.5f) / УГЛЕЙ_ВИДНО;
				float а = i * 2.399963f, r = 0.047f * Mathf.Sqrt(1f - доля) * (0.35f + 0.65f * ((i * 7 % 5) / 4f));
				_горсть.AddChild(new MeshInstance3D
				{
					Mesh = Зал3D.Отломки[i % Зал3D.Отломки.Length], MaterialOverride = жар[i % жар.Length],
					Position = Горсть_где + new Vector3(Mathf.Cos(а) * r, -0.022f + доля * 0.062f, Mathf.Sin(а) * r),
					Rotation = new Vector3(i * 1.3f, i * 2.1f, i * 0.7f),
					Scale = Vector3.One * (0.38f + 0.10f * (i % 3)),
					CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
				});
			}
			_горсть.AddChild(new OmniLight3D
			{
				LightColor = new Color("#ff7a30"), LightEnergy = 0.10f + 0.006f * сколько, OmniRange = 0.7f, Position = Горсть_где + new Vector3(0, 0.07f, 0.05f),
			});
		}
	}

	private float _ниже;

	/// <summary>Глаз говорит — рука опускается: слова ложатся там, где она была.</summary>
	public void Рука_ниже(bool да, float dt)
	{
		_ниже = Mathf.MoveToward(_ниже, да ? 1f : 0f, dt * 2.6f);
		if (_горсть is { } г)
			г.Position = Опущена;
		if (_коробок is { } к && _уходит is null)
			к.Position = Опущена;
	}

	private Vector3 Опущена => new(0, -0.085f * _ниже * _ниже * (3f - 2f * _ниже), 0);

	private static Vector3 Горсть_где => new(Хват.СНЕЖОК.x, Хват.СНЕЖОК.y, Хват.СНЕЖОК.z);

	/// <summary>Откуда летят угли и где коробок — в осях мира.</summary>
	public Vector3 Горсть => _у_глаз.ToGlobal(Горсть_где + (_горсть?.Position ?? Vector3.Zero));

	private Node3D? _коробок;

	/// <summary>Коробок спичек в руке — подарок зала, пока не убран.</summary>
	public bool Коробок_в_руке
	{
		get => _коробок is not null;
		set
		{
			if (value == (_коробок is not null))
				return;
			_коробок?.QueueFree();
			_коробок = null;
			if (!value)
				return;
			_коробок = Рука_зала("коробок");
			var к = Зал3D.Спички();
			к.Name = "вещь";
			к.Position = Горсть_где + new Vector3(0, 0.005f, 0);
			к.RotationDegrees = new Vector3(62, -14, 6);
			_коробок.AddChild(к);
			_уходит = null;
		}
	}

	private ВещьУходит? _уходит;

	/// <summary>Коробок уходит в карман: доля 0 — в руке, 1 — его нет, и рука опустилась.
	/// Как именно — `Дом.Экран.УходВКарман`: сжался в черту, черта — в точку, точка вспыхнула.</summary>
	public void Коробок_уходит(float доля)
	{
		if (_коробок is not { } рука || рука.GetNodeOrNull<Node3D>("вещь") is not { } к)
			return;
		if (_уходит is null)
			рука.AddChild(_уходит = new ВещьУходит(к));
		_уходит.В(доля);
		рука.Position = Опущена + new Vector3(0, -0.34f * УходВКарман.В(доля).рука, 0);
	}

	private Node3D? _рука_12;

	/// <summary>Своя рука в колонии: тонкая, роба, на запястье браслет с номером
	/// (`конвейер/колония_кодом.py`). Поднимается к глазам — и опускается.</summary>
	public void Рука_с_номером(bool да, bool сразу = false)
	{
		if (да == (_рука_12 is not null) && !сразу)
			return;
		var внизу = new Vector3(-0.10f, -0.62f, -0.42f);
		if (!да)
		{
			if (_рука_12 is { } была)
			{
				_рука_12 = null;
				if (сразу)
					была.QueueFree();
				else
				{
					var т = была.CreateTween();
					т.TweenProperty(была, "position", внизу, 0.7).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
					т.TweenCallback(Callable.From(была.QueueFree));
				}
			}
			return;
		}
		_рука_12 = new Node3D { Name = "рука_12", Position = внизу, RotationDegrees = new Vector3(-24, 10, 12) };
		foreach (string имя in new[] { "ThinHand", "HandWear" })
			if (GD.Load<PackedScene>($"res://модели/колония/{имя}.glb")?.Instantiate() is Node3D м)
				_рука_12.AddChild(м);
		_рука_12.AddChild(new Label3D
		{
			Text = "12", FontSize = 64, PixelSize = 0.024f / 64f, Position = new Vector3(0, -0.049f, 0.0345f), Modulate = new Color("#1d2422"), OutlineSize = 0,
		});
		_рука_12.AddChild(new OmniLight3D { LightColor = new Color("#e2fff0"), LightEnergy = 0.12f, OmniRange = 0.8f, Position = new Vector3(0.1f, 0.1f, 0.35f) });
		_у_глаз.AddChild(_рука_12);
		_рука_12.CreateTween().TweenProperty(_рука_12, "position", new Vector3(-0.07f, -0.10f, -0.40f), 1.3)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
	}

	private Node3D Рука_зала(string имя, bool свет = true)
	{
		var узел = new Node3D { Name = имя };
		Руки3D.Кисть_с_рукавом(узел, левая: false,
							   new Transform3D(Руки3D.ГОРСТЬЮ, Горсть_где),
							   new Vector3(Хват.РУКАВ.x, Хват.РУКАВ.y, Хват.РУКАВ.z), Кисть.ГОРСТЬ);
		// в зале темно — рука чуть освещена, иначе вещь в ней чёрная
		if (свет)
			узел.AddChild(new OmniLight3D
		{
			LightColor = new Color("#ffb070"), LightEnergy = 0.35f, OmniRange = 0.9f, Position = Горсть_где + new Vector3(-0.12f, 0.16f, 0.22f),
		});
		_у_глаз.AddChild(узел);
		return узел;
	}
}
