using System;
using System.Collections.Generic;

// Планировщик сближения: ищет точку перехода и строит переходную орбиту (задача Ламберта).
public class RendezvousPlanner
{
    private const double ZMax = 4.0 * Math.PI * Math.PI * (1.0 - 1e-12);
    private const int MaxGridPoints = 12000;

    // Текст последней ошибки, если FindTrans вернул null.
    public string LastError { get; private set; }

    // Ищет момент старта и длительность перехода, при которых корабль встречает цель.
    public TransferPlan FindTrans(SimulationInput vhod)
    {
        LastError = null;
        if (vhod == null)
        {
            throw new ArgumentNullException("vhod");
        }
        if (vhod.OrbitStar.CentralBody != vhod.OrbitTarget.CentralBody)
        {
            LastError = "Орбиты имеют разные центральные тела.";
            return null;
        }

        double mu = Orbit.G * vhod.OrbitStar.CentralBody.Massa;
        if (!(mu > 0) || double.IsInfinity(mu))
        {
            LastError = "Масса центрального тела должна быть положительной.";
            return null;
        }

        double step = vhod.StepSek;
        if (!(step > 0))
        {
            LastError = "Шаг между точками траектории должен быть положительным.";
            return null;
        }

        int maxWaitIndex = (int)Math.Floor(vhod.MaxOzhidanieSek / step + 1e-9);
        int maxTransIndex = (int)Math.Floor(vhod.MaxPerehodSek / step + 1e-9);
        if (maxWaitIndex < 0)
        {
            maxWaitIndex = 0;
        }
        if (maxTransIndex < 1)
        {
            LastError = "Максимальное время перехода меньше шага между точками.";
            return null;
        }

        // Заранее считаем положения корабля и цели на всей сетке времени с шагом StepSek.
        StateVector[] shipStates = new StateVector[maxWaitIndex + 1];
        StateVector[] targetStates = new StateVector[maxWaitIndex + maxTransIndex + 1];
        StateVector current = vhod.OrbitStar.Start;
        shipStates[0] = current;
        for (int i = 1; i <= maxWaitIndex; i++)
        {
            current = vhod.OrbitStar.Advance(current, step);
            shipStates[i] = current;
        }
        current = vhod.OrbitTarget.Start;
        targetStates[0] = current;
        for (int i = 1; i <= maxWaitIndex + maxTransIndex; i++)
        {
            current = vhod.OrbitTarget.Advance(current, step);
            targetStates[i] = current;
        }

        double dx0 = shipStates[0].CoordinatKm.X - targetStates[0].CoordinatKm.X;
        double dy0 = shipStates[0].CoordinatKm.Y - targetStates[0].CoordinatKm.Y;
        if (Math.Sqrt(dx0 * dx0 + dy0 * dy0) < 1.0)
        {
            LastError = "Начальная точка совпадает с целью. Выберите орбиту управляемого корабля.";
            return null;
        }

        // Выбираем шаг грубой сетки так, чтобы проверить не более MaxGridPoints вариантов.
        int level = 0;
        while (true)
        {
            long waitCount = maxWaitIndex / (1L << level) + 1;
            long transCount = maxTransIndex / (1L << level) + 1;
            if (waitCount * transCount <= MaxGridPoints)
            {
                break;
            }
            level++;
            if (level > 20)
            {
                LastError = "Слишком большой диапазон поиска.";
                return null;
            }
        }

        TransferPlan bestPlan = null;
        double bestScore = double.PositiveInfinity;
        int bestWait = 0;
        int bestTrans = 0;
        int stride = 1 << level;
        for (int i = 0; i <= maxWaitIndex; i += stride)
        {
            for (int j = stride; j <= maxTransIndex; j += stride)
            {
                TransferPlan plan;
                double score;
                if (CheckCandidate(vhod, mu, i, j, step, shipStates[i], targetStates[i + j],
                    out plan, out score))
                {
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestPlan = plan;
                        bestWait = i;
                        bestTrans = j;
                    }
                }
            }
        }

        if (bestPlan == null)
        {
            LastError = "Не удалось найти траекторию перехода за заданные ограничения.";
            return null;
        }

        // Уточняем найденный вариант на более мелкой сетке вплоть до шага StepSek.
        for (int lv = level - 1; lv >= 0; lv--)
        {
            int currentStride = 1 << lv;
            int radius = currentStride * 2;
            int i0 = Math.Max(0, bestWait - radius);
            int i1 = Math.Min(maxWaitIndex, bestWait + radius);
            int j0 = Math.Max(currentStride, bestTrans - radius);
            int j1 = Math.Min(maxTransIndex, bestTrans + radius);
            i0 = ((i0 + currentStride - 1) / currentStride) * currentStride;
            j0 = ((j0 + currentStride - 1) / currentStride) * currentStride;

            for (int i = i0; i <= i1; i += currentStride)
            {
                for (int j = j0; j <= j1; j += currentStride)
                {
                    if (i == bestWait && j == bestTrans)
                    {
                        continue;
                    }
                    TransferPlan plan;
                    double score;
                    if (CheckCandidate(vhod, mu, i, j, step, shipStates[i], targetStates[i + j],
                        out plan, out score))
                    {
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestPlan = plan;
                            bestWait = i;
                            bestTrans = j;
                        }
                    }
                }
            }
        }

        return bestPlan;
    }

    // Проверяет вариант старта в момент i*step и перехода за j*step.
    // Оценка — суммарная характеристическая скорость двух импульсов (меньше — выгоднее).
    private bool CheckCandidate(SimulationInput vhod, double mu, int i, int j, double step,
        StateVector shipStart, StateVector targetArrival, out TransferPlan plan, out double score)
    {
        plan = null;
        score = double.PositiveInfinity;

        Vector2D r1 = shipStart.CoordinatKm;
        Vector2D r2 = targetArrival.CoordinatKm;
        double dx = r2.X - r1.X;
        double dy = r2.Y - r1.Y;
        if (dx * dx + dy * dy < 1.0)
        {
            return false;
        }

        double startSek = i * step;
        double periodSek = j * step;
        Vector2D v1;
        Vector2D v2;
        double angle;
        if (!Lambert(r1, r2, periodSek, mu, true, out v1, out v2, out angle))
        {
            return false;
        }

        double r1m = Math.Sqrt(r1.X * r1.X + r1.Y * r1.Y);
        double v1Squared = v1.X * v1.X + v1.Y * v1.Y;
        double energy = v1Squared / 2.0 - mu / r1m;
        if (!(energy < 0))
        {
            return false;
        }

        double momentum = r1.X * v1.Y - r1.Y * v1.X;
        if (momentum <= 0)
        {
            return false;
        }

        // Проверяем, что переходная орбита не задевает центральное тело.
        double dot = r1.X * v1.X + r1.Y * v1.Y;
        double ex = ((v1Squared - mu / r1m) * r1.X - dot * v1.X) / mu;
        double ey = ((v1Squared - mu / r1m) * r1.Y - dot * v1.Y) / mu;
        double eccentricity = Math.Sqrt(ex * ex + ey * ey);
        double semiMajor = 1.0 / (2.0 / r1m - v1Squared / mu);
        double periapsis = semiMajor * (1.0 - eccentricity);
        if (periapsis < vhod.OrbitStar.CentralBody.Radius * 1.05)
        {
            return false;
        }

        double dv1 = Math.Sqrt((v1.X - shipStart.SpeedKm.X) * (v1.X - shipStart.SpeedKm.X)
            + (v1.Y - shipStart.SpeedKm.Y) * (v1.Y - shipStart.SpeedKm.Y));
        double dv2 = Math.Sqrt((v2.X - targetArrival.SpeedKm.X) * (v2.X - targetArrival.SpeedKm.X)
            + (v2.Y - targetArrival.SpeedKm.Y) * (v2.Y - targetArrival.SpeedKm.Y));

        Orbit transferOrbit = new Orbit(vhod.OrbitStar.CentralBody, new StateVector(r1, v1));
        plan = new TransferPlan(startSek, periodSek, transferOrbit);
        score = dv1 + dv2;
        return true;
    }

    // Решение задачи Ламберта: перелёт из r1 в r2 за время tof по эллиптической орбите.
    private static bool Lambert(Vector2D r1, Vector2D r2, double tof, double mu, bool prograde,
        out Vector2D v1, out Vector2D v2, out double angle)
    {
        v1 = new Vector2D(0, 0);
        v2 = new Vector2D(0, 0);
        angle = 0;
        if (!(tof > 0) || !(mu > 0))
        {
            return false;
        }

        double r1m = Math.Sqrt(r1.X * r1.X + r1.Y * r1.Y);
        double r2m = Math.Sqrt(r2.X * r2.X + r2.Y * r2.Y);
        if (r1m <= 0 || r2m <= 0)
        {
            return false;
        }

        double cross = r1.X * r2.Y - r1.Y * r2.X;
        double dot = r1.X * r2.X + r1.Y * r2.Y;
        double cosAngle = dot / (r1m * r2m);
        if (cosAngle > 1.0)
        {
            cosAngle = 1.0;
        }
        if (cosAngle < -1.0)
        {
            cosAngle = -1.0;
        }

        angle = Math.Acos(cosAngle);
        if (prograde && cross < 0)
        {
            angle = 2.0 * Math.PI - angle;
        }
        if (!prograde && cross > 0)
        {
            angle = 2.0 * Math.PI - angle;
        }

        double sinAngle = Math.Sin(angle);
        if (Math.Abs(sinAngle) < 1e-8)
        {
            return false;
        }

        double aCoef = sinAngle * Math.Sqrt(r1m * r2m / (1.0 - cosAngle));
        double fZero = TimeFunction(0.0, r1m, r2m, aCoef, tof, mu);
        if (double.IsNegativeInfinity(fZero) || fZero > 0)
        {
            return false;
        }
        double fMax = TimeFunction(ZMax, r1m, r2m, aCoef, tof, mu);
        if (double.IsNegativeInfinity(fMax) || fMax < 0)
        {
            return false;
        }

        double zLow = 0.0;
        double zHigh = ZMax;
        for (int i = 0; i < 70; i++)
        {
            double zMid = (zLow + zHigh) / 2.0;
            double fMid = TimeFunction(zMid, r1m, r2m, aCoef, tof, mu);
            if (fMid > 0)
            {
                zHigh = zMid;
            }
            else
            {
                zLow = zMid;
            }
        }

        double z = (zLow + zHigh) / 2.0;
        double c;
        double s;
        double y;
        if (!YFunction(z, r1m, r2m, aCoef, out y, out c, out s))
        {
            return false;
        }

        double f = 1.0 - y / r1m;
        double g = aCoef * Math.Sqrt(y / mu);
        if (Math.Abs(g) < 1e-14)
        {
            return false;
        }
        double gDot = 1.0 - y / r2m;
        v1 = new Vector2D((r2.X - f * r1.X) / g, (r2.Y - f * r1.Y) / g);
        v2 = new Vector2D((gDot * r2.X - r1.X) / g, (gDot * r2.Y - r1.Y) / g);

        if (double.IsNaN(v1.X) || double.IsNaN(v1.Y) || double.IsInfinity(v1.X) || double.IsInfinity(v1.Y)
            || double.IsNaN(v2.X) || double.IsNaN(v2.Y) || double.IsInfinity(v2.X) || double.IsInfinity(v2.Y))
        {
            return false;
        }
        return true;
    }

    private static bool YFunction(double z, double r1m, double r2m, double aCoef,
        out double y, out double c, out double s)
    {
        Stumpff(z, out c, out s);
        y = r1m + r2m + aCoef * (z * s - 1.0) / Math.Sqrt(c);
        return y > 0;
    }

    private static double TimeFunction(double z, double r1m, double r2m, double aCoef,
        double tof, double mu)
    {
        double y;
        double c;
        double s;
        if (!YFunction(z, r1m, r2m, aCoef, out y, out c, out s))
        {
            return double.NegativeInfinity;
        }
        return Math.Pow(y / c, 1.5) * s + aCoef * Math.Sqrt(y) - Math.Sqrt(mu) * tof;
    }

    private static void Stumpff(double z, out double c, out double s)
    {
        if (z > 1e-6)
        {
            double root = Math.Sqrt(z);
            c = (1.0 - Math.Cos(root)) / z;
            s = (root - Math.Sin(root)) / (root * root * root);
        }
        else if (z < -1e-6)
        {
            double root = Math.Sqrt(-z);
            c = (Math.Cosh(root) - 1.0) / (-z);
            s = (Math.Sinh(root) - root) / (root * root * root);
        }
        else
        {
            c = 0.5 - z / 24.0 + z * z / 720.0 - z * z * z / 40320.0;
            s = 1.0 / 6.0 - z / 120.0 + z * z / 5040.0 - z * z * z / 362880.0;
        }
    }

    // Создаёт результат: точки полёта с шагом StepSek от выбора орбиты до прибытия.
    public SimulationResult CreatRezult(SimulationInput vhod, TransferPlan plan)
    {
        if (vhod == null)
        {
            throw new ArgumentNullException("vhod");
        }
        if (plan == null)
        {
            throw new ArgumentNullException("plan");
        }
        double step = vhod.StepSek;
        if (!(step > 0))
        {
            throw new ArgumentOutOfRangeException("vhod");
        }

        List<(double X, double Y)> points = new List<(double X, double Y)>();
        double startSek = plan.StartSek;
        double arrivalSek = plan.PribytieSek;

        StateVector state;
        if (startSek <= 0)
        {
            state = plan.Orbita.Start;
        }
        else
        {
            state = vhod.OrbitStar.Start;
        }
        points.Add((state.CoordinatKm.X, state.CoordinatKm.Y));

        double previousTime = 0.0;
        int index = 1;
        while (true)
        {
            double nextTime = index * step;
            if (nextTime > arrivalSek + 1e-6)
            {
                break;
            }
            AdvanceState(ref state, ref previousTime, nextTime, vhod, plan);
            if (Math.Abs(nextTime - arrivalSek) <= 1e-6)
            {
                state = plan.Orbita.Status(plan.PeriodTransSek);
            }
            points.Add((state.CoordinatKm.X, state.CoordinatKm.Y));
            index++;
            if (index > 2000000)
            {
                break;
            }
        }

        double lastTime = (points.Count - 1) * step;
        if (lastTime < arrivalSek - 1e-6)
        {
            StateVector finalState = plan.Orbita.Status(plan.PeriodTransSek);
            points.Add((finalState.CoordinatKm.X, finalState.CoordinatKm.Y));
        }

        return new SimulationResult(vhod, plan, points);
    }

    // Продвигает состояние по участкам: начальная орбита, затем переходная орбита.
    private static void AdvanceState(ref StateVector state, ref double time, double targetTime,
        SimulationInput vhod, TransferPlan plan)
    {
        double remaining = targetTime - time;
        double cursor = time;
        while (remaining > 1e-9)
        {
            if (cursor < plan.StartSek - 1e-9)
            {
                double toStart = plan.StartSek - cursor;
                if (toStart > remaining)
                {
                    toStart = remaining;
                }
                state = vhod.OrbitStar.Advance(state, toStart);
                cursor += toStart;
                remaining -= toStart;
                if (cursor >= plan.StartSek - 1e-9 && cursor <= plan.StartSek + 1e-9)
                {
                    state = plan.Orbita.Start;
                }
            }
            else
            {
                state = plan.Orbita.Advance(state, remaining);
                cursor += remaining;
                remaining = 0;
            }
        }
        time = targetTime;
    }
}
