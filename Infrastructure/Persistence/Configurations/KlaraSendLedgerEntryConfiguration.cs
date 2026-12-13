// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// EF Core configuration of the KLARA send ledger: soft-delete query filter, the quantity with two decimals, the foreign
/// key to the run and the partial unique index on (client, month, KLARA code) over the blocking states (Pending, Sent,
/// Uncertain, ResolvedSent). The index makes the database refuse a second send of the same person, month and code from
/// any period or parallel run (23505, surfaced as a duplicate); Rejected and ResolvedNotSent rows stay outside it, so
/// such a line can be sent again.
/// </summary>
using System.Globalization;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Models.Exports.Klara;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Klacks.Api.Infrastructure.Persistence.Configurations;

public class KlaraSendLedgerEntryConfiguration : IEntityTypeConfiguration<KlaraSendLedgerEntry>
{
    private const string BlockingFilterFormat = "\"is_deleted\" = false AND \"state\" IN ({0})";
    private const string StateSeparator = ", ";
    private static readonly string CharColumnType = $"char({KlaraLedgerLimits.ContentHashLength})";

    public static readonly string BlockingFilter = string.Format(
        CultureInfo.InvariantCulture,
        BlockingFilterFormat,
        string.Join(StateSeparator, KlaraSendLedgerEntry.BlockingStates.Select(s => ((int)s).ToString(CultureInfo.InvariantCulture))));

    public void Configure(EntityTypeBuilder<KlaraSendLedgerEntry> builder)
    {
        builder.HasQueryFilter(e => !e.IsDeleted);
        builder.Property(e => e.Quantity).HasPrecision(KlaraLedgerLimits.QuantityPrecision, KlaraLedgerLimits.QuantityScale);
        builder.Property(e => e.ContentHash).HasColumnType(CharColumnType);

        builder.HasOne<KlaraSendRun>()
            .WithMany()
            .HasForeignKey(e => e.RunId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.ClientId, e.Month, e.KlaraCode })
            .IsUnique()
            .HasFilter(BlockingFilter);
        builder.HasIndex(e => e.RunId);
    }
}
