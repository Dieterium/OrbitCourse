using UnityEngine;

public readonly struct StateVector
{
    public Vector2D CoordinatKm { get; }
    public Vector2D SpeedKm { get; }

    public StateVector(Vector2D coordinat,  Vector2D speedKm)
    {
        CoordinatKm = coordinat;
        SpeedKm = speedKm;
    }    
}
