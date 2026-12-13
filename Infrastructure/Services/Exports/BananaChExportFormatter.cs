// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Formats employee-centric payroll data for the Time Sheet (Zeiterfassung) of Banana Accounting Plus (Banana.ch SA,
/// Switzerland) as a ZIP with one tab-separated text file per employee and calendar year, named
/// "banana-timesheet-&lt;IdNumber&gt;-&lt;yyyy&gt;.txt". The first line holds the case-sensitive Time Sheet Journal
/// column names (NameXml) Date, TimeWork1, TimeSurchargeManual, TimeAbsenceSick, TimeAbsenceHoliday,
/// TimeAbsenceService, TimeAbsenceOther and Notes; every following line is one date of that employee and year,
/// carrying the sum of all entries of that date per column.
/// </summary>
/// <remarks>
/// Sources: Banana support answer of 2026-12-01 (hours belong in the Time Sheet, a CSV/TSV with the Time Sheet NameXml
/// column names, one time sheet file per person) and the Time Sheet documentation
/// (https://www.banana.ch/doc/en/node/10163, file rules https://www.banana.ch/doc/en/node/9966): tab separator, first
/// line = NameXml, dates yyyy-MM-dd, UTF-8. Banana keeps one time sheet file per employee and year and its Journal has
/// no employee column, so the file name carries the Klacks IdNumber (never a name). Klacks has no payroll role here:
/// Banana does not calculate wages.
/// UNVERIFIED pending a manual import test (docs/knowledge/banana-import-test-2026-12-11): the time notation Banana
/// reads from a file (this formatter writes h:mm, e.g. 8:30, hours may exceed 24) and whether Data &gt; Import Rows
/// fills the existing day rows of the Journal or appends new ones. The notation lives in FormatTime only.
/// Mapping: worked hours go to TimeWork1 and surcharges (time, never money) to TimeSurchargeManual; neither needs a
/// wage type. An absence goes to the column named by the WageType of its entry in config.AbsenceMappingJson
/// ({"&lt;absenceId&gt;":{"WageType":"Sick|Holiday|Service|Other"}}, case-insensitive). Protected and total columns
/// and TimeDayType are not written; a public holiday is a day type in Banana, not an absence.
/// Skip accounting: an absence without id, without mapping or with a WageType that names no Banana column counts as
/// SkippedAbsenceCount; a day-based entry (on-call duty) has no Banana column and counts as
/// SkippedUnsupportedUnitCount; an unknown entry kind counts as SkippedUnsupportedKindCount. The only text written is
/// the fixed Notes value, so the file carries no user-entered text. RecordCount is the number of date lines.
/// </remarks>
using System.Globalization;
using System.IO.Compression;
using System.Text;
using Klacks.Api.Application.Constants;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Interfaces.Exports;
using Klacks.Api.Domain.Models.Exports.Payroll;

namespace Klacks.Api.Infrastructure.Services.Exports;

public class BananaChExportFormatter : IPayrollExportFormatter
{
    private const string Delimiter = "\t";
    private const string LineEnding = "\n";
    private const string EmptyField = "";
    private const string NotesValue = "Klacks";
    private const string TimeFormat = "{0}{1}:{2:D2}";
    private const string NegativeSign = "-";
    private const int MinutesPerHour = 60;
    private const string ZipEntryNamePattern = "banana-timesheet-{0}-{1}.txt";
    private const string DuplicateEntrySuffixPattern = "{0}_{1}";
    private const int FirstDuplicateSuffix = 2;
    private const string YearFormat = "D4";

    private const int WorkColumn = 0;
    private const int SurchargeColumn = 1;
    private const int SickColumn = 2;
    private const int HolidayColumn = 3;
    private const int ServiceColumn = 4;
    private const int OtherColumn = 5;
    private const int TimeColumnCount = 6;

    private static readonly string[] HeaderColumns =
    [
        "Date",
        "TimeWork1",
        "TimeSurchargeManual",
        "TimeAbsenceSick",
        "TimeAbsenceHoliday",
        "TimeAbsenceService",
        "TimeAbsenceOther",
        "Notes",
    ];

    private static readonly IReadOnlyDictionary<string, int> AbsenceColumnByWageType =
        new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            [PayrollExportConstants.BananaAbsenceSick] = SickColumn,
            [PayrollExportConstants.BananaAbsenceHoliday] = HolidayColumn,
            [PayrollExportConstants.BananaAbsenceService] = ServiceColumn,
            [PayrollExportConstants.BananaAbsenceOther] = OtherColumn,
        };

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    public string FormatKey => PayrollExportConstants.FormatKeyBananaCh;

    public string ContentType => PayrollExportConstants.ContentTypeZip;

    public string FileExtension => PayrollExportConstants.FileExtensionZip;

    public PayrollExportResult Format(PayrollExportData data, PayrollExportGroupConfig config)
    {
        if (data.Employees.Count == 0)
        {
            return new PayrollExportResult { Content = [] };
        }

        var counter = new PayrollExportSkipCounter();
        var absenceMapping = PayrollAbsenceMappingParser.Parse<PayrollAbsenceMapping>(config.AbsenceMappingJson, counter);
        var recordCount = 0;

        using var memoryStream = new MemoryStream();

        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var usedEntryNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var employee in data.Employees)
            {
                var days = CollectDays(employee, absenceMapping, counter);

                foreach (var year in days.Keys.Select(d => d.Year).Distinct().Order())
                {
                    var rows = days.Where(d => d.Key.Year == year).OrderBy(d => d.Key).ToList();
                    var entryName = BuildEntryName(employee, year, usedEntryNames);
                    WriteZipEntry(archive, entryName, Utf8WithoutBom.GetBytes(BuildFile(rows)));
                    recordCount += rows.Count;
                }
            }
        }

        return counter.ToResult(memoryStream.ToArray(), recordCount);
    }

    private static SortedDictionary<DateOnly, decimal?[]> CollectDays(
        PayrollEmployee employee,
        Dictionary<string, PayrollAbsenceMapping> absenceMapping,
        PayrollExportSkipCounter counter)
    {
        var days = new SortedDictionary<DateOnly, decimal?[]>();

        foreach (var entry in employee.Entries)
        {
            var column = ResolveColumn(entry, absenceMapping, counter);
            if (column is null)
            {
                continue;
            }

            if (!days.TryGetValue(entry.Date, out var values))
            {
                values = new decimal?[TimeColumnCount];
                days[entry.Date] = values;
            }

            values[column.Value] = (values[column.Value] ?? 0m) + entry.Quantity;
            counter.Emitted++;
        }

        return days;
    }

    private static int? ResolveColumn(
        PayrollDayEntry entry,
        Dictionary<string, PayrollAbsenceMapping> absenceMapping,
        PayrollExportSkipCounter counter)
    {
        switch (entry.Kind)
        {
            case PayrollEntryKind.WorkHours when entry.Unit != PayrollQuantityUnit.Hours:
            case PayrollEntryKind.Surcharge when entry.Unit != PayrollQuantityUnit.Hours:
                counter.UnsupportedUnits++;
                return null;

            case PayrollEntryKind.WorkHours:
                return WorkColumn;

            case PayrollEntryKind.Surcharge:
                return SurchargeColumn;

            case PayrollEntryKind.Absence:
                var key = entry.AbsenceId?.ToString();
                var wageType = key != null && absenceMapping.TryGetValue(key, out var mapping)
                    ? mapping?.WageType?.Trim()
                    : null;
                if (string.IsNullOrEmpty(wageType) || !AbsenceColumnByWageType.TryGetValue(wageType, out var column))
                {
                    counter.UnmappedAbsences++;
                    return null;
                }

                if (entry.Unit != PayrollQuantityUnit.Hours)
                {
                    counter.UnsupportedUnits++;
                    return null;
                }

                return column;

            default:
                counter.UnsupportedKinds++;
                return null;
        }
    }

    private static string BuildFile(List<KeyValuePair<DateOnly, decimal?[]>> rows)
    {
        var sb = new StringBuilder();
        AppendLine(sb, HeaderColumns);

        foreach (var (date, values) in rows)
        {
            var fields = new string[HeaderColumns.Length];
            fields[0] = date.ToString(DateTimeFormats.IsoDate, CultureInfo.InvariantCulture);

            for (var column = 0; column < TimeColumnCount; column++)
            {
                fields[column + 1] = values[column] is { } hours ? FormatTime(hours) : EmptyField;
            }

            fields[^1] = NotesValue;
            AppendLine(sb, fields);
        }

        return sb.ToString();
    }

    private static void AppendLine(StringBuilder sb, string[] fields)
    {
        sb.Append(string.Join(Delimiter, fields));
        sb.Append(LineEnding);
    }

    internal static string FormatTime(decimal hours)
    {
        var totalMinutes = (long)Math.Round(hours * MinutesPerHour, MidpointRounding.AwayFromZero);
        var sign = totalMinutes < 0 ? NegativeSign : EmptyField;
        var absoluteMinutes = Math.Abs(totalMinutes);
        return string.Format(
            CultureInfo.InvariantCulture,
            TimeFormat,
            sign,
            absoluteMinutes / MinutesPerHour,
            absoluteMinutes % MinutesPerHour);
    }

    private static string BuildEntryName(PayrollEmployee employee, int year, HashSet<string> usedEntryNames)
    {
        var idNumber = employee.IdNumber.ToString(CultureInfo.InvariantCulture);
        var yearText = year.ToString(YearFormat, CultureInfo.InvariantCulture);
        var entryName = string.Format(CultureInfo.InvariantCulture, ZipEntryNamePattern, idNumber, yearText);

        var suffix = FirstDuplicateSuffix;
        while (!usedEntryNames.Add(entryName))
        {
            var suffixedId = string.Format(CultureInfo.InvariantCulture, DuplicateEntrySuffixPattern, idNumber, suffix);
            entryName = string.Format(CultureInfo.InvariantCulture, ZipEntryNamePattern, suffixedId, yearText);
            suffix++;
        }

        return entryName;
    }

    private static void WriteZipEntry(ZipArchive archive, string entryName, byte[] content)
    {
        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using var entryStream = entry.Open();
        entryStream.Write(content, 0, content.Length);
    }
}
