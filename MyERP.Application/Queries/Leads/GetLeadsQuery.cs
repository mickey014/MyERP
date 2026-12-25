using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Leads;

namespace MyERP.Application.Queries.Leads;

/// <summary>The leads list: newest first, with the pipeline chips.</summary>
public sealed record GetLeadsQuery(
    string? Search = null,
    int? LeadStatusId = null,
    bool Mine = false,
    string? CurrentUserId = null)
    : IQuery<LeadListReadModel>;
