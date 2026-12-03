using System;

public class SimulationSession
{
    private readonly SimulationClock _chasy = new SimulationClock();
    private readonly Spacecraft _ship;
    private readonly OrbBody _target;
    private readonly double _maxOzhidanieSek;
    private readonly double _maxPerehodSek;
    private readonly double _stepSek;

    public SimulationInput Vhod { get; private set; }
    public double Mnozhitel { get { return _chasy.Mnozhitel; } }
    public double TimeSek { get { return _chasy.TimeSek; } }

    public SimulationSession(Spacecraft ship, OrbBody target,
        double maxOzhidanieSek, double maxPerehodSek, double stepSek)
    {
        if (ship == null || target == null)
        {
            throw new ArgumentNullException("Корабль и цель должны быть указаны.");
        }
        if (ship == target || ship.Orbit.CentralBody != target.Orbit.CentralBody)
        {
            throw new ArgumentException("Нужны разные тела с общим центром притяжения.");
        }
        // Проверяем настройки сразу, а не при первом нажатии на орбиту.
        new SimulationInput(ship, target, ship.Orbit, target.Orbit,
            maxOzhidanieSek, maxPerehodSek, stepSek);
        _ship = ship;
        _target = target;
        _maxOzhidanieSek = maxOzhidanieSek;
        _maxPerehodSek = maxPerehodSek;
        _stepSek = stepSek;
    }

    public void SelectOrbit(Orbit orbita)
    {
        if (orbita == null)
        {
            throw new ArgumentNullException("orbita");
        }
        // Фиксируем состояние цели в тот же момент, что и выбранную орбиту.
        Orbit targetOrbit = new Orbit(_target.Orbit.CentralBody,
            new StateVector(new Vector2D(_target.X, _target.Y), _target.V));
        Vhod = new SimulationInput(_ship, _target, orbita, targetOrbit,
            _maxOzhidanieSek, _maxPerehodSek, _stepSek);
    }

    public void Step(double proshloSek)
    {
        _chasy.Step(proshloSek);
    }

    public void SetTemp(double mnozhitel)
    {
        _chasy.SetTemp(mnozhitel);
    }

    public void Restart()
    {
        _chasy.Restart();
        Vhod = null;
    }
}
