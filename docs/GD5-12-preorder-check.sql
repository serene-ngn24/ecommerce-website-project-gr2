-- GD5-12 / SQLite / read-only. Run each statement in DB Browser for SQLite.
-- 1. Batches and active members (including zero members)
SELECT b.Id, b.BatchCode, b.Status, b.OpenAt, b.CloseAt, b.ClosedAt, b.ClosedByUserId,
       b.ExportedAt, b.ExportedByUserId, COUNT(m.Id) AS ActiveOrders
FROM PreOrderBatches b LEFT JOIN PreOrderBatchItems m ON m.PreOrderBatchId=b.Id AND m.RemovedAt IS NULL
GROUP BY b.Id ORDER BY b.Id;
-- 2. Active and removed memberships, linked quote, order progress
SELECT b.BatchCode, o.OrderCode, m.QuoteId, q.VersionNumber, q.Status AS QuoteStatus, o.Status AS OrderStatus,
       m.AddedAt, m.AddedByUserId, m.RemovedAt, m.RemovedByUserId, m.RemovedReason
FROM PreOrderBatchItems m JOIN PreOrderBatches b ON b.Id=m.PreOrderBatchId
JOIN Orders o ON o.Id=m.OrderId JOIN Quotes q ON q.Id=m.QuoteId AND q.OrderId=o.Id
ORDER BY b.BatchCode, o.OrderCode, m.Id;
-- 3. Expected CSV rows (one per locked QuoteItem; only Closed=2, active memberships)
SELECT b.BatchCode, o.OrderCode, q.Id AS QuoteId, q.VersionNumber AS QuoteVersion,
       l.OrderItemId, r.Id AS RevisionId, r.RevisionNumber, r.ProductNameSnapshot AS Product,
       r.SizeSnapshot AS Size, r.MaterialSnapshot AS Material, r.PrintSidesSnapshot AS PrintSides,
       r.Quantity, l.UnitPrice AS UnitPriceVND, l.LineTotal AS LineTotalVND,
       f.Id AS FrontFileId, f.VersionNumber AS FrontFileVersion, f.OriginalFileName AS FrontFileName,
       k.Id AS BackFileId, k.VersionNumber AS BackFileVersion, k.OriginalFileName AS BackFileName
FROM PreOrderBatches b JOIN PreOrderBatchItems m ON m.PreOrderBatchId=b.Id AND m.RemovedAt IS NULL
JOIN Orders o ON o.Id=m.OrderId JOIN Quotes q ON q.Id=m.QuoteId AND q.OrderId=o.Id
JOIN QuoteItems l ON l.QuoteId=q.Id AND l.OrderId=o.Id
JOIN OrderItemRevisions r ON r.Id=l.OrderItemRevisionId AND r.OrderItemId=l.OrderItemId
LEFT JOIN DesignFiles f ON f.OrderItemRevisionId=r.Id AND f.Side=0 AND f.ReviewStatus=1
LEFT JOIN DesignFiles k ON k.OrderItemRevisionId=r.Id AND k.Side=1 AND k.ReviewStatus=1 AND r.PrintSidesSnapshot=2
WHERE b.Status=2 ORDER BY b.BatchCode,o.OrderCode,l.OrderItemId;
-- 4. Verify no duplicate active memberships (expected: 0 rows)
SELECT OrderId, COUNT(*) AS ActiveMemberships FROM PreOrderBatchItems WHERE RemovedAt IS NULL GROUP BY OrderId HAVING COUNT(*)>1;
-- 5. Trace GD5-12 status updates. Paid=4; Batched=5; InProduction=6.
SELECT o.OrderCode,h.PreviousStatus,h.NewStatus,h.ChangedAt,h.ChangedByUserId,h.Note
FROM OrderStatusHistory h JOIN Orders o ON o.Id=h.OrderId
WHERE o.OrderCode LIKE 'ICH-DEMO-B%' ORDER BY h.Id;
-- 6. Check payment and accepted quote of demo orders
SELECT o.OrderCode, o.Status AS OrderStatus, q.Id AS QuoteId, q.Status AS QuoteStatus, q.TotalAmount,
       p.Status AS PaymentStatus, p.Amount,p.ReceivedAmount,p.VerifiedAt,p.ReconciliationStatus
FROM Orders o LEFT JOIN Quotes q ON q.OrderId=o.Id LEFT JOIN Payments p ON p.QuoteId=q.Id
WHERE o.OrderCode LIKE 'ICH-DEMO-B%' ORDER BY o.OrderCode;
PRAGMA foreign_key_check;
