using System;
using System.IO;

// Связывает представление, сеанс моделирования, экспорт в Excel и справку.
public class MainWindow : IDisposable
{
    private readonly SimulationSession _seans;
    private readonly OrbitView _ekran;
    private readonly AstraBody _centralBody;
    private readonly ExcelExporter _excel;
    private readonly HelpService _spravka;

    public MainWindow(OrbitView ekran, SimulationSession seans, AstraBody centralBody)
    {
        if (ekran == null || seans == null || centralBody == null)
        {
            throw new ArgumentNullException("Не указаны представление, сеанс или центр притяжения.");
        }
        _ekran = ekran;
        _seans = seans;
        _centralBody = centralBody;
        _excel = new ExcelExporter();
        _spravka = new HelpService();

        _ekran.OrbitSelected += OrbitSelect;
        _seans.CalculationCompleted += CalcRaedy;
        _seans.FlightSampleChanged += PointChange;
        _seans.AttemptReset += SaveTry;
    }

    // Создать новую попытку: сеанс сбрасывает часы и очищает результат.
    public void NewTry()
    {
        _seans.Restart();
    }

    // Сохранить текущий результат в Excel на рабочий стол.
    public void Save()
    {
        if (_seans.Rezultat == null)
        {
            _ekran.ShowMessage("Сохранять пока нечего: сначала выберите орбиту управляемого корабля.");
            return;
        }

        string folder = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrEmpty(folder))
        {
            folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }
        if (string.IsNullOrEmpty(folder))
        {
            folder = ".";
        }
        string fileName = "OrbitCourse_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".xlsx";
        string put = Path.Combine(folder, fileName);
        try
        {
            _excel.Save(put, _seans.Rezultat);
            _ekran.ShowMessage("Результат сохранён в Excel:\n" + put);
        }
        catch (Exception ex)
        {
            _ekran.ShowMessage("Не удалось сохранить файл: " + ex.Message);
        }
    }

    // Выход из программы (в редакторе Unity — остановка режима Play).
    public void Exit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        UnityEngine.Application.Quit();
#endif
    }

    // Открыть окно справки с инструкцией, автором и описанием выбранного тела.
    public void Spravka()
    {
        string text = _spravka.Instructions() + "\n\n" + _spravka.Avtor();
        OrbBody selected = _ekran.SelectedBody;
        if (selected != null)
        {
            text += "\n\nВЫБРАННОЕ ТЕЛО\n" + _spravka.DescriptionAstraBody(selected);
        }
        _ekran.ShowHelp(text);
    }

    // Передать множитель скорости в сеанс.
    public void WriteTemp(double mnozhitel)
    {
        _seans.SetTemp(mnozhitel);
    }

    // Шаг моделирования за кадр: продвигает часы и переводит корабль по плану перехода.
    public void NaKadr(double proshloSek)
    {
        _seans.Step(proshloSek);
    }

    private void OrbitSelect(object sender, OrbitSelectedEvent e)
    {
        // Сближение считается только для двух кораблей; Луна и планеты — только справочные сведения.
        if (e.Orbita.CentralBody == _centralBody && e.Telo is Spacecraft)
        {
            _ekran.ClearFly();
            _ekran.ShowMessage("Расчёт точки перехода и траектории сближения...");
            _seans.SelectOrbit(e.Orbita, e.Telo);
        }
    }

    private void CalcRaedy(object sender, CalculationCompletedEvent e)
    {
        if (e.Rezultat == null)
        {
            _ekran.ClearFly();
            string error = e.Error;
            if (string.IsNullOrEmpty(error))
            {
                error = "Не удалось рассчитать траекторию перехода.";
            }
            _ekran.ShowMessage("Расчёт не выполнен: " + error);
            return;
        }

        SimulationResult rezultat = e.Rezultat;
        TransferPlan plan = rezultat.Plan;
        string message = "Траектория сближения рассчитана.\n"
            + "Корабль: " + rezultat.Vhod.Ship.Specification
            + " → цель: " + rezultat.Vhod.Target.Specification + "\n"
            + "Точка перехода: X = " + plan.PointTransKm.X.ToString("N1")
            + " км, Y = " + plan.PointTransKm.Y.ToString("N1") + " км\n"
            + "Ожидание на начальной орбите: " + plan.StartSek.ToString("N0") + " с\n"
            + "Переход по переходной орбите: " + plan.PeriodTransSek.ToString("N0") + " с\n"
            + "Прибытие к цели: " + plan.PribytieSek.ToString("N0") + " с\n"
            + "Точек траектории: " + rezultat.Points.Count;
        _ekran.ShowMessage(message);
    }

    private void PointChange(object sender, FlightSampleChangedEvent e)
    {
        _ekran.DrawFly(e.Point);
    }

    private void SaveTry(object sender, AttemptResetEvent e)
    {
        _ekran.ClearFly();
        _ekran.ResetAttemptView();
        _ekran.ShowMessage("Создана новая попытка: время модели и положение тел сброшены, предыдущий результат очищен.");
    }

    public void Dispose()
    {
        _ekran.OrbitSelected -= OrbitSelect;
        _seans.CalculationCompleted -= CalcRaedy;
        _seans.FlightSampleChanged -= PointChange;
        _seans.AttemptReset -= SaveTry;
    }
}
