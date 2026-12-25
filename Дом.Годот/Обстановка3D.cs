// Воздух подъезда (ГДД 23): туман, снег, свет.
//
// «Туман и снег как главные визуальные инструменты» — здесь они настоящие,
// объёмные, а не белая плёнка поверх картинки: туман стоит в воздухе
// и глотает лестницу, снег летит за окном и во дворе.
//
// Всё три числа приходят из `Дом.Экран.Подача` и, значит, из симуляции:
// в буран туман гуще, в затишье виднее, а свет гаснет вместе с домом.
// Ни одно не выставлено на глаз в сцене.
//
// Мягкое освещение из ГДД 23 здесь — это отсутствие солнца: в метель
// за окном нет ни теней, ни направления, только ровный серый свет.

using Godot;
using Дом.Экран;

namespace Дом.Годот;

public partial class Обстановка3D : Node3D
{
	private WorldEnvironment _среда = null!;
	private Godot.Environment _воздух = null!;
	private GpuParticles3D _снег = null!;
	private DirectionalLight3D _небо = null!;

	public override void _Ready()
	{
		_небо_вещество = new ShaderMaterial { Shader = new Shader { Code = НЕБО } };
		_воздух = new Godot.Environment
		{
			BackgroundMode = Godot.Environment.BGMode.Sky,
			Sky = new Sky
			{
				SkyMaterial = _небо_вещество,
				RadianceSize = Sky.RadianceSizeEnum.Size64,
			},
			BackgroundColor = new Color("#20242a"),
			AmbientLightSource = Godot.Environment.AmbientSource.Color,
			AmbientLightColor = new Color("#5a6068"),
			AmbientLightEnergy = 0.30f,
			FogEnabled = true,
			FogLightColor = new Color("#4a5058"),
			FogDensity = 0.012f,
			FogSkyAffect = 0.3f,
			TonemapMode = Godot.Environment.ToneMapper.Filmic,
		};
		Небо_заново();
		_среда = new WorldEnvironment { Environment = _воздух };
		AddChild(_среда);

		// ровный свет без солнца: в метель теней не бывает
		_небо = new DirectionalLight3D
		{
			LightColor = СВЕТ_МЕТЕЛИ,
			LightEnergy = 0.18f,
			RotationDegrees = ТЕНЕЙ_НЕТ,
			ShadowEnabled = false,
		};
		AddChild(_небо);

		_снег = Снег();
		AddChild(_снег);
	}

	/// <summary>
	/// Снег: частицы, а не шейдер.
	///
	/// На плоском экране снег можно было нарисовать шумом, и так оно
	/// и было сделано в первой, панельной версии. В объёме нельзя:
	/// снег должен лететь мимо, а не по стеклу, — иначе он читается
	/// как грязь на камере.
	/// </summary>
	private static GpuParticles3D Снег()
	{
		var вещество = new ParticleProcessMaterial
		{
			EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
			EmissionBoxExtents = new Vector3(12, 1, 8),
			Direction = new Vector3(0.3f, -1, 0.1f),
			Spread = 12,
			Gravity = new Vector3(0, -1.6f, 0),
			InitialVelocityMin = 0.8f,
			InitialVelocityMax = 1.8f,
			ScaleMin = 0.5f,
			ScaleMax = 1.4f,
		};
		// Снежинка проявляется и гаснет, а не возникает и не исчезает разом:
		// новая выскакивала посреди окна целиком, и это было видно
		// (автор, 29.11.2026). Под крышей — гаснет на касании (`Укрыть`).
		var проявление = new Gradient();
		проявление.SetColor(0, new Color(1, 1, 1, 0));
		проявление.SetColor(1, new Color(1, 1, 1, 0));
		проявление.AddPoint(0.12f, Colors.White);
		проявление.AddPoint(0.85f, Colors.White);
		вещество.ColorRamp = new GradientTexture1D { Gradient = проявление };
		вещество.CollisionMode = ParticleProcessMaterial.CollisionModeEnum.HideOnContact;
		var зерно = new QuadMesh { Size = new Vector2(0.045f, 0.045f) };
		зерно.Material = new StandardMaterial3D
		{
			VertexColorUseAsAlbedo = true,
			AlbedoColor = new Color(1, 1, 1, 0.85f),
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
		};
		return new GpuParticles3D
		{
			Amount = 3000,
			Lifetime = 7.0,
			ProcessMaterial = вещество,
			DrawPass1 = зерно,
			Position = new Vector3(0, 9, 0),
			Emitting = true,
			Name = "снег",
			// Рамка видимости по умолчанию — восемь метров, а снег идёт
			// в коробке 24 на 16 и падает метров на двенадцать: стоило
			// рамке уйти из кадра, пропадал весь снег разом
			VisibilityAabb = new Aabb(new Vector3(-14, -16, -10), new Vector3(28, 20, 20)),
			CollisionBaseSize = 0.03f,
		};
	}

	/// <summary>
	/// Держать метель за окном на высоте героя.
	///
	/// Точку считает `Мир.Снаружи`, и это важнее, чем кажется: частицы
	/// ни с чем не сталкиваются, и снег, поставленный «около героя»,
	/// идёт внутри подъезда — сквозь стены, потолок и самого человека.
	/// Снаружи он виден только в окно, и ровно так и задумано (ГДД 23).
	/// </summary>
	public void Следом(Vector3 где) => _снег.Position = где;

	/// <summary>Мир встал — хлопья не летят: вместо них висящие (`Мир.Замер.cs`).</summary>
	public void Снег_виден(bool да) => _снег.Visible = да;

	private (float пелена, float облака, float туман, float свет, float солнце, float час)? _до_сна;

	/// <summary>Снится, что метель кончилась (`ДомУзел.СонНаяву.cs`): ясное небо и низкое
	/// солнце прямо в окно, что смотрит в сторону <paramref name="наружу"/>; null — проснулся,
	/// всё как было.</summary>
	public void Солнце_во_сне(Vector3? наружу)
	{
		if (наружу is not { } н)
		{
			if (_до_сна is not { } было)
				return;
			(_пелена, _облака, _туман, _свет, _солнце, _час) = было;
			_до_сна = null;
			_небо.RotationDegrees = ТЕНЕЙ_НЕТ;
			_небо.LightColor = СВЕТ_МЕТЕЛИ;
			_небо.ShadowEnabled = false;
			_небо_вещество.SetShaderParameter("dream", 0f);
			_снег.Visible = true;
			_воздух.AmbientLightEnergy = _свет * (_улица ? 1.6f : 1.0f);
			_воздух.FogSkyAffect = 0.2f + 0.8f * _пелена;
			Плотность_тумана();
			float час = _час;
			_час = -9f;                 // ночь пересчитать заново
			Час(час);
			return;
		}
		_до_сна ??= (_пелена, _облака, _туман, _свет, _солнце, _час);
		_снег.Visible = false;
		(_пелена, _облака, _туман, _свет) = (0f, 0.16f, 0.0015f, 0.42f);
		Час(12);
		_солнце = 2.6f;
		_воздух.AmbientLightEnergy = _свет;
		_воздух.FogSkyAffect = 0.05f;
		Плотность_тумана();
		Небо_заново();
		var к_солнцу = К_солнцу_сна(н);
		_небо_вещество.SetShaderParameter("sun_dir", к_солнцу);
		_небо_вещество.SetShaderParameter("dream", 1f);
		_небо.LookAtFromPosition(Vector3.Zero, -к_солнцу, Vector3.Up);
		_небо.LightColor = new Color("#ffe2b0");
		_небо.ShadowEnabled = true;
	}

	/// <summary>Где во сне солнце: чуть сбоку от окна и над крышей дома напротив
	/// (до неё от третьего этажа градусов двадцать два).</summary>
	public static Vector3 К_солнцу_сна(Vector3 наружу)
		=> (наружу.Rotated(Vector3.Up, Mathf.DegToRad(3f)) + Vector3.Up * Mathf.Tan(Mathf.DegToRad(25f))).Normalized();

	private static readonly Vector3 ТЕНЕЙ_НЕТ = new(-62, 34, 0);
	private static readonly Color СВЕТ_МЕТЕЛИ = new("#8a94a0");

	private readonly List<GpuParticlesCollisionBox3D> _крыши = new();

	/// <summary>
	/// Где снег гаснет: дом и гаражи — твёрдые коробки, частица на касании
	/// исчезает (`HideOnContact`). Без этого метель, поставленная за окном
	/// (`Мир.Снаружи`), заносила снег в комнаты: частицы ни с чем
	/// не сталкиваются, если им не дать, с чем.
	/// </summary>
	public void Укрыть(IEnumerable<Aabb> где)
	{
		foreach (var к in _крыши)
			к.QueueFree();
		_крыши.Clear();
		foreach (var а in где)
		{
			var к = new GpuParticlesCollisionBox3D { Position = а.GetCenter(), Size = а.Size };
			AddChild(к);
			_крыши.Add(к);
		}
	}

	/// <summary>
	/// Он вышел во двор или вернулся.
	///
	/// В подъезде туман глотает дальний конец лестницы. На дворе он
	/// глотает двор: в буран дальше десятка шагов не видно ничего,
	/// и ровно поэтому за сугробами не надо рисовать город. Плотность
	/// та же, что и была, помноженная, — иначе затишье и буран снаружи
	/// перестали бы отличаться друг от друга.
	/// </summary>
	public void НаУлице(bool да)
	{
		if (_улица == да)
			return;
		_улица = да;
		Плотность_тумана();
		_воздух.AmbientLightEnergy = _свет * (да ? 1.6f : 1.0f);
	}

	private bool _улица;
	private float _туман = 0.012f;
	private float _свет = 0.30f;
	private float _дым;          // гарь от горящего соседнего подъезда: 0 — нет, 1 — стеной
	private float _дым_неба;     // с какой гарью небо и туман перекрашены последний раз

	/// <summary>
	/// Гарь от горящего соседнего подъезда (план ночи 03.12, блок 7б): туман
	/// гуще и бурее. Силу решает узел (`ДомУзел.Дым_кадр`): в подъезде выше
	/// этаж — гуще (дым идёт вверх), дома меньше, назавтра — остатки. Небо
	/// перекрашивается, только когда гарь ушла заметно: оно пересчитывает
	/// отражения, и делать это каждый кадр незачем.
	/// </summary>
	public void Дым(float сила)
	{
		сила = Mathf.Clamp(сила, 0f, 1f);
		if (Mathf.Abs(сила - _дым) < 0.002f && !(сила == 0f && _дым != 0f))
			return;
		_дым = сила;
		Плотность_тумана();
		if (Mathf.Abs(сила - _дым_неба) > 0.03f || (сила == 0f && _дым_неба != 0f))
		{
			_дым_неба = сила;
			Небо_заново();
		}
	}

	/// <summary>Плотность тумана: погода, улица (во дворе он глотает двор)
	/// и гарь — одним правилом, чтобы ни одно не затирало другое.</summary>
	private void Плотность_тумана()
		=> _воздух.FogDensity = _туман * (_улица ? 3.4f : 1.0f) * (1f + 3f * _дым);

	/// <summary>Сколько метёт сейчас (0..1, как `Обстановка.снег`) — миру: задувает
	/// ли в открытую дверь подъезда (ночь 11.12).</summary>
	public float Метёт { get; private set; }

	private (double туман, double снег) _погода = (0.1, 0.08);
	/// <summary>Что за окном сейчас — для сценок у окна (час и погода те же, что у неба).</summary>
	public Дом.Экран.УлицаСейчас За_окном => Дом.Экран.УлицаСейчас.Каким(_час, _погода.туман, _погода.снег);

	public void Обновить(Обстановка что)
	{
		Метёт = (float)Mathf.Clamp(что.снег, 0.0, 1.0);
		_погода = (что.туман, что.снег);
		// туман в буран глотает лестницу, в затишье видно до конца
		// Туман в подъезде съедает дальний конец лестницы, а не руки.
		// Первый заход дал плотность вдесятеро больше нужной, и весь
		// экран был ровно белый — ни стен, ни дверей
		_туман = (float)(0.004 + что.туман * 0.012);
		Плотность_тумана();
		_цвет_тумана = new Color("#3a4048").Lerp(
			new Color("#6a7078"), (float)что.свет);

		// свет: гаснет вместе с домом
		// Нижний предел — не «сколько света в буран», а «сколько нужно,
		// чтобы видеть комнату без окна». Прихожая и коридор внутренние,
		// и при 0.10 в них было черно: играть нельзя, а темнота ничего
		// не рассказывает — она просто мешает.
		_свет = (float)(0.17 + 0.22 * что.свет);
		_воздух.AmbientLightEnergy = _свет * (_улица ? 1.6f : 1.0f);
		_солнце = (float)(0.05 + 0.15 * что.свет);

		_снег.AmountRatio = (float)Mathf.Clamp(что.снег, 0.05, 1.0);

		// небо: в затишье и до метели — облака с просветами, в буран —
		// ровная пелена, и туман застилает его целиком
		_пелена = (float)Mathf.Clamp(что.туман * 0.9 + что.снег * 0.5, 0.0, 1.0);
		_облака = (float)Mathf.Clamp(0.5 + что.снег * 0.7, 0.0, 1.0);
		_воздух.FogSkyAffect = 0.2f + 0.8f * _пелена;
		Небо_заново();
	}

	// ------------------------------------------------------------ небо

	private ShaderMaterial _небо_вещество = null!;
	private float _пелена = 0.15f;      // 0 — чистое небо, 1 — метель стеной
	private float _облака = 0.55f;      // сколько неба закрыто облаками
	private float _ночь;                // 0 — день, 1 — ночь
	/// <summary>Насколько за окном ночь: 0 — день, 1 — ночь.</summary>
	public float Ночь => _ночь;
	private float _час = 12f;
	private float _солнце = 0.18f;      // ровный свет дня — к ночи гаснет
	private Color _цвет_тумана = new("#4a5058");   // днём; ночью — темнее

	/// <summary>
	/// Который час у героя — небо по нему: зимний день короткий, светло
	/// с восьми до пяти, солнце низко на юге, ночью темно и в просветах
	/// звёзды. Зовётся каждый кадр — перекрашивается, только когда
	/// время ушло заметно: небо пересчитывает отражения, и делать это
	/// каждый кадр незачем.
	/// </summary>
	public void Час(double час)
	{
		float ч = (float)(((час % 24) + 24) % 24);
		if (Mathf.Abs(ч - _час) < 0.05f)
			return;
		_час = ч;
		_ночь = (float)Дом.Экран.УлицаСейчас.Ночь(ч);
		Небо_заново();
	}

	/// <summary>Число неба — в шейдер; свет без солнца гаснет к ночи.</summary>
	private void Небо_заново()
	{
		// солнце идёт с востока на запад низко над горизонтом: в полдень
		// градусов двенадцать, на рассвете и закате — у самой земли
		float доля = Mathf.Clamp((_час - 8f) / 9f, 0f, 1f);
		float азимут = Mathf.Lerp(-70f, 70f, доля);
		float высота = Mathf.Max(-4f, Mathf.Sin(доля * Mathf.Pi) * 12f);
		var к_солнцу = new Vector3(Mathf.Sin(Mathf.DegToRad(азимут)), 0, -Mathf.Cos(Mathf.DegToRad(азимут)))
			.Normalized() * Mathf.Cos(Mathf.DegToRad(высота));
		к_солнцу.Y = Mathf.Sin(Mathf.DegToRad(высота));
		_небо_вещество.SetShaderParameter("sun_dir", к_солнцу);
		// закат розовит горизонт, к ночи небо уходит в синюю темноту
		float закат = (float)Дом.Экран.УлицаСейчас.Закат(_час);
		_небо_вещество.SetShaderParameter("dusk", закат);
		_небо_вещество.SetShaderParameter("night", _ночь);
		_небо_вещество.SetShaderParameter("cover", _облака);
		_небо_вещество.SetShaderParameter("veil", _пелена);
		// Туман к ночи темнеет вместе с небом, на закате теплеет. Иначе
		// он остаётся дневным серым и ночью высветляет и небо, и двор:
		// первая проба дала в девять вечера сиреневые сумерки.
		var туман = _цвет_тумана.Lerp(new Color("#8a6a62"), закат * 0.3f);
		туман = туман.Lerp(new Color("#5c5249"), _дым_неба * 0.6f);   // гарь буреет
		_воздух.FogLightColor = туман.Lerp(new Color("#0c1018"), _ночь * 0.8f);
		// горизонт тянется к цвету тумана, чтобы край неба не резал
		_небо_вещество.SetShaderParameter("fog_color", _воздух.FogLightColor);
		if (_небо is not null)
			_небо.LightEnergy = _солнце * (1f - 0.7f * _ночь);
	}

	/// <summary>
	/// Небо — шейдером, без картинки: зимнее, низкое, в облаках. Облака —
	/// шум, спроецированный на купол; солнце — размытое пятно сквозь
	/// пелену; ночью — тёмно-синее, со звёздами в просветах. Ничто
	/// не движется во времени — небо пересчитывается, только когда
	/// меняются погода или час (`Час`).
	/// </summary>
	private const string НЕБО = @"
shader_type sky;

uniform vec3 top_color : source_color = vec3(0.40, 0.48, 0.58);
uniform vec3 horizon_color : source_color = vec3(0.74, 0.77, 0.80);
uniform vec3 ground_color : source_color = vec3(0.50, 0.52, 0.55);
uniform vec3 cloud_color : source_color = vec3(0.78, 0.80, 0.83);
uniform vec3 fog_color : source_color = vec3(0.42, 0.46, 0.50);
uniform vec3 sun_color : source_color = vec3(1.0, 0.86, 0.70);
uniform vec3 sun_dir = vec3(0.0, 0.2, -1.0);
uniform float cover = 0.55;
uniform float veil = 0.15;
uniform float night = 0.0;
uniform float dusk = 0.0;
uniform float dream = 0.0;      // снится, что метель кончилась: небо синее, солнце в полную силу

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float hash3(vec3 p) {
	p = fract(p * 0.3183099 + 0.1);
	p *= 17.0;
	return fract(p.x * p.y * p.z * (p.x + p.y + p.z));
}
float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
			   mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}
float fbm(vec2 p) {
	float v = 0.0;
	float a = 0.5;
	for (int k = 0; k < 5; k++) { v += a * noise(p); p = p * 2.03 + vec2(1.7, 9.2); a *= 0.5; }
	return v;
}

void sky() {
	vec3 d = EYEDIR;
	float h = d.y;
	vec3 sd = normalize(sun_dir);
	float s = max(dot(d, sd), 0.0);

	vec3 horizon = mix(horizon_color, vec3(0.90, 0.62, 0.52), dusk * 0.8);
	vec3 col = mix(horizon, top_color, smoothstep(0.0, 0.55, h));
	if (h < 0.0)
		col = mix(horizon, ground_color, smoothstep(0.0, 0.12, -h));
	col += sun_color * (pow(s, 6.0) * 0.18 + pow(s, 400.0) * 0.9) * (1.0 - cover * 0.6);

	float clouds = 0.0;
	if (h > 0.0) {
		vec2 uv = d.xz / (h + 0.12) * 1.3;
		float c = fbm(uv);
		clouds = smoothstep(1.0 - cover - 0.1, 1.0 - cover + 0.3, c) * smoothstep(0.0, 0.1, h);
		vec3 cc = cloud_color * (0.78 + 0.3 * fbm(uv * 2.3 + 4.0));
		cc = mix(cc, vec3(0.90, 0.72, 0.62), dusk * 0.35);
		cc += sun_color * pow(s, 5.0) * 0.12;
		col = mix(col, cc, clouds);
	}

	if (dream > 0.0) {
		vec3 blue = mix(vec3(0.21, 0.37, 0.53), vec3(0.06, 0.19, 0.45), smoothstep(0.0, 0.7, h));
		blue = mix(blue, vec3(0.62, 0.66, 0.68), clouds * 0.7);
		blue += vec3(1.0, 0.90, 0.66) * (pow(s, 60.0) * 0.12 + pow(s, 500.0) * 0.45);
		blue = mix(blue, vec3(1.6, 1.5, 1.25), smoothstep(0.9985, 0.9990, s));
		col = mix(col, blue, dream);
	}
	col = mix(col, mix(horizon, fog_color, 0.5), veil);
	col *= mix(1.0, 0.07, night);
	col += vec3(0.01, 0.015, 0.035) * night;
	if (h > 0.0) {
		// звёзды — по ячейкам самого направления, в объёме: прежде сетка
		// лежала на плоскости, проекция тянула её к горизонту, и звёзды
		// выстраивались строчками (автор, 29.11). В ячейке звезда сидит
		// не в середине, а со случайным сдвигом, и яркость у каждой своя
		vec3 p = d * 90.0;
		vec3 cell = floor(p);
		vec3 off = vec3(hash3(cell + 7.1), hash3(cell + 13.7), hash3(cell + 29.3)) - 0.5;
		float r = length(fract(p) - 0.5 - off * 0.6);
		float star = step(0.986, hash3(cell)) * smoothstep(0.22, 0.04, r);
		star *= 0.35 + 0.65 * hash3(cell + 3.3);
		col += vec3(0.85, 0.88, 1.0) * star * night * (1.0 - clouds) * (1.0 - veil) * smoothstep(0.05, 0.3, h);
		// луна (ночь 30.11): диск с пятнами морей и ореол; за облаками
		// и в пелене метели тонет, как звёзды, но ореол пробивается сквозь тонкие
		vec3 md = normalize(vec3(-0.55, 0.42, -0.62));   // над двором: видно и из окна героя
		float m = dot(d, md);
		float disc = smoothstep(0.99935, 0.99955, m);
		float seas = fbm((d.xz - md.xz) * 900.0) * 0.35;
		vec3 moon = vec3(0.92, 0.92, 0.86) * (1.0 - seas) * disc;
		float glow = pow(max(m, 0.0), 300.0) * 0.18;
		col += (moon * (1.0 - clouds * 0.9) + vec3(0.6, 0.65, 0.75) * glow * (1.0 - clouds * 0.5)) * night * (1.0 - veil);
	}
	COLOR = col;
}
";
}
