using OpenQA.Selenium;
using MyERP.SeleniumTests.Infrastructure;

namespace MyERP.SeleniumTests.Journeys;

/// <summary>
/// POS journeys that create real records through the UI and read them back.
/// Every test needs <c>MYERP_E2E=1</c> and <c>MYERP_E2E_WRITES=1</c> and uses
/// unique values, so repeated runs against the seeded Development database
/// never collide.
/// </summary>
[Collection("E2E")]
public class PosJourneyTests : E2ETestBase
{
    public PosJourneyTests(E2EFixture fixture) : base(fixture)
    {
    }

    [E2EWriteFact]
    public void Category_Journey_Creates_Edits_And_Deactivates()
    {
        var name = E2EJourney.NextCategoryName();
        Journey.CreateCategory(name);

        var row = Journey.WaitForRow(name);
        Journey.Click(row.FindElement(By.CssSelector("a[title='Edit']")));
        Journey.WaitForUrlContaining("/POS/Categories/Edit/");

        var editedName = $"{name} edit";
        Journey.Fill("Name", editedName);
        Journey.Submit();
        Journey.WaitForPathEndsWith("/POS/Categories");
        Journey.WaitForText($"Category \"{editedName}\" was updated.");

        var editedRow = Journey.WaitForRow(editedName);
        Assert.Contains(editedName, editedRow.Text);

        Journey.Click(editedRow.FindElement(By.CssSelector("form[data-confirm-message] button[type='submit']")));
        ClickConfirm();
        Journey.WaitForText("Category deactivated.");

        var deactivatedRow = Journey.WaitForRow(editedName);
        Assert.Contains("Inactive", deactivatedRow.Text);
    }

    [E2EWriteFact]
    public void Product_Journey_Creates_And_Shows_At_The_Terminal()
    {
        var category = E2EJourney.NextCategoryName();
        Journey.CreateCategory(category);

        var product = Journey.CreateProduct(category);

        Journey.Open($"/POS/Products?search={Uri.EscapeDataString(product.Sku)}");
        var row = Journey.WaitForRow(product.Sku);
        Assert.Contains(product.Name, row.Text);

        Journey.Open("/POS/Terminal");
        Journey.WaitForTerminalGrid();
        Journey.Fill("terminalSearch", product.Sku);
        Wait(Driver).Until(d => d.FindElements(By.CssSelector(".terminal__product-card"))
            .Any(card => card.Text.Contains(product.Name)));
    }

    [E2EWriteFact]
    public void Inventory_Journey_Adds_Stock_And_Shows_It_At_The_Terminal()
    {
        var category = E2EJourney.NextCategoryName();
        Journey.CreateCategory(category);

        var product = Journey.CreateProduct(category);
        Journey.AddStock(product.Sku, 5);

        Journey.Open("/POS/Terminal");
        Journey.WaitForTerminalGrid();
        Journey.Fill("terminalSearch", product.Sku);
        Wait(Driver).Until(d => d.FindElements(By.CssSelector(".terminal__product-card"))
            .Any(card => card.Text.Contains(product.Name) && card.Text.Contains("5 left")));
    }

    [E2EWriteFact]
    public void Sale_Journey_Checks_Out_And_Records_The_Payment()
    {
        var category = E2EJourney.NextCategoryName();
        Journey.CreateCategory(category);

        var product = Journey.CreateProduct(category);
        Journey.AddStock(product.Sku, 3);
        var invoice = Journey.SellOne(product.Sku, product.Name);

        Assert.Equal(2, Journey.OnHand(product.Sku));

        Journey.Open($"/POS/Sales?search={Uri.EscapeDataString(invoice)}");
        var saleRow = Journey.WaitForRow(invoice);
        Assert.Contains("10.00", saleRow.Text);

        Journey.OpenSaleDetails(invoice);
        Journey.WaitForText(product.Name);
        Journey.WaitForText("Cash");

        Journey.Open($"/POS/Payments?search={Uri.EscapeDataString(invoice)}");
        var paymentRow = Journey.WaitForRow(invoice);
        Assert.Contains("Cash", paymentRow.Text);
        Assert.Contains("10.00", paymentRow.Text);
    }

    [E2EWriteFact]
    public void Return_Journey_Returns_A_Sold_Item_And_Restores_Stock()
    {
        var category = E2EJourney.NextCategoryName();
        Journey.CreateCategory(category);

        var product = Journey.CreateProduct(category);
        Journey.AddStock(product.Sku, 3);
        var invoice = Journey.SellOne(product.Sku, product.Name);
        Assert.Equal(2, Journey.OnHand(product.Sku));

        Journey.Open("/POS/Returns");
        Journey.FillByName("invoiceNumber", invoice);
        Journey.SubmitForm("form[action$='/POS/Returns/Lookup'] button[type='submit']");
        Journey.WaitForUrlContaining("/POS/Returns/Process/");

        // Tag-helper ids replace [i]. with _i__.
        Journey.Fill("Items_0__QuantityToReturn", "1");
        Journey.Submit();
        Journey.WaitForPathEndsWith("/POS/Returns");
        Journey.WaitForText("Return processed");
        Journey.WaitForRow(invoice);

        Assert.Equal(3, Journey.OnHand(product.Sku));
    }

    [E2EWriteFact]
    public void Void_Journey_Voids_A_Sale_And_Restores_Stock()
    {
        var category = E2EJourney.NextCategoryName();
        Journey.CreateCategory(category);

        var product = Journey.CreateProduct(category);
        Journey.AddStock(product.Sku, 3);
        var invoice = Journey.SellOne(product.Sku, product.Name);
        Assert.Equal(2, Journey.OnHand(product.Sku));

        Journey.OpenSaleDetails(invoice);
        Journey.Click(Driver.FindElement(By.CssSelector("form[data-confirm-message] button[type='submit']")));
        ClickConfirm();

        Journey.WaitForText("Sale voided and its stock restored.");
        Journey.WaitForText("Voided");
        Assert.Equal(3, Journey.OnHand(product.Sku));
    }

    private void ClickConfirm()
    {
        var confirm = Wait(Driver).Until(d =>
        {
            var button = d.FindElement(By.Id("confirmActionBtn"));
            return button.Displayed ? button : null;
        });

        Journey.Click(confirm);
    }
}
