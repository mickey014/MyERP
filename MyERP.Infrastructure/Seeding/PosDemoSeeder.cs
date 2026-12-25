using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Seeding;

/// <summary>
/// Gives the POS screens something to look at on a fresh database: two
/// customers and one completed sale with a receipt, a payment and matching
/// stock ledger rows. Safe to run repeatedly — the fixed invoice number is
/// the guard, so a second run adds nothing.
/// </summary>
public sealed class PosDemoSeeder(ILogger<PosDemoSeeder> logger) : ISeeder
{
    public string Feature => SeederFeatures.PosDemo;

    public int Order => 40;

    private const string DemoInvoiceNumber = "INV-DEMO-0001";

    private const int CashPaymentMethodId = 1;

    private static readonly Guid DemoIdempotencyKey =
        new("0d3f1c2e-0000-4000-8000-000000000001");

    private static readonly (string Code, string FirstName, string LastName, string Phone)[] Customers =
    [
        ("CUST-DEMO-001", "Maria", "Santos", "0917-000-0001"),
        ("CUST-DEMO-002", "Juan", "Dela Cruz", "0917-000-0002")
    ];

    // SKUs only; prices always come from the stored product, never from here.
    private static readonly (string Sku, int Quantity)[] SaleLines =
    [
        ("BEV-002", 2),
        ("SNK-001", 3)
    ];

    public async Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var saleExists = await db.Sales
            .AnyAsync(sale => sale.InvoiceNumber == DemoInvoiceNumber, cancellationToken);

        if (saleExists)
        {
            logger.LogInformation("POS demo sale already present; nothing to add.");
            return;
        }

        var customers = await EnsureCustomersAsync(db, cancellationToken);

        var buyer = customers.FirstOrDefault()
            ?? throw new InvalidOperationException("The demo customer could not be created.");

        var skus = SaleLines.Select(line => line.Sku).ToList();

        var products = await db.Products
            .Include(product => product.Inventory)
            .Where(product => skus.Contains(product.SKU))
            .ToListAsync(cancellationToken);

        var missing = skus
            .Except(products.Select(product => product.SKU), StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (missing.Count > 0)
        {
            logger.LogWarning(
                "Skipping the POS demo sale: product(s) {Skus} do not exist.",
                string.Join(", ", missing));

            return;
        }

        var items = new List<SaleItem>();
        var stockMoves = new List<(Product Product, int Quantity)>();

        foreach (var (sku, quantity) in SaleLines)
        {
            var product = products.First(p => p.SKU == sku);

            EnsureStock(db, product, quantity);

            items.Add(SaleItem.Create(product, quantity));
            stockMoves.Add((product, quantity));
        }

        var subTotal = items.Sum(item => item.LineTotal);

        // Tender a round cash amount so the receipt shows a realistic change.
        var tendered = Math.Ceiling(subTotal / 100m) * 100m;

        var payments = new List<Payment>
        {
            Payment.Create(CashPaymentMethodId, tendered, referenceNumber: null)
        };

        var sale = Sale.Create(
            buyer.CustomerID,
            cashierUserId: null,
            discountAmount: 0m,
            taxAmount: 0m,
            items,
            payments,
            DemoIdempotencyKey,
            DemoInvoiceNumber);

        db.Sales.Add(sale);

        foreach (var (product, quantity) in stockMoves)
        {
            product.Inventory!.ApplyDelta(-quantity);

            db.InventoryTransactions.Add(
                InventoryTransaction.CreateSale(product.ProductID, quantity, sale.InvoiceNumber));
        }

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "POS demo seeder added {CustomerCount} customer(s) and sale {InvoiceNumber} ({TotalAmount}).",
            customers.Count,
            sale.InvoiceNumber,
            sale.TotalAmount);
    }

    private static async Task<List<Customer>> EnsureCustomersAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var codes = Customers.Select(customer => customer.Code).ToList();

        var existing = await db.Customers
            .Where(customer => codes.Contains(customer.CustomerCode))
            .ToListAsync(cancellationToken);

        var added = new List<Customer>();

        foreach (var (code, firstName, lastName, phone) in Customers)
        {
            if (existing.Any(customer => customer.CustomerCode == code))
            {
                continue;
            }

            var customer = Customer.Create(
                firstName,
                lastName,
                phone,
                idempotencyKey: null,
                customerCode: code);

            db.Customers.Add(customer);
            added.Add(customer);
        }

        if (added.Count > 0)
        {
            // Save first so the sale can reference a real CustomerID.
            await db.SaveChangesAsync(cancellationToken);
        }

        return existing.Concat(added)
            .OrderBy(customer => customer.CustomerCode, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Makes sure there is enough stock to sell, writing an adjustment row for
    /// any top-up so the ledger still adds up. Seeded products start at zero.
    /// </summary>
    private static void EnsureStock(ApplicationDbContext db, Product product, int required)
    {
        if (product.Inventory is null)
        {
            product.Inventory = Inventory.CreateFor(product);
            db.Inventory.Add(product.Inventory);
        }

        var onHand = product.Inventory.QuantityOnHand;
        var shortfall = required - onHand;

        if (shortfall <= 0)
        {
            return;
        }

        product.Inventory.ApplyDelta(shortfall);

        db.InventoryTransactions.Add(
            InventoryTransaction.CreateAdjustment(
                product.ProductID,
                shortfall,
                "Demo seed stock top-up"));
    }
}
