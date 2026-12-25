# MyERP Smoke Tests — Phase 1 to Phase 12

Manual and read-only smoke checks for the MyERP foundation, POS/CRM shells,
database seeding, the Phase 4 POS catalog/stock features, the Phase 5
Terminal/sales/payments/returns flow, the Phase 6 CRM customers feature, the
Phase 7 CRM lead pipeline, the Phase 8 opportunity board, the Phase 9
activities and follow-ups, the Phase 10 sign-in and access control, the
Phase 11 audit log, and the Phase 12 reports.

Use this document after pulling the latest changes or before handing the app to
someone else. It is intentionally a smoke test: it proves the main paths work,
not every edge case.

---

## 1. Scope

| Phase | What is covered |
| --- | --- |
| Phase 1 | Solution build, startup, layout, `/Modules` launcher |
| Phase 2 | POS and CRM module shells, dashboards, placeholder routes, sidebars |
| Phase 3 | EF Core migrations, lookup seed data, seeder flags, idempotent seeding |
| Phase 4 | Categories, Products, Inventory, POS Dashboard |
| Phase 5 | Terminal checkout, Sales, Payments, Returns |
| Phase 6 | CRM Customers, customer profile, notes, CRM Dashboard |
| Phase 7 | CRM Leads pipeline, lead conversion, customer-profile Leads tab |
| Phase 8 | CRM Opportunities pipeline board, opportunity forms, customer-profile Opportunities tab |
| Phase 9 | CRM Activities and Follow-ups lists, forms, completion, customer-profile tabs, lead/opportunity quick actions |
| Phase 10 | Sign-in/sign-out, idle timeout, role-based access control, Admin Users management, friendly error pages |
| Phase 11 | Automatic and explicit audit logging, Admin Audit log page with filters and before/after details |
| Phase 12 | Read-only Reports module (Sales, Inventory, Pipeline, Customers), date ranges, CSV exports, export audit entries |

---

## 2. Prerequisites

- .NET 10 SDK
- SQL Server reachable from the configured connection string
- `ConnectionStrings:DefaultConnection` in `MyERP.Web` user secrets
- PowerShell 5.1 or later (the smoke script uses `Invoke-WebRequest`)
- `dotnet-ef` 10.0.12 if you want to check migrations

Check the connection string without printing its value:

```powershell
dotnet user-secrets list --project .\MyERP.Web\MyERP.Web.csproj
```

Expected: a `ConnectionStrings:DefaultConnection` entry exists.

---

## 3. Start the application

From the repository root:

```powershell
dotnet build MyERP.slnx
dotnet run --project MyERP.Web
```

Expected URLs:

- `https://localhost:7025`
- `http://localhost:5164`

Leave this terminal running. Use a second terminal for the smoke script and
manual checks.

### Seed the database (first run or after a new seeder)

Stop the web app, or use a second terminal:

```powershell
dotnet run --project MyERP.Web -- --seed
```

Expected: Categories, Products, Inventory, PosDemo, CRM demo, and Identity
seeders run. On a fresh database, the Inventory seeder creates one zero-stock
row per product, the PosDemo seeder adds two demo customers plus one demo sale
(`INV-DEMO-0001`), and the Identity seeder creates the five roles plus the
first Administrator (`admin@businesserp.local` / `Admin#12345`). Sign in as
that administrator for the manual checks below.

---

## 4. Automated route check

With the app running:

```powershell
.\Scripts\Smoke-Test.ps1 -BaseUrl http://localhost:5164
```

If the HTTP-to-HTTPS redirect gives you trouble:

```powershell
.\Scripts\Smoke-Test.ps1 -BaseUrl https://localhost:7025 -SkipBuild
```

The script:

- builds the solution unless `-SkipBuild` is supplied;
- signs in as the seeded administrator (`-Email` / `-Password` override the
  defaults `admin@businesserp.local` / `Admin#12345`) and keeps the session
  cookie for every route check;
- checks all Phase 1–12 GET routes, including `/Admin/Users`,
  `/Admin/Users/Create`, `/Admin/AuditLog`, `/Account/ChangePassword`,
  `/Reports`, `/Reports/Sales`, `/Reports/Inventory`, `/Reports/Pipeline`, and
  `/Reports/Customers`;
- checks the product create/edit forms, the stock adjust form, a sale
  details page, the customer create form, a customer profile page, the
  opportunity create/edit forms, and the activity/follow-up create/edit forms
  (ids are discovered from the list pages);
- verifies page markers on the implemented pages;
- prints PASS/FAIL per route and exits non-zero on failure.

Writes are not automated. Continue with the manual sections below.

---

## 5. Phase 1 — Foundation

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| P1-01 | Solution builds | Run `dotnet build MyERP.slnx` | Build succeeds with 0 errors | ✓ |
| P1-02 | App starts | Run `dotnet run --project MyERP.Web` | Console shows the app listening on 7025/5164 | ✓ |
| P1-03 | Home redirects | Open `/` | Redirects to `/Modules` | ✓ |
| P1-04 | Modules launcher | Open `/Modules` | Welcome heading, POS and CRM module cards | ✓ |
| P1-05 | Layout/assets | Inspect any page | Bootstrap, Font Awesome, site CSS, navbar, footer, toast container load | ✓ |
| P1-06 | Missing connection string | Temporarily remove the secret, start the app, restore it afterwards | Startup fails with a clear `DefaultConnection` message, not a silent blank page | ✓ |
| P1-07 | Unknown route | Open `/does-not-exist` | 404 response, not a 500 | ✓ |

---

## 6. Phase 2 — Module shells

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| P2-01 | POS dashboard shell | Open `/POS` | POS dashboard, POS sidebar, POS navigation active | ✓ |
| P2-02 | CRM dashboard shell | Open `/CRM` | CRM dashboard, CRM sidebar, CRM navigation active | ✓ |
| P2-03 | POS pages | Open `/POS/Terminal`, `/POS/Sales`, `/POS/Payments`, `/POS/Returns` | Each returns 200 (implemented in Phase 5 — see section 9) | ✓ |
| P2-04 | CRM activities and follow-ups | Open `/CRM/Activities`, `/CRM/FollowUps` | Each returns 200 with its real list; both are fully implemented in Phase 9 — see section 13 | ✓ |
| P2-05 | CRM customers | Open `/CRM/Customers` | Real customer list with seeded customers; implemented in Phase 6 — see section 10 | ✓ |
| P2-06 | CRM leads | Open `/CRM/Leads` | Real leads pipeline; implemented in Phase 7 — see section 11 | ✓ |
| P2-07 | Sidebar links | Click every POS and CRM sidebar link | Correct page opens; no 404 | ✓ |
| P2-08 | Module cards | Click POS and CRM on `/Modules` | Correct module dashboard opens | ✓ |

---

## 7. Phase 3 — Database and seeding

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| P3-01 | Migrations applied | Run `.\Scripts\List-Migrations.ps1` | Existing migrations are listed; database is up to date | ✓ |
| P3-02 | Seed succeeds | Run `dotnet run --project MyERP.Web -- --seed` | Console reports Categories, Products, Inventory, PosDemo; exit code 0 | ✓ |
| P3-03 | Seed is repeatable | Run the seed command twice | Second run adds 0 categories, 0 products, 0 inventory rows, and 0 demo customers/sales | ✓ |
| P3-04 | Seeder flags exist | Run the SQL in section 12 | `Categories`, `Products`, `Inventory`, `PosDemo` rows exist and are enabled | ✓ |
| P3-05 | Lookup data | Query PaymentMethods, LeadStatuses, OpportunityStages, LeadSources, ActivityTypes | Lookup rows are present | ✓ |
| P3-06 | No pending model changes | Run `dotnet ef migrations has-pending-model-changes --project MyERP.Infrastructure --startup-project MyERP.Web` | Reports no changes | ✓ |
| P3-07 | Seeding guard | Run with `ASPNETCORE_ENVIRONMENT=Production` and `--seed`, commands: `dotnet run --project MyERP.Web --launch-profile production-seeder` | Seeding is refused and exit code is non-zero | ✓ |
| P3-08 | Unique constraints | Create a duplicate category name and duplicate product SKU | Friendly validation message, not a 500 | ✓ |

---

## 8. Phase 4 — POS catalog and stock

### 8.1 Categories (regression)

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| C-01 | List categories | Open `/POS/Categories` | Seeded categories and product counts show | ✓ |
| C-02 | Create category | Add a category with a new name | Success message; row appears | ✓ |
| C-03 | Duplicate name | Create the same name again | Message `A category named "..." already exists.`; no 500 | ✓ |
| C-04 | Create idempotency | On Create, double-click Submit (or submit twice with the same hidden key) | Only one category is created | ✓ |
| C-05 | Edit category | Edit the name/description | Changes save; list updates | ✓ |
| C-06 | Deactivate / activate | Deactivate then activate a category | Status pill changes; no row is deleted | ✓ |

### 8.2 Products

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| P-01 | List products | Open `/POS/Products` | Seeded products show with category, price, stock, status | ✓ |
| P-02 | Search | Search by name, SKU, and barcode | Matching rows show; clear link resets | ✓ |
| P-03 | Category filter | Choose a category in the dropdown | Only that category's products show | ✓ |
| P-04 | Create product | Add a product with a unique SKU, a category, prices, reorder level | Success message; product appears | ✓ |
| P-05 | Companion stock row | Open `/POS/Inventory` after creating the product | The product appears with `0` on hand | ✓ |
| P-06 | Duplicate SKU | Create another product with the same SKU | Message `Another product already uses the SKU "..."`; no 500 | ✓ |
| P-07 | Duplicate barcode | Create another product with the same non-empty barcode | Message `Another product already uses the barcode "..."`; no 500 | ✓ |
| P-08 | Category required | Submit Create without choosing a category | Client/server validation message; form stays open | ✓ |
| P-09 | No categories | Use a fresh database with no categories, then open `/POS/Products/Create` | Redirects to `/POS/Categories/Create` with `Add a category first — every product needs one.` | ✓ |
| P-10 | Edit product | Change name, prices, reorder level, category | Changes save; list updates | ✓ |
| P-11 | Deactivate / activate | Deactivate then activate a product | Status changes; product is not hard-deleted | ✓ |
| P-12 | Low-stock badge | Set a product's stock at or below its reorder level | `Low` badge appears on Products and Inventory | ✓ |

### 8.3 Inventory

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| I-01 | List stock | Open `/POS/Inventory` | Active products show with on-hand, reserved, reorder level, updated time | ✓ |
| I-02 | Search | Search by product name or SKU | Matching rows show; clear link resets | ✓ |
| I-03 | Add stock | Adjust a product: `Add`, quantity `10` | On-hand increases by 10; success message | ✓ |
| I-04 | Remove stock | Adjust the same product: `Remove`, quantity `3` | On-hand decreases by 3 | ✓ |
| I-05 | Over-remove | Try to remove more than the current on-hand | Message `Cannot remove N unit(s); only M on hand.`; stock unchanged | ✓ |
| I-06 | Set exact count | Adjust: `Set`, quantity `25` | On-hand becomes exactly 25 | ✓ |
| I-07 | Adjustment idempotency | On Adjust, submit twice with the same hidden key | Stock changes once; one transaction row | ✓ |
| I-08 | Backfill | Run `--seed` on a database with products that have no stock rows | Inventory seeder adds zero-stock rows | ✓ |
| I-09 | Ledger matches balance | Run the inventory-transaction SQL in section 12 | Sum of transaction quantities for the product matches its on-hand count since the last reset | ✓ |
| I-10 | Inactive product | Deactivate a product | It disappears from `/POS/Inventory`; history is kept | ✓ |

### 8.4 POS Dashboard

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| D-01 | Real dashboard | Open `/POS` | Tiles come from the database; no hardcoded numbers | ✓ |
| D-02 | Product count | Add or deactivate a product, then reload `/POS` | `Total Products` changes | ✓ |
| D-03 | Low stock | Lower stock to the reorder level, then reload `/POS` | `Low Stock` increases | ✓ |
| D-04 | Sales tiles | Fresh database with no sales | `Today's Sales` is ₱0.00 and transactions are 0 | ✓ |
| D-05 | Voided sales | Insert a test sale with status `Voided` (optional) | It is excluded from today's sales and transaction count | ✓ |

---

## 9. Phase 5 — Terminal, Sales, Payments, Returns

The demo seeder gives you a working sale to click through: customers
`CUST-DEMO-001`/`CUST-DEMO-002` and invoice `INV-DEMO-0001` (₱190.00).

### 9.1 Terminal

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| T-01 | Terminal renders | Open `/POS/Terminal` | Product grid with stock counts, category pills, cart, payment panel | ✓ |
| T-02 | Add to cart | Click a product card | Line appears; subtotal and total update | ✓ |
| T-03 | Stock cap | Click a product more times than it has on hand | Quantity stops at on-hand; the card shows `Out of stock` | ✓ |
| T-04 | Search and filter | Type a name/SKU/barcode; click a category pill | Grid filters to matching products | ✓ |
| T-05 | Discount and tax | Enter a discount and a tax amount | Total = subtotal − discount + tax | ✓ |
| T-06 | Payment gate | Add a payment smaller than the total | `Complete Sale` stays disabled and balance shows | ✓ |
| T-07 | Checkout | Pay the total, then `Complete Sale` | Receipt modal: invoice number, lines, totals, tendered, change | ✓ |
| T-08 | New sale | Click `New Sale` on the receipt | Cart, payments, customer and discount clear; grid stock refreshes | ✓ |
| T-09 | Checkout double-submit | Replay Checkout with the same idempotency key (double-click, or retry after a lost response) | Only one sale exists; the original receipt is returned | ✓ |
| T-10 | Quick-add customer | `New` in the cart, enter a name, `Add Customer` | Customer is added to the dropdown and selected; only one row is created | ✓ |

### 9.2 Sales

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| S-01 | List sales | Open `/POS/Sales` | Demo sale shows with invoice, date, customer, total, status | ✓ |
| S-02 | Search | Search by invoice number, then by customer name | Matching rows show; `Clear` resets | ✓ |
| S-03 | Date range | Set `From`/`To` around today | Only sales in range show | ✓ |
| S-04 | Details | Open a sale | Lines, totals, and payments match the receipt | ✓ |
| S-05 | Void | `Void Sale` on a completed sale | Status becomes `Voided`; stock is restored; a ledger row is written | ✓ |
| S-06 | Void twice | Void the same sale again | Refused with a friendly message, not a 500 | ✓ |
| S-07 | Voided excluded from returns | Look up the voided invoice on `/POS/Returns` | `No sale found with invoice number "..."` | ✓ |

### 9.3 Payments

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| Y-01 | List payments | Open `/POS/Payments` | Rows show date, invoice, method, reference, amount | ✓ |
| Y-02 | Search | Search by invoice or reference number | Matching rows show | ✓ |
| Y-03 | Date range | Set `From`/`To` around today | Only payments in range show | ✓ |
| Y-04 | Invoice link | Click an invoice number | The matching sale details page opens | ✓ |

### 9.4 Returns

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| N-01 | Lookup | On `/POS/Returns`, enter `INV-DEMO-0001` | Redirects to the return form for that sale | ✓ |
| N-02 | Unknown invoice | Enter a made-up invoice number | `No sale found with invoice number "..."`; no 500 | ✓ |
| N-03 | Return quantities | Enter a quantity above `Returnable` | Validation blocks the submit; nothing is written | ✓ |
| N-04 | Process return | Return 1 unit with a reason | Success with the refund amount; stock increases; ledger `Return` row; `Recent Returns` lists it | ✓ |
| N-05 | Return cap after return | Reopen the same sale's return form | `Already Returned` reflects the first return; `Returnable` is reduced | ✓ |
| N-06 | Return idempotency | Submit the same return twice (same hidden key) | One return row and one refund | ✓ |
| N-07 | Voided sale | Look up a voided invoice | Not found (voided sales cannot be returned) | ✓ |

---

## 10. Phase 6 — CRM Customers

The demo seeder gives you two customers to look at:
`CUST-DEMO-001` (Maria Santos, one ₱190.00 sale) and `CUST-DEMO-002`
(Juan Dela Cruz, no purchases).

### 10.1 Customers list and forms

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| CR-01 | List customers | Open `/CRM/Customers` | Seeded customers show with code, company, phone, email, status | ✓ |
| CR-02 | Search | Search by name, company, phone, or email; then `Clear` | Matching rows show; clear resets | ✓ |
| CR-03 | Create customer | `Add Customer`, enter a name and contact details, save | Redirects to the list; success message; new row appears with a generated `CUST-…` code | ✓ |
| CR-04 | Create validation | Submit without a first or last name | Form stays open with a validation message; nothing is saved | ✓ |
| CR-05 | Create idempotency | On Create, submit twice with the same hidden key | Only one customer is created | ✓ |
| CR-06 | Edit customer | Edit name/company/contact details | Changes save; list updates | ✓ |
| CR-07 | Deactivate / activate | Deactivate then activate a customer | Status pill changes; sales history is kept; no row is deleted | ✓ |
| CR-08 | Inactive in POS | Deactivate a customer, then open the Terminal customer picker | The customer is not offered for new sales | ✓ |

### 10.2 Customer profile

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| CP-01 | Profile totals | Open the profile for `CUST-DEMO-001` | `Total Purchases` ₱190.00, `Orders` 1, a `Last Purchase` date | ✓ |
| CP-02 | Sales history | Inspect the `Sales` tab | `INV-DEMO-0001` listed with date, total, status and a link to the sale | ✓ |
| CP-03 | Voided sale excluded | Void `INV-DEMO-0001`, then reopen the profile | Its amount and order count drop; the voided row still shows in the tab | ✓ |
| CP-04 | Activities and Follow-ups tabs | Open the Activities and Follow-ups tabs | Both list the records linked to the customer, newest first, with type/date or due date; each has a create button | ✓ |
| CP-05 | Add note | On the `Notes` tab, type a note and save | Redirects back to the profile; the note appears newest-first | ✓ |
| CP-06 | Note validation | Submit a blank note | Error message; no row is written | ✓ |
| CP-07 | Note idempotency | Submit the same note twice with the same hidden key | Only one note is created | ✓ |
| CP-08 | Leads tab | Open the `Leads` tab for `CUST-DEMO-001` | The linked `Maria Santos` lead shows with its status and value; `New Lead` opens a pre-filled form | ✓ |
| CP-09 | Opportunities tab | Open the `Opportunities` tab for `CUST-DEMO-001` | The linked `Maria Santos — office supplies renewal` deal shows with its stage and value; `New Opportunity` opens a pre-filled form | ✓ |

### 10.3 CRM Dashboard

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| CD-01 | Real dashboard | Open `/CRM` | Tiles come from the database; no hardcoded numbers | ✓ |
| CD-02 | Customer tile | Create or deactivate a customer, then reload `/CRM` | `Total Customers` changes | ✓ |
| CD-03 | New customers tile | Seed data is recent | `New Customers (30d)` counts active customers created in the last 30 days | ✓ |
| CD-04 | Lead tile | Open `/CRM` | `Open Leads` counts every lead that is not `Converted` or `Lost` | ✓ |
| CD-05 | Opportunity tile | Open `/CRM` | `Open Opportunities` counts every deal that is not `Won` or `Lost` | ✓ |
| CD-06 | Pending Follow-ups tile | Open `/CRM` | `Pending Follow-ups` counts every follow-up that is not completed (overdue ones included) | ✓ |

---

## 11. Phase 7 — CRM Leads

The demo seeder adds four leads across the pipeline: `Maria Santos` (Qualified,
linked to `CUST-DEMO-001`), `Acme Trading` (New), `Carlo Mendoza` (Contacted),
and `Bayanihan Foods` (Lost).

### 11.1 Pipeline and forms

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| LD-01 | List leads | Open `/CRM/Leads` | Seeded leads show with name, contact, source, estimated value, status, and added date | ✓ |
| LD-02 | Pipeline chips | Inspect the chips above the list | Every status shows a count; `All` shows the total | ✓ |
| LD-03 | Status filter | Click a chip, then `All` | Only leads in that stage show; counts stay unchanged; `All` resets | ✓ |
| LD-04 | Search | Search by name, email, or phone; then `Clear` | Matching rows show; clear resets | ✓ |
| LD-05 | Create lead | `Add Lead`, enter a name and details, save | Redirects to the list; success message; new row appears | ✓ |
| LD-06 | Create validation | Submit without a name or status | Form stays open with validation messages; nothing is saved | ✓ |
| LD-07 | Create idempotency | Submit the same Create form twice with the same hidden key | Only one lead is created | ✓ |
| LD-08 | Edit lead | Change name, contact, status, source, or value | Changes save; list and chips update | ✓ |

### 11.2 Conversion

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| CV-01 | Convert an unlinked lead | Convert `Acme Trading` | A customer `Acme` / `Trading` is created; the lead becomes Converted and links to it; browser opens the profile | ✓ |
| CV-02 | Convert a linked lead | Convert `Maria Santos` | The existing customer is reused; no duplicate is created; the lead becomes Converted | ✓ |
| CV-03 | Convert idempotency | Submit the same convert action twice with the same key | Only one customer is created; the lead is converted once | ✓ |
| CV-04 | Single-word name | Create a lead named `Solo`, then convert it | Conversion is refused with a clear message; the lead and customer count are unchanged | ✓ |
| CV-05 | No convert on Converted | Inspect a Converted row | The convert button is gone; the customer link remains | ✓ |

### 11.3 Profile and dashboard

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| LP-01 | Profile Leads tab | Open `CUST-DEMO-001`, then the `Leads` tab | The linked `Maria Santos` lead shows with status and value | ✓ |
| LP-02 | New lead from profile | Click `New Lead` on the profile | Create form is pre-filled from the customer and links the lead on save | ✓ |
| LP-03 | Open Leads tile | Convert a New lead, then reload `/CRM` | `Open Leads` drops by one; Converted and Lost leads are not counted | ✓ |

---

## 12. Phase 8 — CRM Opportunities

The demo seeder adds six deals across the board: `Maria Santos — office supplies
renewal` (Negotiation, linked to `CUST-DEMO-001`), `Acme Trading — annual
contract` (Proposal), `Carlo Mendoza — starter package` (Qualified, already
overdue), `Bayanihan Foods — restock deal` (Won), `Northwind Pilots — pilot
program` (Lost), and `Acme Trading — branch rollout` (New).

### 12.1 Pipeline board and forms

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| OP-01 | Pipeline board | Open `/CRM/Opportunities` | Every stage (`New`…`Lost`) gets a column with its count and total; cards show deal, customer, value and expected close | ✓ |
| OP-02 | Open and won totals | Inspect the summary tiles | `Open pipeline value` and `Open opportunities` exclude `Won`/`Lost`; `Won` shows the closed-won total | ✓ |
| OP-03 | Overdue marker | Find `Carlo Mendoza — starter package` | Its open card shows the close date plus `overdue` | ✓ |
| OP-04 | Search | Search a deal or customer name, then `Clear` | Only matching cards remain; clearing resets the board | ✓ |
| OP-05 | Create opportunity | `Add Opportunity`, choose a customer and stage, enter a value, save | Redirects to the board with a success message; the card appears in the chosen column | ✓ |
| OP-06 | Create validation | Submit without a name, customer, stage, or value | Form stays open with validation messages; no card is added | ✓ |
| OP-07 | Create idempotency | Submit the same Create form twice with the same hidden key | Only one deal is created | ✓ |
| OP-08 | Edit opportunity | Use a card's pencil to change name, value, or stage | Changes save; success message; the card updates on the board | ✓ |
| OP-09 | Move stage | Change a card's stage dropdown | The board reloads with a success message; the card sits in the new column | ✓ |

### 12.2 Profile and dashboard

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| OP-10 | Profile Opportunities tab | Open `CUST-DEMO-001`, then the `Opportunities` tab | The linked `Maria Santos — office supplies renewal` deal shows with stage, value and close date; `New Opportunity` opens a pre-filled form | ✓ |
| OP-11 | Open Opportunities tile | Move a deal to `Won` (or create one), then reload `/CRM` | `Open Opportunities` drops/increases; `Won` and `Lost` deals are not counted | ✓ |
| OP-12 | Activity and follow-up quick actions | Use a card's quick actions and the profile tabs | Logging an activity or scheduling a follow-up from a deal or lead links it to that record (and its customer) | ✓ |

---

## 13. Phase 9 — CRM Activities and Follow-ups

The demo seeder adds three activities — `Intro call with Maria Santos`
(completed, on `CUST-DEMO-001`), `Quarterly review meeting` (open, on the Maria
Santos lead), and `Sent annual contract proposal` (open, on the `Acme Trading —
annual contract` deal) — and three follow-ups: `Confirm renewal quantities with
Maria.` (overdue), `Check whether Carlo has reviewed the starter package quote.`
(pending, on the Carlo Mendoza lead), and `Nudge Acme about the signed annual
contract.` (completed).

### 13.1 Lists and forms

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| AF-01 | Activities list | Open `/CRM/Activities` | Seeded activities with type, date, linked record and completion state; filter pills switch between All/Open/Done | ✓ |
| AF-02 | Follow-ups list | Open `/CRM/FollowUps` | Seeded follow-ups with due date, linked record and state; the `Overdue` pill highlights `Confirm renewal quantities with Maria.` | ✓ |
| AF-03 | Create activity | `Log Activity`, enter a subject, pick a date and at least one customer/lead/deal, save | Redirects to the list with a success message; the activity appears | ✓ |
| AF-04 | Create validation | Submit without a subject or without any link | Form stays open with validation messages; nothing is saved | ✓ |
| AF-05 | Link rules | Link an activity to a lead that belongs to a different customer | Rejected; a lead/deal link may not contradict the chosen customer | ✓ |
| AF-06 | Create idempotency | Submit the same Create form twice with the same hidden key | Only one activity (or follow-up) is created | ✓ |
| AF-07 | Edit activity | Use a row's pencil to change type, subject, details, date or completion | Saves; links stay fixed; success message | ✓ |
| AF-08 | Schedule follow-up | `Schedule Follow-up`, pick a due date, add notes and a link, save | Redirects to the list with a success message; the reminder appears | ✓ |
| AF-09 | Edit follow-up | Use a row's pencil to change the due date or notes | Saves; the link stays fixed; success message | ✓ |
| AF-10 | Complete from the list | Click the check button on an open activity and an open follow-up | The row switches to done with a success message; completing again is a no-op | ✓ |

### 13.2 Profile, pipeline, and dashboard

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| AF-11 | Profile tabs | Open `CUST-DEMO-001`, then the Activities and Follow-ups tabs | `Intro call with Maria Santos` and `Confirm renewal quantities with Maria.` show; each tab's create button pre-fills the customer | ✓ |
| AF-12 | Lead quick actions | On `/CRM/Leads`, use a row's activity/follow-up quick action | The form opens with that lead (and its customer) preselected; saving shows the record on the lead and the profile | ✓ |
| AF-13 | Deal quick actions | On `/CRM/Opportunities`, use a card's activity/follow-up quick action | The form opens with that deal preselected; saving links it to the deal and its customer | ✓ |
| AF-14 | Pending Follow-ups tile | Complete a pending follow-up, then reload `/CRM` | `Pending Follow-ups` drops by one; overdue and completed rows behave as described in CD-06 | ✓ |
| AF-15 | Seeding idempotency | Run `--seed` twice after adding activities/follow-ups | No duplicate activities or follow-ups appear | ✓ |

---

## 14. Phase 10 — Sign-in and access control

Default seeded administrator: `admin@businesserp.local` / `Admin#12345`.
Signing out and back in is required for these checks; anonymous visits to app
routes redirect to `/Account/Login`.

### 14.1 Authentication and session

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| AU-01 | Anonymous redirect | Sign out, then open `/Modules` or `/POS` | Redirects to `/Account/Login` | ✓ |
| AU-02 | Invalid credentials | Submit a wrong password | Generic `Invalid email or password.`; no account-existence hint | ✓ |
| AU-03 | Lockout | Fail five sign-ins for one account | Account is locked; message says locked/deactivated; unlock after 15 minutes or reactivate | ✓ |
| AU-04 | Sign in | Sign in with the seeded administrator | Lands on `/Modules`; navbar shows the name and the Modules dropdown | ✓ |
| AU-05 | Remember me | Sign in with `Remember me on this device` | Email cookie remembers the address after sign-out; password is never remembered | ✓ |
| AU-06 | Sign out | Use the profile menu → `Sign out` | Redirects to `/Account/Login`; back button does not reopen an authenticated page | ✓ |
| AU-07 | Idle timeout | Sign in and wait for the idle warning modal | `Stay signed in` keeps the session; `Sign out now` or expiry redirects to login with the inactivity message | ✓ |
| AU-08 | Change password | Profile menu → `Change password` → change it | Success message; session stays signed in; old password fails, new password works | ✓ |
| AU-09 | Error pages | Open `/Error/403`, `/Error/404`, `/Error/500`, and an unknown URL while signed in | Friendly pages render (404 for unknown URLs); no raw exception page | ✓ |

### 14.2 Role-based access

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| AC-01 | Module launcher filtering | Sign in as Cashier, then Sales, Manager, and CRM User | Launcher cards and the Modules dropdown's module/feature submenus only show what the role can enter | ✓ |
| AC-02 | POS manage routes | Sign in as Cashier; open `/POS/Products`, `/POS/Categories`, `/POS/Inventory`, `/POS/Payments`, `/POS/Returns` | Redirects to `/Account/AccessDenied`; Cashier can still use `/POS`, `/POS/Terminal`, `/POS/Sales` | ✓ |
| AC-03 | Sale actions | Open a sale as Cashier, then as Manager | Void and Process Return are hidden for Cashier and allowed for Manager | ✓ |
| AC-04 | CRM pipeline routes | Sign in as Cashier; open `/CRM/Leads`, `/CRM/Opportunities`, `/CRM/Activities`, `/CRM/FollowUps` | Access denied; Cashier can still view `/CRM` and `/CRM/Customers` | ✓ |
| AC-05 | Customer profile tabs | Open a customer as Cashier, Sales, and CRM User | Pipeline tabs show only with `CRM.Full`; sale links show only with `POS.Enter` | ✓ |
| AC-06 | Admin-only routes | Sign in as Manager; open `/Admin/Users` | Access denied; only Administrator sees Users | ✓ |
| AC-07 | Sidebar filtering | Inspect POS and CRM sidebars per role | Sidebar links hide pages the role cannot open | ✓ |

### 14.3 Admin Users

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| AD-01 | Users list | Sign in as Administrator; open `/Admin/Users` | Name, email, role, status, actions; current user shows `(you)` | ✓ |
| AD-02 | Create user | `Add User`, unique email, choose a role, starting password, save | Redirects to list with success; row appears; new user can sign in | ✓ |
| AD-03 | Create idempotency | Submit the Create form twice with the same hidden key | Only one account is created; failed attempts keep the same key | ✓ |
| AD-04 | Validation | Try a duplicate email or an invalid role | Form stays open with a friendly message; nothing is created | ✓ |
| AD-05 | Edit user | Change name and role, leave password blank, save | Row updates; existing password still works | ✓ |
| AD-06 | Reset password | Edit a user, enter a new password, save | User can sign in with the new password | ✓ |
| AD-07 | Deactivate / reactivate | Deactivate a user, try signing in, then reactivate | Deactivated user cannot sign in; reactivated user can | ✓ |
| AD-08 | Self-deactivation | Try to deactivate your own account | Refused; you remain active and signed in | ✓ |
| AD-09 | Last administrator | As the only active Administrator, try changing your role | Refused; one active Administrator always remains | ✓ |
| AD-10 | Super admin protected | Sign in as another Administrator; open `/Admin/Users` | Seeded admin shows `Super Admin`; no Deactivate/Activate action; direct POSTs are refused | ✓ |
| AD-11 | Super admin edit restriction | As another Administrator, try editing the super admin row or POST its Edit route | No Edit action on the row; direct POST refused with `The super admin account can only be edited by itself.`; the super admin can still edit itself | ✓ |

---

## 15. Phase 11 — Audit log

Audit entries are written automatically for Category, Product, Customer,
CustomerNote, Lead, Opportunity, Activity, FollowUp, Sale, and SaleReturn
changes, and explicitly for authentication and user-management actions. The
page is Administrator-only at `/Admin/AuditLog`.

### 15.1 Audit page and records

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| AL-01 | Admin-only page | Sign in as Manager; open `/Admin/AuditLog` | Redirects to `/Account/AccessDenied`; only Administrator sees the Audit log tab | ✓ |
| AL-02 | Audit log tab | Sign in as Administrator; open `/Admin/Users` | `Users` and `Audit log` tabs show; `Audit log` opens `/Admin/AuditLog` | ✓ |
| AL-03 | Empty state | Filter to a term no entry matches | Friendly `No entries match.` message; no 500 | ✓ |
| AL-04 | Business create actions | Create a category, product, customer, lead, opportunity, activity, follow-up | Each appears as `Created <Entity>` with the signed-in administrator as the user | ✓ |
| AL-05 | Business update actions | Edit a category/product/customer/lead/opportunity/activity/follow-up | `Updated <Entity>` entry expanded shows only the changed fields with before → after values; `UpdatedAt` never appears | ✓ |
| AL-06 | Activate/deactivate actions | Deactivate then reactivate a category, product, or customer | `Deactivated <Entity>` and `Reactivated <Entity>` entries appear | ✓ |
| AL-07 | Sale, void, and return actions | Void a sale and process a return | `Voided Sale` and `Created Sale return` entries appear; stock/ledger details are not duplicated into audit rows | ✓ |
| AL-08 | Customer note | Add a note on a customer profile | `Created Customer note` entry appears linked to the note id | ✓ |
| AL-09 | Follow-up completion | Complete then reopen a follow-up | `Completed Follow-up` and `Reopened Follow-up` entries appear | ✓ |
| AL-10 | Search | Search by action text, user email, and record id | Matching entries show; `Clear` resets to all entries | ✓ |
| AL-11 | Entity filter | Choose an entity type in the dropdown | Only entries for that record type show | ✓ |
| AL-12 | Date range | Filter with `From`/`To` around today, then a past-only range | Today's entries show; the past-only range shows none; dates use the viewer's local day | ✓ |
| AL-13 | Pagination | Seed enough entries to exceed one page | Page summary and `Older`/`Newer` links move through entries newest-first and keep the active filters | ✓ |
| AL-14 | Append-only UI | Inspect the audit table | No edit or delete actions exist on entries | ✓ |

### 15.2 Auth and user-management audit

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| AL-15 | Sign in and sign out | Sign out, then sign in as the administrator | `Signed out` and `Signed in` entries record the user id and email | ✓ |
| AL-16 | Failed sign-in | Submit a wrong password | `Sign-in failed` entry records the attempted email and a generic reason, never the password | ✓ |
| AL-17 | Inactivity sign-out | Let the idle warning expire or choose `Sign out now` | `Signed out (inactivity)` entry records the user | ✓ |
| AL-18 | Password change | Profile menu → `Change password` | `Changed own password` entry appears with no password values | ✓ |
| AL-19 | User management | Create a user, edit name/role, reset password, deactivate, reactivate | `Created user`, `Updated user`, `Reset user password`, `Deactivated user`, and `Reactivated user` entries appear with the acting administrator | ✓ |
| AL-20 | No secrets stored | Inspect the user/auth audit entries in the page or SQL | No passwords, password hashes, or security stamps appear in old or new values | ✓ |
| AL-21 | Best-effort failure | Covered by `tests/MyERP.IntegrationTests/Phase11/AuditFailureTests.cs` | A failing audit store never rolls back or fails the audited operation | ✓ |
| AL-22 | Seeding | Run `--seed` twice after Phase 11 | No duplicate rows are added; seeded audit rows show `System` as the user | ✓ |

---

## 16. Phase 12 — Reports

Reports are read-only and reachable only by Administrator and Manager. The
Profile page shortcut and sidebar links are hidden from other roles, and
their routes redirect to `/Account/AccessDenied`. Reports is not a card on the
`/Modules` launcher.

### 16.1 Overview, navigation, and date range

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| RP-01 | Overview | Sign in as Administrator; open `/Reports` | Cards for Sales, Inventory, Pipeline, Customers; sidebar shows Overview, Sales, Inventory, Pipeline, Customers; the Reports shortcut is on the User Profile page (profile menu → Profile) | ✓ |
| RP-02 | Profile visibility | Sign in as Manager, then Cashier, Sales, and CRM User | `/Modules` shows no Reports card; Manager sees the Reports shortcut on the Profile page; the other roles do not | ✓ |
| RP-03 | Role restriction | As Cashier/Sales/CRM User open `/Reports` and `/Reports/Sales/Export` | Redirected to `/Account/AccessDenied`; Administrator and Manager get 200 | ✓ |
| RP-04 | Default range | Open `/Reports/Sales` | From = today − 29 days, To = today; heading matches the period; `Last 30 days` preset is selected | ✓ |
| RP-05 | Reversed dates | Open `/Reports/Sales?fromDate=2025-06-07&toDate=2025-06-01` | Inputs normalize to `2025-06-01`–`2025-06-07` | ✓ |
| RP-06 | 366-day cap | Open `/Reports/Sales?fromDate=2020-01-01&toDate=2021-12-31` | Inputs normalize to `2020-12-31`–`2021-12-31` (366 inclusive days) | ✓ |

### 16.2 Sales report

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| RS-01 | Seeded sales page | Open `/Reports/Sales` | Net sales ₱190.00, 1 transaction, average ₱190.00, refunds ₱0.00 for `INV-DEMO-0001`; Cash shows ₱190.00 (the ₱10 change is deducted); Cola 1.5L ×2 and Potato Chips 50g ×3 top products; daily rows and cashier section render | ✓ |
| RS-02 | Voided excluded | Void a completed sale, then reload `/Reports/Sales` | Voided sale is excluded from net sales, transaction count, payment methods, top products, and daily totals; the separate `Voided sales` line counts it | ✓ |
| RS-03 | Refunds | Process a return in the period, then reload `/Reports/Sales` | `Refunds (returns)` and `Net sales after refunds` reflect the refund; top products remain before returns | ✓ |
| RS-04 | Daily rows | Pick a short range | Every calendar day appears, including days with 0 sales | ✓ |
| RS-05 | Export | Click `Export CSV` | Downloads `sales-<from>_to_<to>.csv` with daily `Date,Transactions,Net sales` rows, UTF-8 BOM, invariant numbers/dates | ✓ |

### 16.3 Inventory report

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| RI-01 | Snapshot | Open `/Reports/Inventory` | Active products and units show; stock values at cost/selling price and potential margin render; category bar breakdown and reorder list (Out/Low pills, shortfall, adjust link) show | ✓ |
| RI-02 | Inactive excluded | Deactivate a product, then reload `/Reports/Inventory` | Product leaves active count, values, category breakdown, and reorder list | ✓ |
| RI-03 | Missing stock row | Remove a product's Inventory row in test data | Product is treated as 0 on hand and appears in the reorder list | ✓ |
| RI-04 | Export | Click `Export CSV` | Downloads `stock-<today>.csv` with active products and invariant numbers; injection-prone text is prefixed with `'` and quoted | ✓ |

### 16.4 Pipeline report

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| RP-07 | Snapshot and leads | Open `/Reports/Pipeline` | Open pipeline value/count, Won, win rate, overdue deals, lead counts, status/source breakdown, activities logged/completed, pending/overdue follow-ups render | ✓ |
| RP-08 | Period filters | Change the range to exclude a lead/activity date | Leads and activities (and their breakdowns/counts) only include the selected period; opportunities and follow-ups stay current snapshots | ✓ |
| RP-09 | Won/Lost/Converted | Move a deal to Won and convert a lead, then reload | Won total/win rate and converted/lead conversion rate update using the stage/status names | ✓ |
| RP-10 | Export | Click `Export all opportunities (CSV)` | Downloads `opportunities-<today>.csv` listing all opportunities; injection-prone names are protected | ✓ |

### 16.5 Customers report

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| RC-01 | Known vs walk-in | Open `/Reports/Customers` | Known-customer sales and walk-in totals/counts reflect only completed sales in the period; new customers added counts customers created in the period | ✓ |
| RC-02 | Top 15 vs CSV | Have more than 15 customers with sales in the period | Page lists the top 15 by spend; `Export CSV` lists all buyers | ✓ |
| RC-03 | Voided/outside period | Void a sale or move its date outside the range, then reload | That sale is excluded from totals and top customers | ✓ |
| RC-04 | Export | Click `Export CSV` | Downloads `customers-<from>_to_<to>.csv` with `Customer,Orders,Total spent,Last purchase`; injection-prone names are protected | ✓ |

### 16.6 Export audit and safety

| ID | Test | Steps | Expected | Result |
| --- | --- | --- | --- | --- |
| RA-01 | Export audit entries | Perform each export, then open `/Admin/AuditLog` as Administrator and search `Exported report` | One entry per export: action `Exported report`, entity `Report`, entity ID `Sales`/`Inventory`/`Pipeline`/`Customers`, new values `{ From, To }` in `yyyy-MM-dd` or null for the snapshot reports, user = signed-in account | ✓ |
| RA-02 | CSV safety | Export a report containing a name beginning with `=`, `+`, `-`, `@`, tab, or CR, and fields with commas/quotes | Dangerous text starts with `'`; commas/quotes are RFC-4180 quoted; file starts with UTF-8 BOM | ✓ |
| RA-03 | No schema/seeding change | Run `--seed` twice and `has-pending-model-changes` | Reports adds no entity/migration/seeder; second seed adds no rows; model check is clean | ✓ |

---

## 17. Regression checks

| ID | Test | Expected | Result |
| --- | --- | --- | --- |
| R-01 | Categories still work | List/create/edit/deactivate all succeed after the Phase 4 changes | ✓ |
| R-02 | Existing routes unchanged | `/POS/Products`, `/POS/Inventory`, `/POS`, and `/POS/Categories` keep their URLs | ✓ |
| R-03 | No placeholder text on implemented pages | Products, Inventory, Terminal, Sales, Payments, Returns, CRM Customers, CRM Leads, CRM Opportunities, CRM Activities, and CRM Follow-ups no longer show “will be built” placeholder copy | ✓ |
| R-04 | Seeding is idempotent | Running `--seed` twice adds no duplicates | ✓ |
| R-05 | Build is clean | `dotnet build MyERP.slnx` has 0 errors | ✓ |
| R-06 | Demo data present | After seeding, `/POS/Sales` shows `INV-DEMO-0001` and `/POS/Payments` shows its cash payment | ✓ |
| R-07 | CRM customers still work | List/search/create/edit/deactivate and note add all succeed after the CRM dashboard change | ✓ |
| R-08 | Signed-in route regression | After Phase 10, every Phase 1–9 route still works for the seeded Administrator; anonymous requests redirect to login | ✓ |
| R-09 | Audit logging does not break app flows | After Phase 11, all Phase 1–10 routes and write paths still work and the smoke script passes | ✓ |

---

## 18. Optional SQL checks

Run these against the MyERP database.

### Seeder flags

```sql
SELECT Feature, IsEnabled, LastRunAtUtc
FROM platform.SeederFlags
ORDER BY Feature;
```

Expected: `Categories`, `Products`, `Inventory`, `PosDemo`, `CrmDemo`, and `Identity` (and any later features).

### Demo data

```sql
SELECT s.InvoiceNumber, s.Status, s.TotalAmount,
       pm.Name AS Method, p.Amount
FROM pos.Sales AS s
JOIN pos.Payments AS p ON p.SaleID = s.SaleID
JOIN pos.PaymentMethods AS pm ON pm.PaymentMethodID = p.PaymentMethodID
WHERE s.InvoiceNumber = 'INV-DEMO-0001';
```

Expected: `Completed`, `190.00`, method `Cash`, amount `200.00`.

### Demo opportunities

```sql
SELECT o.Name, s.Name AS Stage, o.EstimatedValue, o.ExpectedCloseDate
FROM crm.Opportunities AS o
JOIN crm.OpportunityStages AS s ON s.OpportunityStageID = o.OpportunityStageID
ORDER BY s.SortOrder, o.Name;
```

Expected: six demo deals spread across the stages, one of them linked to
`CUST-DEMO-001`.

### Products and stock rows

```sql
SELECT p.SKU, p.Name, i.QuantityOnHand, p.ReorderLevel
FROM pos.Products AS p
LEFT JOIN inventory.Inventory AS i ON i.ProductID = p.ProductID
ORDER BY p.SKU;
```

Expected: every product has an inventory row after seeding.

### Recent stock movements

```sql
SELECT TOP (20)
    t.InventoryTransactionID,
    p.SKU,
    t.TransactionType,
    t.Quantity,
    t.Remarks,
    t.TransactionDate
FROM inventory.InventoryTransactions AS t
JOIN pos.Products AS p ON p.ProductID = t.ProductID
ORDER BY t.TransactionDate DESC;
```

Expected: every Add/Remove/Set produces one row with the signed delta.

### Lookup seed data

```sql
SELECT COUNT(*) AS PaymentMethods FROM pos.PaymentMethods;
SELECT COUNT(*) AS LeadStatuses FROM crm.LeadStatuses;
SELECT COUNT(*) AS OpportunityStages FROM crm.OpportunityStages;
SELECT COUNT(*) AS LeadSources FROM crm.LeadSources;
SELECT COUNT(*) AS ActivityTypes FROM crm.ActivityTypes;
```

Expected: each count is greater than zero.

### Audit rows

```sql
SELECT TOP (20)
    AuditLogID,
    CreatedAt,
    UserName,
    Action,
    EntityName,
    EntityID
FROM admin.AuditLogs
ORDER BY CreatedAt DESC, AuditLogID DESC;
```

Expected: recent changes record the action, entity, and signed-in user (or
`System` when there is no signed-in user). `OldValues` and `NewValues` hold
JSON field diffs; user and auth rows never contain passwords, hashes, or
security stamps.

---

## 19. Results summary

| Phase | Passed | Failed | Notes |
|---|---:|---:|---|
| Phase 1 — Foundation |Yes|  |  |
| Phase 2 — Module shells |Yes |  |  |
| Phase 3 — Database/seeding |Yes |  |  |
| Phase 4 — Categories |Yes|  |  |
| Phase 4 — Products |Yes  |  |  |
| Phase 4 — Inventory |Yes  |  |  |
| Phase 4 — Dashboard |Yes|    |
| Phase 5 — Terminal |Yes|  |  |
| Phase 5 — Sales |Yes|  |  |
| Phase 5 — Payments |Yes|  |  |
| Phase 5 — Returns |Yes|  |  |
| Phase 6 — CRM Customers |Yes|  |  |
| Phase 6 — Customer profile |Yes|  |  |
| Phase 6 — CRM Dashboard |Yes|  |  |
| Phase 7 — CRM Leads |Yes|  |  |
| Phase 7 — Lead conversion |Yes|  |  |
| Phase 7 — Profile/dashboard |Yes|  |  |
| Phase 8 — Opportunities board |Yes|  |  |
| Phase 8 — Opportunity forms |Yes|  |  |
| Phase 8 — Profile/dashboard |Yes|  |  |
| Phase 9 — Activities list/forms |Yes|  |  |
| Phase 9 — Follow-ups list/forms |Yes|  |  |
| Phase 9 — Profile/pipeline/dashboard |Yes|  |  |
| Phase 10 — Sign-in/session |Yes |  |  |
| Phase 10 — Role-based access |Yes |  |  |
| Phase 10 — Admin Users |Yes |  |  |
| Phase 11 — Audit page and records | Yes |  |  |
| Phase 11 — Auth/user audit | Yes |  |  |
| Phase 12 — Reports overview/access/range | Yes |  |  |
| Phase 12 — Sales report | Yes |  |  |
| Phase 12 — Inventory report | Yes |  |  |
| Phase 12 — Pipeline report | Yes |  |  |
| Phase 12 — Customers report | Yes |  |  |
| Phase 12 — Export safety/audit | Yes |  |  |
| Regression |Yes|  |  |

Tester: ____________________  
Date: ____________________  
Build/commit: ____________________

---

## 20. Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| App fails at startup with a `DefaultConnection` error | User secret missing | Set `ConnectionStrings:DefaultConnection` in `MyERP.Web` user secrets |
| `Invoke-WebRequest` fails on the HTTPS redirect | Local development certificate is not trusted | Use the `http://localhost:5164` URL, or run the script with `-BaseUrl https://localhost:7025` (PowerShell 6+ skips the certificate check) |
| Smoke script reports 404 for a module page | App is not running, or the route is wrong | Start the app and confirm the URL in the browser first |
| `Invalid object name` / `Invalid column name` | Migrations are behind the model | Run `.\Scripts\Update-Database.ps1` |
| `Pending model changes` warning | A model change has no migration | Run `.\Scripts\Add-Migration.ps1 -Name DescriptiveName`, review it, then update the database |
| Seeder adds no rows | The matching `SeederFlags` row is disabled | Enable the flag or delete the row so the next run recreates it enabled |
| Duplicate category/product appears after seeding | Seeders were changed in a non-idempotent way | Keep the existence checks; rerun `--seed` and compare counts |
| Inventory page is empty | No active products, or all stock rows are missing | Add a product or run `--seed` to backfill inventory rows |
| Remove adjustment says stock cannot go below zero | Expected business rule | Reduce the quantity or use `Set` to the correct count |

---

## 21. Notes

- Automated coverage lives in `tests/` — `MyERP.UnitTests`,
  `MyERP.IntegrationTests`, and `MyERP.SeleniumTests`; run `dotnet test MyERP.slnx`.
  `Scripts/Smoke-Test.ps1` covers read-only route checks against a running app;
  this document covers the manual write paths. Guide: `docs/TESTING.md`.
- The Terminal, Sales, Payments, and Returns pages are implemented in Phase 5;
  CRM Customers and the CRM Dashboard are implemented in Phase 6; the CRM Leads
  pipeline and the profile's Leads tab are implemented in Phase 7; the CRM
  Opportunities pipeline board, its forms, and the profile's Opportunities tab
  are implemented in Phase 8; the CRM Activities and Follow-ups lists, forms,
  completion, profile tabs, and lead/opportunity quick actions are implemented
  in Phase 9.
- Inventory adjustments, product creation, customer creation, lead creation,
  lead conversion, checkout, return processing, note adding, and quick-add
  customer are idempotent: the same hidden key cannot apply the same write twice.
- A voided sale cannot be returned; the Returns lookup excludes it.
- Phase 10 requires an authenticated session on `/Account/Login`; the Identity
  seeder creates the five roles and the first Administrator only when `--seed`
  runs. Role policies control POS/CRM pages, module cards, sidebar links, sale
  actions, customer profile tabs, and Admin-only user management.
- Phase 11 adds the Admin-only `/Admin/AuditLog` page and the `AuditLogs`
  table. Business changes are recorded automatically by the EF SaveChanges
  interceptor; sign-in, password, and user-management actions are recorded
  explicitly. Audit writes are best-effort and never fail the audited
  operation, and the page is read-only.
- Phase 12 adds the read-only Reports module at `/Reports` for Administrator
  and Manager only. It introduces no entities, tables, migrations, or seeders;
  every CSV export writes an `Exported report` audit row, and the Selenium
  `ReportsJourneyTests` check is read-only while sharing the existing write
  gate.
