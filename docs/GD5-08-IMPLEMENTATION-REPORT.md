# GD5-08 Quotation & Shipping — Implementation Report

## Summary

Implemented a minimal Admin/Staff quote workflow on the verified `main` baseline `78b17d1fd2f99536acc1d20787246e777e3a3a49`. The workflow requires the latest OrderItem revisions and required design sides to be approved before sending a Quote.

## Business rules implemented

- The first Quote uses the Order's shipping region and fee snapshots for GHN and non-GHN orders. A zero fee is valid. Missing snapshots block Quote creation; no current-tariff fallback is used.
- Each Quote revision stores its own recipient, phone, and delivery address snapshots. Existing historical Quotes may keep all these new fields NULL.
- A revision with the same delivery address retains the prior Quote's shipping region and fee, even if the current tariff changes.
- A changed delivery address is resolved with `ShippingRegionResolver` and the active `ShippingFees` entry. The Order's original shipping snapshot is never modified.
- A new revision is based on the latest Quote, including when that Quote has already been superseded. The prior active Quote is superseded in the same transaction.
- QuoteItems, voucher discount, total, customer acceptance and simulated Payment all refer to the same Quote revision. Payment amount is taken from that accepted Quote's `TotalAmount`.

## Files changed

- Application: `QuotationService`, Admin/Staff quote controller and views, quote form/view models, DI and Admin-area navigation.
- Persistence: Quote address snapshot properties/configuration, migration `20261208120000_AddQuoteDeliveryAddressSnapshots`, migration target model, and `AppDbContextModelSnapshot`.
- Customer UI: displays the address captured by each Quote; historical Quotes without address snapshots are identified as such.
- Tests: expanded `IchigoPrinting.CheckoutChecks` for GHN zero/missing snapshots, non-GHN snapshots, unchanged/changed addresses, superseded revisions, voucher calculation/recheck, acceptance and payment.
- Documentation: database design, checkout handover, test plan/results, and this report.

## Verification

- `dotnet build src\IchigoPrinting\IchigoPrinting.csproj --no-restore` — **passed**, 0 warnings and 0 errors.
- `dotnet run --project tests\IchigoPrinting.CheckoutChecks\IchigoPrinting.CheckoutChecks.csproj --no-restore` — **88/88 assertions passed**.
- Tests applied migrations only to isolated temporary SQLite databases. No shared or production database was migrated or written.
- `git -c core.whitespace=cr-at-eol diff --check` — passed for the repository's Windows CRLF files.

The test runner verifies model/snapshot agreement, no pending migration/model changes, and valid SQLite foreign keys. It does not replace browser/HTTP authorization and anti-forgery testing of the new Admin/Staff pages.

## Migration and remaining checks

The migration is required because Quote now has five nullable address snapshot columns and a constraint requiring either all five to be NULL (legacy data) or a complete address snapshot. Do not apply it to a shared database until the team reviews and schedules the migration.

Not verified in this run: Admin/Staff/Customer/Guest access through the new pages, HTTP anti-forgery behavior, browser/mobile UX, and production address rules or shipping tariffs. New test-plan cases TC-069–TC-074 remain **Not Run** for those end-to-end checks.

`CHANGELOG.md` was not changed because its repository convention only records merged changes. Add an entry after this implementation is reviewed and merged.

## Git safety

- Branch remains `main`; no stage, commit, push, merge, checkout or reset was performed.
- The pre-existing unusual root untracked file remains unmodified and unstaged.
- The worktree contains the listed implementation/documentation changes; there are no claims that they have been merged.
