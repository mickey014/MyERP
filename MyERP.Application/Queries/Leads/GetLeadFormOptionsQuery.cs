using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Leads;

namespace MyERP.Application.Queries.Leads;

/// <summary>The status and source lookups the lead form needs.</summary>
public sealed record GetLeadFormOptionsQuery : IQuery<LeadFormOptionsReadModel>;
