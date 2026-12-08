using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace IchigoPrinting.Hubs;

[AllowAnonymous]
public sealed class ChatHub(ChatAccess access) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var http = Context.GetHttpContext();
        var actor = http is null ? null : await access.IdentifyAsync(http);
        if (actor is null)
        {
            Context.Abort();
            return;
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, actor.Group, Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }
}
