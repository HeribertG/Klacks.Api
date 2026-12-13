// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// EF Core configuration of the KLARA send run: soft-delete query filter and the planned lines as jsonb.
/// </summary>
using Klacks.Api.Domain.Models.Exports.Klara;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Klacks.Api.Infrastructure.Persistence.Configurations;

public class KlaraSendRunConfiguration : IEntityTypeConfiguration<KlaraSendRun>
{
    private const string JsonbColumnType = "jsonb";

    public void Configure(EntityTypeBuilder<KlaraSendRun> builder)
    {
        builder.HasQueryFilter(r => !r.IsDeleted);
        builder.Property(r => r.PlannedLinesJson).HasColumnType(JsonbColumnType);
    }
}
