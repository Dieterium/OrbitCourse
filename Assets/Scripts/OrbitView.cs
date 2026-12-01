using System;
using System.Collections.Generic;
using UnityEngine;

public class OrbitView : MonoBehaviour
{
    private const double MoonOrbitKm = 384400;
    private const double spaceShip1Km = 162200;
    private const double spaceShip2Km = 223300;

    private const double SceneUnitsPerKm = 4.0 / MoonOrbitKm;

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

    private Star _sun;

    private readonly Dictionary<Planet, Transform> _planetModels = new Dictionary<Planet, Transform>();
    private readonly Dictionary<Planet, float> _planetDistances = new Dictionary<Planet, float>();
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

        Star sun = new Star(1, 1.99e30, 696000, "Солнце");

        StateVector earthStart = new StateVector(
            new Vector2D(149600000, 0),
            new Vector2D(0, 29.8));

        Planet earth = new Planet(
            2, 5.97217e24, 6371, "Земля", new Orbit(sun, earthStart));
        _sun = sun;
        sun.AddOrbBody(earth);
        _earth = earth;
        _earth.AngularSpeed = -0.00015;
        CreateSolarSystem();

        double moonSpeedKmS = Math.Sqrt(Orbit.G * earth.Massa / MoonOrbitKm);

        StateVector moonStart = new StateVector(
            new Vector2D(MoonOrbitKm, 0),
            new Vector2D(0, moonSpeedKmS));

        _moon = new Sputnicplanet(
            3, 7.35e22, 1737, "Луна", new Orbit(earth, moonStart));
        earth.AddOrbBodySputnicplanet(_moon);
        _moon.AngularSpeed = -0.0001525;

        double spaceShip1KmS = Math.Sqrt(Orbit.G * earth.Massa / spaceShip1Km);

        StateVector spaceShip1Start = new StateVector(
            new Vector2D(spaceShip1Km, 0),
            new Vector2D(0, spaceShip1KmS));

        _ship1 = new Spacecraft(
            4, 100000, 20, "Большой синий корабль", new Orbit(earth, spaceShip1Start));
        earth.AddOrbBodySpacecraft(_ship1);
        _ship1.AngularSpeed = 0.0001;

        double spaceShip2KmS = Math.Sqrt(Orbit.G * earth.Massa / spaceShip2Km) * 1.1;

        StateVector spaceShip2Start = new StateVector(
            new Vector2D(spaceShip2Km, 0),
            new Vector2D(0, spaceShip2KmS));

        _ship2 = new Spacecraft(
            5, 70000, 15, "Маленький красный корабль", new Orbit(earth, spaceShip2Start));
        earth.AddOrbBodySpacecraft(_ship2);
        _ship2.AngularSpeed = -0.00008;

        foreach (var sp in earth.orbBodsySputnicplanet)
        {
            DrawMoon(sp);
        }

        foreach (var craft in earth.orbBodysSpacecraft)
        {
            DrawShip(craft);
        }
    }

    private void Update()
    {
        if (_earth == null || simulatedSecondsPerSecond <= 0)
        {
            return;
        }

        double elapsed = (double)Time.deltaTime * simulatedSecondsPerSecond;
        UpdateSolarSystem(elapsed);
        RotateBody(earthModel, _earth, elapsed);
        RotateBody(moonModel, _moon, elapsed);
        RotateBody(SpaseShip1_blue, _ship1, elapsed);
        RotateBody(SpaseShip2_red, _ship2, elapsed);

        foreach (Sputnicplanet sp in _earth.orbBodsySputnicplanet)
        {
            StateVector current = new StateVector(new Vector2D(sp.X, sp.Y), sp.V);
            StateVector next = sp.Orbit.Advance(current, elapsed);
            sp.UpdateState(next.CoordinatKm, next.SpeedKm);
            DrawMoon(sp);
        }

        foreach (Spacecraft craft in _earth.orbBodysSpacecraft)
        {
            StateVector current = new StateVector(new Vector2D(craft.X, craft.Y), craft.V);
            StateVector next = craft.Orbit.Advance(current, elapsed);
            craft.UpdateState(next.CoordinatKm, next.SpeedKm);
            DrawShip(craft);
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

    private void CreateSolarSystem()
    {
        _sun.AngularSpeed = 0.00017;
        _planetModels.Add(_earth, earthModel);
        _planetDistances.Add(_earth, 26f);

        // Расстояния для расчёта — в км, последнее число — радиус орбиты на экране.
        AddPlanet(mercuryModel, "Mercury", 10, 3.30e23, 2440, 57910000, 12f);
        AddPlanet(venusModel, "Venus", 11, 4.87e24, 6052, 108200000, 18f);
        AddPlanet(marsModel, "Mars", 12, 6.42e23, 3390, 227940000, 36f);
        AddPlanet(jupiterModel, "Jupiter", 13, 1.898e27, 69911, 778600000, 48f);
        AddPlanet(saturnModel, "Saturn", 14, 5.68e26, 58232, 1433500000, 64f);
        AddPlanet(uranusModel, "Uranus", 15, 8.68e25, 25362, 2872500000, 82f);
        AddPlanet(neptuneModel, "Neptune", 16, 1.024e26, 24622, 4495100000, 100f);
        DrawSolarSystem();
    }

    private void AddPlanet(Transform model, string name, int id, double massa, double radius,
        double distanceKm, float sceneDistance)
    {
        double speed = Math.Sqrt(Orbit.G * _sun.Massa / distanceKm);
        StateVector start = new StateVector(
            new Vector2D(distanceKm, 0),
            new Vector2D(0, speed));
        Planet planet = new Planet(id, massa, radius, name, new Orbit(_sun, start));
        planet.AngularSpeed = 0.00015;
        _sun.AddOrbBody(planet);
        _planetModels.Add(planet, model);
        _planetDistances.Add(planet, sceneDistance);
    }

    private void UpdateSolarSystem(double elapsed)
    {
        foreach (var item in _planetModels)
        {
            Planet planet = item.Key;
            StateVector current = new StateVector(new Vector2D(planet.X, planet.Y), planet.V);
            StateVector next = planet.Orbit.Advance(current, elapsed);
            planet.UpdateState(next.CoordinatKm, next.SpeedKm);
            if (planet != _earth && item.Value != null)
            {
                RotateBody(item.Value, planet, elapsed);
            }
        }
        if (sunModel != null)
        {
            RotateBody(sunModel, _sun, elapsed);
        }
        DrawSolarSystem();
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
}


