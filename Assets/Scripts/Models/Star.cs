using System;
using System.Collections.Generic;
using UnityEngine;

public class Star : CentralBody
{
    public IReadOnlyList<Planet> Planets
    {
        get
        {
            List<Planet> planets = new List<Planet>();

            foreach (OrbBody body in orbBodys)
            {
                planets.Add((Planet)body);
            }

            return planets;
        }
    }

    public Star(int id, double massa, double radius, string specification)
        : base(id, massa, radius, specification)
    {
    }

    public override void AddOrbBody(OrbBody body)
    {
        if (!(body is Planet))
        {
            throw new ArgumentException("Звезде можно добавить только планету.");
        }

        base.AddOrbBody(body);
    }
}
