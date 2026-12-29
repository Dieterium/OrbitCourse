using System;
using System.Text;

// Справочная информация: инструкция, сведения об авторе и описание выбранного тела.
public class HelpService
{
    private readonly string _instructions;
    private readonly string _avtor;

    public HelpService()
    {
        _avtor = "Курсовой проект «Движение космических тел».\n"
            + "Автор: Dieterium.\n"
            + "Среда разработки: Unity 6000.4.9f1, язык C#.";
        _instructions = "КАК ПОЛЬЗОВАТЬСЯ ПРОГРАММОЙ\n"
            + "1. Нажмите левой кнопкой мыши на линию орбиты — она подсветится жёлтым, а справа появится карточка выбранного тела.\n"
            + "2. Для расчёта сближения выберите орбиту одного из кораблей — синего или красного. Выбранный корабль станет управляемым, второй — целью. Программа найдёт точку перехода, построит переходную орбиту и покажет траекторию полёта зелёной линией. Орбиты Луны и планет служат только для просмотра справочных сведений.\n"
            + "3. Кнопка «Пауза» / «Продолжить» останавливает и возобновляет моделирование. Кнопки «Медленнее ÷2» и «Быстрее ×2» изменяют скорость моделирования.\n"
            + "4. «Создать новую попытку» очищает результат расчёта, возвращает тела в начальное положение и сбрасывает время модели.\n"
            + "5. «Сохранить» выгружает входные параметры, план перехода и координаты точек полёта в файл Excel (.xlsx).\n"
            + "6. «Выход» завершает работу программы.\n\n"
            + "КАК СЧИТАЕТСЯ ПЕРЕХОД\n"
            + "Движение рассчитывается в плоскости XZ относительно центрального тела (для околоземных объектов — Земли) методом velocity Verlet. Точка перехода и переходная орбита подбираются решением задачи Ламберта: перебором моментов старта и длительности перехода выбирается вариант с минимальной суммарной характеристической скоростью двух импульсов.\n\n"
            + "ОБОЗНАЧЕНИЯ\n"
            + "Ожидание — время движения по начальной орбите до точки перехода.\n"
            + "Переход — время полёта по переходной орбите до встречи с целью.\n"
            + "Прибытие — суммарное время от выбора орбиты до встречи.";
    }

    public string Instructions()
    {
        return _instructions;
    }

    public string Avtor()
    {
        return _avtor;
    }

    public string DescriptionAstraBody(AstraBody telo)
    {
        if (telo == null)
        {
            return "Тело не выбрано.";
        }

        StringBuilder text = new StringBuilder();
        if (telo is Star)
        {
            text.AppendLine("Тип: звезда, центральное тело системы.");
        }
        else if (telo is Planet)
        {
            text.AppendLine("Тип: планета Солнечной системы.");
        }
        else if (telo is Sputnicplanet)
        {
            text.AppendLine("Тип: естественный спутник.");
        }
        else if (telo is Spacecraft)
        {
            text.AppendLine("Тип: космический корабль.");
        }
        else
        {
            text.AppendLine("Тип: космическое тело.");
        }

        text.AppendLine("Название: " + telo.Specification);
        text.AppendLine("ID: " + telo.ID);
        text.AppendLine("Масса: " + telo.Massa.ToString("0.###E+0") + " кг");
        text.AppendLine("Радиус: " + telo.Radius.ToString("N1") + " км");
        text.AppendLine("Вращение: " + telo.AngularSpeed.ToString("G4") + " °/с");

        OrbBody body = telo as OrbBody;
        if (body != null)
        {
            text.AppendLine("Высота над поверхностью: " + body.H.ToString("N1") + " км");
            text.AppendLine("Центр притяжения: " + body.Orbit.CentralBody.Specification);
            double speed = Math.Sqrt(body.V.X * body.V.X + body.V.Y * body.V.Y);
            text.AppendLine("Скорость: " + speed.ToString("N3") + " км/с");
            text.AppendLine("Координаты: X = " + body.X.ToString("N1") + "; Y = " + body.Y.ToString("N1") + " км");
            double period = OrbitalPeriod(body);
            if (period > 0)
            {
                text.AppendLine("Период обращения: " + period.ToString("N0") + " с ("
                    + (period / 86400.0).ToString("N2") + " сут)");
            }
            if (telo is Spacecraft)
            {
                text.Append("Назначение: корабль может выполнить переход к другому кораблю; при выборе его орбиты он становится управляемым, а второй корабль — целью.");
            }
            else if (telo is Sputnicplanet)
            {
                text.Append("Естественный спутник Земли, движение рассматривается относительно Земли.");
            }
            else if (telo is Planet)
            {
                text.Append("Планета движется по орбите вокруг Солнца; её орбита показана для справки.");
            }
        }
        else if (telo is Star)
        {
            Star star = (Star)telo;
            text.Append("Число планет в системе: " + star.Planets.Count + ".");
        }
        return text.ToString();
    }

    private static double OrbitalPeriod(OrbBody body)
    {
        if (body == null || body.Orbit == null || body.Orbit.CentralBody == null)
        {
            return 0;
        }
        double mu = Orbit.G * body.Orbit.CentralBody.Massa;
        StateVector start = body.Orbit.Start;
        double r = Math.Sqrt(start.CoordinatKm.X * start.CoordinatKm.X
            + start.CoordinatKm.Y * start.CoordinatKm.Y);
        double vSquared = start.SpeedKm.X * start.SpeedKm.X + start.SpeedKm.Y * start.SpeedKm.Y;
        if (r <= 0 || !(mu > 0))
        {
            return 0;
        }
        double energy = vSquared / 2.0 - mu / r;
        if (energy >= 0)
        {
            return 0;
        }
        double semiMajor = -mu / (2.0 * energy);
        return 2.0 * Math.PI * Math.Sqrt(semiMajor * semiMajor * semiMajor / mu);
    }
}
