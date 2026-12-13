// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Turns the closed payroll entries of a period into KLARA lines: one line per person, calendar month and KLARA code,
/// carrying the summed quantity rounded once to two decimals (midpoint away from zero, as the klara-ch CSV list does).
/// Worked hours go to the BaseHours target, surcharge hours of every kind to the SurchargeHours target, absences to the
/// target of their absence id. A source without a target becomes a blocked line (UnmappedWageType) per person, month
/// and source; an entry whose unit differs from the unit declared for its code blocks the whole line (UnitMismatch);
/// a line whose quantity is not positive is blocked (QuantityNotPositive). Lines are ordered by person, month and code.
/// </summary>
/// <param name="employees">Persons with their closed day entries</param>
/// <param name="mapping">Klacks source to KLARA code and unit</param>
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Klacks.Api.Application.Constants;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Models.Exports.Payroll;

namespace Klacks.Api.Application.Services.Exports.Klara;

public static class KlaraLineBuilder
{
    private const string HashFieldSeparator = "|";
    private const string QuantityHashFormat = "0.00";
    private const string UnitMismatchDetail = "The Klacks quantity is in another unit than the unit declared for this KLARA code.";

    public static List<KlaraPreviewLineDto> Build(IEnumerable<PayrollEmployee> employees, KlaraWageTypeMappingDto mapping)
    {
        var lines = new List<KlaraPreviewLineDto>();

        foreach (var employee in employees)
        {
            var groups = new Dictionary<(DateOnly Month, bool Mapped, string Key), LineAccumulator>();

            foreach (var entry in employee.Entries)
            {
                var month = new DateOnly(entry.Date.Year, entry.Date.Month, 1);
                var source = SourceOf(entry);
                var target = TargetOf(entry, mapping);
                var code = target?.Code.Trim() ?? string.Empty;
                var mapped = code.Length > 0;
                var groupKey = (month, mapped, mapped ? code : source);

                if (!groups.TryGetValue(groupKey, out var accumulator))
                {
                    accumulator = new LineAccumulator(month, mapped ? code : string.Empty, mapped ? target!.Unit : entry.Unit);
                    groups[groupKey] = accumulator;
                }

                accumulator.Add(entry, source, mapped);
            }

            lines.AddRange(groups.Values.Select(a => a.ToLine(employee)));
        }

        return lines
            .OrderBy(l => l.ClientName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(l => l.ClientId)
            .ThenBy(l => l.Month)
            .ThenBy(l => l.KlaraCode, StringComparer.Ordinal)
            .ThenBy(l => l.Sources, StringComparer.Ordinal)
            .ToList();
    }

    public static string ComputeContentHash(Guid clientId, DateOnly month, string code, PayrollQuantityUnit unit, decimal quantity)
    {
        var payload = string.Join(
            HashFieldSeparator,
            clientId.ToString(),
            month.ToString(DateTimeFormats.IsoDate, CultureInfo.InvariantCulture),
            code,
            ((int)unit).ToString(CultureInfo.InvariantCulture),
            quantity.ToString(QuantityHashFormat, CultureInfo.InvariantCulture));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }

    private static string SourceOf(PayrollDayEntry entry) => entry.Kind switch
    {
        PayrollEntryKind.WorkHours => KlaraConnectorConstants.SourceBaseHours,
        PayrollEntryKind.Surcharge => KlaraConnectorConstants.SourceSurchargeHours,
        PayrollEntryKind.Absence => KlaraConnectorConstants.SourceAbsencePrefix + entry.AbsenceId,
        _ => entry.Kind.ToString(),
    };

    private static KlaraWageTypeTargetDto? TargetOf(PayrollDayEntry entry, KlaraWageTypeMappingDto mapping) => entry.Kind switch
    {
        PayrollEntryKind.WorkHours => mapping.BaseHours,
        PayrollEntryKind.Surcharge => mapping.SurchargeHours,
        PayrollEntryKind.Absence when entry.AbsenceId is { } absenceId
            => mapping.Absences.GetValueOrDefault(absenceId),
        _ => null,
    };

    private sealed class LineAccumulator
    {
        private readonly SortedSet<string> _sources = new(StringComparer.Ordinal);
        private decimal _quantity;
        private bool _unitMismatch;
        private bool _unmapped;

        public LineAccumulator(DateOnly month, string code, PayrollQuantityUnit unit)
        {
            Month = month;
            Code = code;
            Unit = unit;
        }

        private DateOnly Month { get; }

        private string Code { get; }

        private PayrollQuantityUnit Unit { get; }

        public void Add(PayrollDayEntry entry, string source, bool mapped)
        {
            _sources.Add(source);
            _quantity += entry.Quantity;
            _unmapped |= !mapped;
            _unitMismatch |= mapped && entry.Unit != Unit;
        }

        public KlaraPreviewLineDto ToLine(PayrollEmployee employee)
        {
            var quantity = Math.Round(_quantity, KlaraConnectorConstants.QuantityDecimals, MidpointRounding.AwayFromZero);
            var line = new KlaraPreviewLineDto
            {
                ClientId = employee.ClientId,
                IdNumber = employee.IdNumber,
                ClientName = employee.FullName,
                Month = Month,
                KlaraCode = Code,
                Unit = Unit,
                Quantity = quantity,
                Sources = string.Join(KlaraConnectorConstants.SourceSeparator, _sources),
                ContentHash = ComputeContentHash(employee.ClientId, Month, Code, Unit, quantity),
            };

            if (_unmapped)
            {
                line.BlockReason = KlaraLineBlockReason.UnmappedWageType;
            }
            else if (_unitMismatch)
            {
                line.BlockReason = KlaraLineBlockReason.UnitMismatch;
                line.BlockDetail = UnitMismatchDetail;
            }
            else if (quantity <= 0m)
            {
                line.BlockReason = KlaraLineBlockReason.QuantityNotPositive;
            }

            return line;
        }
    }
}
