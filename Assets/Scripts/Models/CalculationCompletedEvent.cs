using System;

// Событие окончания расчёта: либо готовый результат, либо текст ошибки.
public class CalculationCompletedEvent : EventArgs
{
    public SimulationResult Rezultat { get; }
    public string Error { get; }

    public CalculationCompletedEvent(SimulationResult rezultat, string error)
    {
        Rezultat = rezultat;
        Error = error;
    }
}
