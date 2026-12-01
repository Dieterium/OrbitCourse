using UnityEngine;

public abstract class AstraBody
{
    private readonly int _id;
    private readonly double _massa;
    private readonly double _radius;
    private readonly string _specification;

    private double _angularSpeed;
    private double _x;
    private double _y;
    private Vector2D _v;

    // Градусы за модельную секунду, знак определяет направление.
    public double AngularSpeed
    {
        get { return _angularSpeed; }
        set
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new System.ArgumentOutOfRangeException("value");
            }

            _angularSpeed = value;
        }
    }

    public int ID => _id;
    public double Massa => _massa;
    public double Radius => _radius;
    public string Specification => _specification;
    public double X => _x;
    public double Y => _y;
    public Vector2D V => _v;

    protected AstraBody(int id, double massa, double radius, string specification)
    {
        _id = id;
        _massa = massa;
        _radius = radius;
        _specification = specification;
    }

    public virtual void UpdateState(Vector2D position, Vector2D velocity)
    {
        _x = position.X;
        _y = position.Y;
        _v = velocity;
    }
}
