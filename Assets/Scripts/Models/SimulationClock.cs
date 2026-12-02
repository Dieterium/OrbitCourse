using System;

public class SimulationClock
{
    public double Mnozhitel { get; private set; } = 1;
    public double TimeSek { get; private set; }

    public void SetTemp(double mnozhitel)
    {
        if (mnozhitel < 0 || double.IsNaN(mnozhitel) || double.IsInfinity(mnozhitel))
        {
            throw new ArgumentOutOfRangeException("mnozhitel");
        }
        Mnozhitel = mnozhitel;
    }

    public void Step(double proshloSek)
    {
        if (proshloSek < 0 || double.IsNaN(proshloSek) || double.IsInfinity(proshloSek))
        {
            throw new ArgumentOutOfRangeException("proshloSek");
        }
        double nextTime = TimeSek + proshloSek * Mnozhitel;
        if (double.IsInfinity(nextTime))
        {
            throw new ArgumentOutOfRangeException("proshloSek");
        }
        TimeSek = nextTime;
    }

    public void Restart()
    {
        TimeSek = 0;
    }
}
