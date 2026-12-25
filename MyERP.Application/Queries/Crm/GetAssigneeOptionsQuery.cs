using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Crm;

namespace MyERP.Application.Queries.Crm;

/// <summary>
/// The "Assigned to" dropdown. Pass the record's current owner when editing so
/// an inactive owner is retained as a selected option.
/// </summary>
public sealed record GetAssigneeOptionsQuery(string? SelectedId = null)
    : IQuery<AssigneeOptionsReadModel>;
