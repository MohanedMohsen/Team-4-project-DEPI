using MediCare.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Hubs;

public class ReceptionHub : Hub
{
    public Task JoinReceptionGroup()
        => Groups.AddToGroupAsync(Context.ConnectionId, "Reception");

    public Task JoinDoctorGroup(int doctorId)
        => Groups.AddToGroupAsync(Context.ConnectionId, $"Doctor_{doctorId}");

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Doctor},{AppRoles.Reception}")]
    public Task JoinStaffChatGroup()
        => Groups.AddToGroupAsync(Context.ConnectionId, "StaffChat");
}
