using System;

// Событие изменения текущей точки выборки траектории полёта.
public class FlightSampleChangedEvent : EventArgs
{
    public (double X, double Y) Point { get; }

    public FlightSampleChangedEvent((double X, double Y) point)
    {
        Point = point;
    }
}
