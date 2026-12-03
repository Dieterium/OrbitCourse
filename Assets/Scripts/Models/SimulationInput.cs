using System;

public class SimulationInput
{
    public Spacecraft Ship { get; }
    public OrbBody Target { get; }
    public Orbit OrbitStar { get; }
    public Orbit OrbitTarget { get; }
    public double MaxOzhidanieSek { get; }
    public double MaxPerehodSek { get; }
    public double StepSek { get; }

    public SimulationInput(Spacecraft ship, OrbBody target, Orbit orbitStar,
        Orbit orbitTarget, double maxOzhidanieSek, double maxPerehodSek, double stepSek)
    {
        if (ship == null || target == null || orbitStar == null || orbitTarget == null)
        {
            throw new ArgumentNullException("Объекты и орбиты должны быть указаны.");
        }
        if (ship == target)
        {
            throw new ArgumentException("Корабль и цель должны быть разными телами.");
        }
        if (orbitStar.CentralBody != orbitTarget.CentralBody)
        {
            throw new ArgumentException("Орбиты должны иметь общее центральное тело.");
        }
        if (maxOzhidanieSek < 0 || double.IsNaN(maxOzhidanieSek) || double.IsInfinity(maxOzhidanieSek)
            || maxPerehodSek <= 0 || double.IsNaN(maxPerehodSek) || double.IsInfinity(maxPerehodSek)
            || stepSek <= 0 || double.IsNaN(stepSek) || double.IsInfinity(stepSek))
        {
            throw new ArgumentOutOfRangeException("Параметры времени заданы неверно.");
        }
        Ship = ship;
        Target = target;
        OrbitStar = orbitStar;
        OrbitTarget = orbitTarget;
        MaxOzhidanieSek = maxOzhidanieSek;
        MaxPerehodSek = maxPerehodSek;
        StepSek = stepSek;
    }
}
