-- Read-only verification queries for IchigoPrinting SQLite.
-- Run in the same database used by the running application.
-- View must match these five query results (all time).

-- 1. Revenue and distinct paid order count.
WITH PaidQuotes AS (
  SELECT q.Id AS QuoteId, q.OrderId, o.Status, p.ReceivedAmount
  FROM Payments p JOIN Quotes q ON p.QuoteId = q.Id
  JOIN Orders o ON q.OrderId = o.Id
  WHERE p.Status = 1 AND p.VerifiedAt IS NOT NULL
    AND p.ReceivedAmount = p.Amount AND p.Amount = q.TotalAmount
    AND p.Currency = 'VND' AND p.ReceivedCurrency = p.Currency
    AND q.Status = 2 AND q.AcceptedAt IS NOT NULL AND o.Status <> 9
)
SELECT COALESCE(SUM(ReceivedAmount), 0) AS TotalRevenue,
       COUNT(DISTINCT OrderId) AS PaidOrders FROM PaidQuotes;

-- 2. Orders by status (including zero counts).
WITH Statuses(Status) AS (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9),(10))
SELECT s.Status, COUNT(o.Id) AS OrderCount
FROM Statuses s LEFT JOIN Orders o ON o.Status = s.Status
GROUP BY s.Status ORDER BY s.Status;

-- 3. Top five products by paid quantity (use the exact quoted revision).
WITH PaidQuotes AS (
  SELECT q.Id AS QuoteId
  FROM Payments p JOIN Quotes q ON p.QuoteId = q.Id JOIN Orders o ON q.OrderId = o.Id
  WHERE p.Status = 1 AND p.VerifiedAt IS NOT NULL
    AND p.ReceivedAmount = p.Amount AND p.Amount = q.TotalAmount
    AND p.Currency = 'VND' AND p.ReceivedCurrency = p.Currency
    AND q.Status = 2 AND q.AcceptedAt IS NOT NULL AND o.Status <> 9
)
SELECT product.Id, product.Name, SUM(r.Quantity) AS Quantity
FROM PaidQuotes pq JOIN QuoteItems qi ON qi.QuoteId = pq.QuoteId
JOIN OrderItemRevisions r ON r.Id = qi.OrderItemRevisionId
JOIN Products product ON product.Id = r.ProductId
GROUP BY product.Id, product.Name ORDER BY Quantity DESC, product.Id LIMIT 5;

-- 4. Paid products not delivered to completion: Paid, Batched, InProduction, Shipping, OnHold.
WITH PaidQuotes AS (
  SELECT q.Id AS QuoteId
  FROM Payments p JOIN Quotes q ON p.QuoteId = q.Id JOIN Orders o ON q.OrderId = o.Id
  WHERE p.Status = 1 AND p.VerifiedAt IS NOT NULL
    AND p.ReceivedAmount = p.Amount AND p.Amount = q.TotalAmount
    AND p.Currency = 'VND' AND p.ReceivedCurrency = p.Currency
    AND q.Status = 2 AND q.AcceptedAt IS NOT NULL AND o.Status IN (4,5,6,7,10)
)
SELECT COALESCE(SUM(r.Quantity), 0) AS PendingDeliveryQuantity
FROM PaidQuotes pq JOIN QuoteItems qi ON qi.QuoteId = pq.QuoteId
JOIN OrderItemRevisions r ON r.Id = qi.OrderItemRevisionId;

-- 5. Customer accounts, including inactive customers.
SELECT COUNT(DISTINCT u.Id) AS TotalCustomers
FROM AspNetUsers u JOIN AspNetUserRoles ur ON u.Id = ur.UserId
JOIN AspNetRoles r ON r.Id = ur.RoleId WHERE r.NormalizedName = 'CUSTOMER';
