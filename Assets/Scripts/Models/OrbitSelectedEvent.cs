using System;

public class OrbitSelectedEvent : EventArgs
{
    public Orbit Orbita { get; }

    public OrbitSelectedEvent(Orbit orbita)
    {
        if (orbita == null)
        {
            throw new ArgumentNullException("orbita");
        }
        Orbita = orbita;
    }
}
