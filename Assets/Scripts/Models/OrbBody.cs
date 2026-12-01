using System;
using UnityEngine;

public abstract class OrbBody : AstraBody
{
     private double _h;
    private Orbit _orbit;

    public double H => _h;
    public Orbit Orbit
    {
        get
        {
            return _orbit;
        }

        protected set
        {
            if (value == null)
            {
                throw new ArgumentNullException("value");
            }

            _orbit = value;
            UpdateHeight();
        }
    }

    protected OrbBody(
            int id,
            double massa,
            double radius,
            string specification,
            Orbit orbit)
            : base(id, massa, radius, specification)
    {
        if (orbit == null)
        {
            throw new ArgumentNullException("orbit");
        }

        _orbit = orbit;
        base.UpdateState(orbit.Start.CoordinatKm, orbit.Start.SpeedKm);
        UpdateHeight();
    }

    public override void UpdateState(Vector2D position, Vector2D velocity)
    {
        base.UpdateState(position, velocity);
        UpdateHeight();
    }

    private void UpdateHeight()
    {
        double distanceKm = Math.Sqrt(X * X + Y * Y);
        _h = distanceKm - _orbit.CentralBody.Radius;
    }
}
