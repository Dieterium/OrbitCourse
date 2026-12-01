using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UIElements.Experimental;
using System;

public class Planet : OrbBody
{
    private readonly List<Spacecraft> _orbBodysSpacecraft = new List<Spacecraft>();
    private readonly List<Sputnicplanet> _orbBodysSputnicplanet = new List<Sputnicplanet>();

    public IReadOnlyList<Spacecraft> orbBodysSpacecraft
    {
        get { return _orbBodysSpacecraft; }
    }

    public IReadOnlyList<Sputnicplanet> orbBodsySputnicplanet
    {
        get { return _orbBodysSputnicplanet; }
    }

    public Planet (int id,
        double massa,
        double radius,
        string specification,
        Orbit orbit)
        : base(id, massa, radius, specification, orbit)
    {
    }

    public void AddOrbBodySpacecraft (Spacecraft spacecraft)
    {
        if (spacecraft == null)
        {
            throw new ArgumentNullException("satellite");
        }

        _orbBodysSpacecraft.Add(spacecraft);
    }

    public void AddOrbBodySputnicplanet (Sputnicplanet sputnicplanet)
    {
        if (sputnicplanet == null)
        {
            throw new ArgumentNullException("satellite");
        }

        _orbBodysSputnicplanet.Add(sputnicplanet);
    }
}
