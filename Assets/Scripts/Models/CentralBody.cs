using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class CentralBody : AstraBody
{
    private readonly List<OrbBody> _orbBodys = new List<OrbBody>();
    
    public IReadOnlyList<OrbBody> orbBodys
    {
        get { return _orbBodys; }
    }

    protected CentralBody(int id, double massa, double radius, string specification)
        : base(id, massa, radius, specification)
    {

    }

    public virtual void AddOrbBody(OrbBody body)
    {
        if (body == null)
        {
            throw new ArgumentNullException("body");
        }

        _orbBodys.Add(body);
    }
}
