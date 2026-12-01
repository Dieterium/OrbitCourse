using UnityEngine;

public class Spacecraft : OrbBody
{
    public Spacecraft(
        int id,
        double massa,
        double radius,
        string specification,
        Orbit orbit)
        : base(id, massa, radius, specification, orbit)
    {
    }

    public void ChangeOrbit(Orbit orbit)
    {
        Orbit = orbit;
    }
}
