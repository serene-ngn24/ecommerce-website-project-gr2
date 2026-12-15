using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public enum CartChangeStatus { Success, Invalid, Unavailable, NotFound, Conflict }

public sealed record CartChangeResult(CartChangeStatus Status, int? CartItemId = null);

public sealed class CartService(AppDbContext db, ProductCatalog catalog, DesignStorage? storage = null)
{
    private static readonly IReadOnlyDictionary<string, string[]> Complements =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["slogan"] = ["quat", "anh-in"],
            ["quat"] = ["slogan", "anh-in"],
            ["anh-in"] = ["phu-kien-mica", "huy-hieu"],
            ["huy-hieu"] = ["anh-in", "phu-kien-mica"],
            ["phu-kien-mica"] = ["anh-in", "huy-hieu"]
        };

    public async Task<long> GetBadgeQuantityAsync(string userId, CancellationToken cancellationToken) =>
        await db.CartItems.Where(item => item.UserId == userId)
            .SumAsync(item => (long?)item.Quantity, cancellationToken) ?? 0L;

    public async Task<CartChangeResult> AddAsync(string userId, AddCartItemInput input,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || input.ProductOptionId <= 0 || input.Quantity <= 0 ||
            input.CustomerNote?.Length > 2000)
            return new(CartChangeStatus.Invalid);

        var option = await db.ProductOptions.AsNoTracking()
            .Where(item => item.Id == input.ProductOptionId)
            .Select(item => new { item.ProductId })
            .SingleOrDefaultAsync(cancellationToken);
        if (option is null) return new(CartChangeStatus.NotFound);

        var price = (await catalog.GetOptionPricesAsync(option.ProductId, cancellationToken))
            .SingleOrDefault(item => item.ProductOptionId == input.ProductOptionId);
        if (price is null) return new(CartChangeStatus.Unavailable);
        if (price.CurrentPrice > 0 && input.Quantity > long.MaxValue / price.CurrentPrice)
            return new(CartChangeStatus.Invalid);

        // Each personalized request gets its own CartItem. GD5-04 attaches files after this ID exists.
        var item = new CartItem
        {
            UserId = userId,
            ProductOptionId = input.ProductOptionId,
            Quantity = input.Quantity,
            CustomerNote = string.IsNullOrWhiteSpace(input.CustomerNote) ? null : input.CustomerNote.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        db.CartItems.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return new(CartChangeStatus.Success, item.Id);
    }

    public async Task<CartChangeResult> AddRecommendedAsync(string userId, IReadOnlyCollection<int> productOptionIds,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || productOptionIds.Count == 0 ||
            productOptionIds.Any(id => id <= 0))
            return new(CartChangeStatus.Invalid);

        var options = await db.ProductOptions.AsNoTracking()
            .Where(option => productOptionIds.Contains(option.Id) && option.IsActive &&
                option.Product.IsActive && option.Product.Category.IsActive)
            .Select(option => new { option.Id, option.ProductId, CategorySlug = option.Product.Category.Slug })
            .ToListAsync(cancellationToken);

        if (options.Count != productOptionIds.Distinct().Count())
            return new(CartChangeStatus.Unavailable);

        var cartRows = await (from item in db.CartItems.AsNoTracking()
                            join option in db.ProductOptions.AsNoTracking() on item.ProductOptionId equals option.Id
                            where item.UserId == userId
                            select new { option.ProductId, CategorySlug = option.Product.Category.Slug })
            .ToListAsync(cancellationToken);

        var cartProductIds = cartRows.Select(row => row.ProductId).ToHashSet();
        var cartCategories = cartRows.Select(row => row.CategorySlug).Distinct().ToArray();
        var selectedCategories = options.Select(option => option.CategorySlug).Distinct().ToArray();

        var validCategories = cartCategories
            .Where(Complements.ContainsKey)
            .SelectMany(category => Complements[category])
            .ToHashSet(StringComparer.Ordinal);

        var isRelatedToCart = selectedCategories.All(category => validCategories.Contains(category));
        var isRelatedToEachOther = selectedCategories.Length == 2 &&
            Complements.TryGetValue(selectedCategories[0], out var related) &&
            related.Contains(selectedCategories[1], StringComparer.Ordinal);

        if (!isRelatedToCart && !isRelatedToEachOther)
            return new(CartChangeStatus.Unavailable);

        var toAdd = options.Where(option => !cartProductIds.Contains(option.ProductId))
            .GroupBy(option => option.ProductId)
            .Select(group => group.First())
            .ToList();

        if (toAdd.Count == 0) return new(CartChangeStatus.Success);

        foreach (var option in toAdd)
        {
            var price = (await catalog.GetOptionPricesAsync(option.ProductId, cancellationToken))
                .SingleOrDefault(item => item.ProductOptionId == option.Id);

            if (price is null || price.CurrentPrice <= 0)
                return new(CartChangeStatus.Unavailable);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        foreach (var option in toAdd)
        {
            db.CartItems.Add(new CartItem
            {
                UserId = userId,
                ProductOptionId = option.Id,
                Quantity = 1,
                CreatedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(CartChangeStatus.Success);
    }

    public async Task<CartChangeResult> UpdateQuantityAsync(string userId, int cartItemId, int quantity,
        string concurrencyToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || cartItemId <= 0 || quantity <= 0 ||
            string.IsNullOrWhiteSpace(concurrencyToken)) return new(CartChangeStatus.Invalid);

        var item = await db.CartItems.SingleOrDefaultAsync(row => row.Id == cartItemId && row.UserId == userId,
            cancellationToken);
        if (item is null) return new(CartChangeStatus.NotFound);
        if (item.ConcurrencyToken != concurrencyToken) return new(CartChangeStatus.Conflict);

        var option = await db.ProductOptions.AsNoTracking()
            .Where(row => row.Id == item.ProductOptionId)
            .Select(row => new { row.ProductId })
            .SingleOrDefaultAsync(cancellationToken);
        var price = option is null ? null : (await catalog.GetOptionPricesAsync(option.ProductId, cancellationToken))
            .SingleOrDefault(row => row.ProductOptionId == item.ProductOptionId);
        if (price is null) return new(CartChangeStatus.Unavailable);
        if (price.CurrentPrice > 0 && quantity > long.MaxValue / price.CurrentPrice)
            return new(CartChangeStatus.Invalid);

        item.Quantity = quantity;
        item.UpdatedAt = DateTime.UtcNow;
        item.ConcurrencyToken = Guid.NewGuid().ToString("N");
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return new(CartChangeStatus.Conflict); }
        return new(CartChangeStatus.Success, item.Id);
    }

    public async Task<CartChangeResult> RemoveAsync(string userId, int cartItemId,
        string concurrencyToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || cartItemId <= 0 ||
            string.IsNullOrWhiteSpace(concurrencyToken)) return new(CartChangeStatus.Invalid);

        var item = await db.CartItems.SingleOrDefaultAsync(row => row.Id == cartItemId && row.UserId == userId,
            cancellationToken);
        if (item is null) return new(CartChangeStatus.NotFound);
        if (item.ConcurrencyToken != concurrencyToken) return new(CartChangeStatus.Conflict);

        // Delete physical files after the database cascade only when no DesignFile still references the key.
        var keys = await db.DesignFiles.AsNoTracking().Where(file => file.CartItemId == item.Id)
            .Select(file => file.StorageKey).ToListAsync(cancellationToken);
        db.CartItems.Remove(item);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return new(CartChangeStatus.Conflict); }
        foreach (var key in keys)
            if (!await db.DesignFiles.AsNoTracking().AnyAsync(file => file.StorageKey == key, cancellationToken))
                storage?.Delete(key);
        return new(CartChangeStatus.Success);
    }

    public async Task<CartPage> GetPageAsync(string userId, bool hasDetailsRoute,
        CancellationToken cancellationToken)
    {
        var rows = await (from item in db.CartItems.AsNoTracking()
                          join option in db.ProductOptions.AsNoTracking() on item.ProductOptionId equals option.Id
                          join product in db.Products.AsNoTracking() on option.ProductId equals product.Id
                          join category in db.Categories.AsNoTracking() on product.CategoryId equals category.Id
                          where item.UserId == userId
                          orderby item.CreatedAt, item.Id
                          select new { Item = item, Option = option, Product = product,
                              CategorySlug = category.Slug, CategoryActive = category.IsActive })
            .ToListAsync(cancellationToken);

        var ids = rows.Select(row => row.Item.Id).ToArray();
        var files = await db.DesignFiles.AsNoTracking()
            .Where(file => file.CartItemId != null && ids.Contains(file.CartItemId.Value))
            .OrderBy(file => file.Side).ThenByDescending(file => file.VersionNumber)
            .Select(file => new { file.Id, file.CartItemId, file.OriginalFileName, file.Side,
                file.VersionNumber, file.ReviewStatus })
            .ToListAsync(cancellationToken);
        var filesByItem = files.GroupBy(file => file.CartItemId!.Value).ToDictionary(group => group.Key,
            group => (IReadOnlyList<CartDesignFile>)group.Select(file =>
                new CartDesignFile(file.Id, file.OriginalFileName, file.Side, file.VersionNumber, file.ReviewStatus)).ToList());

        var prices = new Dictionary<int, IReadOnlyDictionary<int, ProductOptionPrice>>();
        foreach (var productId in rows.Select(row => row.Product.Id).Distinct())
            prices[productId] = (await catalog.GetOptionPricesAsync(productId, cancellationToken))
                .ToDictionary(price => price.ProductOptionId);

        var lines = new List<CartLine>();
        decimal subtotal = 0;
        long quantity = 0;
        foreach (var row in rows)
        {
            var active = prices[row.Product.Id].TryGetValue(row.Option.Id, out var price);
            var available = row.Product.IsActive && row.CategoryActive && row.Option.IsActive && active;
            decimal lineTotal = 0;
            if (available)
            {
                lineTotal = (decimal)price!.CurrentPrice * row.Item.Quantity;
                subtotal += lineTotal;
            }
            quantity = quantity <= long.MaxValue - row.Item.Quantity ? quantity + row.Item.Quantity : long.MaxValue;
            lines.Add(new CartLine(row.Item.Id, row.Product.Id, row.Option.Id, row.Product.Name, row.Product.ImagePath,
                row.Option.Size, row.Option.Material, row.Option.PrintSides, row.Item.Quantity,
                row.Item.CustomerNote, row.Item.ConcurrencyToken, row.Option.ReferencePrice,
                available ? price!.CurrentPrice : 0, lineTotal, available,
                filesByItem.GetValueOrDefault(row.Item.Id) ?? [], row.Product.Slug));
        }

        var cartProductIds = rows.Select(row => row.Product.Id).ToHashSet();
        var cartCategories = rows.Select(row => row.CategorySlug).Distinct().ToArray();
        var suggestions = await GetSuggestionsAsync(cartProductIds, cartCategories, cancellationToken);
        var combos = await GetCombosAsync(cartProductIds, cartCategories, subtotal, cancellationToken);
        return new CartPage(lines, suggestions, combos, subtotal, quantity, hasDetailsRoute);
    }

    private async Task<IReadOnlyList<CartSuggestion>> GetSuggestionsAsync(HashSet<int> cartProductIds,
        IReadOnlyCollection<string> cartCategories, CancellationToken cancellationToken)
    {
        var priorities = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var category in cartCategories)
            if (Complements.TryGetValue(category, out var related))
                foreach (var slug in related)
                    priorities[slug] = priorities.GetValueOrDefault(slug) + 1;
        if (priorities.Count == 0) return [];

        var slugs = priorities.Keys.ToArray();
        var products = await db.Products.AsNoTracking()
            .Where(product => product.IsActive && product.Category.IsActive &&
                slugs.Contains(product.Category.Slug) && !cartProductIds.Contains(product.Id) &&
                product.Options.Any(option => option.IsActive))
            .Select(product => new { product.Id, product.Slug, product.Name, product.ImagePath,
                CategorySlug = product.Category.Slug })
            .ToListAsync(cancellationToken);
        var ordered = products.OrderByDescending(product => priorities[product.CategorySlug])
            .ThenBy(product => product.Id);
        var suggestions = new List<CartSuggestion>(4);
        foreach (var product in ordered)
        {
            var prices = await catalog.GetOptionPricesAsync(product.Id, cancellationToken);
            if (prices.Count == 0) continue;
            suggestions.Add(new CartSuggestion(product.Id, product.Slug, product.Name, product.ImagePath,
                prices.Min(price => price.CurrentPrice)));
            if (suggestions.Count == 4) break;
        }
        return suggestions;
    }

    private async Task<IReadOnlyList<CartCombo>> GetCombosAsync(HashSet<int> cartProductIds,
        IReadOnlyCollection<string> cartCategories, decimal subtotal, CancellationToken cancellationToken)
    {
        var priorities = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var category in cartCategories)
            if (Complements.TryGetValue(category, out var related))
                foreach (var slug in related)
                    priorities[slug] = priorities.GetValueOrDefault(slug) + 1;

        if (priorities.Count == 0 || subtotal <= 0) return [];

        var slugs = priorities.Keys.Concat(cartCategories).Distinct().ToArray();
        var products = await db.Products.AsNoTracking()
            .Where(product => product.IsActive && product.Category.IsActive &&
                slugs.Contains(product.Category.Slug) && product.Options.Any(option => option.IsActive))
            .Select(product => new { product.Id, product.Slug, product.Name, product.ImagePath,
                CategorySlug = product.Category.Slug })
            .ToListAsync(cancellationToken);

        var candidates = new List<(CartComboItem Item, string CategorySlug, int Priority)>();
        foreach (var product in products)
        {
            var isInCart = cartProductIds.Contains(product.Id);
            if (!isInCart && !priorities.ContainsKey(product.CategorySlug)) continue;

            var price = (await catalog.GetOptionPricesAsync(product.Id, cancellationToken))
                .Where(option => option.CurrentPrice > 0 &&
                (!isInCart || cartProductIds.Contains(product.Id)))
                .OrderBy(option => option.CurrentPrice)
                .FirstOrDefault();

            if (price is null) continue;

            candidates.Add((new CartComboItem(product.Id, price.ProductOptionId, product.Slug,
                product.Name, product.ImagePath, price.Size, price.Material, price.PrintSides,
                price.CurrentPrice, isInCart), product.CategorySlug,
                priorities.GetValueOrDefault(product.CategorySlug)));
        }

        var combos = new List<(CartCombo Combo, int Priority)>();
        for (var i = 0; i < candidates.Count; i++)
        {
            for (var j = i + 1; j < candidates.Count; j++)
            {
                var first = candidates[i];
                var second = candidates[j];

                if (!Complements.TryGetValue(first.CategorySlug, out var related) ||
                    !related.Contains(second.CategorySlug, StringComparer.Ordinal))
                    continue;

                var additionalCost = (first.Item.IsInCart ? 0L : first.Item.UnitPrice) +
                    (second.Item.IsInCart ? 0L : second.Item.UnitPrice);
                if (additionalCost <= 0) continue;

                var ratio = additionalCost / subtotal;
                var withinBudget = ratio >= 0.10m && ratio <= 0.40m;

                var combo = new CartCombo(
                    $"{first.Item.Name} + {second.Item.Name}",
                    "Bộ sản phẩm bổ trợ được đề xuất dựa trên giỏ hàng của bạn.",
                    [first.Item, second.Item],
                    additionalCost,
                    ratio,
                    withinBudget);

                combos.Add((combo, first.Priority + second.Priority));
            }
        }

        return combos
            .OrderByDescending(item => item.Priority)
            .ThenByDescending(item => item.Combo.IsWithinBudget)
            .ThenBy(item => Math.Abs(item.Combo.BudgetRatio - 0.30m))
            .ThenBy(item => item.Combo.AdditionalCost)
            .Take(2)
            .Select(item => item.Combo)
            .ToList();
    }


    public async Task<IReadOnlyList<ProductComboSuggestion>>
        GetProductComboSuggestionsAsync(
            int productId, CancellationToken ct)
    {
        var category = await db.Products.AsNoTracking()
            .Where(p => p.Id == productId &&
                        p.IsActive && p.Category.IsActive)
            .Select(p => p.Category.Slug)
            .SingleOrDefaultAsync(ct);

        if (category is null ||
            !Complements.TryGetValue(category, out var related))
            return [];

        var products = await db.Products.AsNoTracking()
            .Where(p => p.Id != productId &&
                        p.IsActive &&
                        p.Category.IsActive &&
                        related.Contains(p.Category.Slug) &&
                        p.Options.Any(o => o.IsActive))
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.Slug,
                p.Name,
                p.ImagePath
            })
            .ToListAsync(ct);

        var suggestions = new List<ProductComboSuggestion>();

        foreach (var product in products)
        {
            var price = (await catalog.GetOptionPricesAsync(
                    product.Id, ct))
                .Where(p => p.CurrentPrice > 0)
                .OrderBy(p => p.CurrentPrice)
                .FirstOrDefault();

            if (price is null) continue;

            suggestions.Add(new ProductComboSuggestion(
                price.ProductOptionId,
                product.Slug,
                product.Name,
                product.ImagePath,
                price.Size,
                price.Material,
                price.PrintSides,
                price.CurrentPrice));

            if (suggestions.Count == 4) break;
        }

        return suggestions;
    }


}
