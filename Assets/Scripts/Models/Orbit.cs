using System;

public class Orbit
{
    internal const double G = 6.67430e-20; // км³ / (кг · с²)
    private const double MaxStepSek = 5.0;

    public AstraBody CentralBody { get; }
    public StateVector Start { get; }

    public Orbit(AstraBody body, StateVector start)
    {
        if (body == null)
        {
            throw new ArgumentNullException("body");
        }

        CentralBody = body;
        Start = start;
    }

    public StateVector Status(double sek)
    {
        return Advance(Start, sek);
    }

    // Продолжает движение от уже рассчитанной точки.
    internal StateVector Advance(StateVector current, double sek)
    {
        if (sek < 0 || double.IsNaN(sek) || double.IsInfinity(sek))
        {
            throw new ArgumentOutOfRangeException("sek");
        }

        if (sek == 0)
        {
            return current;
        }

        double mu = G * CentralBody.Massa;
        if (!(mu > 0) || double.IsInfinity(mu))
        {
            throw new InvalidOperationException("Масса центрального тела должна быть положительной и конечной.");
        }

        Vector2D position = current.CoordinatKm;
        Vector2D speed = current.SpeedKm;
        Vector2D acceleration = Gravity(position, mu);

        int steps = Math.Max(1, checked((int)Math.Ceiling(sek / MaxStepSek)));
        double dt = sek / steps;

        for (int i = 0; i < steps; i++)
        {
            // Сначала рассчитываем положение на следующем шаге.
            double x = position.X + speed.X * dt + acceleration.X * dt * dt / 2;
            double y = position.Y + speed.Y * dt + acceleration.Y * dt * dt / 2;
            position = new Vector2D(x, y);

            // Притяжение в новой точке меняется, поэтому берём среднее ускорение.
            Vector2D newAcceleration = Gravity(position, mu);
            double vx = speed.X + (acceleration.X + newAcceleration.X) * dt / 2;
            double vy = speed.Y + (acceleration.Y + newAcceleration.Y) * dt / 2;
            speed = new Vector2D(vx, vy);
            acceleration = newAcceleration;
        }

        return new StateVector(position, speed);
    }

    private static Vector2D Gravity(Vector2D position, double mu)
    {
        double x = position.X;
        double y = position.Y;
        double distanceSquared = x * x + y * y;

        if (distanceSquared == 0)
        {
            throw new InvalidOperationException("Тело находится в центре притяжения.");
        }

        double distance = Math.Sqrt(distanceSquared);
        double factor = -mu / (distanceSquared * distance);
        return new Vector2D(x * factor, y * factor);
    }
}
