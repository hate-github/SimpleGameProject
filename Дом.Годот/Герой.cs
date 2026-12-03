// Герой от первого лица (ГДД 23).
//
// Ходит, смотрит, стучит в двери. Ничего не решает: подойти к двери —
// это не ответ на вопрос, а способ его задать. Что случится дальше,
// по-прежнему решает дом.
//
// Тело здесь тоже читается (ГДД 23): замёрзший идёт медленнее, у голодного
// шатается взгляд. Числа для этого приходят из `Дом.Экран.Подача` —
// те же самые, что красят края экрана, и другого источника у них нет.
//
// Шаги звучат по тому, на чём он стоит: снег, бетон, доски (`Шаги`,
// `Поверхность`). Поверхность приходит от тела под ногами — того же
// касания, которое цикл столкновений раньше просто пропускал.
//
// Мышь захватывается, пока никакой экран не открыт: телефон, карта,
// настройки и развёрнутый список вариантов отпускают её обратно, потому
// что в них тыкают курсором. Свёрнутый лист вопроса — не отпускает:
// при нём ходят.
//
// Ходьба — действия из настроек (`Управление`), а не буквы: какие клавиши
// ведут вперёд, решает игрок. Чувствительность мыши и инверсию ставит
// корневой узел — тоже из настроек.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Герой : CharacterBody3D
{
	/// <summary>Шаг обычного человека — не бегуна.</summary>
	[Export] public float Шаг { get; set; } = 2.4f;

	/// <summary>Во сколько раз быстрее бегом (действие «бег», по умолчанию Shift;
	/// просьба автора 30.11: «слишком медленно перемещается»). Усталый
	/// и замёрзший бежит хуже: при полной тяжести — лишь на четверть быстрее шага.</summary>
	[Export] public float Бег { get; set; } = 1.9f;

	/// <summary>Бежит ли сейчас: держит «бег» и идёт.</summary>
	public bool Бежит { get; private set; }

	/// <summary>Присел (вечер 02.12): глаза ниже, ни шагу — первый шаг поднимает.</summary>
	public bool Сидит { get; private set; }
	private float _сидя;                       // 0 — стоит, 1 — сидит: глаза опускаются плавно
	private const float ГЛАЗА = 1.62f, ГЛАЗА_СИДЯ = 1.12f, ГЛАЗА_ЛЁЖА = 0.3f;
	private float _глаза_низ = ГЛАЗА_СИДЯ;      // куда опускаются глаза: сидя или лёжа (встаёт — оттуда же)

	/// <summary>Лёг в снег (вечер 02.12): как сел, только глаза у самой земли
	/// и взгляд в небо; первый шаг поднимает.</summary>
	public bool Лежит { get; private set; }

	/// <summary>Проба (только песочница): столько секунд идти вперёд, как по клавише.</summary>
	public double Проба_вперёд { get; set; }

	private Vector3 _где_сел;
	private Vector3? _встать_на;                // откуда подошёл — туда и встаёт
	private CollisionObject3D? _сиденье;        // на чём сидит — его прицел не видит

	/// <summary>Куда смотреть, пока скован делом (за ноутбуком — на экран;
	/// критика пролога 03.12): тело и глаза плавно наводятся на точку.
	/// Встал — снято.</summary>
	public Vector3? Глядеть_на { get; set; }

	// ── Ведут ────────────────────────────────────────────────────────────
	// Пролог по сценарию (заметки автора 03.12: «гг скорее выходил в прологе
	// через анимации… по концу анимации он должен уже быть в магазине; если
	// так не сделать — я забежал в подвал, а задания у меня нет»): шаг
	// «вести» ведёт героя сам — по точкам пути сетки (`Навигация.Путь`), шагом
	// или бегом, телом, как ходит игрок (`MoveAndSlide`, ступени — пандусами),
	// а не переносом. Ввода нет (узел держит героя скованным), взгляд — вперёд
	// по дороге; дошёл — повернулся лицом к тому, к чему вели, и сказал узлу.
	// Застрял у точки — к следующей; не дошёл за срок — поставлен на место:
	// катсцена не должна стать новым местом, где застревают.

	private Vector3[]? _ведут;
	private int _ведут_точка;
	private bool _ведут_бегом;
	private Vector3? _ведут_лицом;
	private System.Action? _ведут_дошёл;
	private double _ведут_всего, _ведут_срок, _ведут_стоит, _ведут_поворот;
	private Vector3 _ведут_было;

	/// <summary>Идёт ли сам, по шагу сценария «вести».</summary>
	public bool Ведут => _ведут is not null;

	/// <summary>Точка пути дошла, если до неё по полу ближе этого (последняя — ближе
	/// <see cref="ВЕДУТ_КОНЕЦ"/>) и она на той же высоте: этажи лестничной клетки
	/// лежат друг над другом, и площадка третьего этажа по полу там же, где второго.</summary>
	public const float ВЕДУТ_ТОЧКА = 0.35f, ВЕДУТ_КОНЕЦ = 0.15f, ВЕДУТ_ЭТАЖ = 1.0f;

	/// <summary>Стоит у точки дольше — к следующей; срок пути — вдвое дольше его
	/// длины на шаге и ещё столько; поворот лицом — не дольше.</summary>
	public const double ВЕДУТ_ЗАСТРЯЛ = 1.2, ВЕДУТ_ЗАПАС = 6.0, ВЕДУТ_ПОВОРОТ = 0.8;

	/// <summary>
	/// Вести по <paramref name="путь"/> (точки по полу, первая — где стоит)
	/// шагом или бегом; дойдя — лицом к <paramref name="лицом_к"/> (по горизонтали)
	/// и <paramref name="дошёл"/>. Прежнее ведение снимается молча.
	/// </summary>
	public void Вести(Vector3[] путь, bool бегом, Vector3? лицом_к, System.Action дошёл)
	{
		Встать();
		_ведут = путь;
		_ведут_точка = 0;
		_ведут_бегом = бегом;
		_ведут_лицом = лицом_к;
		_ведут_дошёл = дошёл;
		_ведут_всего = 0;
		_ведут_стоит = 0;
		_ведут_поворот = 0;
		_ведут_было = GlobalPosition;
		float длина = 0f;
		for (int i = 1; i < путь.Length; i++)
			длина += путь[i - 1].DistanceTo(путь[i]);
		_ведут_срок = 2.0 * длина / Шаг + ВЕДУТ_ЗАПАС;
	}

	/// <summary>Перестать вести (новая жизнь, выход в меню): без «дошёл».</summary>
	public void Не_вести()
	{
		_ведут = null;
		_ведут_дошёл = null;
	}

	/// <summary>Кадр ведения: куда шагнуть (по полу) — или ноль, пока
	/// поворачивается лицом к цели.</summary>
	private Vector3 Ведут_кадр(float delta)
	{
		var путь = _ведут!;
		_ведут_всего += delta;
		// не сдвинулся с прошлого кадра — стоит (упёрся в соседа, в угол)
		float сдвиг = new Vector2(GlobalPosition.X - _ведут_было.X, GlobalPosition.Z - _ведут_было.Z).Length();
		_ведут_было = GlobalPosition;
		_ведут_стоит = _ведут_точка < путь.Length && сдвиг < 0.15f * Шаг * delta ? _ведут_стоит + delta : 0;
		if (_ведут_стоит > ВЕДУТ_ЗАСТРЯЛ)
		{
			_ведут_точка++;
			_ведут_стоит = 0;
		}
		while (_ведут_точка < путь.Length)
		{
			var т = путь[_ведут_точка];
			bool последняя = _ведут_точка == путь.Length - 1;
			float по_полу = new Vector2(т.X - GlobalPosition.X, т.Z - GlobalPosition.Z).Length();
			if (по_полу < (последняя ? ВЕДУТ_КОНЕЦ : ВЕДУТ_ТОЧКА) && Mathf.Abs(т.Y - GlobalPosition.Y) < ВЕДУТ_ЭТАЖ)
				_ведут_точка++;
			else
				break;
		}
		if (_ведут_точка < путь.Length && _ведут_всего > _ведут_срок)
		{
			// не дошёл за срок — на место, как ставили до катсцены
			GlobalPosition = путь[^1] with { Y = путь[^1].Y + 0.05f };
			_ведут_точка = путь.Length;
		}
		if (_ведут_точка >= путь.Length)
		{
			// дошёл: лицом к тому, к чему вели, — и сказать
			_ведут_поворот += delta;
			if (_ведут_лицом is { } л)
			{
				var к = new Vector2(л.X - GlobalPosition.X, л.Z - GlobalPosition.Z);
				float надо = Mathf.Atan2(-к.X, -к.Y);
				if (_ведут_поворот < ВЕДУТ_ПОВОРОТ && Mathf.Abs(Mathf.AngleDifference(Rotation.Y, надо)) > 0.03f)
				{
					Навести(л with { Y = _глаза.GlobalPosition.Y }, delta * 2f);
					return Vector3.Zero;
				}
				Rotation = new Vector3(0, надо, 0);
				_глаза.Rotation = Vector3.Zero;
			}
			var дошёл = _ведут_дошёл;
			Не_вести();
			дошёл?.Invoke();
			return Vector3.Zero;
		}
		var цель = путь[_ведут_точка];
		var куда = new Vector3(цель.X - GlobalPosition.X, 0, цель.Z - GlobalPosition.Z);
		float до = куда.Length();
		float скорость = Шаг * (float)(1.0 - 0.45 * Тяжесть);
		if (_ведут_бегом)
			скорость *= Mathf.Lerp(Бег, 1.25f, Mathf.Clamp((float)Тяжесть, 0f, 1f));
		// у последней точки — не проскочить её за кадр
		if (_ведут_точка == путь.Length - 1)
			скорость = Mathf.Min(скорость, до / Mathf.Max(delta, 1e-3f));
		// взгляд — вперёд по дороге, на высоте глаз над следующей точкой
		// (вниз по маршу — чуть вниз)
		var вперёд = Вперёд_по_пути(путь, 2.2f);
		Навести(вперёд with { Y = вперёд.Y + ГЛАЗА - 0.25f }, delta);
		return до < 1e-4f ? Vector3.Zero : куда / до * скорость;
	}

	/// <summary>Точка пути на <paramref name="дальше"/> метров вперёд от героя
	/// (по полу; кончился путь — его конец).</summary>
	private Vector3 Вперёд_по_пути(Vector3[] путь, float дальше)
	{
		var от = GlobalPosition;
		for (int i = _ведут_точка; i < путь.Length; i++)
		{
			float отрезок = new Vector2(путь[i].X - от.X, путь[i].Z - от.Z).Length();
			if (отрезок >= дальше)
				return от + (путь[i] - от) * (дальше / Mathf.Max(отрезок, 1e-3f));
			дальше -= отрезок;
			от = путь[i];
		}
		return путь[^1];
	}

	/// <summary>
	/// Сесть на вещь (<paramref name="на"/> — середина сиденья по полу): тело —
	/// на неё, сквозь мебель (иначе капсула её же и вытолкнет), развернувшись
	/// спиной к ней, взгляд — прямо перед собой. Перенесли (сон, пролог, новая
	/// жизнь) — встал сам.
	/// </summary>
	public void Сесть(Vector3 на, Vector3? лицом = null, CollisionObject3D? сиденье = null)
	{
		_встать_на = GlobalPosition;
		// своё сиденье прицел не видит (критика пролога 03.12: «сел на стул —
		// работать за ПК с него не мог»: луч вниз, на стол, входил в область
		// стула сверху и упирался в неё)
		if (_сиденье is not null && IsInstanceValid(_сиденье))
			_луч.RemoveException(_сиденье);
		_сиденье = сиденье;
		if (сиденье is not null)
			_луч.AddException(сиденье);
		var от = new Vector2(на.X - GlobalPosition.X, на.Z - GlobalPosition.Z);
		// лавочка — лицом во двор, а не туда, откуда подошёл (вечер 02.12)
		if (лицом is { } л)
			от = new Vector2(-л.X, -л.Z);
		CollisionMask &= ~Хранилище.СЛОЙ_МЕБЕЛИ;
		GlobalPosition = new Vector3(на.X, GlobalPosition.Y, на.Z);
		// подошёл и сел — лицом туда, откуда подходил
		if (от.Length() > 0.05f)
			Rotation = new Vector3(0, Mathf.Atan2(от.X, от.Y), 0);
		Прямо();
		Сидит = true;
		_глаза_низ = ГЛАЗА_СИДЯ;
		_где_сел = GlobalPosition;
	}

	/// <summary>Лечь на спину там, где стоит: глаза у земли, взгляд вверх.</summary>
	public void Лечь()
	{
		Сесть(GlobalPosition);
		Лежит = true;
		_глаза_низ = ГЛАЗА_ЛЁЖА;
		if (_глаза is not null)
			_глаза.Rotation = new Vector3(1.2f, 0, 0);
	}

	/// <summary>Встать (шаг, бег, или узел — пролог, новая жизнь): туда, откуда сел,
	/// если с тех пор не переносили.</summary>
	public void Встать()
	{
		if (!Сидит)
			return;
		bool на_месте = new Vector2(GlobalPosition.X - _где_сел.X, GlobalPosition.Z - _где_сел.Z).Length() < 0.3f;
		// встал из снега сам (не перенесли) — в сугробе остаётся отпечаток (вечер 02.12)
		if (Лежит && на_месте)
			Мир.Отлежали?.Invoke(_где_сел, GlobalRotation.Y);
		Сидит = false;
		Лежит = false;
		Глядеть_на = null;
		if (_сиденье is not null && IsInstanceValid(_сиденье))
			_луч.RemoveException(_сиденье);
		_сиденье = null;
		CollisionMask |= Хранилище.СЛОЙ_МЕБЕЛИ;
		if (_встать_на is { } где && на_месте)
			GlobalPosition = new Vector3(где.X, GlobalPosition.Y, где.Z);
		_встать_на = null;
	}

	[Export] public float Чувствительность { get; set; } = 0.0022f;

	/// <summary>Множитель к чувствительности и инверсия взгляда по вертикали —
	/// из настроек (Esc).</summary>
	public float Множитель_мыши { get; set; } = 1f;
	public bool Инверсия_мыши { get; set; }

	private Camera3D _глаза = null!;
	private double _часы;

	/// <summary>Насколько плохо телу: замедляет и качает взгляд.
	/// Ставится корневым узлом из `Подача.Видно`.</summary>
	public double Дрожь { get; set; }

	/// <summary>Замедление от усталости и холода (ГДД 23).</summary>
	public double Тяжесть { get; set; }

	/// <summary>Ходить и вертеть головой можно, только когда не открыт
	/// ни один экран.</summary>
	public bool Свободен { get; set; } = true;

	/// <summary>
	/// Скован: экран не открыт, но ни шагу, ни поворота головы — идёт долгое
	/// дело (взлом, обыск), героя держат или он без сознания. Мышь при этом
	/// остаётся захваченной: камера и дело за неё не спорят, потому что
	/// камера стоит (задание автора, п. 5). Прицел остаётся на вещи, и дело
	/// не срывается оттого, что рука дрогнула.
	/// </summary>
	public bool Скован { get; set; }

	/// <summary>На что смотрит — квартира под прицелом или ничего.</summary>
	public int? Перед_дверью { get; private set; }

	/// <summary>Смотрит ли на входную дверь подъезда.</summary>
	public bool Перед_выходом { get; private set; }

	/// <summary>Перед человеком на площадке — его id. Это не дверь: он может
	/// стоять у чужой, и номер его квартиры герою не виден (автор, 30.11.2026).</summary>
	public string? Перед_соседом { get; private set; }

	/// <summary>Человек дальше руки, но в прямой видимости (до
	/// `Беседы.ОКЛИКНУТЬ_ДАЛЬШЕ`), — его id: окликнуть (`ДомУзел.Окликнуть`).
	/// Только когда в руку луч не упёрся ни во что, с чем есть дело.</summary>
	public string? Окликнуть { get; private set; }

	/// <summary>Во что упёрся луч прицела — имя узла и расстояние (пробы:
	/// что заслоняет человека, когда прицел пуст).</summary>
	public string Под_лучом => _луч.IsColliding() && _луч.GetCollider() is Node узел
		? $"{узел.Name} в {_глаза.GlobalPosition.DistanceTo(_луч.GetCollisionPoint()):0.00} м"
		: "ничего";

	/// <summary>На какой предмет смотрит: замок, ящик, дверь погреба, верстак.
	/// Кладовые — гаражи и погреба — говорят только предметами.</summary>
	public Предмет? Перед_предметом { get; private set; }

	/// <summary>Обо что упёрся в этом кадре — имя узла, если упёрся.
	///
	/// Заведено потому, что трижды за перенос «герой не идёт» разбиралось
	/// по кадрам и трижды неверно, а `GetSlideCollision` называл виновника
	/// с первого раза. Читается при включённой слежке.</summary>
	public string Помеха { get; private set; } = "";

	public Camera3D глаза => _глаза;

	/// <summary>Что в руках — у камеры справа внизу (задание автора, п. 22).
	/// Тот же узел, что у фигур соседей (`Руки3D`).</summary>
	public Руки3D руки { get; private set; } = null!;

	/// <summary>Движения руки: достать, убрать, бить по замку, шаг (п. 21).</summary>
	public Аниматор аниматор { get; private set; } = null!;

	/// <summary>Идёт ли: для шага в аниматоре.</summary>
	public bool Идёт => IsOnFloor() && new Vector2(Velocity.X, Velocity.Z).Length() > 0.3f;

	/// <summary>Как звучат шаги: разброс высоты и шанс скрипа досок.
	/// Ставятся до того, как герой встал в мир.</summary>
	public float Разброс_шагов { get; set; } = 0.03f;
	public float Скрип_шагов { get; set; } = 0.08f;

	private Node3D _ноша = null!;
	private int _нога_следа;
	private int _снег_на_подошвах;
	private CpuParticles3D _пар = null!;
	private double _до_вдоха;

	/// <summary>Холодно — изо рта пар (ГДД 23: «дыхание»; ночь 30.11, блок 36).
	/// Решает узел: на улице, в метель — и в подъезде, дома — по градусам.</summary>
	public bool Пар { get; set; }

	/// <summary>
	/// Облачко выдоха: у героя — у камеры, у соседа — у лица (`Сосед3D`).
	///
	/// Первая версия (блок 36) выпускала половину облачка разом в одной точке
	/// в полуметре перед глазами: в первый миг выдоха посреди кадра вставал
	/// плотный круг (автор 30.11: «чёрная окружность перед экраном»), а на ходу
	/// герой догонял облачко и проходил сквозь него. Теперь выдох тянется
	/// (частицы выходят за полсекунды, из шарика, а не из точки), проявляется
	/// из ничего и тает, а ближе полуметра к камере гаснет совсем
	/// (`DistanceFade`): облачко видно впереди и снизу, а не у самых глаз.
	/// </summary>
	public static CpuParticles3D Пар_изо_рта()
	{
		var прозрачность = new Gradient();
		прозрачность.SetColor(0, new Color(1, 1, 1, 0f));
		прозрачность.SetColor(1, new Color(1, 1, 1, 0f));
		прозрачность.AddPoint(0.15f, new Color(1, 1, 1, 0.22f));
		прозрачность.AddPoint(0.45f, new Color(1, 1, 1, 0.12f));
		var рост = new Curve();
		рост.AddPoint(new Vector2(0, 0.6f));
		рост.AddPoint(new Vector2(1, 2.6f));
		return new CpuParticles3D
		{
			Name = "пар",
			Position = new Vector3(0, -0.26f, -0.3f),
			Emitting = false,
			OneShot = true,
			Amount = 10,
			Lifetime = 1.5,
			Explosiveness = 0.35f,
			EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
			EmissionSphereRadius = 0.03f,
			Direction = new Vector3(0, 0.2f, -1),
			Spread = 14,
			InitialVelocityMin = 0.35f,
			InitialVelocityMax = 0.55f,
			DampingMin = 0.25f,
			DampingMax = 0.4f,
			Gravity = new Vector3(0, 0.1f, 0),
			ScaleAmountCurve = рост,
			ColorRamp = прозрачность,
			Mesh = new QuadMesh
			{
				Size = new Vector2(0.07f, 0.07f),
				Material = new StandardMaterial3D
				{
					Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
					BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
					VertexColorUseAsAlbedo = true,
					AlbedoColor = new Color(0.86f, 0.88f, 0.92f),
					AlbedoTexture = Мир.Пятно(),
					ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
					DistanceFadeMode = BaseMaterial3D.DistanceFadeModeEnum.PixelAlpha,
					DistanceFadeMinDistance = 0.3f,
					DistanceFadeMaxDistance = 0.75f,
				},
			},
		};
	}
	private string? _ноша_вид;

	/// <summary>Что несёт в таре (ночь 30.11, блок 32): пакеты, сумка — в левой
	/// руке у края экрана, рюкзак — лямкой на плече; пусто — ничего.</summary>
	public void Ноша(string? тара)
	{
		if (тара == _ноша_вид)
			return;
		_ноша_вид = тара;
		foreach (var н in _ноша.GetChildren())
			н.QueueFree();
		void Брус(Color c, Vector3 размер, Vector3 где, float шерох = 0.8f)
			=> _ноша.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = размер }, Position = где,
				MaterialOverride = new StandardMaterial3D { AlbedoColor = c, Roughness = шерох } });
		switch (тара)
		{
			case "ПАКЕТ":
				Брус(new Color("#d8d8d0"), new Vector3(0.22f, 0.2f, 0.12f), new Vector3(0, -0.1f, 0), 0.4f);
				Брус(new Color("#d8d8d0"), new Vector3(0.02f, 0.12f, 0.02f), new Vector3(-0.06f, 0.05f, 0), 0.4f);
				Брус(new Color("#d8d8d0"), new Vector3(0.02f, 0.12f, 0.02f), new Vector3(0.06f, 0.05f, 0), 0.4f);
				break;
			case "СУМКА":
				Брус(new Color("#4a3426"), new Vector3(0.3f, 0.2f, 0.12f), new Vector3(0, -0.12f, 0), 0.7f);
				Брус(new Color("#2e2018"), new Vector3(0.22f, 0.02f, 0.02f), new Vector3(0, 0.02f, 0), 0.7f);
				break;
			case "РЮКЗАК":
				Брус(new Color("#3a4a36"), new Vector3(0.03f, 0.3f, 0.012f), new Vector3(-0.2f, 0.1f, 0.1f), 0.9f);
				break;
		}
	}

	private MeshInstance3D? _снежок;

	/// <summary>Снежок в руке (вечер 02.12): белый комок справа внизу, пока не брошен
	/// (`ДомУзел.Снежок.cs`).</summary>
	public bool Снежок_в_руке
	{
		get => _снежок is not null;
		set
		{
			if (value == (_снежок is not null))
				return;
			if (!value)
			{
				_снежок!.QueueFree();
				_снежок = null;
				return;
			}
			_снежок = new MeshInstance3D
			{
				Name = "снежок",
				Mesh = new SphereMesh { Radius = 0.045f, Height = 0.09f, RadialSegments = 10, Rings = 6 },
				Position = new Vector3(0.2f, -0.2f, -0.42f),
				MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#e8ecef"), Roughness = 1f },
				CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
			};
			_глаза.AddChild(_снежок);
		}
	}

	/// <summary>По чему он идёт — поверхность тела под ногами.</summary>
	public string Под_ногами { get; private set; } = Поверхность.БЕТОН;

	private Шаги _шаги = null!;

	/// <summary>Снегоступы на ногах — шаги по снегу звучат иначе (`Шаги`).</summary>
	/// <summary>Скрип снега в мороз (`Шаги.Скрип`).</summary>
	public (float высота, float громче) Скрип_снега
	{
		set { if (_шаги is not null) _шаги.Скрип = value; }
	}

	public bool В_снегоступах
	{
		get => _шаги?.В_снегоступах ?? false;
		set { if (_шаги is not null) _шаги.В_снегоступах = value; }
	}
	private float _путь;
	private const float ШАГ_ДЛИНА = 0.85f;     // метров пути на шаг
	private const float ШАГ_БЕГОМ = 1.25f;     // бегом шаг длиннее

	public override void _Ready()
	{
		// Мебель кладовых лежит на своём слое: в неё упираются, но луч
		// сквозь неё видит, иначе коробку на верстаке не выбрать. Створка
		// входной двери и люди — тоже на своих слоях: в сетку ходьбы соседей
		// они не запекаются, а герой в них упирается как прежде.
		CollisionMask = 1 | Хранилище.СЛОЙ_МЕБЕЛИ | Мир.СЛОЙ_ДВЕРЕЙ | Мир.СЛОЙ_ЛЮДЕЙ;

		var форма = new CollisionShape3D
		{
			Shape = new CapsuleShape3D { Height = 1.75f, Radius = 0.3f },
			Position = new Vector3(0, 0.875f, 0),
		};
		AddChild(форма);

		_глаза = new Camera3D
		{
			Position = new Vector3(0, 1.62f, 0),   // рост глаз, не макушки
			Fov = 72,
			Far = 60,
		};
		AddChild(_глаза);

		_луч = new RayCast3D
		{
			TargetPosition = new Vector3(0, 0, -2.2f),  // рука дотянется
			Enabled = true,
			// своя дверь распахнута, и вместо створки в проёме стоит
			// область: тело в нём не пропустило бы человека домой
			CollideWithAreas = true,
			// сосед у двери — та же дверь: луч видит людей, и нетвёрдых тоже
			// (`Мир.СЛОЙ_ВИДНО`: встал, где стоит герой, тронулся рядом на марше)
			CollisionMask = 1 | Мир.СЛОЙ_ЛЮДЕЙ | Мир.СЛОЙ_ВИДНО,
		};
		_глаза.AddChild(_луч);
		// тот же луч, только дальше: человек на марше или через площадку —
		// окликнуть; стены и створки держат его так же
		_луч_даль = new RayCast3D
		{
			TargetPosition = new Vector3(0, 0, -Беседы.ОКЛИКНУТЬ_ДАЛЬШЕ),
			Enabled = true,
			CollideWithAreas = true,
			CollisionMask = 1 | Мир.СЛОЙ_ЛЮДЕЙ | Мир.СЛОЙ_ВИДНО,
		};
		_глаза.AddChild(_луч_даль);

		// руки — справа внизу у камеры: что держит, то и видно
		руки = new Руки3D
		{
			Name = "руки",
			Position = new Vector3(0.28f, -0.30f, -0.50f),
			RotationDegrees = new Vector3(-25, 15, -8),
		};
		_глаза.AddChild(руки);
		// ноша — слева внизу: пакеты и сумка в руке, лямка рюкзака на плече
		_ноша = new Node3D { Name = "ноша", Position = new Vector3(-0.30f, -0.27f, -0.55f), RotationDegrees = new Vector3(-10, -12, 6) };
		_глаза.AddChild(_ноша);
		_пар = Пар_изо_рта();
		_глаза.AddChild(_пар);
		аниматор = new Аниматор { Name = "аниматор", Рука = руки };
		AddChild(аниматор);

		_шаги = new Шаги
		{
			Name = "шаги",
			Разброс = Разброс_шагов,
			СкрипШанс = Скрип_шагов,
		};
		AddChild(_шаги);

		Input.MouseMode = Управление.Захват;
	}

	private RayCast3D _луч = null!;
	private RayCast3D _луч_даль = null!;

	/// <summary>Выпрямить взгляд: не вверх и не в пол. Зовётся, когда
	/// человека ставят на новое место, — иначе он смотрит туда же, куда
	/// смотрел в конце прошлой жизни.</summary>
	public void Прямо()
	{
		if (_глаза is not null)
			_глаза.Rotation = Vector3.Zero;
		_с_захвата = 0;
	}

	/// <summary>Повернуть тело и наклонить глаза к точке — плавно, за кадр
	/// на долю пути (`Глядеть_на`).</summary>
	private void Навести(Vector3 цель, float delta)
	{
		var к = цель - _глаза.GlobalPosition;
		float гор = new Vector2(к.X, к.Z).Length();
		if (гор < 0.05f)
			return;
		float доля = Mathf.Min(1f, delta * 4f);
		Rotation = new Vector3(0, Mathf.LerpAngle(Rotation.Y, Mathf.Atan2(-к.X, -к.Z), доля), 0);
		float наклон = Mathf.Clamp(Mathf.Atan2(к.Y, гор), -1.4f, 1.4f);
		_глаза.Rotation = new Vector3(Mathf.Lerp(_глаза.Rotation.X, наклон, доля), 0, 0);
	}

	/// <summary>
	/// Сколько секунд назад захватили мышь.
	///
	/// Первое движение после захвата — не движение: система уводит курсор
	/// в середину окна, и разница приходит сразу на пол-экрана. Взгляд
	/// от этого разворачивает в потолок, и было это видно каждый раз,
	/// когда игра стартовала не по щелчку в окно.
	/// </summary>
	private double _с_захвата;

	private void Следить_за_захватом(double delta)
	{
		bool взята = Управление.Захвачена;
		_с_захвата = взята ? _с_захвата + delta : 0;
	}

	public override void _UnhandledInput(InputEvent e)
	{
		// Esc мышь здесь больше не отпускает: он открывает настройки
		// (корневой узел), и выйти из игры можно оттуда
		if (e is InputEventMouseMotion м && Свободен && !Скован && _с_захвата > 0.25
			&& Управление.Захвачена)
		{
			float к = Чувствительность * Множитель_мыши;
			RotateY(-м.Relative.X * к);
			_глаза.RotateX((Инверсия_мыши ? 1f : -1f) * м.Relative.Y * к);
			_глаза.Rotation = new Vector3(
				Mathf.Clamp(_глаза.Rotation.X, -1.4f, 1.4f), 0, 0);
		}
	}

	private double _стоит;          // сколько секунд жмут ход, а тело ни с места

	/// <summary>
	/// Застрял: ход жмут, а тело полсекунды не сдвинулось ни на миллиметр,
	/// и сдвинуться некуда ни в одну сторону — капсулу зажала тонкая
	/// двусторонняя форма (порог гаража, 30.09.2026: автор стоял у выхода,
	/// пока не вышел из игры). Тогда — на два сантиметра вверх: этого хватает,
	/// чтобы капсула вышла из формы, а тяжесть вернёт её на пол. Упёрся
	/// в стену — не застрял: назад или вбок путь есть, и ничего не делается.
	/// </summary>
	private void Выбраться(double delta, bool жмут, Vector3 до)
	{
		var сдвиг = GlobalPosition - до;
		if (!жмут || new Vector2(сдвиг.X, сдвиг.Z).Length() > 0.001f)
		{
			_стоит = 0;
			return;
		}
		if ((_стоит += delta) < 0.5)
			return;
		_стоит = 0;
		foreach (var к in new[] { Vector3.Forward, Vector3.Back, Vector3.Left, Vector3.Right })
			if (!TestMove(GlobalTransform, к * 0.05f))
				return;                                // есть куда — не застрял
		GlobalPosition += Vector3.Up * 0.02f;
		GD.Print($"[застрял] {GlobalPosition.X:F2} {GlobalPosition.Y:F2} {GlobalPosition.Z:F2}: "
				 + "сдвинуться некуда ни в одну сторону — поднял на 2 см");
	}

	public override void _PhysicsProcess(double delta)
	{
		// выдох: раз в три с лишним секунды, запыхался — чаще
		_до_вдоха -= delta;
		if (Пар && _до_вдоха <= 0 && IsInstanceValid(_пар))
		{
			_пар.Restart();
			_до_вдоха = (Тяжесть > 0.5f || Бежит ? 1.6 : 3.2) + GD.Randf() * 0.8;
		}
		_часы += delta;
		Следить_за_захватом(delta);

		var v = Velocity;
		v.Y -= 12.0f * (float)delta;                   // тяжесть

		var куда = Vector2.Zero;
		if (Свободен && !Скован)
		{
			if (Управление.Зажато(Клавиши.ВПЕРЁД)) куда.Y -= 1;
			if (Управление.Зажато(Клавиши.НАЗАД)) куда.Y += 1;
			if (Управление.Зажато(Клавиши.ВЛЕВО)) куда.X -= 1;
			if (Управление.Зажато(Клавиши.ВПРАВО)) куда.X += 1;
			if (Проба_вперёд > 0)
			{
				Проба_вперёд -= delta;
				куда.Y -= 1;
			}
			куда = куда.Normalized();
			// сидит — первый шаг поднимает, но в этот кадр ещё не идёт
			if (Сидит && куда != Vector2.Zero)
				Встать();
			// перенесли (лёг у постели, новая жизнь) — уже не сидит
			if (Сидит && new Vector2(GlobalPosition.X - _где_сел.X, GlobalPosition.Z - _где_сел.Z).Length() > 0.3f)
				Встать();
			if (Сидит || _сидя > 0.3f)
				куда = Vector2.Zero;

			// замёрзший и усталый идёт медленнее — это и есть «замедление»
			float скорость = Шаг * (float)(1.0 - 0.45 * Тяжесть);
			Бежит = куда != Vector2.Zero && Управление.Зажато(Клавиши.БЕГ);
			if (Бежит)
				скорость *= Mathf.Lerp(Бег, 1.25f, Mathf.Clamp((float)Тяжесть, 0f, 1f));
			var шаг = (Transform.Basis * new Vector3(куда.X, 0, куда.Y))
					  .Normalized() * скорость;
			v.X = шаг.X;
			v.Z = шаг.Z;
		}
		else if (_ведут is not null && Свободен)
		{
			// шаг сценария «вести»: идёт сам; экран открыт — стоит и ждёт
			var шаг = Ведут_кадр((float)delta);
			v.X = шаг.X;
			v.Z = шаг.Z;
			Бежит = _ведут_бегом && шаг != Vector3.Zero;
		}
		else
		{
			v.X = 0;
			v.Z = 0;
			Бежит = false;
		}
		// бегом взгляд чуть шире — скорость чувствуется
		_глаза.Fov = Mathf.Lerp(_глаза.Fov, Бежит ? 77f : 72f, 1f - Mathf.Exp(-6f * (float)delta));

		Velocity = v;
		UpDirection = Vector3.Up;
		FloorMaxAngle = Mathf.DegToRad(60);            // по ступеням лезем сами
		var до = GlobalPosition;
		MoveAndSlide();

		// Пол под ногами — тоже касание, и в списке он всегда. Помеха —
		// это то, что стоит поперёк: у него нормаль почти горизонтальна.
		Помеха = "";
		for (int i = 0; i < GetSlideCollisionCount(); i++)
		{
			var с = GetSlideCollision(i);
			if (Mathf.Abs(с.GetNormal().Y) > 0.7f)
			{
				Под_ногами = Поверхность.Чья(с.GetCollider());
				continue;
			}
			if (с.GetCollider() is Node кто)
				Помеха = Помеха.Length == 0 ? кто.Name.ToString()
										   : Помеха + "," + кто.Name;
		}

		Выбраться(delta, куда != Vector2.Zero || Ведут, до);

		// шаг — на каждые ШАГ_ДЛИНА пути по полу; тронулся — первый почти сразу
		float по_земле = new Vector2(Velocity.X, Velocity.Z).Length();
		if (IsOnFloor() && по_земле > 0.3f)
		{
			_путь += по_земле * (float)delta;
			float длина = Бежит ? ШАГ_БЕГОМ : ШАГ_ДЛИНА;
			if (_путь >= длина)
			{
				_путь -= длина;
				_шаги.Шагнуть(Под_ногами);
				// след на снегу (`Мир.Следы`)
				if (Под_ногами == Поверхность.СНЕГ)
				{
					Мир.Наступили?.Invoke(GlobalPosition, GlobalRotation.Y, _нога_следа ^= 1);
					_снег_на_подошвах = Мир.МОКРЫХ_ШАГОВ;
				}
				// вошёл со снега — несколько мокрых шагов по полу (блок 45)
				else if (_снег_на_подошвах > 0 && Мир.В_секции(GlobalPosition))
				{
					_снег_на_подошвах--;
					Мир.Наследили?.Invoke(GlobalPosition, GlobalRotation.Y, _нога_следа ^= 1);
				}
			}
		}
		else
			_путь = ШАГ_ДЛИНА * 0.7f;

		// взгляд качает от холода и паники: мелко и медленно, не тряской
		float кач = (float)Дрожь * 0.012f;
		_сидя = Mathf.MoveToward(_сидя, Сидит ? 1f : 0f, (float)delta * 2.5f);
		float глаза = Mathf.Lerp(ГЛАЗА, _глаза_низ, Mathf.SmoothStep(0f, 1f, _сидя));
		_глаза.Position = new Vector3(
			Mathf.Sin((float)_часы * 1.7f) * кач,
			глаза + Mathf.Sin((float)_часы * 2.3f) * кач,
			0);
		if (Глядеть_на is { } цель && Скован)
			Навести(цель, (float)delta);

		Перед_дверью = null;
		Перед_выходом = false;
		Перед_предметом = null;
		Перед_соседом = null;
		if (_луч.IsColliding() && _луч.GetCollider() is Предмет предмет)
			Перед_предметом = предмет;
		else if (_луч.IsColliding() && _луч.GetCollider() is Node узел)
		{
			// «дверь6» — дверь, «дверь6_валя» — Валя у шестой двери, «сосед_валя_идёт» —
			// на лестнице, «двор_валя» — во дворе (`Дом.Экран.Прицел`, просьба автора 03.12:
			// «NPC на лестнице не был кликабельным» — луч знал только того, кто у двери)
			var что = Прицел.Разобрать(узел.Name.ToString());
			Перед_соседом = что.сосед;
			Перед_дверью = что.дверь;
			Перед_выходом = что.выход;
		}
		// дальше руки — только человек (просьба автора 03.12: идущего по маршу
		// лучом в 2.2 м не догнать): позвать издали
		Окликнуть = null;
		if (Перед_предметом is null && Перед_соседом is null && Перед_дверью is null && !Перед_выходом
			&& _луч_даль.IsColliding() && _луч_даль.GetCollider() is Node даль && даль is not Предмет)
			Окликнуть = Прицел.Разобрать(даль.Name.ToString()).сосед;
	}
}
