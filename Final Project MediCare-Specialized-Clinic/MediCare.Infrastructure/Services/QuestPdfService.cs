using MediCare.Application.Common;
using MediCare.Domain.Entities;
using MediCare.Domain.Interfaces;
using Microsoft.AspNetCore.Hosting;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MediCare.Infrastructure.Services;

public class QuestPdfService : IPrescriptionPdfService
{
    private readonly IWebHostEnvironment _env;

    static QuestPdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public QuestPdfService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public byte[] Render(Prescription prescription, ClinicSettings settings)
    {
        var verifyPayload = $"MEDICARE-RX-{prescription.Id}-P{prescription.PatientId}-D{prescription.DoctorId}-{prescription.IssuedAt:yyyyMMdd}";
        byte[] qrBytes;
        using (var qrGenerator = new QRCodeGenerator())
        using (var qrData = qrGenerator.CreateQrCode(verifyPayload, QRCodeGenerator.ECCLevel.Q))
        using (var qrCode = new PngByteQRCode(qrData))
        {
            qrBytes = qrCode.GetGraphic(6);
        }

        var signatureBytes = ReadWebRootBytes(prescription.Doctor?.SignaturePath);
        var templateBytes = ReadWebRootBytes(prescription.Doctor?.PrescriptionTemplatePath);
        var hasTemplate = templateBytes is { Length: > 0 };
        var showSignatureOnTemplate = hasTemplate && !(prescription.Doctor?.TemplateHasSignature ?? false) && signatureBytes is { Length: > 0 };

        var topMm = Math.Clamp(prescription.Doctor?.TemplateTopMm ?? 40, 0, 120);
        var bottomMm = Math.Clamp(prescription.Doctor?.TemplateBottomMm ?? 35, 0, 120);
        var sideMm = Math.Clamp(prescription.Doctor?.TemplateSideMm ?? 15, 0, 60);

        var diagnosis = prescription.Visit?.Diagnosis?.Trim();
        var visitNotes = prescription.Visit?.Notes?.Trim();
        var rxNotes = prescription.Notes?.Trim();
        var hasDiagnosis = !string.IsNullOrWhiteSpace(diagnosis);
        var hasVisitNotes = !string.IsNullOrWhiteSpace(visitNotes);
        var hasRxNotes = !string.IsNullOrWhiteSpace(rxNotes) && !string.Equals(rxNotes, visitNotes, StringComparison.Ordinal);

        var cardSurfaceColor = hasTemplate ? Color.FromHex("FFFFFFEB") : Colors.Grey.Lighten4;
        var rowAltColor = hasTemplate ? Color.FromHex("FFFFFFDC") : Colors.Grey.Lighten5;
        var rowBaseColor = hasTemplate ? Color.FromHex("FFFFFFE8") : Colors.White;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.ContentFromRightToLeft();
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial"));

                if (hasTemplate)
                {
                    page.Background().Image(templateBytes!).FitUnproportionally();
                    page.MarginTop(topMm, Unit.Millimetre);
                    page.MarginBottom(bottomMm, Unit.Millimetre);
                    page.MarginLeft(sideMm, Unit.Millimetre);
                    page.MarginRight(sideMm, Unit.Millimetre);
                }
                else
                {
                    page.Margin(28);
                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text(settings.ClinicName).FontSize(18).Bold().FontColor(Colors.Teal.Darken3);
                                c.Item().Text(settings.Address).FontSize(10).FontColor(Colors.Grey.Darken2);
                                c.Item().Text($"هاتف العيادة: {settings.Phone}").FontSize(10).FontColor(Colors.Grey.Darken2);
                            });
                            row.ConstantItem(180).AlignLeft().Column(c =>
                            {
                                c.Item().Text($"د. {prescription.Doctor?.User?.FullName ?? "-"}").FontSize(13).Bold();
                                c.Item().Text(prescription.Doctor?.Specialty ?? "").FontSize(10).FontColor(Colors.Teal.Darken2);
                                c.Item().Text($"التاريخ: {ArabicTimeFormatter.FormatDateTime(prescription.IssuedAt.ToLocalTime())}").FontSize(9).FontColor(Colors.Grey.Darken1);
                            });
                        });
                        col.Item().PaddingTop(8).LineHorizontal(1.5f).LineColor(Colors.Teal.Darken2);
                    });
                }

                page.Content().PaddingVertical(hasTemplate ? 4 : 14).Column(col =>
                {
                    col.Item().Background(cardSurfaceColor).Padding(10).Row(row =>
                    {
                        row.RelativeItem().Text($"اسم المريض: {prescription.Patient?.FullName ?? "-"}").Bold();
                        var age = prescription.Patient?.Age;
                        row.ConstantItem(95).Text($"السن: {(age.HasValue ? $"{age} سنة" : "-")}");
                        if (hasTemplate)
                        {
                            row.ConstantItem(150).AlignLeft().Text($"التاريخ: {ArabicTimeFormatter.FormatDateTime(prescription.IssuedAt.ToLocalTime())}").FontSize(9).FontColor(Colors.Grey.Darken2);
                        }
                        else
                        {
                            row.ConstantItem(140).Text($"رقم الروشتة: #{prescription.Id}");
                        }
                    });

                    if (hasDiagnosis || hasVisitNotes || hasRxNotes)
                    {
                        col.Item().PaddingTop(10).Background(rowBaseColor).Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(n =>
                        {
                            if (hasDiagnosis)
                            {
                                n.Item().Text("التشخيص:").Bold().FontColor(Colors.Teal.Darken3);
                                n.Item().PaddingTop(2).Text(diagnosis!);
                            }
                            if (hasVisitNotes)
                            {
                                n.Item().PaddingTop(hasDiagnosis ? 6 : 0).Text("ملاحظات الطبيب:").Bold().FontColor(Colors.Teal.Darken3);
                                n.Item().PaddingTop(2).Text(visitNotes!);
                            }
                            if (hasRxNotes)
                            {
                                var heading = hasVisitNotes ? "ملاحظات الروشتة:" : "ملاحظات الطبيب:";
                                n.Item().PaddingTop(hasDiagnosis || hasVisitNotes ? 6 : 0).Text(heading).Bold().FontColor(Colors.Teal.Darken3);
                                n.Item().PaddingTop(2).Text(rxNotes!);
                            }
                        });
                    }

                    col.Item().PaddingTop(12).Text("℞ الأدوية الموصوفة:").FontSize(14).Bold().FontColor(Colors.Teal.Darken3);

                    col.Item().PaddingTop(8).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(28);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.ConstantColumn(60);
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            static IContainer HeaderStyle(IContainer c) =>
                                c.Background(Colors.Teal.Darken3).Padding(6).AlignRight();

                            header.Cell().Element(HeaderStyle).Text("#").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderStyle).Text("الدواء").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderStyle).Text("الجرعة").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderStyle).Text("التكرار").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderStyle).Text("المدة").FontColor(Colors.White).Bold();
                            header.Cell().Element(HeaderStyle).Text("التعليمات").FontColor(Colors.White).Bold();
                        });

                        int index = 1;
                        foreach (var item in prescription.Items)
                        {
                            var bg = index % 2 == 0 ? rowAltColor : rowBaseColor;
                            IContainer CellStyle(IContainer c) => c.Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(6);

                            var drugDisplay = string.IsNullOrWhiteSpace(item.Drug?.FullNameAr)
                                ? item.Drug?.FullNameEn ?? $"Drug #{item.DrugId}"
                                : $"{item.Drug.FullNameAr} ({item.Drug.FullNameEn})";

                            table.Cell().Element(CellStyle).Text(index.ToString());
                            table.Cell().Element(CellStyle).Text(drugDisplay).Bold();
                            table.Cell().Element(CellStyle).Text(item.Dose);
                            table.Cell().Element(CellStyle).Text(item.Frequency);
                            table.Cell().Element(CellStyle).Text($"{item.DurationDays} يوم");
                            table.Cell().Element(CellStyle).Text(item.Instructions);
                            index++;
                        }
                    });

                    if (showSignatureOnTemplate)
                    {
                        col.Item().PaddingTop(16).AlignLeft().Height(46).Image(signatureBytes!).FitArea();
                    }
                });

                if (!hasTemplate)
                {
                    page.Footer().Column(col =>
                    {
                        col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                        col.Item().PaddingTop(8).Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                if (signatureBytes is { Length: > 0 })
                                {
                                    c.Item().Height(46).AlignRight().Image(signatureBytes).FitArea();
                                }
                                c.Item().Text($"د. {prescription.Doctor?.User?.FullName ?? "-"}").FontSize(11).Bold();
                                c.Item().PaddingTop(4).Text($"كود التحقق: {verifyPayload}").FontSize(8).FontColor(Colors.Grey.Darken1);
                            });
                            row.ConstantItem(64).Height(64).Image(qrBytes);
                        });
                    });
                }
            });
        });

        return document.GeneratePdf();
    }

    private byte[]? ReadWebRootBytes(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || string.IsNullOrWhiteSpace(_env.WebRootPath))
            return null;

        var trimmed = relativePath.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_env.WebRootPath, trimmed));
        var rootFull = Path.GetFullPath(_env.WebRootPath);

        if (!fullPath.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
            return null;

        return File.ReadAllBytes(fullPath);
    }
}
