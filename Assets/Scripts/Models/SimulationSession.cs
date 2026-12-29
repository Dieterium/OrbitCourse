using System;

// Сеанс моделирования: хранит входные данные, запускает расчёт сближения,
// управляет часами модели и переводит корабль на переходную орбиту.
public class SimulationSession
{
    private readonly SimulationClock _chasy = new SimulationClock();
    private readonly RendezvousPlanner _calc = new RendezvousPlanner();
    private readonly Spacecraft _blue;
    private readonly OrbBody _red;
    private Spacecraft _ship;
    private OrbBody _target;
    private readonly double _maxOzhidanieSek;
    private readonly double _maxPerehodSek;
    private readonly double _stepSek;

    private TransferPlan _plan;
    private double _selectionTimeSek;
    private double _lastMissionSek;
    private bool _startApplied;
    private bool _arrivalApplied;

    public SimulationInput Vhod { get; private set; }
    public SimulationResult Rezultat { get; private set; }
    public double Mnozhitel { get { return _chasy.Mnozhitel; } }
    public double TimeSek { get { return _chasy.TimeSek; } }

    // Корабль, который сейчас выполняет переход (синий или красный).
    public Spacecraft UpravlyaemyKorabl
    {
        get { return _ship; }
    }

    public event EventHandler<CalculationCompletedEvent> CalculationCompleted;
    public event EventHandler<FlightSampleChangedEvent> FlightSampleChanged;
    public event EventHandler<AttemptResetEvent> AttemptReset;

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
        _blue = ship;
        _red = target;
        _ship = ship;
        _target = target;
        _maxOzhidanieSek = maxOzhidanieSek;
        _maxPerehodSek = maxPerehodSek;
        _stepSek = stepSek;
    }

    // Принимает выбранную орбиту, сохраняет состояние цели на этот же момент и запускает расчёт.
    // По умолчанию управляемым считается синий корабль, цель — красный.
    public void SelectOrbit(Orbit orbita)
    {
        SelectOrbit(orbita, null);
    }

    // Если выбрана орбита красного корабля, он становится управляемым, а синий — целью.
    public void SelectOrbit(Orbit orbita, OrbBody vybrannoeTelo)
    {
        if (orbita == null)
        {
            throw new ArgumentNullException("orbita");
        }
        // Переход считается только для кораблей; Луна и планеты не участвуют в сближении.
        if (vybrannoeTelo != null && !(vybrannoeTelo is Spacecraft))
        {
            return;
        }

        if (vybrannoeTelo != null && ReferenceEquals(vybrannoeTelo, _red) && _red is Spacecraft)
        {
            _ship = (Spacecraft)_red;
            _target = _blue;
        }
        else
        {
            _ship = _blue;
            _target = _red;
        }

        Orbit targetOrbit = new Orbit(_target.Orbit.CentralBody,
            new StateVector(new Vector2D(_target.X, _target.Y), _target.V));
        SimulationInput input = new SimulationInput(_ship, _target, orbita, targetOrbit,
            _maxOzhidanieSek, _maxPerehodSek, _stepSek);

        Vhod = input;
        Rezultat = null;
        _plan = null;
        _selectionTimeSek = _chasy.TimeSek;
        _lastMissionSek = 0;
        _startApplied = false;
        _arrivalApplied = false;

        TransferPlan plan = _calc.FindTrans(input);
        if (plan == null)
        {
            string error = _calc.LastError;
            if (string.IsNullOrEmpty(error))
            {
                error = "Не удалось найти траекторию перехода за заданные ограничения.";
            }
            RaiseCalculationCompleted(null, error);
            return;
        }

        _plan = plan;
        SimulationResult result = _calc.CreatRezult(input, plan);
        Rezultat = result;

        // В момент выбора орбиты корабль находится в начальной точке выбранной орбиты.
        _ship.ChangeOrbit(input.OrbitStar);
        StateVector startState = input.OrbitStar.Start;
        _ship.UpdateState(startState.CoordinatKm, startState.SpeedKm);
        if (plan.StartSek <= 0)
        {
            ApplyTransferStart();
        }

        // Передаём каждую точку траектории в представление для отрисовки.
        if (FlightSampleChanged != null)
        {
            for (int i = 0; i < result.Points.Count; i++)
            {
                FlightSampleChanged(this, new FlightSampleChangedEvent(result.Points[i]));
            }
        }
        RaiseCalculationCompleted(result, null);
    }

    public void Step(double proshloSek)
    {
        _chasy.Step(proshloSek);
        if (Rezultat == null || _plan == null)
        {
            return;
        }

        double mission = _chasy.TimeSek - _selectionTimeSek;
        if (mission <= _lastMissionSek)
        {
            return;
        }

        double remaining = mission - _lastMissionSek;
        double cursor = _lastMissionSek;
        while (remaining > 1e-9)
        {
            if (!_startApplied)
            {
                double toStart = _plan.StartSek - cursor;
                if (toStart <= 1e-9)
                {
                    ApplyTransferStart();
                    continue;
                }
                if (toStart >= remaining)
                {
                    AdvanceShip(remaining);
                    cursor += remaining;
                    remaining = 0;
                }
                else
                {
                    AdvanceShip(toStart);
                    cursor += toStart;
                    remaining -= toStart;
                    ApplyTransferStart();
                }
            }
            else if (!_arrivalApplied)
            {
                double toArrival = _plan.PribytieSek - cursor;
                if (toArrival <= 1e-9)
                {
                    ApplyArrival();
                    continue;
                }
                if (toArrival >= remaining)
                {
                    AdvanceShip(remaining);
                    cursor += remaining;
                    remaining = 0;
                }
                else
                {
                    AdvanceShip(toArrival);
                    cursor += toArrival;
                    remaining -= toArrival;
                    ApplyArrival();
                }
            }
            else
            {
                AdvanceShip(remaining);
                cursor += remaining;
                remaining = 0;
            }
        }
        _lastMissionSek = mission;
    }

    private void AdvanceShip(double dt)
    {
        if (dt <= 0)
        {
            return;
        }
        StateVector current = new StateVector(new Vector2D(_ship.X, _ship.Y), _ship.V);
        StateVector next = _ship.Orbit.Advance(current, dt);
        _ship.UpdateState(next.CoordinatKm, next.SpeedKm);
    }

    private void ApplyTransferStart()
    {
        _ship.ChangeOrbit(_plan.Orbita);
        StateVector state = _plan.Orbita.Start;
        _ship.UpdateState(state.CoordinatKm, state.SpeedKm);
        _startApplied = true;
    }

    private void ApplyArrival()
    {
        StateVector arrival = Vhod.OrbitTarget.Status(_plan.PribytieSek);
        Orbit finalOrbit = new Orbit(Vhod.OrbitTarget.CentralBody, arrival);
        _ship.ChangeOrbit(finalOrbit);
        _ship.UpdateState(arrival.CoordinatKm, arrival.SpeedKm);
        _arrivalApplied = true;
    }

    public void SetTemp(double mnozhitel)
    {
        _chasy.SetTemp(mnozhitel);
    }

    public void Restart()
    {
        _chasy.Restart();
        Vhod = null;
        Rezultat = null;
        _plan = null;
        _ship = _blue;
        _target = _red;
        _selectionTimeSek = 0;
        _lastMissionSek = 0;
        _startApplied = false;
        _arrivalApplied = false;
        if (AttemptReset != null)
        {
            AttemptReset(this, new AttemptResetEvent());
        }
    }

    private void RaiseCalculationCompleted(SimulationResult rezultat, string error)
    {
        if (CalculationCompleted != null)
        {
            CalculationCompleted(this, new CalculationCompletedEvent(rezultat, error));
        }
    }
}
