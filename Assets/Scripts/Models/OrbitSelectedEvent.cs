using System;

public class OrbitSelectedEvent : EventArgs
{
    public Orbit Orbita { get; }
    public OrbBody Telo { get; }

    public OrbitSelectedEvent(Orbit orbita)
        : this(orbita, null)
    {
    }

    public OrbitSelectedEvent(Orbit orbita, OrbBody telo)
    {
        if (orbita == null)
        {
            throw new ArgumentNullException("orbita");
        }
        Orbita = orbita;
        Telo = telo;
    }
}
