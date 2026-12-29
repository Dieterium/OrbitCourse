using System;

// План перехода: когда и откуда начинается манёвр, по какой орбите идёт полёт и когда прибытие.
public class TransferPlan
{
    public double StartSek { get; }
    public double PeriodTransSek { get; }
    public Orbit Orbita { get; }
    public double PribytieSek { get; }
    public Vector2D PointTransKm { get; }

    public TransferPlan(double startSek, double periodTransSek, Orbit orbita)
    {
        if (orbita == null)
        {
            throw new ArgumentNullException("orbita");
        }
        if (startSek < 0 || double.IsNaN(startSek) || double.IsInfinity(startSek))
        {
            throw new ArgumentOutOfRangeException("startSek");
        }
        if (periodTransSek <= 0 || double.IsNaN(periodTransSek) || double.IsInfinity(periodTransSek))
        {
            throw new ArgumentOutOfRangeException("periodTransSek");
        }

        StartSek = startSek;
        PeriodTransSek = periodTransSek;
        Orbita = orbita;
        PribytieSek = startSek + periodTransSek;
        PointTransKm = orbita.Start.CoordinatKm;
    }
}
