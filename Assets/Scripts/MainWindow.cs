using System;

// Связывает выбор в представлении с сеансом моделирования.
public class MainWindow : IDisposable
{
    private readonly SimulationSession _seans;
    private readonly OrbitView _ekran;
    private readonly AstraBody _centralBody;

    public MainWindow(OrbitView ekran, SimulationSession seans, AstraBody centralBody)
    {
        if (ekran == null || seans == null || centralBody == null)
        {
            throw new ArgumentNullException("Не указаны представление, сеанс или центр притяжения.");
        }
        _ekran = ekran;
        _seans = seans;
        _centralBody = centralBody;
        _ekran.OrbitSelected += OrbitSelect;
    }

    private void OrbitSelect(object sender, OrbitSelectedEvent e)
    {
        if (e.Orbita.CentralBody == _centralBody)
        {
            _seans.SelectOrbit(e.Orbita);
        }
    }

    public void WriteTemp(double mnozhitel)
    {
        _seans.SetTemp(mnozhitel);
    }

    public void Dispose()
    {
        _ekran.OrbitSelected -= OrbitSelect;
    }
}
