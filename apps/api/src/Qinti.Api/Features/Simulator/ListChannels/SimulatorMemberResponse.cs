using Qinti.Api.Infrastructure.Database;

namespace Qinti.Api.Features.Simulator.ListChannels;

/// <summary>A member of the business, who writes with a role.</summary>
/// <param name="Phone">Number in E.164.</param>
/// <param name="Name">Name to show.</param>
/// <param name="Roles">OWNER, ADMIN, CASHIER or COURIER; a number can have several.</param>
public sealed record SimulatorMemberResponse(string Phone, string Name, IReadOnlyList<MemberRole> Roles);
