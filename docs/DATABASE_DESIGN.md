# Ichigo Printing — database design (physical SQLite schema)

Baseline `cbd0185eaa0bdcae56aa43f3ed2338464b5c758e`; generated from a fresh database by applying all 10 EF Core migrations. This document describes the physical schema, not a proposed business rule. ERD image status: **PENDING VISUAL EXPORT**.

## Architecture and counting rule

ASP.NET Core MVC uses EF Core and SQLite. `AppDbContext` maps business entities and seven ASP.NET Core Identity tables. Count the 25 business tables plus seven Identity tables in the ERD. Exclude `__EFMigrationsHistory`, `__EFMigrationsLock` and SQLite `sqlite_%` internals from ERD counts. The fresh database contains 32 ERD tables, 317 columns, 32 primary keys, 53 foreign keys, 95 SQLite indexes (including implicit PK/UNIQUE indexes), 31 unique non-PK indexes, 70 named CHECK constraints and 3 triggers.

## Functional groups

- **Identity & accounts:** `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `UserAddresses`

- **Catalog & product options:** `Categories`, `Products`, `ProductOptions`, `ProductOptionPromotions`, `ProductViewHistory`

- **Design & customer support:** `DesignFiles`, `ChatConversations`, `ChatMessages`, `ChatMessageImages`

- **Cart & order:** `CartItems`, `Orders`, `OrderItems`, `OrderItemRevisions`, `OrderStatusHistory`, `OrderNotificationReads`

- **Quotation & payment:** `Quotes`, `QuoteItems`, `Payments`, `Vouchers`

- **Pre-order & shipping:** `PreOrderBatches`, `PreOrderBatchItems`, `ShippingSettings`, `FreeShippingPrograms`

- **Reviews:** `ProductReviews`

## Data dictionary

Types, nullability and defaults below come from `PRAGMA table_xinfo`. `PK(n)` is the position in a composite key. `FK` lists referenced tables. SQLite reports primary-key columns in some table definitions with `notnull=0`; those columns are effectively non-null by primary-key semantics and are marked as such here.

### AspNetRoleClaims (identity)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `RoleId` | `TEXT` | No | — | FK→AspNetRoles |
| `ClaimType` | `TEXT` | Yes | — |  |
| `ClaimValue` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `RoleId` | `AspNetRoles(Id)` | CASCADE | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_AspNetRoleClaims_RoleId` | `RoleId` | No | c | — |

### AspNetRoles (identity)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `TEXT` | No | — | PK(1) |
| `Name` | `TEXT` | Yes | — |  |
| `NormalizedName` | `TEXT` | Yes | — |  |
| `ConcurrencyStamp` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| — | — | — | — |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `RoleNameIndex` | `NormalizedName` | Yes | c | — |
| `sqlite_autoindex_AspNetRoles_1` | `Id` | Yes | pk | — |

### AspNetUserClaims (identity)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `UserId` | `TEXT` | No | — | FK→AspNetUsers |
| `ClaimType` | `TEXT` | Yes | — |  |
| `ClaimValue` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `UserId` | `AspNetUsers(Id)` | CASCADE | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_AspNetUserClaims_UserId` | `UserId` | No | c | — |

### AspNetUserLogins (identity)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `LoginProvider` | `TEXT` | No | — | PK(1) |
| `ProviderKey` | `TEXT` | No | — | PK(2) |
| `ProviderDisplayName` | `TEXT` | Yes | — |  |
| `UserId` | `TEXT` | No | — | FK→AspNetUsers |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `UserId` | `AspNetUsers(Id)` | CASCADE | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_AspNetUserLogins_UserId` | `UserId` | No | c | — |
| `sqlite_autoindex_AspNetUserLogins_1` | `LoginProvider, ProviderKey` | Yes | pk | — |

### AspNetUserRoles (identity)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `UserId` | `TEXT` | No | — | PK(1), FK→AspNetUsers |
| `RoleId` | `TEXT` | No | — | PK(2), FK→AspNetRoles |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `UserId` | `AspNetUsers(Id)` | CASCADE | NO ACTION |
| `RoleId` | `AspNetRoles(Id)` | CASCADE | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_AspNetUserRoles_RoleId` | `RoleId` | No | c | — |
| `sqlite_autoindex_AspNetUserRoles_1` | `UserId, RoleId` | Yes | pk | — |

### AspNetUserTokens (identity)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `UserId` | `TEXT` | No | — | PK(1), FK→AspNetUsers |
| `LoginProvider` | `TEXT` | No | — | PK(2) |
| `Name` | `TEXT` | No | — | PK(3) |
| `Value` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `UserId` | `AspNetUsers(Id)` | CASCADE | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `sqlite_autoindex_AspNetUserTokens_1` | `UserId, LoginProvider, Name` | Yes | pk | — |

### AspNetUsers (identity)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `TEXT` | No | — | PK(1) |
| `FullName` | `TEXT` | Yes | — |  |
| `IsActive` | `INTEGER` | No | `1` |  |
| `UserName` | `TEXT` | Yes | — |  |
| `NormalizedUserName` | `TEXT` | Yes | — |  |
| `Email` | `TEXT` | Yes | — |  |
| `NormalizedEmail` | `TEXT` | Yes | — |  |
| `EmailConfirmed` | `INTEGER` | No | — |  |
| `PasswordHash` | `TEXT` | Yes | — |  |
| `SecurityStamp` | `TEXT` | Yes | — |  |
| `ConcurrencyStamp` | `TEXT` | Yes | — |  |
| `PhoneNumber` | `TEXT` | Yes | — |  |
| `PhoneNumberConfirmed` | `INTEGER` | No | — |  |
| `TwoFactorEnabled` | `INTEGER` | No | — |  |
| `LockoutEnd` | `TEXT` | Yes | — |  |
| `LockoutEnabled` | `INTEGER` | No | — |  |
| `AccessFailedCount` | `INTEGER` | No | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| — | — | — | — |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `UserNameIndex` | `NormalizedUserName` | Yes | c | — |
| `EmailIndex` | `NormalizedEmail` | No | c | — |
| `sqlite_autoindex_AspNetUsers_1` | `Id` | Yes | pk | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_AspNetUsers_BooleanValues` | `EmailConfirmed IN (0, 1) AND PhoneNumberConfirmed IN (0, 1) AND TwoFactorEnabled IN (0, 1) AND LockoutEnabled IN (0, 1) AND IsActive IN (0, 1)` |

### CartItems (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `UserId` | `TEXT` | No | — | FK→AspNetUsers |
| `ProductOptionId` | `INTEGER` | No | — | FK→ProductOptions |
| `Quantity` | `INTEGER` | No | — |  |
| `CustomerNote` | `TEXT` | Yes | — |  |
| `ConcurrencyToken` | `TEXT` | No | — |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `UpdatedAt` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `ProductOptionId` | `ProductOptions(Id)` | RESTRICT | NO ACTION |
| `UserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_CartItems_UserId` | `UserId` | No | c | — |
| `IX_CartItems_ProductOptionId` | `ProductOptionId` | No | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_CartItems_Quantity` | `Quantity > 0` |

### Categories (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `Name` | `TEXT` | No | — |  |
| `Slug` | `TEXT` | No | — |  |
| `Description` | `TEXT` | Yes | — |  |
| `IsActive` | `INTEGER` | No | `1` |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `UpdatedAt` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| — | — | — | — |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_Categories_Slug` | `Slug` | Yes | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_Categories_BooleanValues` | `IsActive IN (0, 1)` |
| `CK_Categories_RequiredText` | `length(trim(Name)) > 0 AND length(trim(Slug)) > 0 AND Slug = lower(Slug)` |

### ChatConversations (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `CustomerId` | `TEXT` | Yes | — | FK→AspNetUsers |
| `GuestKey` | `TEXT` | Yes | — |  |
| `AssignedStaffId` | `TEXT` | Yes | — | FK→AspNetUsers |
| `IsResolved` | `INTEGER` | No | — |  |
| `StaffReadThrough` | `INTEGER` | No | — |  |
| `UpdatedAt` | `TEXT` | No | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `CustomerId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |
| `AssignedStaffId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_ChatConversations_IsResolved_UpdatedAt` | `IsResolved, UpdatedAt` | No | c | — |
| `IX_ChatConversations_GuestKey` | `GuestKey` | Yes | c | — |
| `IX_ChatConversations_CustomerId` | `CustomerId` | Yes | c | — |
| `IX_ChatConversations_AssignedStaffId` | `AssignedStaffId` | No | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_ChatConversations_Owner` | `(CustomerId IS NULL) <> (GuestKey IS NULL)` |
| `CK_ChatConversations_ReadCursor` | `StaffReadThrough >= 0` |

### ChatMessageImages (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `MessageId` | `INTEGER` | No | — | PK(1), FK→ChatMessages |
| `Bytes` | `BLOB` | No | — |  |
| `MediaType` | `TEXT` | No | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `MessageId` | `ChatMessages(Id)` | CASCADE | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| — | — | — | — | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_ChatMessageImages_MediaType` | `MediaType IN ('image/jpeg','image/png')` |

### ChatMessages (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `ConversationId` | `INTEGER` | No | — | FK→ChatConversations |
| `SenderUserId` | `TEXT` | Yes | — | FK→AspNetUsers |
| `FromStaff` | `INTEGER` | No | — |  |
| `ClientMessageId` | `TEXT` | No | — |  |
| `Body` | `TEXT` | No | — |  |
| `ProductId` | `INTEGER` | Yes | — | FK→Products |
| `ProductName` | `TEXT` | Yes | — |  |
| `SentAt` | `TEXT` | No | — |  |
| `ProductOptionId` | `INTEGER` | Yes | — | FK→ProductOptions |
| `ProductOptionLabel` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `ProductId` | `Products(Id)` | SET NULL | NO ACTION |
| `ConversationId` | `ChatConversations(Id)` | CASCADE | NO ACTION |
| `SenderUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |
| `ProductOptionId` | `ProductOptions(Id)` | SET NULL | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_ChatMessages_ProductOptionId` | `ProductOptionId` | No | c | — |
| `IX_ChatMessages_SenderUserId_SentAt` | `SenderUserId, SentAt` | No | c | — |
| `IX_ChatMessages_ProductId` | `ProductId` | No | c | — |
| `IX_ChatMessages_ConversationId_Id` | `ConversationId, Id` | No | c | — |
| `IX_ChatMessages_ConversationId_ClientMessageId` | `ConversationId, ClientMessageId` | Yes | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_ChatMessages_Body` | `length(trim(Body)) BETWEEN 1 AND 1000` |
| `CK_ChatMessages_Staff` | `FromStaff = 0 OR SenderUserId IS NOT NULL` |

### DesignFiles (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `CartItemId` | `INTEGER` | Yes | — | FK→CartItems |
| `OrderItemRevisionId` | `INTEGER` | Yes | — | FK→OrderItemRevisions |
| `Side` | `INTEGER` | No | — |  |
| `VersionNumber` | `INTEGER` | No | — |  |
| `OriginalFileName` | `TEXT` | No | — |  |
| `StorageKey` | `TEXT` | No | — |  |
| `ContentType` | `TEXT` | No | — |  |
| `FileSize` | `INTEGER` | No | — |  |
| `ContentHash` | `TEXT` | No | — |  |
| `ReviewStatus` | `INTEGER` | No | — |  |
| `RejectionReason` | `TEXT` | Yes | — |  |
| `UploadedByUserId` | `TEXT` | No | — | FK→AspNetUsers |
| `ReviewedByUserId` | `TEXT` | Yes | — | FK→AspNetUsers |
| `UploadedAt` | `TEXT` | No | — |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `ReviewedAt` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `OrderItemRevisionId` | `OrderItemRevisions(Id)` | RESTRICT | NO ACTION |
| `CartItemId` | `CartItems(Id)` | CASCADE | NO ACTION |
| `UploadedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |
| `ReviewedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_DesignFiles_UploadedByUserId` | `UploadedByUserId` | No | c | — |
| `IX_DesignFiles_StorageKey` | `StorageKey` | No | c | — |
| `IX_DesignFiles_ReviewedByUserId` | `ReviewedByUserId` | No | c | — |
| `IX_DesignFiles_OrderItemRevisionId_Side` | `OrderItemRevisionId, Side` | Yes | c | — |
| `IX_DesignFiles_CartItemId_Side_VersionNumber` | `CartItemId, Side, VersionNumber` | Yes | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_DesignFiles_CartReview` | `CartItemId IS NULL OR (ReviewStatus = 0 AND ReviewedByUserId IS NULL AND ReviewedAt IS NULL AND RejectionReason IS NULL)` |
| `CK_DesignFiles_Owner` | `(CartItemId IS NULL) <> (OrderItemRevisionId IS NULL)` |
| `CK_DesignFiles_RejectionReason` | `ReviewStatus <> 2 OR (RejectionReason IS NOT NULL AND length(trim(RejectionReason)) > 0)` |
| `CK_DesignFiles_ReviewMetadata` | `ReviewStatus = 0 OR (ReviewedByUserId IS NOT NULL AND ReviewedAt IS NOT NULL)` |
| `CK_DesignFiles_ReviewStatus` | `ReviewStatus BETWEEN 0 AND 2` |
| `CK_DesignFiles_Side` | `Side IN (0, 1)` |
| `CK_DesignFiles_VersionAndSize` | `VersionNumber > 0 AND FileSize > 0` |

### FreeShippingPrograms (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `Name` | `TEXT` | No | — |  |
| `MinimumGoodsAmount` | `INTEGER` | No | — |  |
| `MaximumSupport` | `INTEGER` | Yes | — |  |
| `InnerCityOnly` | `INTEGER` | No | — |  |
| `StartAt` | `TEXT` | No | — |  |
| `EndAt` | `TEXT` | No | — |  |
| `IsActive` | `INTEGER` | No | — |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `UpdatedAt` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| — | — | — | — |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_FreeShippingPrograms_IsActive_StartAt_EndAt` | `IsActive, StartAt, EndAt` | No | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_FreeShippingPrograms_Amounts` | `MinimumGoodsAmount >= 0 AND (MaximumSupport IS NULL OR MaximumSupport > 0)` |
| `CK_FreeShippingPrograms_Window` | `EndAt > StartAt` |

### OrderItemRevisions (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `OrderItemId` | `INTEGER` | No | — | FK→OrderItems |
| `ProductId` | `INTEGER` | No | — | FK→ProductOptions, FK→OrderItems |
| `ProductOptionId` | `INTEGER` | No | — | FK→ProductOptions |
| `RevisionNumber` | `INTEGER` | No | — |  |
| `ProductNameSnapshot` | `TEXT` | No | — |  |
| `SizeSnapshot` | `TEXT` | No | — |  |
| `MaterialSnapshot` | `TEXT` | No | — |  |
| `PrintSidesSnapshot` | `INTEGER` | No | — |  |
| `ReferenceUnitPriceSnapshot` | `INTEGER` | No | — |  |
| `Quantity` | `INTEGER` | No | — |  |
| `CustomerNote` | `TEXT` | Yes | — |  |
| `ReviewStatus` | `INTEGER` | No | — |  |
| `RejectionReason` | `TEXT` | Yes | — |  |
| `ReviewedByUserId` | `TEXT` | Yes | — | FK→AspNetUsers |
| `ReviewedAt` | `TEXT` | Yes | — |  |
| `CreatedByUserId` | `TEXT` | No | — | FK→AspNetUsers |
| `CreatedAt` | `TEXT` | No | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `ProductOptionId, ProductId` | `ProductOptions(Id, ProductId)` | RESTRICT | NO ACTION |
| `OrderItemId, ProductId` | `OrderItems(Id, ProductId)` | RESTRICT | NO ACTION |
| `ReviewedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |
| `CreatedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_OrderItemRevisions_ReviewStatus` | `ReviewStatus` | No | c | — |
| `IX_OrderItemRevisions_ReviewedByUserId` | `ReviewedByUserId` | No | c | — |
| `IX_OrderItemRevisions_ProductOptionId_ProductId` | `ProductOptionId, ProductId` | No | c | — |
| `IX_OrderItemRevisions_OrderItemId_RevisionNumber` | `OrderItemId, RevisionNumber` | Yes | c | — |
| `IX_OrderItemRevisions_OrderItemId_ProductId` | `OrderItemId, ProductId` | No | c | — |
| `IX_OrderItemRevisions_CreatedByUserId` | `CreatedByUserId` | No | c | — |
| `sqlite_autoindex_OrderItemRevisions_1` | `Id, OrderItemId` | Yes | u | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_OrderItemRevisions_OrderSpecification` | `Quantity > 0 AND ReferenceUnitPriceSnapshot >= 0 AND PrintSidesSnapshot IN (1, 2)` |
| `CK_OrderItemRevisions_RejectionReason` | `ReviewStatus <> 2 OR (RejectionReason IS NOT NULL AND length(trim(RejectionReason)) > 0)` |
| `CK_OrderItemRevisions_ReviewMetadata` | `ReviewStatus = 0 OR (ReviewedByUserId IS NOT NULL AND ReviewedAt IS NOT NULL)` |
| `CK_OrderItemRevisions_ReviewStatus` | `ReviewStatus BETWEEN 0 AND 2` |
| `CK_OrderItemRevisions_RevisionNumber` | `RevisionNumber > 0` |

### OrderItems (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `OrderId` | `INTEGER` | No | — | FK→Orders |
| `ProductId` | `INTEGER` | No | — | FK→Products |
| `CreatedAt` | `TEXT` | No | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `ProductId` | `Products(Id)` | RESTRICT | NO ACTION |
| `OrderId` | `Orders(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_OrderItems_ProductId` | `ProductId` | No | c | — |
| `IX_OrderItems_OrderId` | `OrderId` | No | c | — |
| `sqlite_autoindex_OrderItems_2` | `Id, ProductId` | Yes | u | — |
| `sqlite_autoindex_OrderItems_1` | `Id, OrderId` | Yes | u | — |

### OrderNotificationReads (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `UserId` | `TEXT` | No | — | PK(1), FK→AspNetUsers |
| `OrderStatusHistoryId` | `INTEGER` | No | — | PK(2), FK→OrderStatusHistory |
| `ReadAt` | `TEXT` | No | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `OrderStatusHistoryId` | `OrderStatusHistory(Id)` | RESTRICT | NO ACTION |
| `UserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_OrderNotificationReads_OrderStatusHistoryId` | `OrderStatusHistoryId` | No | c | — |
| `sqlite_autoindex_OrderNotificationReads_1` | `UserId, OrderStatusHistoryId` | Yes | pk | — |

### OrderStatusHistory (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `ChangedAt` | `TEXT` | No | — |  |
| `ChangedByUserId` | `TEXT` | Yes | — | FK→AspNetUsers |
| `NewStatus` | `INTEGER` | No | — |  |
| `Note` | `TEXT` | Yes | — |  |
| `OrderId` | `INTEGER` | No | — | FK→Orders |
| `PreviousStatus` | `INTEGER` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `OrderId` | `Orders(Id)` | RESTRICT | NO ACTION |
| `ChangedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_OrderStatusHistory_OrderId_ChangedAt` | `OrderId, ChangedAt` | No | c | — |
| `IX_OrderStatusHistory_ChangedByUserId` | `ChangedByUserId` | No | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_OrderStatusHistory_ProgressNote` | `PreviousStatus IS NULL OR PreviousStatus <> NewStatus OR (Note IS NOT NULL AND length(trim(Note)) > 0)` |
| `CK_OrderStatusHistory_Status` | `(PreviousStatus IS NULL OR PreviousStatus BETWEEN 0 AND 13) AND NewStatus BETWEEN 0 AND 13` |

### Orders (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `AddressLine` | `TEXT` | No | — |  |
| `CancellationReason` | `TEXT` | Yes | — |  |
| `CancelledAt` | `TEXT` | Yes | — |  |
| `CarrierProvinceId` | `INTEGER` | Yes | — |  |
| `CarrierStatus` | `TEXT` | Yes | — |  |
| `CarrierSyncedAt` | `TEXT` | Yes | — |  |
| `CarrierWardId` | `INTEGER` | Yes | — |  |
| `CheckoutToken` | `TEXT` | No | — |  |
| `CompletedAt` | `TEXT` | Yes | — |  |
| `ConcurrencyToken` | `TEXT` | No | — |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `CustomerNote` | `TEXT` | Yes | — |  |
| `DeliveryMethod` | `INTEGER` | No | — |  |
| `Email` | `TEXT` | No | — |  |
| `EstimatedDeliveryAt` | `TEXT` | Yes | — |  |
| `HoldReason` | `TEXT` | Yes | — |  |
| `OrderCode` | `TEXT` | No | — |  |
| `PhoneNumber` | `TEXT` | No | — |  |
| `PickupCode` | `TEXT` | Yes | — |  |
| `ProvinceOrCity` | `TEXT` | No | — |  |
| `RecipientName` | `TEXT` | No | — |  |
| `RequestedVoucherCode` | `TEXT` | Yes | — |  |
| `ShippingFeeAmountSnapshot` | `INTEGER` | Yes | — |  |
| `ShippingFeeIsEstimate` | `INTEGER` | No | — |  |
| `ShippingFeeOriginalSnapshot` | `INTEGER` | Yes | — |  |
| `ShippingRegionCodeSnapshot` | `TEXT` | Yes | — |  |
| `Status` | `INTEGER` | No | — |  |
| `TrackingNumber` | `TEXT` | Yes | — |  |
| `UpdatedAt` | `TEXT` | Yes | — |  |
| `UserId` | `TEXT` | No | — | FK→AspNetUsers |
| `Ward` | `TEXT` | No | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `UserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_Orders_UserId_CreatedAt` | `UserId, CreatedAt` | No | c | — |
| `IX_Orders_UserId_CheckoutToken` | `UserId, CheckoutToken` | Yes | c | — |
| `IX_Orders_Status_CreatedAt` | `Status, CreatedAt` | No | c | — |
| `IX_Orders_OrderCode` | `OrderCode` | Yes | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_Orders_Cancellation` | `Status <> 9 OR (CancelledAt IS NOT NULL AND CancellationReason IS NOT NULL AND length(trim(CancellationReason)) > 0)` |
| `CK_Orders_CheckoutShippingSnapshot` | `(ShippingRegionCodeSnapshot IS NULL AND ShippingFeeAmountSnapshot IS NULL) OR (ShippingRegionCodeSnapshot IS NOT NULL AND length(trim(ShippingRegionCodeSnapshot)) > 0 AND ShippingFeeAmountSnapshot IS NOT NULL AND ShippingFeeAmountSnapshot >= 0)` |
| `CK_Orders_Completion` | `Status <> 8 OR CompletedAt IS NOT NULL` |
| `CK_Orders_DeliveryMethod` | `DeliveryMethod IN (0, 1)` |
| `CK_Orders_Hold` | `Status <> 10 OR (HoldReason IS NOT NULL AND length(trim(HoldReason)) > 0)` |
| `CK_Orders_PickupCode` | `PickupCode IS NULL OR length(PickupCode) = 6` |
| `CK_Orders_RequestedVoucherCode` | `RequestedVoucherCode IS NULL OR (length(trim(RequestedVoucherCode)) BETWEEN 1 AND 128 AND RequestedVoucherCode = upper(RequestedVoucherCode))` |
| `CK_Orders_Status` | `Status BETWEEN 0 AND 13` |

### Payments (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `QuoteId` | `INTEGER` | No | — | FK→Quotes |
| `PaymentCode` | `TEXT` | No | — |  |
| `Provider` | `TEXT` | No | — |  |
| `ProviderTransactionId` | `TEXT` | Yes | — |  |
| `IdempotencyKey` | `TEXT` | No | — |  |
| `Amount` | `INTEGER` | No | — |  |
| `ReceivedAmount` | `INTEGER` | Yes | — |  |
| `Currency` | `TEXT` | No | `'VND'` |  |
| `ReceivedCurrency` | `TEXT` | Yes | — |  |
| `Status` | `INTEGER` | No | — |  |
| `ReconciliationStatus` | `INTEGER` | No | — |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `ExpiresAt` | `TEXT` | Yes | — |  |
| `PaidAt` | `TEXT` | Yes | — |  |
| `VerifiedAt` | `TEXT` | Yes | — |  |
| `FailureReason` | `TEXT` | Yes | — |  |
| `ReconciliationNote` | `TEXT` | Yes | — |  |
| `ResolvedAt` | `TEXT` | Yes | — |  |
| `ResolvedByUserId` | `TEXT` | Yes | — | FK→AspNetUsers |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `QuoteId` | `Quotes(Id)` | RESTRICT | NO ACTION |
| `ResolvedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `UX_Payments_Succeeded` | `QuoteId` | Yes | c | `Status = 1` |
| `UX_Payments_Pending` | `QuoteId` | Yes | c | `Status = 0` |
| `IX_Payments_ResolvedByUserId` | `ResolvedByUserId` | No | c | — |
| `IX_Payments_ReconciliationStatus` | `ReconciliationStatus` | No | c | — |
| `IX_Payments_QuoteId_Status` | `QuoteId, Status` | No | c | — |
| `IX_Payments_Provider_ProviderTransactionId` | `Provider, ProviderTransactionId` | Yes | c | `ProviderTransactionId IS NOT NULL` |
| `IX_Payments_PaymentCode` | `PaymentCode` | Yes | c | — |
| `IX_Payments_IdempotencyKey` | `IdempotencyKey` | Yes | c | — |
| `IX_Payments_CreatedAt` | `CreatedAt` | No | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_Payments_Amounts` | `Amount > 0 AND Currency = 'VND' AND (ReceivedAmount IS NULL OR ReceivedAmount >= 0)` |
| `CK_Payments_ReceivedUnapplied` | `Status <> 5 OR (ReceivedAmount IS NOT NULL AND ReceivedCurrency IS NOT NULL AND length(trim(ReceivedCurrency)) > 0 AND VerifiedAt IS NOT NULL)` |
| `CK_Payments_Resolution` | `ReconciliationStatus <> 2 OR (ResolvedAt IS NOT NULL AND ResolvedByUserId IS NOT NULL AND ReconciliationNote IS NOT NULL AND length(trim(ReconciliationNote)) > 0)` |
| `CK_Payments_Status` | `Status BETWEEN 0 AND 5 AND ReconciliationStatus BETWEEN 0 AND 2` |
| `CK_Payments_Succeeded` | `Status <> 1 OR (ReceivedAmount IS NOT NULL AND ReceivedAmount = Amount AND ReceivedCurrency IS NOT NULL AND ReceivedCurrency = Currency AND VerifiedAt IS NOT NULL)` |

### PreOrderBatchItems (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `PreOrderBatchId` | `INTEGER` | No | — | FK→PreOrderBatches |
| `OrderId` | `INTEGER` | No | — | FK→Quotes, FK→Orders |
| `QuoteId` | `INTEGER` | No | — | FK→Quotes |
| `AddedAt` | `TEXT` | No | — |  |
| `AddedByUserId` | `TEXT` | No | — | FK→AspNetUsers |
| `RemovedAt` | `TEXT` | Yes | — |  |
| `RemovedByUserId` | `TEXT` | Yes | — | FK→AspNetUsers |
| `RemovedReason` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `QuoteId, OrderId` | `Quotes(Id, OrderId)` | RESTRICT | NO ACTION |
| `PreOrderBatchId` | `PreOrderBatches(Id)` | RESTRICT | NO ACTION |
| `OrderId` | `Orders(Id)` | RESTRICT | NO ACTION |
| `RemovedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |
| `AddedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `UX_PreOrderBatchItems_Active` | `OrderId` | Yes | c | `RemovedAt IS NULL` |
| `IX_PreOrderBatchItems_RemovedByUserId` | `RemovedByUserId` | No | c | — |
| `IX_PreOrderBatchItems_QuoteId_OrderId` | `QuoteId, OrderId` | No | c | — |
| `IX_PreOrderBatchItems_QuoteId` | `QuoteId` | No | c | — |
| `IX_PreOrderBatchItems_PreOrderBatchId_RemovedAt` | `PreOrderBatchId, RemovedAt` | No | c | — |
| `IX_PreOrderBatchItems_AddedByUserId` | `AddedByUserId` | No | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_PreOrderBatchItems_Removal` | `(RemovedAt IS NULL AND RemovedByUserId IS NULL AND RemovedReason IS NULL) OR (RemovedAt IS NOT NULL AND RemovedReason IS NOT NULL AND length(trim(RemovedReason)) > 0)` |

### PreOrderBatches (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `BatchCode` | `TEXT` | No | — |  |
| `Name` | `TEXT` | No | — |  |
| `Description` | `TEXT` | Yes | — |  |
| `OpenAt` | `TEXT` | No | — |  |
| `CloseAt` | `TEXT` | No | — |  |
| `Status` | `INTEGER` | No | — |  |
| `CreatedByUserId` | `TEXT` | No | — | FK→AspNetUsers |
| `ClosedByUserId` | `TEXT` | Yes | — | FK→AspNetUsers |
| `CreatedAt` | `TEXT` | No | — |  |
| `UpdatedAt` | `TEXT` | Yes | — |  |
| `ClosedAt` | `TEXT` | Yes | — |  |
| `ExportedAt` | `TEXT` | Yes | — |  |
| `ExportedByUserId` | `TEXT` | Yes | — | FK→AspNetUsers |
| `ConcurrencyToken` | `TEXT` | No | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `ExportedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |
| `CreatedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |
| `ClosedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_PreOrderBatches_Status_OpenAt_CloseAt` | `Status, OpenAt, CloseAt` | No | c | — |
| `IX_PreOrderBatches_ExportedByUserId` | `ExportedByUserId` | No | c | — |
| `IX_PreOrderBatches_CreatedByUserId` | `CreatedByUserId` | No | c | — |
| `IX_PreOrderBatches_ClosedByUserId` | `ClosedByUserId` | No | c | — |
| `IX_PreOrderBatches_BatchCode` | `BatchCode` | Yes | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_PreOrderBatches_Closure` | `Status <> 2 OR (ClosedAt IS NOT NULL AND ClosedByUserId IS NOT NULL)` |
| `CK_PreOrderBatches_Export` | `ExportedAt IS NULL OR Status = 2` |
| `CK_PreOrderBatches_Period` | `CloseAt > OpenAt` |
| `CK_PreOrderBatches_Status` | `Status BETWEEN 0 AND 3` |

### ProductOptionPromotions (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `ProductOptionId` | `INTEGER` | No | — | FK→ProductOptions |
| `CampaignCode` | `TEXT` | No | — |  |
| `PromotionPrice` | `INTEGER` | No | — |  |
| `StartsAtUtc` | `INTEGER` | No | — |  |
| `EndsAtUtc` | `INTEGER` | No | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `ProductOptionId` | `ProductOptions(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_ProductOptionPromotions_ProductOptionId_StartsAtUtc_EndsAtUtc` | `ProductOptionId, StartsAtUtc, EndsAtUtc` | No | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_ProductOptionPromotions_CampaignCode` | `length(trim(CampaignCode)) BETWEEN 1 AND 64` |
| `CK_ProductOptionPromotions_PromotionPrice` | `typeof(PromotionPrice) = 'integer' AND PromotionPrice >= 0` |
| `CK_ProductOptionPromotions_Validity` | `typeof(StartsAtUtc) = 'integer' AND typeof(EndsAtUtc) = 'integer' AND StartsAtUtc >= 0 AND StartsAtUtc < EndsAtUtc AND EndsAtUtc <= 3155378975999999999` |

### ProductOptions (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `ProductId` | `INTEGER` | No | — | FK→Products |
| `Size` | `TEXT` | No | — |  |
| `Material` | `TEXT` | No | — |  |
| `PrintSides` | `INTEGER` | No | — |  |
| `ReferencePrice` | `INTEGER` | No | — |  |
| `MockupFrontPath` | `TEXT` | Yes | — |  |
| `MockupBackPath` | `TEXT` | Yes | — |  |
| `IsActive` | `INTEGER` | No | `1` |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `UpdatedAt` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `ProductId` | `Products(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_ProductOptions_ProductId_Size_Material_PrintSides` | `ProductId, Size, Material, PrintSides` | Yes | c | — |
| `IX_ProductOptions_ProductId_IsActive` | `ProductId, IsActive` | No | c | — |
| `sqlite_autoindex_ProductOptions_1` | `Id, ProductId` | Yes | u | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_ProductOptions_BooleanValues` | `IsActive IN (0, 1)` |
| `CK_ProductOptions_PrintSides` | `PrintSides IN (1, 2)` |
| `CK_ProductOptions_ReferencePrice` | `ReferencePrice >= 0` |
| `CK_ProductOptions_SizeAndMaterial` | `length(trim(Size)) > 0 AND length(trim(Material)) > 0` |

### ProductReviews (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `OrderItemId` | `INTEGER` | No | — | FK→OrderItems |
| `Rating` | `INTEGER` | No | — |  |
| `Comment` | `TEXT` | Yes | — |  |
| `IsVisible` | `INTEGER` | No | `1` |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `UpdatedAt` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `OrderItemId` | `OrderItems(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_ProductReviews_OrderItemId` | `OrderItemId` | Yes | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_ProductReviews_BooleanValues` | `IsVisible IN (0, 1)` |
| `CK_ProductReviews_Rating` | `Rating BETWEEN 1 AND 5` |

### ProductViewHistory (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `UserId` | `TEXT` | No | — | PK(1), FK→AspNetUsers |
| `ProductId` | `INTEGER` | No | — | PK(2), FK→Products |
| `LastViewedAt` | `TEXT` | No | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `ProductId` | `Products(Id)` | RESTRICT | NO ACTION |
| `UserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_ProductViewHistory_UserId_LastViewedAt` | `UserId, LastViewedAt` | No | c | — |
| `IX_ProductViewHistory_ProductId` | `ProductId` | No | c | — |
| `sqlite_autoindex_ProductViewHistory_1` | `UserId, ProductId` | Yes | pk | — |

### Products (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `CategoryId` | `INTEGER` | No | — | FK→Categories |
| `Name` | `TEXT` | No | — |  |
| `Slug` | `TEXT` | No | — |  |
| `Description` | `TEXT` | No | — |  |
| `ImagePath` | `TEXT` | No | — |  |
| `MockupFrontPath` | `TEXT` | Yes | — |  |
| `MockupBackPath` | `TEXT` | Yes | — |  |
| `IsFeatured` | `INTEGER` | No | `0` |  |
| `IsActive` | `INTEGER` | No | `1` |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `UpdatedAt` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `CategoryId` | `Categories(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_Products_Slug` | `Slug` | Yes | c | — |
| `IX_Products_IsActive_IsFeatured` | `IsActive, IsFeatured` | No | c | — |
| `IX_Products_CategoryId` | `CategoryId` | No | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_Products_BooleanValues` | `IsFeatured IN (0, 1) AND IsActive IN (0, 1)` |
| `CK_Products_RequiredText` | `length(trim(Name)) > 0 AND length(trim(Slug)) > 0 AND Slug = lower(Slug) AND length(trim(Description)) > 0 AND length(trim(ImagePath)) > 0` |

### QuoteItems (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `QuoteId` | `INTEGER` | No | — | FK→Quotes |
| `OrderId` | `INTEGER` | No | — | FK→Quotes, FK→OrderItems |
| `OrderItemId` | `INTEGER` | No | — | FK→OrderItems, FK→OrderItemRevisions |
| `OrderItemRevisionId` | `INTEGER` | No | — | FK→OrderItemRevisions |
| `UnitPrice` | `INTEGER` | No | — |  |
| `LineTotal` | `INTEGER` | No | — |  |
| `Note` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `QuoteId, OrderId` | `Quotes(Id, OrderId)` | RESTRICT | NO ACTION |
| `OrderItemId, OrderId` | `OrderItems(Id, OrderId)` | RESTRICT | NO ACTION |
| `OrderItemRevisionId, OrderItemId` | `OrderItemRevisions(Id, OrderItemId)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_QuoteItems_QuoteId_OrderItemId` | `QuoteId, OrderItemId` | Yes | c | — |
| `IX_QuoteItems_QuoteId_OrderId` | `QuoteId, OrderId` | No | c | — |
| `IX_QuoteItems_OrderItemRevisionId_OrderItemId` | `OrderItemRevisionId, OrderItemId` | No | c | — |
| `IX_QuoteItems_OrderItemRevisionId` | `OrderItemRevisionId` | No | c | — |
| `IX_QuoteItems_OrderItemId_OrderId` | `OrderItemId, OrderId` | No | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_QuoteItems_Amounts` | `UnitPrice >= 0 AND LineTotal >= 0` |

### Quotes (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `AcceptedAt` | `TEXT` | Yes | — |  |
| `AddressLineSnapshot` | `TEXT` | Yes | — |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `CreatedByUserId` | `TEXT` | No | — | FK→AspNetUsers |
| `DiscountAmount` | `INTEGER` | No | `0` |  |
| `ExpiresAt` | `TEXT` | Yes | — |  |
| `ImportDutyAmount` | `INTEGER` | No | 0 | Thuế nhập khẩu (GD7-04) |
| `ImportDutyNote` | `TEXT` | Yes | — | Căn cứ thuế: VKFTA có C/O mẫu VK hoặc MFN (tối đa 200 ký tự) |
| `ImportFeeAmount` | `INTEGER` | No | 0 | Tổng phần quốc tế = cước + thuế nhập khẩu (GD7-03) |
| `InternationalShippingAmount` | `INTEGER` | No | 0 | Cước bay Hàn Quốc về Việt Nam (GD7-04) |
| `Note` | `TEXT` | Yes | — |  |
| `OrderId` | `INTEGER` | No | — | FK→Orders |
| `PhoneNumberSnapshot` | `TEXT` | Yes | — |  |
| `ProvinceOrCitySnapshot` | `TEXT` | Yes | — |  |
| `RecipientNameSnapshot` | `TEXT` | Yes | — |  |
| `RejectedAt` | `TEXT` | Yes | — |  |
| `SentAt` | `TEXT` | Yes | — |  |
| `ShippingFeeAmount` | `INTEGER` | No | — |  |
| `ShippingRegionCodeSnapshot` | `TEXT` | No | — |  |
| `ShippingSupportAmount` | `INTEGER` | No | — |  |
| `Status` | `INTEGER` | No | — |  |
| `Subtotal` | `INTEGER` | No | — |  |
| `SupersededAt` | `TEXT` | Yes | — |  |
| `TotalAmount` | `INTEGER` | No | — |  |
| `VatRatePercent` | `INTEGER` | No | 8 | Mức thuế GTGT khi lập báo giá (GD7-03) |
| `VersionNumber` | `INTEGER` | No | — |  |
| `VoucherCodeSnapshot` | `TEXT` | Yes | — |  |
| `VoucherId` | `INTEGER` | Yes | — | FK→Vouchers |
| `WardSnapshot` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `VoucherId` | `Vouchers(Id)` | RESTRICT | NO ACTION |
| `OrderId` | `Orders(Id)` | RESTRICT | NO ACTION |
| `CreatedByUserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `UX_Quotes_Active` | `OrderId` | Yes | c | `Status IN (0, 1, 2)` |
| `IX_Quotes_VoucherId` | `VoucherId` | No | c | — |
| `IX_Quotes_OrderId_VersionNumber` | `OrderId, VersionNumber` | Yes | c | — |
| `IX_Quotes_OrderId_Status` | `OrderId, Status` | No | c | — |
| `IX_Quotes_CreatedByUserId` | `CreatedByUserId` | No | c | — |
| `sqlite_autoindex_Quotes_1` | `Id, OrderId` | Yes | u | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_Quotes_Accepted` | `Status <> 2 OR AcceptedAt IS NOT NULL` |
| `CK_Quotes_Amounts` | `Subtotal >= 0 AND DiscountAmount BETWEEN 0 AND Subtotal AND ShippingFeeAmount >= 0 AND ImportFeeAmount >= 0 AND VatRatePercent BETWEEN 0 AND 20 AND TotalAmount = Subtotal - DiscountAmount + ImportFeeAmount + ShippingFeeAmount` |
| `CK_Quotes_DeliveryAddressSnapshot` | `(RecipientNameSnapshot IS NULL AND PhoneNumberSnapshot IS NULL AND ProvinceOrCitySnapshot IS NULL AND WardSnapshot IS NULL AND AddressLineSnapshot IS NULL) OR (RecipientNameSnapshot IS NOT NULL AND length(trim(RecipientNameSnapshot)) > 0 AND PhoneNumberSnapshot IS NOT NULL AND length(trim(PhoneNumberSnapshot)) > 0 AND ProvinceOrCitySnapshot IS NOT NULL AND length(trim(ProvinceOrCitySnapshot)) > 0 AND WardSnapshot IS NOT NULL AND AddressLineSnapshot IS NOT NULL AND length(trim(AddressLineSnapshot)) > 0)` |
| `CK_Quotes_Status` | `Status BETWEEN 0 AND 5` |
| `CK_Quotes_Superseded` | `Status <> 4 OR SupersededAt IS NOT NULL` |
| `CK_Quotes_VersionNumber` | `VersionNumber > 0` |
| `CK_Quotes_VoucherSnapshot` | `((VoucherId IS NULL) = (VoucherCodeSnapshot IS NULL)) AND (VoucherId IS NOT NULL OR DiscountAmount = 0)` |

### ShippingSettings (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `PickupEnabled` | `INTEGER` | No | — |  |
| `PickupAddress` | `TEXT` | No | — |  |
| `PickupHours` | `TEXT` | No | — |  |
| `InnerWardIds` | `TEXT` | No | — |  |
| `FallbackInnerFee` | `INTEGER` | No | — |  |
| `FallbackOuterFee` | `INTEGER` | No | — |  |
| `UpdatedAt` | `TEXT` | Yes | — |  |
| `UpdatedByUserId` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| — | — | — | — |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| — | — | — | — | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_ShippingSettings_Fees` | `FallbackInnerFee >= 0 AND FallbackOuterFee >= 0` |
| `CK_ShippingSettings_Single` | `Id = 1` |

### UserAddresses (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `UserId` | `TEXT` | No | — | FK→AspNetUsers |
| `RecipientName` | `TEXT` | No | — |  |
| `PhoneNumber` | `TEXT` | No | — |  |
| `ProvinceOrCity` | `TEXT` | No | — |  |
| `Ward` | `TEXT` | No | — |  |
| `AddressLine` | `TEXT` | No | — |  |
| `IsDefault` | `INTEGER` | No | `0` |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `UpdatedAt` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| `UserId` | `AspNetUsers(Id)` | RESTRICT | NO ACTION |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `UX_UserAddresses_Default` | `UserId` | Yes | c | `IsDefault = 1` |
| `IX_UserAddresses_UserId` | `UserId` | No | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_UserAddresses_BooleanValues` | `IsDefault IN (0, 1)` |

### Vouchers (business)

| Column | SQLite type | Nullable | Default SQL | Key |
|---|---|---|---|---|
| `Id` | `INTEGER` | No | — | PK(1) |
| `Code` | `TEXT` | No | — |  |
| `Name` | `TEXT` | No | — |  |
| `Description` | `TEXT` | Yes | — |  |
| `DiscountType` | `INTEGER` | No | — |  |
| `DiscountValue` | `INTEGER` | No | — |  |
| `MinimumOrderAmount` | `INTEGER` | No | — |  |
| `MaximumDiscountAmount` | `INTEGER` | Yes | — |  |
| `UsageLimit` | `INTEGER` | Yes | — |  |
| `PerUserLimit` | `INTEGER` | Yes | — |  |
| `StartAt` | `TEXT` | No | — |  |
| `EndAt` | `TEXT` | No | — |  |
| `IsPublic` | `INTEGER` | No | — |  |
| `IsActive` | `INTEGER` | No | `1` |  |
| `CreatedAt` | `TEXT` | No | — |  |
| `UpdatedAt` | `TEXT` | Yes | — |  |

**Foreign keys**

| Columns | References | ON DELETE | ON UPDATE |
|---|---|---|---|
| — | — | — | — |

**Indexes**

| Name | Columns | Unique | Origin | Partial predicate |
|---|---|---|---|---|
| `IX_Vouchers_IsActive_StartAt_EndAt` | `IsActive, StartAt, EndAt` | No | c | — |
| `IX_Vouchers_Code` | `Code` | Yes | c | — |

**CHECK constraints**

| Name | SQL expression |
|---|---|
| `CK_Vouchers_BooleanValues` | `IsPublic IN (0, 1) AND IsActive IN (0, 1)` |
| `CK_Vouchers_Code` | `length(trim(Code)) > 0 AND Code = upper(Code)` |
| `CK_Vouchers_Discount` | `DiscountType IN (0, 1) AND DiscountValue > 0 AND (DiscountType <> 0 OR DiscountValue <= 100) AND MinimumOrderAmount >= 0` |
| `CK_Vouchers_Limits` | `(MaximumDiscountAmount IS NULL OR MaximumDiscountAmount > 0) AND (UsageLimit IS NULL OR UsageLimit > 0) AND (PerUserLimit IS NULL OR PerUserLimit > 0)` |
| `CK_Vouchers_Period` | `EndAt > StartAt` |

## Data integrity and important relationships

Foreign keys enforce parent existence when SQLite foreign keys are enabled. Restricted deletes preserve order, quote, payment and revision history. Identity joins use composite primary keys. `OrderNotificationReads` has `(UserId, OrderStatusHistoryId)` as its composite primary key. Order and Quote carry delivery and address snapshots so later address or tariff changes do not rewrite historical amounts. Some relationships use composite foreign keys to ensure linked rows belong to the same order and product. See the explicit FK table above for the actual cardinality and actions.

## Cart, order, quotation and payment

`CartItems` records active selections. `Orders` and `OrderItems` preserve submitted requests; `OrderItemRevisions` and `DesignFiles` retain design history. `Quotes` and `QuoteItems` represent priced versions, with one active quote per order enforced by a partial unique index. `Payments` references `Quotes`, carrying provider, state and reconciliation fields for gateway flows. `Vouchers` can be linked from quotes. Presence of these columns does not prove a gateway has been tested end to end.

## Shipping and pre-order

`ShippingSettings` and `FreeShippingPrograms` replace the former region fee table. Delivery method, carrier location/status and fee snapshots live in `Orders` and `Quotes`. `PreOrderBatches` and `PreOrderBatchItems` group eligible orders; their foreign keys constrain the associated order and quote. The exact eligibility and free-shipping rules are service logic, not fully enforced by SQL.

## Identity and authorization

The seven `AspNet*` tables store users, roles, claims, logins and tokens. `AspNetUserRoles` is a composite-key join. Role policies and ownership checks are enforced in application code and cannot be established from the database schema alone. Do not export user data with the schema.

## Migration history

| Order | Migration | EF Core product version |
|---:|---|---|
| 1 | `20261207175328_InitialCreate` | 10.0.16 |
| 2 | `20261207190355_AddProductOptionPromotions` | 10.0.16 |
| 3 | `20261208071142_AddCheckoutSnapshots` | 10.0.16 |
| 4 | `20261208095714_AddLiveChat` | 10.0.16 |
| 5 | `20261208102417_AddChatMessageImages` | 10.0.16 |
| 6 | `20261208105532_AddChatProductOptionContext` | 10.0.16 |
| 7 | `20261208120000_AddQuoteDeliveryAddressSnapshots` | 10.0.16 |
| 8 | `20261213201338_AddOrderNotificationReads` | 10.0.16 |
| 9 | `20261214123903_AddShippingOptionsAndKoreaLeg` | 10.0.16 |
| 10 | `20261214130000_BackfillCarrierWardIds` | 10.0.16 |

## Triggers and limitations

The physical database has these triggers; DBML cannot express their body directly.

| Trigger | Table | SQL |
|---|---|---|
| `TR_ProductOptionPromotions_Check_INSERT` | `ProductOptionPromotions` | `CREATE TRIGGER TR_ProductOptionPromotions_Check_INSERT BEFORE INSERT ON ProductOptionPromotions FOR EACH ROW BEGIN SELECT RAISE(ABORT, 'ProductOptionPromotion_Price_NotBelowReference') WHERE NEW.PromotionPrice >= ( SELECT ReferencePrice FROM ProductOptions WHERE Id = NEW.ProductOptionId ); SELECT RAISE(ABORT, 'ProductOptionPromotion_OverlappingValidity') WHERE EXISTS ( SELECT 1 FROM ProductOptionPromotions AS existing WHERE existing.ProductOptionId = NEW.ProductOptionId AND 1 = 1 AND existing.StartsAtUtc < NEW.EndsAtUtc AND NEW.StartsAtUtc < existing.EndsAtUtc ); END` |
| `TR_ProductOptionPromotions_Check_UPDATE` | `ProductOptionPromotions` | `CREATE TRIGGER TR_ProductOptionPromotions_Check_UPDATE BEFORE UPDATE ON ProductOptionPromotions FOR EACH ROW BEGIN SELECT RAISE(ABORT, 'ProductOptionPromotion_Price_NotBelowReference') WHERE NEW.PromotionPrice >= ( SELECT ReferencePrice FROM ProductOptions WHERE Id = NEW.ProductOptionId ); SELECT RAISE(ABORT, 'ProductOptionPromotion_OverlappingValidity') WHERE EXISTS ( SELECT 1 FROM ProductOptionPromotions AS existing WHERE existing.ProductOptionId = NEW.ProductOptionId AND existing.Id <> OLD.Id AND existing.StartsAtUtc < NEW.EndsAtUtc AND NEW.StartsAtUtc < existing.EndsAtUtc ); END` |
| `TR_ProductOptions_CheckPromotionPrice` | `ProductOptions` | `CREATE TRIGGER TR_ProductOptions_CheckPromotionPrice BEFORE UPDATE OF ReferencePrice ON ProductOptions FOR EACH ROW WHEN NEW.ReferencePrice < OLD.ReferencePrice BEGIN SELECT RAISE(ABORT, 'ProductOption_ReferencePrice_BelowPromotion') WHERE EXISTS ( SELECT 1 FROM ProductOptionPromotions AS promotion WHERE promotion.ProductOptionId = OLD.Id AND promotion.PromotionPrice >= NEW.ReferencePrice AND promotion.EndsAtUtc > 621355968000000000 + CAST(strftime('%s', 'now') AS INTEGER) * 10000000 + CAST(substr(strftime('%f', 'now'), 4, 3) AS INTEGER) * 10000 ); END` |

DBML cannot directly execute named CHECK expressions, trigger bodies, collations, or SQLite partial-index predicates. Predicate notes in DBML are for readers only. Service-level rules (order transitions, provider callbacks, voucher use, shipping eligibility) require separate code and runtime tests. The model and snapshot report no pending model changes; physical metadata and generated DBML were compared separately.

## Historical decisions

The project uses SQLite/EF Core migrations and stores snapshots for transactional records. `ShippingFees` was an earlier tariff model and is absent from the current physical schema. `AddShippingOptionsAndKoreaLeg` introduced configurable shipping and Korea-leg fields; `AddOrderNotificationReads` introduced per-user read state. These are migration facts, not claims that all external integrations are live.
