using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Leads;

namespace MyERP.Application.Queries.Leads;

public sealed record GetLeadByIdQuery(int LeadId) : IQuery<LeadReadModel?>;
