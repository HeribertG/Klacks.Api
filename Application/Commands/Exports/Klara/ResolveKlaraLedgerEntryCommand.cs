// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;

namespace Klacks.Api.Application.Commands.Exports.Klara;

/// <summary>
/// Clears an uncertain KLARA ledger row after an administrator checked KLARA, with a mandatory note.
/// </summary>
public record ResolveKlaraLedgerEntryCommand(Guid EntryId, KlaraResolveLedgerRequest Resolution) : IRequest<KlaraLedgerEntryDto>;
