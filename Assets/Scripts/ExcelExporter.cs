using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

// Сохраняет входные параметры, план перехода и точки траектории в книгу Excel (.xlsx).
public class ExcelExporter
{
    private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

    public void Save(string put, SimulationResult result)
    {
        if (string.IsNullOrEmpty(put))
        {
            throw new ArgumentException("Не указан путь для сохранения.", "put");
        }
        if (result == null)
        {
            throw new ArgumentNullException("result");
        }

        string directory = Path.GetDirectoryName(put);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using (FileStream stream = new FileStream(put, FileMode.Create, FileAccess.Write, FileShare.None))
        using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            AddEntry(archive, "[Content_Types].xml", ContentTypesXml());
            AddEntry(archive, "_rels/.rels", RootRelsXml());
            AddEntry(archive, "xl/workbook.xml", WorkbookXml());
            AddEntry(archive, "xl/_rels/workbook.xml.rels", WorkbookRelsXml());
            AddEntry(archive, "xl/styles.xml", StylesXml());
            AddEntry(archive, "xl/worksheets/sheet1.xml", ParametersSheetXml(result));
            AddEntry(archive, "xl/worksheets/sheet2.xml", PointsSheetXml(result));
        }
    }

    private static void AddEntry(ZipArchive archive, string name, string content)
    {
        ZipArchiveEntry entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using (Stream stream = entry.Open())
        using (StreamWriter writer = new StreamWriter(stream, Utf8NoBom))
        {
            writer.Write(content);
        }
    }

    private static string ContentTypesXml()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">"
            + "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>"
            + "<Default Extension=\"xml\" ContentType=\"application/xml\"/>"
            + "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>"
            + "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>"
            + "<Override PartName=\"/xl/worksheets/sheet2.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>"
            + "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>"
            + "</Types>";
    }

    private static string RootRelsXml()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
            + "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>"
            + "</Relationships>";
    }

    private static string WorkbookXml()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" "
            + "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">"
            + "<sheets>"
            + "<sheet name=\"Параметры\" sheetId=\"1\" r:id=\"rId1\"/>"
            + "<sheet name=\"Точки полёта\" sheetId=\"2\" r:id=\"rId2\"/>"
            + "</sheets>"
            + "</workbook>";
    }

    private static string WorkbookRelsXml()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
            + "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>"
            + "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet2.xml\"/>"
            + "<Relationship Id=\"rId3\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>"
            + "</Relationships>";
    }

    private static string StylesXml()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">"
            + "<fonts count=\"2\">"
            + "<font><sz val=\"11\"/><name val=\"Calibri\"/></font>"
            + "<font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font>"
            + "</fonts>"
            + "<fills count=\"2\">"
            + "<fill><patternFill patternType=\"none\"/></fill>"
            + "<fill><patternFill patternType=\"gray125\"/></fill>"
            + "</fills>"
            + "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>"
            + "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>"
            + "<cellXfs count=\"2\">"
            + "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>"
            + "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>"
            + "</cellXfs>"
            + "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>"
            + "</styleSheet>";
    }

    private static string ParametersSheetXml(SimulationResult result)
    {
        SimulationInput vhod = result.Vhod;
        TransferPlan plan = result.Plan;
        StringBuilder sheet = new StringBuilder();
        sheet.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sheet.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");

        int row = 1;
        AddRow(sheet, row++, true, "Движение космических тел — параметры сближения");
        AddRow(sheet, row++, false, "Дата сохранения", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        row++;
        AddRow(sheet, row++, true, "ПАРАМЕТР", "ЗНАЧЕНИЕ");
        AddRow(sheet, row++, true, "ВХОДНЫЕ ПАРАМЕТРЫ");
        AddRow(sheet, row++, false, "Управляемый корабль", vhod.Ship.Specification);
        AddRow(sheet, row++, false, "ID корабля", vhod.Ship.ID);
        AddRow(sheet, row++, false, "Масса корабля, кг", vhod.Ship.Massa);
        AddRow(sheet, row++, false, "Радиус корабля, км", vhod.Ship.Radius);
        AddRow(sheet, row++, false, "Цель", vhod.Target.Specification);
        AddRow(sheet, row++, false, "ID цели", vhod.Target.ID);
        AddRow(sheet, row++, false, "Масса цели, кг", vhod.Target.Massa);
        AddRow(sheet, row++, false, "Радиус цели, км", vhod.Target.Radius);
        AddRow(sheet, row++, false, "Центральное тело", vhod.OrbitStar.CentralBody.Specification);
        AddRow(sheet, row++, false, "Начальная орбита: X, км", vhod.OrbitStar.Start.CoordinatKm.X);
        AddRow(sheet, row++, false, "Начальная орбита: Y, км", vhod.OrbitStar.Start.CoordinatKm.Y);
        AddRow(sheet, row++, false, "Начальная орбита: Vx, км/с", vhod.OrbitStar.Start.SpeedKm.X);
        AddRow(sheet, row++, false, "Начальная орбита: Vy, км/с", vhod.OrbitStar.Start.SpeedKm.Y);
        AddRow(sheet, row++, false, "Орбита цели: X, км", vhod.OrbitTarget.Start.CoordinatKm.X);
        AddRow(sheet, row++, false, "Орбита цели: Y, км", vhod.OrbitTarget.Start.CoordinatKm.Y);
        AddRow(sheet, row++, false, "Орбита цели: Vx, км/с", vhod.OrbitTarget.Start.SpeedKm.X);
        AddRow(sheet, row++, false, "Орбита цели: Vy, км/с", vhod.OrbitTarget.Start.SpeedKm.Y);
        AddRow(sheet, row++, false, "Максимальное ожидание, с", vhod.MaxOzhidanieSek);
        AddRow(sheet, row++, false, "Максимальное время перехода, с", vhod.MaxPerehodSek);
        AddRow(sheet, row++, false, "Шаг между точками, с", vhod.StepSek);
        row++;
        AddRow(sheet, row++, true, "ПЛАН ПЕРЕХОДА");
        AddRow(sheet, row++, false, "Время начала перехода (StartSek), с", plan.StartSek);
        AddRow(sheet, row++, false, "Длительность перехода (PeriodTransSek), с", plan.PeriodTransSek);
        AddRow(sheet, row++, false, "Время прибытия (PribytieSek), с", plan.PribytieSek);
        AddRow(sheet, row++, false, "Точка перехода: X, км", plan.PointTransKm.X);
        AddRow(sheet, row++, false, "Точка перехода: Y, км", plan.PointTransKm.Y);
        AddRow(sheet, row++, false, "Скорость в точке перехода: Vx, км/с", plan.Orbita.Start.SpeedKm.X);
        AddRow(sheet, row++, false, "Скорость в точке перехода: Vy, км/с", plan.Orbita.Start.SpeedKm.Y);
        AddRow(sheet, row++, false, "Количество точек траектории", result.Points.Count);
        if (result.Points.Count > 0)
        {
            (double X, double Y) last = result.Points[result.Points.Count - 1];
            AddRow(sheet, row++, false, "Последняя точка: X, км", last.X);
            AddRow(sheet, row++, false, "Последняя точка: Y, км", last.Y);
        }

        sheet.Append("</sheetData></worksheet>");
        return sheet.ToString();
    }

    private static string PointsSheetXml(SimulationResult result)
    {
        StringBuilder sheet = new StringBuilder();
        sheet.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sheet.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");

        AddRow(sheet, 1, true, "№", "Время, с", "X, км", "Y, км");
        double step = result.Vhod.StepSek;
        double arrival = result.Plan.PribytieSek;
        for (int i = 0; i < result.Points.Count; i++)
        {
            double time = i * step;
            if (time > arrival)
            {
                time = arrival;
            }
            AddRow(sheet, i + 2, false, i, time, result.Points[i].X, result.Points[i].Y);
        }

        sheet.Append("</sheetData></worksheet>");
        return sheet.ToString();
    }

    private static void AddRow(StringBuilder sheet, int rowIndex, bool bold, params object[] cells)
    {
        sheet.Append("<row r=\"").Append(rowIndex).Append("\">");
        for (int i = 0; i < cells.Length; i++)
        {
            object cell = cells[i];
            if (cell == null)
            {
                continue;
            }
            string reference = ColumnName(i + 1) + rowIndex.ToString(CultureInfo.InvariantCulture);
            string style = bold ? " s=\"1\"" : "";
            if (cell is string)
            {
                sheet.Append("<c r=\"").Append(reference).Append("\" t=\"inlineStr\"").Append(style)
                    .Append("><is><t xml:space=\"preserve\">")
                    .Append(Escape((string)cell))
                    .Append("</t></is></c>");
            }
            else if (cell is double)
            {
                double number = (double)cell;
                if (double.IsNaN(number) || double.IsInfinity(number))
                {
                    continue;
                }
                sheet.Append("<c r=\"").Append(reference).Append("\"").Append(style)
                    .Append("><v>").Append(number.ToString("R", CultureInfo.InvariantCulture)).Append("</v></c>");
            }
            else if (cell is int || cell is long)
            {
                sheet.Append("<c r=\"").Append(reference).Append("\"").Append(style)
                    .Append("><v>").Append(Convert.ToString(cell, CultureInfo.InvariantCulture)).Append("</v></c>");
            }
            else
            {
                sheet.Append("<c r=\"").Append(reference).Append("\" t=\"inlineStr\"").Append(style)
                    .Append("><is><t xml:space=\"preserve\">")
                    .Append(Escape(cell.ToString()))
                    .Append("</t></is></c>");
            }
        }
        sheet.Append("</row>");
    }

    private static string ColumnName(int column)
    {
        string name = "";
        while (column > 0)
        {
            int remainder = (column - 1) % 26;
            name = (char)('A' + remainder) + name;
            column = (column - 1) / 26;
        }
        return name;
    }

    private static string Escape(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }
        return text.Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
    }
}
