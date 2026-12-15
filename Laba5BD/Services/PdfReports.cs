using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AirReports;

/// <summary>Генерація PDF-звітів (QuestPDF, ліцензія Community).</summary>
public static class PdfReports
{
    const string Font = "Lato";      
    const string Brand = "#0b4f6c";

    static IContainer Th(IContainer c) =>
        c.Background(Brand).Padding(5).DefaultTextStyle(x => x.FontColor(Colors.White).SemiBold());

    static IContainer Td(IContainer c) =>
        c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(4);

    static void Footer(PageDescriptor page) =>
        page.Footer().AlignCenter().Text(x =>
        {
            x.Span("Сторінка ").FontSize(8);
            x.CurrentPageNumber().FontSize(8);
            x.Span(" з ").FontSize(8);
            x.TotalPages().FontSize(8);
        });

    public static byte[] ConnectedStations(IReadOnlyList<ConnectedStation> rows, string status)
    {
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(28);
            page.DefaultTextStyle(x => x.FontFamily(Font).FontSize(9));

            page.Header().Column(col =>
            {
                col.Item().Text("Звіт: список підключених станцій").FontSize(16).Bold().FontColor(Brand);
                col.Item().Text(
                        $"Сформовано: {DateTime.Now:dd.MM.yyyy HH:mm} · Станцій: {rows.Count}" +
                        (string.IsNullOrEmpty(status) ? "" : $" · Статус: {status}"))
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
            });

            page.Content().PaddingVertical(10).Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(45);   // №
                    c.RelativeColumn(1.2f); // місто
                    c.RelativeColumn(2.5f); // адреса
                    c.ConstantColumn(55);   // статус
                    c.ConstantColumn(70);   // підключена з
                    c.RelativeColumn(3);    // параметри
                });

                t.Header(h =>
                {
                    h.Cell().Element(Th).Text("№");
                    h.Cell().Element(Th).Text("Місто");
                    h.Cell().Element(Th).Text("Адреса");
                    h.Cell().Element(Th).Text("Статус");
                    h.Cell().Element(Th).Text("Підключена з");
                    h.Cell().Element(Th).Text("Параметри повітря");
                });

                foreach (var s in rows)
                {
                    t.Cell().Element(Td).Text(s.Number);
                    t.Cell().Element(Td).Text(s.City);
                    t.Cell().Element(Td).Text(s.Address);
                    t.Cell().Element(Td).Text(s.Status);
                    t.Cell().Element(Td).Text(Fmt.Date(s.ConnectedAt));
                    t.Cell().Element(Td).Text(s.Params.Length == 0 ? "—" : string.Join(", ", s.Params));
                }
            });

            Footer(page);
        })).GeneratePdf();
    }

    public static byte[] Measurements(StationInfo? station, string stationId, DateTime from, DateTime to,
                                      IReadOnlyList<MeasurementStat> rows)
    {
        var title = station is null ? $"Станція {stationId}" : $"Станція № {station.Number}";

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(28);
            page.DefaultTextStyle(x => x.FontFamily(Font).FontSize(10));

            page.Header().Column(col =>
            {
                col.Item().Text("Звіт: результати вимірювань станції за період").FontSize(16).Bold().FontColor(Brand);
                col.Item().Text(title).FontSize(12).SemiBold();
                if (station is not null)
                    col.Item().Text($"{station.City}{(string.IsNullOrWhiteSpace(station.Address) ? "" : ", " + station.Address)}")
                        .FontColor(Colors.Grey.Darken1);
                col.Item().Text($"Період: {from:dd.MM.yyyy} — {to:dd.MM.yyyy}")
                    .FontColor(Colors.Grey.Darken1);
            });

            page.Content().PaddingVertical(12).Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);   // параметр
                    c.RelativeColumn(1.3f);// одиниця
                    c.RelativeColumn(1);   // max
                    c.RelativeColumn(1);   // min
                    c.RelativeColumn(1);   // avg
                    c.RelativeColumn(1.2f);// к-сть
                });

                t.Header(h =>
                {
                    h.Cell().Element(Th).Text("Параметр");
                    h.Cell().Element(Th).Text("Одиниця");
                    h.Cell().Element(Th).AlignRight().Text("Макс.");
                    h.Cell().Element(Th).AlignRight().Text("Мін.");
                    h.Cell().Element(Th).AlignRight().Text("Середнє");
                    h.Cell().Element(Th).AlignRight().Text("Вимірювань");
                });

                foreach (var m in rows)
                {
                    t.Cell().Element(Td).Text(m.Name);
                    t.Cell().Element(Td).Text(m.Unit);
                    t.Cell().Element(Td).AlignRight().Text(Fmt.Num(m.Max));
                    t.Cell().Element(Td).AlignRight().Text(Fmt.Num(m.Min));
                    t.Cell().Element(Td).AlignRight().Text(Fmt.Num(m.Avg));
                    t.Cell().Element(Td).AlignRight().Text(m.Count.ToString(CultureInfo.InvariantCulture));
                }
            });

            Footer(page);
        })).GeneratePdf();
    }
}
