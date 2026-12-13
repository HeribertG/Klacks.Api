// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;

namespace Klacks.Api.Application.Queries.Exports.Klara;

/// <summary>
/// Lists the KLARA ledger rows whose outcome is unknown (Uncertain, Pending).
/// </summary>
public record ListOpenKlaraLedgerEntriesQuery() : IRequest<List<KlaraLedgerEntryDto>>;
