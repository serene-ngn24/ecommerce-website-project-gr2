using System.Collections.Concurrent;

namespace IchigoPrinting.Services;

public sealed record CartAddOutcome(CartChangeResult Result, string? Message = null,
    bool HadFiles = false, bool AllFilesSaved = false);

// A short-lived request key prevents a retry or double click from creating another CartItem
// in this single MVC process. The key is scoped to the authenticated customer.
public sealed class CartAddRegistry
{
    private sealed record Entry(DateTime CreatedAt,
        Lazy<Task<CartAddOutcome>> Work);

    private readonly ConcurrentDictionary<string, Entry> entries = new();

    public async Task<CartAddOutcome> RunAsync(string userId, Guid requestId,
        Func<Task<CartAddOutcome>> action)
    {
        var expiredBefore = DateTime.UtcNow.AddMinutes(-30);
        foreach (var (oldKey, value) in entries)
            if (value.CreatedAt < expiredBefore)
                entries.TryRemove(new KeyValuePair<string, Entry>(oldKey, value));
        var key = userId + ":" + requestId.ToString("N");
        var entry = entries.GetOrAdd(key, _ => new Entry(DateTime.UtcNow,
            new Lazy<Task<CartAddOutcome>>(action, LazyThreadSafetyMode.ExecutionAndPublication)));
        try { return await entry.Work.Value; }
        catch
        {
            entries.TryRemove(new KeyValuePair<string, Entry>(key, entry));
            throw;
        }
    }
}
