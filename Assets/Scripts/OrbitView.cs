using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class OrbitView : MonoBehaviour
{
    private const double MoonOrbitKm = 384400;
    private const double spaceShip1Km = 162200;
    private const double spaceShip2Km = 223300;

    private const double SceneUnitsPerKm = 4.0 / MoonOrbitKm;
    private const float UiScale = 1.5f;

    [SerializeField] private Transform sunModel;
    [SerializeField] private Transform mercuryModel;
    [SerializeField] private Transform venusModel;
    [SerializeField] private Transform marsModel;
    [SerializeField] private Transform jupiterModel;
    [SerializeField] private Transform saturnModel;
    [SerializeField] private Transform uranusModel;
    [SerializeField] private Transform neptuneModel;
    [SerializeField] private Transform earthModel;
    [SerializeField] private Transform moonModel;
    [SerializeField] private Transform SpaseShip1_blue;
    [SerializeField] private Transform SpaseShip2_red;
    [SerializeField] private float simulatedSecondsPerSecond = 5000000f;

    [SerializeField] private double maxOzhidanieSek = 1500000;
    [SerializeField] private double maxPerehodSek = 900000;
    [SerializeField] private double stepSek = 300;

    private SimulationSession _seans;
    private MainWindow _window;
    private OrbBody _selectedBody;
    private Orbit _selectedOrbit;
    private Orbit _ship1StartOrbit;
    private Orbit _ship2StartOrbit;
    private Transform _flyLineObject;
    private LineRenderer _flyLine;
    private Material _flyMaterial;
    private bool _flyDirty;
    private readonly List<Vector3> _flyPoints = new List<Vector3>();
    private string _message = "Выберите орбиту мыши: жёлтая линия — выбранная орбита, зелёная — рассчитанная траектория перехода.";
    private bool _helpVisible;
    private string _helpText = "";
    private Vector2 _helpScroll;
    private readonly Dictionary<Orbit, LineRenderer> _orbitRenderers = new Dictionary<Orbit, LineRenderer>();
    private readonly Dictionary<Orbit, OrbBody> _orbitBodies = new Dictionary<Orbit, OrbBody>();
    private readonly Dictionary<Orbit, Color> _orbitColors = new Dictionary<Orbit, Color>();
    public event EventHandler<OrbitSelectedEvent> OrbitSelected;
    private double _tempBeforePause;
    private Star _sun;
    private Transform _camera;
    private Vector3 _cameraOffset;

    private readonly Dictionary<Planet, Transform> _planetModels = new Dictionary<Planet, Transform>();
    private readonly Dictionary<Planet, float> _planetDistances = new Dictionary<Planet, float>();
    private readonly List<Orbit> _orbits = new List<Orbit>();
    private Transform _orbitLines;
    private Transform _planetOrbitLines;
    private Material _orbitMaterial;

    public IReadOnlyList<Orbit> Orbits
    {
        get { return _orbits; }
    }

    private Planet _earth;
    private Sputnicplanet _moon;
    private Spacecraft _ship1;
    private Spacecraft _ship2;

    private void Start()
    {
        if (sunModel == null || mercuryModel == null || venusModel == null || marsModel == null
            || jupiterModel == null || saturnModel == null || uranusModel == null || neptuneModel == null
            || earthModel == null || moonModel == null || SpaseShip1_blue == null || SpaseShip2_red == null)
        {
            Debug.LogError("В OrbitView нужно указать модели Солнца, всех планет, Луны и кораблей.", this);
            enabled = false;
            return;
        }

        Material skybox = Resources.Load<Material>("SpaceSkybox");
        if (skybox != null)
        {
            RenderSettings.skybox = skybox;
        }
        else
        {
            Debug.LogError("Не найден материал Resources/SpaceSkybox.", this);
        }

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.Skybox;
            _camera = mainCamera.transform;
            _cameraOffset = _camera.position - earthModel.position;
        }

        // Страховка от старых значений, сохранённых в сцене: иначе переход может не находиться.
        if (maxOzhidanieSek < 1500000)
        {
            maxOzhidanieSek = 1500000;
        }
        if (maxPerehodSek < 900000)
        {
            maxPerehodSek = 900000;
        }
        if (stepSek < 120 || stepSek > 900000)
        {
            stepSek = 300;
        }

        _tempBeforePause = Math.Max(1, simulatedSecondsPerSecond);
        CreateSolarSystem();
        CreateEarthBodies();
        _ship1StartOrbit = _ship1.Orbit;
        _ship2StartOrbit = _ship2.Orbit;
        _seans = new SimulationSession(_ship1, _ship2, maxOzhidanieSek, maxPerehodSek, stepSek);
        _window = new MainWindow(this, _seans, _earth);
        _window.WriteTemp(simulatedSecondsPerSecond);
        DrawOrbit();
        DrawSolarSystem();
        DrawEarthBodies();
    }

    private void Update()
    {
        if (_seans == null || _seans.Mnozhitel == 0)
        {
            return;
        }

        double previousTime = _seans.TimeSek;
        if (_window != null)
        {
            _window.NaKadr(Time.unscaledDeltaTime);
        }
        else
        {
            _seans.Step(Time.unscaledDeltaTime);
        }
        double elapsed = _seans.TimeSek - previousTime;
        UpdateSolarSystem(elapsed);
        UpdateEarthBodies(elapsed);
        DrawSolarSystem();
        DrawEarthBodies();
    }

    private void LateUpdate()
    {
        if (_earth != null && _camera != null)
        {
            _camera.position = earthModel.position + _cameraOffset;
        }
        Mouse mouse = Mouse.current;
        if (_seans != null && mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            Click(mouse.position.ReadValue());
        }
        UpdateFlyLine();
    }

    private void OnDestroy()
    {
        if (_window != null)
        {
            _window.Dispose();
        }
    }

    private void OnGUI()
    {
        if (_seans == null)
        {
            return;
        }

        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(UiScale, UiScale, 1f));
        DrawGui();
        GUI.matrix = oldMatrix;
    }

    // Интерфейс рисуется в логических координатах и увеличивается через GUI.matrix.
    private void DrawGui()
    {
        GUILayout.BeginArea(ControlRect(), GUI.skin.box);
        double speed = _seans.Mnozhitel;
        if (speed == 0)
        {
            speed = _tempBeforePause;
        }
        GUILayout.Label("Скорость: " + speed.ToString("0.##") + "×    Время: "
            + _seans.TimeSek.ToString("0") + " с");
        GUILayout.BeginHorizontal();
        string pauseText = "Пауза";
        if (_seans.Mnozhitel == 0)
        {
            pauseText = "Продолжить";
        }
        if (GUILayout.Button(pauseText, GUILayout.Height(36)))
        {
            if (_seans.Mnozhitel == 0)
            {
                _window.WriteTemp(_tempBeforePause);
            }
            else
            {
                _tempBeforePause = _seans.Mnozhitel;
                _window.WriteTemp(0);
            }
        }
        if (GUILayout.Button("Медленнее ÷2", GUILayout.Height(36)))
        {
            speed = Math.Max(1, speed / 2);
            _tempBeforePause = speed;
            if (_seans.Mnozhitel > 0)
            {
                _window.WriteTemp(speed);
            }
        }
        if (GUILayout.Button("Быстрее ×2", GUILayout.Height(36)))
        {
            speed = Math.Min(5000000, speed * 2);
            _tempBeforePause = speed;
            if (_seans.Mnozhitel > 0)
            {
                _window.WriteTemp(speed);
            }
        }
        GUILayout.EndHorizontal();
        if (GUILayout.Button("Создать новую попытку", GUILayout.Height(28)))
        {
            if (_window != null)
            {
                _window.NewTry();
            }
        }
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Сохранить", GUILayout.Height(28)))
        {
            if (_window != null)
            {
                _window.Save();
            }
        }
        if (GUILayout.Button("Выход", GUILayout.Height(28)))
        {
            if (_window != null)
            {
                _window.Exit();
            }
        }
        if (GUILayout.Button("Справка", GUILayout.Height(28)))
        {
            if (_window != null)
            {
                _window.Spravka();
            }
        }
        GUILayout.EndHorizontal();
        GUIStyle statusStyle = new GUIStyle(GUI.skin.label);
        statusStyle.wordWrap = true;
        GUILayout.Label(_message, statusStyle);
        GUILayout.EndArea();
        GUILayout.BeginArea(InfoRect(), GUI.skin.box);
        GUILayout.Label("ВЫБРАННЫЙ ОБЪЕКТ");
        if (_selectedBody == null)
        {
            GUILayout.Label("Нажми на линию орбиты, чтобы увидеть данные тела.");
        }
        else
        {
            GUIStyle text = new GUIStyle(GUI.skin.label);
            text.wordWrap = true;
            OrbBody body = _selectedBody;
            double velocity = Math.Sqrt(body.V.X * body.V.X + body.V.Y * body.V.Y);
            GUILayout.Label(body.Specification, text);
            GUILayout.Label("ID: " + body.ID);
            GUILayout.Label("Масса: " + body.Massa.ToString("0.###E+0") + " кг");
            GUILayout.Label("Радиус: " + body.Radius.ToString("N1") + " км");
            GUILayout.Label("Высота над поверхностью: " + body.H.ToString("N1") + " км", text);
            GUILayout.Label("Скорость: " + velocity.ToString("N3") + " км/с");
            GUILayout.Label("Координаты: X = " + body.X.ToString("N1")
                + "; Y = " + body.Y.ToString("N1") + " км", text);
            GUILayout.Label("Вращение: " + body.AngularSpeed.ToString("G4") + " °/с");
            GUILayout.Label("Центр притяжения: " + body.Orbit.CentralBody.Specification, text);
            if (body is Planet)
            {
                GUILayout.Label("Планета Солнечной системы. Её орбита показана для справки.", text);
            }
            else if (body is Sputnicplanet)
            {
                GUILayout.Label("Естественный спутник Земли.", text);
            }
            else
            {
                GUILayout.Label("Космический корабль на околоземной орбите.", text);
            }
            GUILayout.Space(8);
            if (body.Orbit.CentralBody == _earth)
            {
                if (body == _ship1)
                {
                    GUILayout.Label("Начальная орбита передана в сеанс. Управляемый корабль — выбранный, цель — "
                        + _ship2.Specification + ".", text);
                }
                else if (body == _ship2)
                {
                    GUILayout.Label("Начальная орбита передана в сеанс. Управляемый корабль — выбранный, цель — "
                        + _ship1.Specification + ".", text);
                }
                else
                {
                    GUILayout.Label("Орбита Луны показана для справки. Для расчёта сближения выберите орбиту одного из кораблей.", text);
                }
            }
            else
            {
                GUILayout.Label("Для сближения выбери орбиту корабля вокруг Земли.", text);
            }
        }
        GUILayout.EndArea();

        if (_helpVisible)
        {
            GUILayout.BeginArea(HelpRect(), GUI.skin.box);
            GUILayout.Label("СПРАВКА");
            _helpScroll = GUILayout.BeginScrollView(_helpScroll, GUILayout.ExpandHeight(true));
            GUIStyle helpStyle = new GUIStyle(GUI.skin.label);
            helpStyle.wordWrap = true;
            GUILayout.Label(_helpText, helpStyle);
            GUILayout.EndScrollView();
            if (GUILayout.Button("Закрыть", GUILayout.Height(30)))
            {
                _helpVisible = false;
            }
            GUILayout.EndArea();
        }
    }

    private Rect ControlRect()
    {
        return new Rect(12, 12, 494, 266);
    }

    private static float UiWidth
    {
        get { return Screen.width / UiScale; }
    }

    private static float UiHeight
    {
        get { return Screen.height / UiScale; }
    }

    private Rect InfoRect()
    {
        float width = Mathf.Min(340, UiWidth * 0.42f);
        float y = 12;
        if (UiWidth < 870)
        {
            y = ControlRect().yMax + 12;
        }
        float height = Mathf.Min(490, UiHeight - y - 12);
        if (height < 160)
        {
            height = 160;
        }
        return new Rect(UiWidth - width - 12, y, width, height);
    }

    private Rect HelpRect()
    {
        float width = Mathf.Min(760, UiWidth - 40);
        float height = Mathf.Min(560, UiHeight - 40);
        if (width < 200)
        {
            width = UiWidth;
        }
        if (height < 150)
        {
            height = UiHeight;
        }
        return new Rect((UiWidth - width) / 2f, (UiHeight - height) / 2f, width, height);
    }

    public OrbBody SelectedBody
    {
        get { return _selectedBody; }
    }

    public void ShowMessage(string text)
    {
        _message = text ?? "";
    }

    public void ShowHelp(string text)
    {
        _helpText = text ?? "";
        _helpVisible = true;
        _helpScroll = Vector2.zero;
    }

    // Добавляет точку к зелёной линии рассчитанной траектории полёта (относительно Земли).
    public void DrawFly((double X, double Y) tochka)
    {
        if (double.IsNaN(tochka.X) || double.IsInfinity(tochka.X)
            || double.IsNaN(tochka.Y) || double.IsInfinity(tochka.Y))
        {
            return;
        }
        if (_flyLine == null)
        {
            if (_orbitLines == null)
            {
                return;
            }
            if (_flyMaterial == null)
            {
                _flyMaterial = Resources.Load<Material>("OrbitLine");
                if (_flyMaterial == null)
                {
                    _flyMaterial = _orbitMaterial;
                }
            }
            GameObject flyObject = new GameObject("Flight trajectory");
            flyObject.transform.SetParent(_orbitLines, false);
            _flyLineObject = flyObject.transform;
            _flyLine = flyObject.AddComponent<LineRenderer>();
            _flyLine.sharedMaterial = _flyMaterial;
            _flyLine.useWorldSpace = false;
            _flyLine.loop = false;
            _flyLine.startWidth = 0.03f;
            _flyLine.endWidth = 0.03f;
            _flyLine.startColor = new Color(0.25f, 1f, 0.35f);
            _flyLine.endColor = new Color(0.25f, 1f, 0.35f);
            _flyLine.numCornerVertices = 2;
            _flyLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _flyLine.receiveShadows = false;
            _flyPoints.Clear();
        }
        Vector3 point = new Vector3(
            (float)(tochka.X * SceneUnitsPerKm), 0f, (float)(tochka.Y * SceneUnitsPerKm));
        _flyPoints.Add(point);
        _flyDirty = true;
    }

    // Обновляет линию траектории один раз за кадр, после приёма всех точек.
    private void UpdateFlyLine()
    {
        if (!_flyDirty || _flyLine == null)
        {
            return;
        }
        _flyLine.positionCount = _flyPoints.Count;
        _flyLine.SetPositions(_flyPoints.ToArray());
        _flyDirty = false;
    }

    public void ClearFly()
    {
        if (_flyLineObject != null)
        {
            _flyLineObject.gameObject.SetActive(false);
            Destroy(_flyLineObject.gameObject);
        }
        _flyLineObject = null;
        _flyLine = null;
        _flyDirty = false;
        _flyPoints.Clear();
    }

    // Возвращает тела в начальное положение и перерисовывает исходные орбиты.
    public void ResetAttemptView()
    {
        ClearFly();
        _helpVisible = false;
        if (_ship1StartOrbit != null)
        {
            _ship1.ChangeOrbit(_ship1StartOrbit);
        }
        if (_ship2StartOrbit != null)
        {
            _ship2.ChangeOrbit(_ship2StartOrbit);
        }
        foreach (Planet planet in _sun.Planets)
        {
            ResetBodyToStart(planet);
        }
        foreach (Sputnicplanet sp in _earth.orbBodsySputnicplanet)
        {
            ResetBodyToStart(sp);
        }
        foreach (Spacecraft craft in _earth.orbBodysSpacecraft)
        {
            ResetBodyToStart(craft);
        }
        DrawOrbit();
        DrawSolarSystem();
        DrawEarthBodies();
    }

    private static void ResetBodyToStart(OrbBody body)
    {
        if (body == null || body.Orbit == null)
        {
            return;
        }
        StateVector start = body.Orbit.Start;
        body.UpdateState(start.CoordinatKm, start.SpeedKm);
    }

    public Orbit SearchOrbit(Vector2 tochka)
    {
        if (_camera == null)
        {
            return null;
        }
        Camera camera = _camera.GetComponent<Camera>();
        Orbit found = null;
        float closest = 10 * 10;
        foreach (var item in _orbitRenderers)
        {
            LineRenderer line = item.Value;
            if (line == null || !line.gameObject.activeInHierarchy)
            {
                continue;
            }
            for (int i = 0; i < line.positionCount; i++)
            {
                Vector3 a = camera.WorldToScreenPoint(line.transform.TransformPoint(line.GetPosition(i)));
                Vector3 b = camera.WorldToScreenPoint(line.transform.TransformPoint(line.GetPosition((i + 1) % line.positionCount)));
                if (a.z < camera.nearClipPlane || b.z < camera.nearClipPlane)
                {
                    continue;
                }
                Vector2 start = new Vector2(a.x, a.y);
                Vector2 end = new Vector2(b.x, b.y);
                Vector2 segment = end - start;
                float t = 0;
                if (segment.sqrMagnitude > 0)
                {
                    t = Mathf.Clamp01(Vector2.Dot(tochka - start, segment) / segment.sqrMagnitude);
                }
                float distance = (tochka - (start + segment * t)).sqrMagnitude;
                if (distance < closest)
                {
                    closest = distance;
                    found = item.Key;
                }
            }
        }
        return found;
    }

    private void Click(Vector2 tochka)
    {
        if (_helpVisible)
        {
            return;
        }
        Vector2 guiPoint = new Vector2(tochka.x / UiScale, (Screen.height - tochka.y) / UiScale);
        if (ControlRect().Contains(guiPoint) || InfoRect().Contains(guiPoint))
        {
            return;
        }
        Orbit orbit = SearchOrbit(tochka);
        if (orbit == null)
        {
            return;
        }
        _selectedOrbit = orbit;
        _selectedBody = _orbitBodies[orbit];
        foreach (var item in _orbitRenderers)
        {
            Color color = _orbitColors[item.Key];
            float width = 0.015f;
            if (_orbitBodies[item.Key] is Planet)
            {
                width = 0.04f;
            }
            if (item.Key == _selectedOrbit)
            {
                color = Color.yellow;
                width *= 1.8f;
            }
            item.Value.startColor = color;
            item.Value.endColor = color;
            item.Value.startWidth = width;
            item.Value.endWidth = width;
        }
        // Снимок состояния в момент выбора; летящее тело не перемещаем.
        Orbit selected = new Orbit(orbit.CentralBody,
            new StateVector(new Vector2D(_selectedBody.X, _selectedBody.Y), _selectedBody.V));
        if (OrbitSelected != null)
        {
            OrbitSelected(this, new OrbitSelectedEvent(selected, _selectedBody));
        }
    }

    private void CreateSolarSystem()
    {
        _sun = new Star(1, 1.99e30, 696000, "Солнце");
        _sun.AngularSpeed = 0.00017;

        // Расстояния для расчёта — в км, последнее число — радиус орбиты на экране.
        AddPlanet(mercuryModel, "Mercury", 10, 3.30e23, 2440, 57910000, 12f);
        AddPlanet(venusModel, "Venus", 11, 4.87e24, 6052, 108200000, 18f);
        _earth = AddPlanet(earthModel, "Земля", 2, 5.97217e24, 6371, 149600000, 26f, 29.8);
        _earth.AngularSpeed = -0.00015;
        AddPlanet(marsModel, "Mars", 12, 6.42e23, 3390, 227940000, 36f);
        AddPlanet(jupiterModel, "Jupiter", 13, 1.898e27, 69911, 778600000, 48f);
        AddPlanet(saturnModel, "Saturn", 14, 5.68e26, 58232, 1433500000, 64f);
        AddPlanet(uranusModel, "Uranus", 15, 8.68e25, 25362, 2872500000, 82f);
        AddPlanet(neptuneModel, "Neptune", 16, 1.024e26, 24622, 4495100000, 100f);
    }

    private Planet AddPlanet(Transform model, string name, int id, double massa, double radius,
        double distanceKm, float sceneDistance, double speed = 0)
    {
        if (speed == 0)
        {
            speed = Math.Sqrt(Orbit.G * _sun.Massa / distanceKm);
        }
        StateVector start = new StateVector(
            new Vector2D(distanceKm, 0),
            new Vector2D(0, speed));
        Planet planet = new Planet(id, massa, radius, name, new Orbit(_sun, start));
        planet.AngularSpeed = 0.00015;
        _sun.AddOrbBody(planet);
        _planetModels.Add(planet, model);
        _planetDistances.Add(planet, sceneDistance);
        return planet;
    }

    private void CreateEarthBodies()
    {
        double moonSpeedKmS = Math.Sqrt(Orbit.G * _earth.Massa / MoonOrbitKm);

        StateVector moonStart = new StateVector(
            new Vector2D(MoonOrbitKm, 0),
            new Vector2D(0, moonSpeedKmS));

        _moon = new Sputnicplanet(
            3, 7.35e22, 1737, "Луна", new Orbit(_earth, moonStart));
        _earth.AddOrbBodySputnicplanet(_moon);
        _moon.AngularSpeed = -0.0001525;

        double spaceShip1KmS = Math.Sqrt(Orbit.G * _earth.Massa / spaceShip1Km);

        StateVector spaceShip1Start = new StateVector(
            new Vector2D(spaceShip1Km, 0),
            new Vector2D(0, spaceShip1KmS));

        _ship1 = new Spacecraft(
            4, 100000, 20, "Большой синий корабль", new Orbit(_earth, spaceShip1Start));
        _earth.AddOrbBodySpacecraft(_ship1);
        _ship1.AngularSpeed = 0.0001;

        double spaceShip2KmS = Math.Sqrt(Orbit.G * _earth.Massa / spaceShip2Km) * 1.1;

        StateVector spaceShip2Start = new StateVector(
            new Vector2D(spaceShip2Km, 0),
            new Vector2D(0, spaceShip2KmS));

        _ship2 = new Spacecraft(
            5, 70000, 15, "Маленький красный корабль", new Orbit(_earth, spaceShip2Start));
        _earth.AddOrbBodySpacecraft(_ship2);
        _ship2.AngularSpeed = -0.00008;

    }

    private void UpdateBody(OrbBody body, double elapsed)
    {
        StateVector current = new StateVector(new Vector2D(body.X, body.Y), body.V);
        StateVector next = body.Orbit.Advance(current, elapsed);
        body.UpdateState(next.CoordinatKm, next.SpeedKm);
    }

    private void UpdateSolarSystem(double elapsed)
    {
        RotateBody(sunModel, _sun, elapsed);
        foreach (var item in _planetModels)
        {
            UpdateBody(item.Key, elapsed);
            RotateBody(item.Value, item.Key, elapsed);
        }
    }

    private void UpdateEarthBodies(double elapsed)
    {
        foreach (Sputnicplanet sp in _earth.orbBodsySputnicplanet)
        {
            UpdateBody(sp, elapsed);
        }
        Spacecraft controlled = _seans != null ? _seans.UpravlyaemyKorabl : null;
        foreach (Spacecraft craft in _earth.orbBodysSpacecraft)
        {
            // После расчёта сближения управляемым кораблём (синим или красным) двигает сеанс.
            if (craft == controlled && _seans != null && _seans.Rezultat != null)
            {
                continue;
            }
            UpdateBody(craft, elapsed);
        }
        RotateBody(moonModel, _moon, elapsed);
        RotateBody(SpaseShip1_blue, _ship1, elapsed);
        RotateBody(SpaseShip2_red, _ship2, elapsed);
    }

    private void DrawEarthBodies()
    {
        if (_orbitLines != null)
        {
            _orbitLines.position = earthModel.position;
        }
        foreach (Sputnicplanet sp in _earth.orbBodsySputnicplanet)
        {
            DrawMoon(sp);
        }
        foreach (Spacecraft craft in _earth.orbBodysSpacecraft)
        {
            DrawShip(craft);
        }
    }

    public void DrawOrbit()
    {
        if (_earth == null)
        {
            return;
        }
        if (_orbitLines != null)
        {
            _orbitLines.gameObject.SetActive(false);
            Destroy(_orbitLines.gameObject);
        }

        if (_planetOrbitLines != null)
        {
            _planetOrbitLines.gameObject.SetActive(false);
            Destroy(_planetOrbitLines.gameObject);
        }
        _orbits.Clear();
        _orbitRenderers.Clear();
        _orbitBodies.Clear();
        _orbitColors.Clear();
        _selectedBody = null;
        _selectedOrbit = null;
        _orbitMaterial = Resources.Load<Material>("OrbitLine");
        if (_orbitMaterial == null)
        {
            Debug.LogError("Не найден материал Resources/OrbitLine.", this);
            return;
        }

        _orbitLines = new GameObject("Orbits").transform;
        _orbitLines.SetParent(transform, true);
        _orbitLines.position = earthModel.position;
        _planetOrbitLines = new GameObject("Planet Orbits").transform;
        _planetOrbitLines.SetParent(transform, true);
        _planetOrbitLines.position = sunModel.position;

        foreach (var item in _planetModels)
        {
            Planet planet = item.Key;
            Vector2D start = planet.Orbit.Start.CoordinatKm;
            double distance = Math.Sqrt(start.X * start.X + start.Y * start.Y);
            double scale = _planetDistances[planet] / distance;
            DrawOrbit(planet, new Color(0.65f, 0.65f, 0.7f), _planetOrbitLines, scale, 0.04f);
        }

        foreach (Sputnicplanet sp in _earth.orbBodsySputnicplanet)
        {
            DrawOrbit(sp, new Color(0.65f, 0.65f, 0.7f), _orbitLines, SceneUnitsPerKm, 0.015f);
        }
        foreach (Spacecraft craft in _earth.orbBodysSpacecraft)
        {
            Color color = new Color(0.2f, 0.65f, 1f);
            if (craft == _ship2)
            {
                color = new Color(1f, 0.25f, 0.15f);
            }
            DrawOrbit(craft, color, _orbitLines, SceneUnitsPerKm, 0.015f);
        }
    }

    private void DrawOrbit(OrbBody body, Color color, Transform center, double scale, float width)
    {
        Orbit orbit = body.Orbit;
        StateVector state = orbit.Start;
        Vector2D position = state.CoordinatKm;
        Vector2D speed = state.SpeedKm;
        double distance = Math.Sqrt(position.X * position.X + position.Y * position.Y);
        double mu = Orbit.G * orbit.CentralBody.Massa;
        double energy = (speed.X * speed.X + speed.Y * speed.Y) / 2 - mu / distance;
        double momentum = position.X * speed.Y - position.Y * speed.X;
        if (energy >= 0 || momentum == 0)
        {
            Debug.LogWarning("Для этого тела нет замкнутой орбиты: " + body.Specification, this);
            return;
        }

        // Геометрия эллипса из начальных координат и скорости.
        // Время здесь не нужно: даже орбиту Нептуна строим за 256 точек.
        double speedSquared = speed.X * speed.X + speed.Y * speed.Y;
        double dot = position.X * speed.X + position.Y * speed.Y;
        double ex = ((speedSquared - mu / distance) * position.X - dot * speed.X) / mu;
        double ey = ((speedSquared - mu / distance) * position.Y - dot * speed.Y) / mu;
        double eccentricity = Math.Sqrt(ex * ex + ey * ey);
        double axisX = position.X / distance;
        double axisY = position.Y / distance;
        if (eccentricity > 1e-8)
        {
            axisX = ex / eccentricity;
            axisY = ey / eccentricity;
        }
        double parameter = momentum * momentum / mu;
        const int pointCount = 256;
        Vector3[] points = new Vector3[pointCount];
        for (int i = 0; i < pointCount; i++)
        {
            double angle = 2 * Math.PI * i / pointCount;
            double cos = Math.Cos(angle);
            double sin = Math.Sin(angle);
            double radius = parameter / (1 + eccentricity * cos);
            points[i] = new Vector3(
                (float)(radius * (axisX * cos - axisY * sin) * scale), 0f,
                (float)(radius * (axisY * cos + axisX * sin) * scale));
        }

        GameObject lineObject = new GameObject("Orbit " + body.ID);
        lineObject.transform.SetParent(center, false);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.sharedMaterial = _orbitMaterial;
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = pointCount;
        line.SetPositions(points);
        line.startWidth = width;
        line.endWidth = width;
        line.startColor = color;
        line.endColor = color;
        line.numCornerVertices = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        _orbits.Add(orbit);
        _orbitRenderers.Add(orbit, line);
        _orbitBodies.Add(orbit, body);
        _orbitColors.Add(orbit, color);
    }

    private Vector3 PlanetOffset(Planet planet)
    {
        Vector2D start = planet.Orbit.Start.CoordinatKm;
        double startDistance = Math.Sqrt(start.X * start.X + start.Y * start.Y);
        double scale = _planetDistances[planet] / startDistance;
        return new Vector3((float)(planet.X * scale), 0f,
            (float)(planet.Y * scale));
    }

    private void DrawSolarSystem()
    {
        // Солнце — неподвижный центр, все планеты движутся относительно него.
        Vector3 sunPosition = sunModel.position;
        if (_planetOrbitLines != null)
        {
            _planetOrbitLines.position = sunPosition;
        }
        foreach (var item in _planetModels)
        {
            if (item.Value != null)
            {
                item.Value.position = sunPosition + PlanetOffset(item.Key);
            }
        }
    }

    private void RotateBody(Transform model, AstraBody body, double elapsed)
    {
        float angle = (float)((body.AngularSpeed * elapsed) % 360.0);
        model.Rotate(Vector3.up, angle, Space.World);
    }
    private void DrawMoon(Sputnicplanet _sp)
    {
        Vector3 offset = new Vector3(
            (float)(_sp.X * SceneUnitsPerKm),
            0f,
            (float)(_sp.Y * SceneUnitsPerKm));

        moonModel.position = earthModel.position + offset;
    }

    private void DrawShip(Spacecraft _ship)
    {
        Vector3 offset = new Vector3(
            (float)(_ship.X * SceneUnitsPerKm),
            0f,
            (float)(_ship.Y * SceneUnitsPerKm));

        if (_ship == _ship1)
        {
            SpaseShip1_blue.position = earthModel.position + offset;
        }
        else if (_ship == _ship2)
        {
            SpaseShip2_red.position = earthModel.position + offset;
        }
    }

    [ContextMenu("Set model sizes")]
    private void SetModelSizes()
    {
        if (earthModel == null)
        {
            return;
        }
        float earthSize = ModelSize(earthModel);
        SetModelSize(sunModel, earthSize * 6f);
        SetModelSize(mercuryModel, earthSize * 0.38f);
        SetModelSize(venusModel, earthSize * 0.95f);
        SetModelSize(marsModel, earthSize * 0.53f);
        SetModelSize(jupiterModel, earthSize * 2.5f);
        SetModelSize(saturnModel, earthSize * 3f);
        SetModelSize(uranusModel, earthSize * 1.5f);
        SetModelSize(neptuneModel, earthSize * 1.4f);
    }

    private float ModelSize(Transform model)
    {
        Renderer[] parts = model.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0)
        {
            return 0f;
        }
        Bounds bounds = parts[0].bounds;
        foreach (Renderer part in parts)
        {
            bounds.Encapsulate(part.bounds);
        }
        return Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
    }

    private void SetModelSize(Transform model, float size)
    {
        if (model == null)
        {
            return;
        }
        float currentSize = ModelSize(model);
        if (currentSize > 0f)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.Undo.RecordObject(model, "Set model size");
            }
#endif
            model.localScale *= size / currentSize;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(model);
                UnityEditor.EditorUtility.SetDirty(model);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(model.gameObject.scene);
            }
#endif
        }
    }
}



