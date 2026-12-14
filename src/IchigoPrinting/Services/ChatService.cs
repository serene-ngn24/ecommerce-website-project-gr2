using IchigoPrinting.Data;
using IchigoPrinting.Hubs;
using IchigoPrinting.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class ChatService(AppDbContext db, TimeProvider clock, IHubContext<ChatHub> hub, ILogger<ChatService> log)
{
    private IQueryable<ChatConversation> Owned(ChatActor actor) => actor.UserId is not null
        ? db.ChatConversations.Where(item => item.CustomerId == actor.UserId)
        : db.ChatConversations.Where(item => item.GuestKey == actor.GuestKey);

    public async Task<ChatPage> CustomerPageAsync(ChatActor actor, long after, CancellationToken ct)
    {
        var conversation = await Owned(actor).AsNoTracking().SingleOrDefaultAsync(ct);
        return await PageAsync(actor, conversation, after, ct);
    }

    public async Task<ChatPage?> StaffPageAsync(ChatActor actor, long id, long after, CancellationToken ct)
    {
        var conversation = await db.ChatConversations.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);
        if (conversation is null) return null;
        var page = await PageAsync(actor, conversation, after, ct);
        // The customer card only changes when the thread changes hands, so it is sent with the first page only.
        return after > 0 || conversation.CustomerId is null ? page : page with { Customer = await CustomerCardAsync(conversation.CustomerId, ct) };
    }

    /// <summary>Who the staff member is talking to, with recent orders so questions about an order need no lookup.</summary>
    private async Task<ChatCustomer?> CustomerCardAsync(string customerId, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().Where(item => item.Id == customerId)
            .Select(item => new { item.FullName, item.Email, item.PhoneNumber }).SingleOrDefaultAsync(ct);
        if (user is null) return null;
        var orders = await db.Orders.AsNoTracking().Where(item => item.UserId == customerId)
            .OrderByDescending(item => item.CreatedAt).Take(5)
            .Select(item => new { item.Id, item.OrderCode, item.Status, item.CreatedAt }).ToListAsync(ct);
        return new(user.FullName ?? user.Email ?? "Khách hàng", user.Email, user.PhoneNumber,
            orders.Select(item => new ChatCustomerOrder(item.Id, item.OrderCode, OrderStatusName(item.Status), item.CreatedAt)).ToList());
    }

    private static string OrderStatusName(OrderStatus status) => OrderStatusText.Label(status);

    private async Task<ChatPage> PageAsync(ChatActor actor, ChatConversation? thread, long after, CancellationToken ct)
    {
        if (thread is null)
        {
            return new(actor.Session, null, [], false);
        }
        var messages = await db.ChatMessages.AsNoTracking()
            .Where(item => item.ConversationId == thread.Id && item.Id > after)
            .OrderBy(item => item.Id).Take(101)
            .Select(item => new ChatLine(item.Id, item.Body, item.FromStaff, item.SentAt, item.ProductName, item.Image != null, item.ProductOptionLabel))
            .ToListAsync(ct);
        var hasMore = messages.Count > 100;
        if (hasMore) messages.RemoveAt(100);
        var context = actor.IsStaff
            ? await db.ChatMessages.Where(item => item.ConversationId == thread.Id && item.ProductName != null)
                .OrderByDescending(item => item.Id).Select(item => new { item.ProductName, item.ProductOptionLabel }).FirstOrDefaultAsync(ct)
            : null;
        return new(actor.Session, new ChatThread(thread.Id, thread.IsResolved, thread.AssignedStaffId != null,
            actor.IsStaff && thread.AssignedStaffId == actor.UserId, thread.StaffReadThrough, context?.ProductName, context?.ProductOptionLabel), messages, hasMore);
    }

    /// <summary>Every open thread, then the most recent resolved ones; older resolved threads stay in the database.</summary>
    public async Task<List<ChatInboxItem>> InboxAsync(ChatActor actor, CancellationToken ct)
    {
        var open = await InboxQuery(actor, db.ChatConversations.AsNoTracking().Where(item => !item.IsResolved))
            .ToListAsync(ct);
        var resolved = await InboxQuery(actor, db.ChatConversations.AsNoTracking().Where(item => item.IsResolved))
            .Take(ResolvedInboxLimit).ToListAsync(ct);
        return [.. open, .. resolved];
    }

    public const int ResolvedInboxLimit = 50;

    private IQueryable<ChatInboxItem> InboxQuery(ChatActor actor, IQueryable<ChatConversation> source) => source
        .OrderByDescending(item => item.UpdatedAt).ThenByDescending(item => item.Id)
        .Select(item => new ChatInboxItem(item.Id, item.GuestKey != null, item.IsResolved, item.AssignedStaffId != null,
            item.AssignedStaffId == actor.UserId, item.UpdatedAt,
            item.Messages.Count(message => !message.FromStaff && message.Id > item.StaffReadThrough),
            item.Messages.OrderByDescending(message => message.Id).Select(message => message.Body).FirstOrDefault(),
            item.Messages.Where(message => message.ProductName != null).OrderByDescending(message => message.Id)
                .Select(message => message.ProductName).FirstOrDefault(),
            db.Users.Where(user => user.Id == item.CustomerId).Select(user => user.FullName ?? user.Email).FirstOrDefault()));

    public async Task<ChatMessageImage?> ImageAsync(ChatActor actor, long messageId, CancellationToken ct)
    {
        var messages = db.ChatMessages.AsNoTracking().Where(item => item.Id == messageId);
        if (!actor.IsStaff)
            messages = messages.Where(item => Owned(actor).Any(thread => thread.Id == item.ConversationId));
        return await messages.Select(item => item.Image).SingleOrDefaultAsync(ct);
    }

    public async Task<ChatAction> SendAsync(ChatActor actor, long? staffConversationId, ChatDraft draft, CancellationToken ct,
        ChatMessageImage? image = null)
    {
        var body = draft.Text?.Trim();
        if (image != null && string.IsNullOrEmpty(body)) body = "Ảnh đính kèm";
        if (string.IsNullOrEmpty(body) || body.Length > 1000 || draft.ClientMessageId == Guid.Empty)
        {
            return new(400, "Nhập tin nhắn từ 1 đến 1.000 ký tự.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var conversation = actor.IsStaff
            ? await db.ChatConversations.SingleOrDefaultAsync(item => item.Id == staffConversationId, ct)
            : await Owned(actor).SingleOrDefaultAsync(ct);

        if (conversation is not null)
        {
            var duplicate = await db.ChatMessages.AsNoTracking().SingleOrDefaultAsync(item =>
                item.ConversationId == conversation.Id && item.ClientMessageId == draft.ClientMessageId, ct);
            if (duplicate is not null)
            {
                return duplicate.FromStaff == actor.IsStaff && duplicate.SenderUserId == actor.UserId
                    ? new(200, MessageId: duplicate.Id)
                    : new(409, "Không thể dùng lại mã tin nhắn này.");
            }
        }
        if (actor.IsStaff && (conversation is null || conversation.IsResolved || conversation.AssignedStaffId != actor.UserId))
        {
            return new(409, "Hãy nhận hội thoại đang mở trước khi trả lời.");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var cutoff = now.AddMinutes(-1);
        var recent = db.ChatMessages.Where(item => item.SentAt >= cutoff);
        var count = actor.UserId is not null
            ? await recent.CountAsync(item => item.SenderUserId == actor.UserId, ct)
            : conversation is null ? 0 : await recent.CountAsync(item => item.ConversationId == conversation.Id && !item.FromStaff, ct);
        if (count >= 12)
        {
            return new(429, "Bạn đang gửi quá nhanh. Hãy thử lại sau một phút.");
        }

        int? productId = null;
        string? productName = null;
        int? optionId = null;
        string? optionLabel = null;
        if (!actor.IsStaff && !string.IsNullOrWhiteSpace(draft.ProductSlug))
        {
            var product = await db.Products.Where(item => item.Slug == draft.ProductSlug && item.IsActive && item.Category.IsActive)
                .Select(item => new { item.Id, item.Name }).SingleOrDefaultAsync(ct);
            if (product is null) return new(400, "Sản phẩm này hiện không còn trong danh mục.");
            productId = product.Id;
            productName = product.Name;
        }
        if (!actor.IsStaff && draft.ProductOptionId is int requestedOption)
        {
            var option = await db.ProductOptions.Where(item => item.Id == requestedOption && item.ProductId == productId && item.IsActive)
                .Select(item => new { item.Id, item.Size, item.Material, item.PrintSides }).SingleOrDefaultAsync(ct);
            if (option is null) return new(400, "Quy cách đã chọn không còn phù hợp. Hãy chọn lại trên trang sản phẩm.");
            optionId = option.Id;
            optionLabel = $"{option.Size}, {option.Material}, {option.PrintSides} mặt";
        }

        if (conversation is null)
        {
            conversation = new ChatConversation { CustomerId = actor.UserId, GuestKey = actor.GuestKey };
            db.ChatConversations.Add(conversation);
        }
        if (!actor.IsStaff && conversation.IsResolved)
        {
            conversation.IsResolved = false;
            conversation.AssignedStaffId = null;
        }
        conversation.UpdatedAt = now;
        var message = new ChatMessage
        {
            Conversation = conversation, SenderUserId = actor.UserId, FromStaff = actor.IsStaff,
            ClientMessageId = draft.ClientMessageId, Body = body, SentAt = now,
            ProductId = productId, ProductName = productName, ProductOptionId = optionId, ProductOptionLabel = optionLabel, Image = image
        };
        db.ChatMessages.Add(message);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await NotifyAsync(conversation);
        return new(200, MessageId: message.Id);
    }

    public async Task<ChatAction> ClaimAsync(ChatActor actor, long id, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var changed = await db.ChatConversations.Where(item => item.Id == id && !item.IsResolved && item.AssignedStaffId == null)
            .ExecuteUpdateAsync(change => change.SetProperty(item => item.AssignedStaffId, actor.UserId)
                .SetProperty(item => item.UpdatedAt, now), ct);
        var thread = await db.ChatConversations.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);
        if (thread is null) return new(404, "Không tìm thấy hội thoại.");
        if (changed == 1) await NotifyAsync(thread);
        return !thread.IsResolved && thread.AssignedStaffId == actor.UserId
            ? new(200)
            : new(409, thread.IsResolved ? "Hội thoại đã được giải quyết." : "Nhân viên khác đã nhận hội thoại này.");
    }

    public async Task<ChatAction> ResolveAsync(ChatActor actor, long id, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var changed = await db.ChatConversations.Where(item => item.Id == id && !item.IsResolved && item.AssignedStaffId == actor.UserId)
            .ExecuteUpdateAsync(change => change.SetProperty(item => item.IsResolved, true)
                .SetProperty(item => item.UpdatedAt, now), ct);
        var thread = await db.ChatConversations.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);
        if (thread is null) return new(404, "Không tìm thấy hội thoại.");
        if (changed == 1) await NotifyAsync(thread);
        return thread.IsResolved && thread.AssignedStaffId == actor.UserId
            ? new(200)
            : new(409, "Chỉ nhân viên đang phụ trách mới có thể giải quyết hội thoại.");
    }

    public async Task<ChatAction> ReleaseAsync(ChatActor actor, long id, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var changed = await db.ChatConversations.Where(item => item.Id == id && !item.IsResolved && item.AssignedStaffId == actor.UserId)
            .ExecuteUpdateAsync(change => change.SetProperty(item => item.AssignedStaffId, (string?)null)
                .SetProperty(item => item.UpdatedAt, now), ct);
        var thread = await db.ChatConversations.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);
        if (thread is null) return new(404, "Không tìm thấy hội thoại.");
        if (changed == 1) await NotifyAsync(thread);
        return changed == 1 ? new(200) : new(409, "Chỉ nhân viên đang phụ trách mới có thể trả hội thoại về hàng chờ.");
    }

    /// <summary>Staff replies the customer has not seen yet, counted after the last message id the browser showed.</summary>
    public async Task<ChatUnread> CustomerUnreadAsync(ChatActor actor, long after, CancellationToken ct)
    {
        var thread = await Owned(actor).AsNoTracking().Select(item => (long?)item.Id).SingleOrDefaultAsync(ct);
        if (thread is null) return new(false, 0, 0);
        var replies = db.ChatMessages.AsNoTracking().Where(item => item.ConversationId == thread && item.FromStaff);
        var latest = await replies.MaxAsync(item => (long?)item.Id, ct) ?? 0;
        var count = await replies.CountAsync(item => item.Id > after, ct);
        return new(true, Math.Min(count, 99), latest);
    }

    /// <summary>
    /// Moves the chat a visitor started before signing in into the customer's own conversation.
    /// The guest cookie proves the visitor owned that thread, so no message changes hands between people.
    /// </summary>
    public async Task<bool> AdoptGuestConversationAsync(string guestKey, string customerId, CancellationToken ct)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var guest = await db.ChatConversations.SingleOrDefaultAsync(item => item.GuestKey == guestKey, ct);
            if (guest is null) return true;
            var own = await db.ChatConversations.SingleOrDefaultAsync(item => item.CustomerId == customerId, ct);
            if (own is null)
            {
                guest.GuestKey = null;
                guest.CustomerId = customerId;
                own = guest;
            }
            else
            {
                var guestUnread = await db.ChatMessages.AnyAsync(item =>
                    item.ConversationId == guest.Id && !item.FromStaff && item.Id > guest.StaffReadThrough, ct);
                await db.ChatMessages.Where(item => item.ConversationId == guest.Id)
                    .ExecuteUpdateAsync(change => change.SetProperty(item => item.ConversationId, own.Id), ct);
                if (guestUnread) own.StaffReadThrough = Math.Min(own.StaffReadThrough, guest.StaffReadThrough);
                if (!guest.IsResolved && own.IsResolved)
                {
                    // Same rule as a customer writing again: the thread reopens for whoever was helping the guest, or the queue.
                    own.IsResolved = false;
                    own.AssignedStaffId = guest.AssignedStaffId;
                }
                else if (!guest.IsResolved)
                {
                    own.AssignedStaffId ??= guest.AssignedStaffId;
                }
                if (guest.UpdatedAt > own.UpdatedAt) own.UpdatedAt = guest.UpdatedAt;
                db.ChatConversations.Remove(guest);
            }
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            await NotifyAsync(own);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Signing in must still work. The guest cookie is kept, so the next request tries the move again.
            log.LogWarning(exception, "Could not move the guest chat into the customer account.");
            return false;
        }
    }

    public async Task<ChatAction> MarkReadAsync(long id, long through, CancellationToken ct)
    {
        var readThrough = await db.ChatMessages.Where(item => item.ConversationId == id && !item.FromStaff && item.Id <= through)
            .MaxAsync(item => (long?)item.Id, ct) ?? 0;
        var changed = await db.ChatConversations.Where(item => item.Id == id && item.StaffReadThrough < readThrough)
            .ExecuteUpdateAsync(change => change.SetProperty(item => item.StaffReadThrough, readThrough), ct);
        if (changed != 0)
        {
            // The customer sees "Nhân viên đã xem", so their browser is told as well.
            var thread = await db.ChatConversations.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);
            await NotifyAsync(thread);
        }
        return new(200);
    }

    private async Task NotifyAsync(ChatConversation? conversation)
    {
        try
        {
            if (conversation is null)
            {
                await hub.Clients.Group("staff-chat").SendAsync("Changed");
                return;
            }
            var customer = new ChatActor(conversation.CustomerId, conversation.GuestKey, false);
            await hub.Clients.Groups("staff-chat", customer.Group).SendAsync("Changed");
        }
        catch (Exception exception)
        {
            // The database write has completed. Reconnect and periodic reads recover any missed signal.
            log.LogWarning(exception, "Could not deliver the chat update signal.");
        }
    }
}

public sealed record ChatDraft(Guid ClientMessageId, string? Text, string? ProductSlug, int? ProductOptionId = null);
public sealed record ChatUnread(bool HasConversation, int Count, long LatestStaffMessageId);
public sealed record ChatAction(int Status, string? Error = null, long? MessageId = null);
public sealed record ChatLine(long Id, string Body, bool FromStaff, DateTime SentAt, string? ProductName, bool HasImage, string? ProductOptionLabel);
public sealed record ChatThread(long Id, bool IsResolved, bool IsAssigned, bool AssignedToMe, long ReadThrough, string? ProductName, string? ProductOptionLabel);
public sealed record ChatPage(string Session, ChatThread? Thread, IReadOnlyList<ChatLine> Messages, bool HasMore,
    ChatCustomer? Customer = null);
public sealed record ChatInboxItem(long Id, bool IsGuest, bool IsResolved, bool IsAssigned, bool AssignedToMe, DateTime UpdatedAt,
    int Unread, string? LastMessage, string? ProductName, string? CustomerName);
public sealed record ChatCustomer(string Name, string? Email, string? PhoneNumber, IReadOnlyList<ChatCustomerOrder> Orders);
public sealed record ChatCustomerOrder(int Id, string OrderCode, string Status, DateTime CreatedAt);
