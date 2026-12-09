using MyERP.Domain.Entities;
using MyERP.Domain.Enums;

namespace MyERP.UnitTests.Domain;

public class InventoryTransactionTests
{
    [Fact]
    public void CreateAdjustment_KeepsSignedQuantityAndAdjustmentType()
    {
        var transaction = InventoryTransaction.CreateAdjustment(3, -4, "count fix");

        Assert.Equal(3, transaction.ProductID);
        Assert.Equal(-4, transaction.Quantity);
        Assert.Equal("count fix", transaction.Remarks);
        Assert.Equal(InventoryTransactionType.Adjustment, transaction.TransactionType);
    }

    [Theory]
    [InlineData(5, -5)]
    [InlineData(-5, -5)]
    public void CreateSale_AlwaysStoresNegativeQuantity(int input, int expected)
    {
        var transaction = InventoryTransaction.CreateSale(3, input, "INV-1");

        Assert.Equal(expected, transaction.Quantity);
        Assert.Equal("INV-1", transaction.ReferenceNumber);
        Assert.Equal(InventoryTransactionType.Sale, transaction.TransactionType);
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(-5, 5)]
    public void CreateReturn_AlwaysStoresPositiveQuantity(int input, int expected)
    {
        var transaction = InventoryTransaction.CreateReturn(3, input, "INV-1");

        Assert.Equal(expected, transaction.Quantity);
        Assert.Equal(InventoryTransactionType.Return, transaction.TransactionType);
    }

    [Fact]
    public void CreateVoidRestore_RestoresStockAsAdjustment()
    {
        var transaction = InventoryTransaction.CreateVoidRestore(3, 5, "INV-1");

        Assert.Equal(5, transaction.Quantity);
        Assert.Equal(InventoryTransactionType.Adjustment, transaction.TransactionType);
    }

    [Fact]
    public void TypeSetters_ChangeTransactionType()
    {
        var transaction = new InventoryTransaction();

        transaction.PurchaseType();
        Assert.Equal(InventoryTransactionType.Purchase, transaction.TransactionType);

        transaction.TransferType();
        Assert.Equal(InventoryTransactionType.Transfer, transaction.TransactionType);
    }
}
