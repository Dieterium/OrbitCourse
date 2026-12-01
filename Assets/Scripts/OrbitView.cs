using System;
using UnityEngine;

public class OrbitView : MonoBehaviour
{
    private const double MoonOrbitKm = 384400;
    private const double spaceShip1Km = 162200;
    private const double spaceShip2Km = 223300;

    private const double SceneUnitsPerKm = 4.0 / MoonOrbitKm;

    [SerializeField] private Transform earthModel;
    [SerializeField] private Transform moonModel;
    [SerializeField] private Transform SpaseShip1_blue;
    [SerializeField] private Transform SpaseShip2_red;
    [SerializeField] private float simulatedSecondsPerSecond = 50000f;

    private Planet _earth;
    private Sputnicplanet _moon;
    private Spacecraft _ship1;
    private Spacecraft _ship2;

    private void Start()
    {
        if (earthModel == null || moonModel == null || SpaseShip1_blue == null || SpaseShip2_red == null)
        {
            Debug.LogError("В OrbitView нужно указать модели Земли, Луны и корабли.", this);
            enabled = false;
            return;
        }

        Star sun = new Star(1, 1.99e30, 696000, "Солнце");

        StateVector earthStart = new StateVector(
            new Vector2D(149600000, 0),
            new Vector2D(0, 29.8));

        Planet earth = new Planet(
            2, 5.97217e24, 6371, "Земля", new Orbit(sun, earthStart));
        sun.AddOrbBody(earth);
        _earth = earth;
        _earth.AngularSpeed = -0.00015;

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
