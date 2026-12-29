using System;
using System.Collections.Generic;

// Результат расчёта сближения: входные данные, план перехода и точки траектории полёта.
public class SimulationResult
{
    public SimulationInput Vhod { get; }
    public TransferPlan Plan { get; }
    public IReadOnlyList<(double X, double Y)> Points { get; }

    public SimulationResult(SimulationInput vhod, TransferPlan plan, IReadOnlyList<(double X, double Y)> points)
    {
        if (vhod == null)
        {
            throw new ArgumentNullException("vhod");
        }
        if (plan == null)
        {
            throw new ArgumentNullException("plan");
        }
        if (points == null)
        {
            throw new ArgumentNullException("points");
        }

        List<(double X, double Y)> copy = new List<(double X, double Y)>();
        for (int i = 0; i < points.Count; i++)
        {
            copy.Add(points[i]);
        }

        Vhod = vhod;
        Plan = plan;
        Points = copy;
    }
}
