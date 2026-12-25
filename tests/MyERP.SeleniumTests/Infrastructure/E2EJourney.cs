using System.Globalization;
using System.Text.RegularExpressions;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace MyERP.SeleniumTests.Infrastructure;

/// <summary>
/// Real-data actions shared by the browser journeys. Every helper drives the
/// public UI, waits for the navigation it triggers, and reads the record back
/// (list row, details page, receipt, stock row) before the test moves on.
/// </summary>
public sealed class E2EJourney
{
    private readonly IWebDriver driver;
    private readonly string baseUrl;

    public E2EJourney(IWebDriver driver, string baseUrl)
    {
        this.driver = driver;
        this.baseUrl = baseUrl.TrimEnd('/');
    }

    /// <summary>The product a journey created, so later steps can find it again.</summary>
    public sealed record ProductSeed(string Sku, string Name);

    public static string NextCategoryName() => $"E2E Cat {NewToken()}";

    public static string NextProductSku() => $"E2E-{NewToken(12)}".ToUpperInvariant();

    public static string NextProductName() => $"E2E Product {NewToken(8)}";

    public static string NextLastName() => $"E2E{NewToken(10)}";

    public static string NextPhone() =>
        $"0917{Random.Shared.Next(0, 10_000_000).ToString("D7", CultureInfo.InvariantCulture)}";

    public static string NextUserEmail() => $"e2e.user.{NewToken(10)}@businesserp.local";

    public static string NextUserFullName() => $"E2E User {NewToken(8)}";

    public static string NextUserPassword() => $"E2Epass-{NewToken(8)}-1A";

    // ---------------------------------------------------------------
    // Navigation and form helpers
    // ---------------------------------------------------------------

    /// <summary>
    /// Loads a path and signs in with the configured seeded administrator when
    /// the request is redirected to the login page.
    /// </summary>
    public void Open(string path, bool autoSignIn = true)
    {
        driver.Navigate().GoToUrl(baseUrl + path);
        WaitForDocumentReady();

        if (autoSignIn && IsLoginPage())
        {
            SignIn(E2EEnvironment.Email, E2EEnvironment.Password);
        }
    }

    /// <summary>Signs in from the login page with the supplied credentials.</summary>
    public void SignIn(string email, string password, bool rememberMe = false)
    {
        Fill("Email", email);
        Fill("Password", password);

        if (rememberMe)
        {
            var checkbox = driver.FindElement(By.Id("RememberMe"));
            if (!checkbox.Selected)
            {
                Click(checkbox);
            }
        }

        Click(driver.FindElement(By.CssSelector("form[data-submit-once] button[type='submit']")));
        Wait().Until(d => !IsLoginPage(d));
        WaitForDocumentReady();
    }

    /// <summary>Submits the navbar sign-out form and waits for the login page.</summary>
    public void SignOut()
    {
        var form = Wait().Until(d => d.FindElements(By.CssSelector("form[action$='/Account/Logout']"))
            .FirstOrDefault(candidate => candidate.Displayed || candidate.GetAttribute("action")?.Contains("/Account/Logout") == true));
        ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].submit();", form);
        Wait().Until(d => IsLoginPage(d));
        WaitForDocumentReady();
    }

    /// <summary>Clicks the confirmation modal's action button and waits for it to close.</summary>
    public void ConfirmAction()
    {
        var confirm = Wait().Until(d =>
        {
            var button = d.FindElement(By.Id("confirmActionBtn"));
            return button.Displayed ? button : null;
        });
        Click(confirm);
    }

    public void Fill(string id, string value)
    {
        var input = Wait().Until(d => d.FindElement(By.Id(id)));
        input.Clear();
        input.SendKeys(value);
    }

    /// <summary>Fills an input that only has a <c>name</c>, such as the returns lookup box.</summary>
    public void FillByName(string name, string value)
    {
        var input = Wait().Until(d => d.FindElement(By.Name(name)));
        input.Clear();
        input.SendKeys(value);
    }

    /// <summary>
    /// Scrolls the element to the middle of the viewport and clicks it, falling
    /// back to a DOM click when a sticky header/footer or toast would intercept
    /// the pointer. Long lists (many accumulated E2E rows) need this.
    /// </summary>
    public void Click(IWebElement element)
    {
        ((IJavaScriptExecutor)driver).ExecuteScript(
            "arguments[0].scrollIntoView({ block: 'center', inline: 'center' });",
            element);

        try
        {
            element.Click();
        }
        catch (ElementClickInterceptedException)
        {
            ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", element);
        }
    }

    /// <summary>Submits the page's main create/edit form.</summary>
    public void Submit() =>
        Click(driver.FindElement(By.CssSelector("form[data-submit-once] button[type='submit']")));

    /// <summary>Submits a form that intentionally has no <c>data-submit-once</c>.</summary>
    public void SubmitForm(string buttonSelector) =>
        Click(driver.FindElement(By.CssSelector(buttonSelector)));

    public IWebElement WaitForRow(string text) =>
        Wait().Until(d => d.FindElements(By.CssSelector("table.data-table tbody tr"))
            .FirstOrDefault(row => row.Displayed && row.Text.Contains(text)));

    public void WaitForText(string text) =>
        Wait().Until(d => d.PageSource.Contains(text));

    public void WaitForUrlContaining(string fragment) =>
        Wait().Until(d => d.Url.Contains(fragment));

    public void WaitForPathEndsWith(string suffix) =>
        Wait().Until(d => new Uri(d.Url).AbsolutePath.TrimEnd('/')
            .EndsWith(suffix, StringComparison.OrdinalIgnoreCase));

    public void WaitForTerminalGrid() =>
        Wait().Until(d => d.FindElements(By.CssSelector(".terminal__product-card")).Count > 0);

    // ---------------------------------------------------------------
    // POS records
    // ---------------------------------------------------------------

    public void CreateCategory(string name)
    {
        Open("/POS/Categories/Create");
        Fill("Name", name);
        Fill("Description", "Created by the real-data Selenium journey.");
        Submit();
        WaitForPathEndsWith("/POS/Categories");
        WaitForText($"Category \"{name}\" was created.");
        WaitForRow(name);
    }

    public ProductSeed CreateProduct(string categoryName, decimal sellingPrice = 10m)
    {
        var sku = NextProductSku();
        var name = NextProductName();

        Open("/POS/Products/Create");
        Fill("SKU", sku);
        Fill("Name", name);
        new SelectElement(driver.FindElement(By.Id("CategoryID"))).SelectByText(categoryName);
        Fill("CostPrice", "5.00");
        Fill("SellingPrice", sellingPrice.ToString("0.00", CultureInfo.InvariantCulture));
        Fill("ReorderLevel", "0");

        Submit();
        WaitForPathEndsWith("/POS/Products");
        WaitForText($"Product \"{name}\" was created.");
        WaitForRow(sku);

        return new ProductSeed(sku, name);
    }

    /// <summary>Adds stock and proves the Inventory list shows the new count.</summary>
    public void AddStock(string sku, int quantity)
    {
        Open($"/POS/Inventory?search={Uri.EscapeDataString(sku)}");
        var row = WaitForRow(sku);
        Click(row.FindElement(By.CssSelector("a[title='Adjust stock']")));
        WaitForUrlContaining("/POS/Inventory/Adjust/");

        // The radio itself is visually hidden behind its Bootstrap label; the
        // Add mode is already checked, but clicking the label proves the toggle.
        Click(driver.FindElement(By.CssSelector("label[for='typeAdd']")));
        Fill("Quantity", quantity.ToString(CultureInfo.InvariantCulture));
        Submit();

        Wait().Until(d => !d.Url.Contains("/POS/Inventory/Adjust/"));
        WaitForText("Stock was updated.");
        Assert.Equal(quantity, OnHand(sku));
    }

    /// <summary>Reads the On Hand column for a SKU from the Inventory list.</summary>
    public int OnHand(string sku)
    {
        Open($"/POS/Inventory?search={Uri.EscapeDataString(sku)}");
        var row = WaitForRow(sku);
        var cell = row.FindElements(By.TagName("td"))[3].Text.Trim();
        var digits = new string(cell.TakeWhile(char.IsDigit).ToArray());
        return int.Parse(digits, CultureInfo.InvariantCulture);
    }

    /// <summary>Sells one unit at the Terminal and returns the invoice number.</summary>
    public string SellOne(string sku, string productName, decimal price = 10m)
    {
        Open("/POS/Terminal");
        WaitForTerminalGrid();

        Fill("terminalSearch", sku);
        Wait().Until(d => d.FindElements(By.CssSelector(".terminal__product-card"))
            .Any(card => card.Text.Contains(productName)));

        Click(driver.FindElement(By.CssSelector(".terminal__product-card:not(.is-disabled)")));
        Wait().Until(d => d.FindElement(By.Id("terminalCartItems")).Text.Contains(productName));

        Fill("paymentAmountInput", price.ToString("0.00", CultureInfo.InvariantCulture));
        Click(driver.FindElement(By.Id("btnAddPayment")));
        Wait().Until(d => d.FindElement(By.Id("btnCheckout")).Enabled);
        Click(driver.FindElement(By.Id("btnCheckout")));

        var receipt = Wait().Until(d =>
        {
            var modal = d.FindElement(By.Id("receiptModal"));
            return modal.Displayed ? d.FindElement(By.Id("receiptContent")).Text : null;
        });

        var match = Regex.Match(receipt, @"Invoice:\s*(?<invoice>\S+)");
        Assert.True(match.Success, $"The receipt did not show an invoice number: {receipt}");
        return match.Groups["invoice"].Value;
    }

    /// <summary>Opens a sale from the Sales list and returns the details page.</summary>
    public void OpenSaleDetails(string invoice)
    {
        Open($"/POS/Sales?search={Uri.EscapeDataString(invoice)}");
        var row = WaitForRow(invoice);
        Click(row.FindElement(By.CssSelector("a[title='View details']")));
        WaitForUrlContaining("/POS/Sales/Details/");
        WaitForText(invoice);
    }

    // ---------------------------------------------------------------
    // CRM records
    // ---------------------------------------------------------------

    public void CreateCustomer(string firstName, string lastName, string phone)
    {
        Open("/CRM/Customers/Create");
        Fill("FirstName", firstName);
        Fill("LastName", lastName);
        Fill("Phone", phone);
        Submit();
        WaitForPathEndsWith("/CRM/Customers");
        WaitForText($"Customer \"{firstName} {lastName}\" was created.");
        WaitForRow(lastName);
    }

    public void OpenCustomerDetails(string search)
    {
        Open($"/CRM/Customers?search={Uri.EscapeDataString(search)}");
        var row = WaitForRow(search);
        Click(row.FindElement(By.CssSelector("a.fw-semibold")));
        WaitForUrlContaining("/CRM/Customers/Details/");
    }

    /// <summary>Adds a note on the customer profile and proves the note shows up.</summary>
    public void AddCustomerNote(string customerSearch, string note)
    {
        OpenCustomerDetails(customerSearch);
        Click(driver.FindElement(By.CssSelector("[data-bs-target='#tab-notes']")));

        var textarea = Wait().Until(d =>
            d.FindElement(By.CssSelector("#tab-notes textarea[name='Note']")));
        textarea.Clear();
        textarea.SendKeys(note);

        Click(driver.FindElement(By.CssSelector("#tab-notes form button[type='submit']")));
        WaitForUrlContaining("/CRM/Customers/Details/");
        WaitForText("Note added.");

        Click(driver.FindElement(By.CssSelector("[data-bs-target='#tab-notes']")));
        WaitForText(note);
    }

    /// <summary>Adds a lead from the pipeline form and proves the list shows it.</summary>
    public void CreateLead(string leadName, string email)
    {
        Open("/CRM/Leads/Create");
        Fill("LeadName", leadName);
        Fill("Email", email);
        Fill("Phone", NextPhone());
        new SelectElement(driver.FindElement(By.Id("LeadStatusId"))).SelectByText("New");
        new SelectElement(driver.FindElement(By.Id("LeadSourceId"))).SelectByText("Website");
        Fill("EstimatedValue", "42000");

        Submit();
        WaitForPathEndsWith("/CRM/Leads");
        WaitForText($"Lead \"{leadName}\" was added.");
        WaitForRow(leadName);
    }

    /// <summary>
    /// Captures a deal for the customer whose dropdown text contains
    /// <paramref name="customerFragment"/>, then proves the board shows it.
    /// </summary>
    public void CreateOpportunity(string customerFragment, string name, decimal value = 12345m)
    {
        Open("/CRM/Opportunities/Create");
        Fill("Name", name);
        SelectContaining("CustomerId", customerFragment);
        new SelectElement(driver.FindElement(By.Id("OpportunityStageId"))).SelectByText("Qualified");
        Fill("EstimatedValue", value.ToString("0.00", CultureInfo.InvariantCulture));

        Submit();
        WaitForPathEndsWith("/CRM/Opportunities");
        WaitForText($"Opportunity \"{name}\" was added.");
        WaitForText(name);
    }

    /// <summary>Opens the edit page from a deal's card on the pipeline board.</summary>
    public void OpenOpportunityEdit(string name)
    {
        Click(Card(name).FindElement(By.CssSelector("a[title='Edit']")));
        WaitForUrlContaining("/CRM/Opportunities/Edit/");
    }

    /// <summary>
    /// Logs an activity for the customer whose dropdown text contains
    /// <paramref name="customerFragment"/>, then proves the list shows it.
    /// </summary>
    public void CreateActivity(string customerFragment, string subject)
    {
        Open("/CRM/Activities/Create");
        Fill("Subject", subject);
        SelectContaining("CustomerID", customerFragment);
        Submit();

        WaitForPathEndsWith("/CRM/Activities");
        WaitForText($"Activity \"{subject}\" was logged.");
        WaitForRow(subject);
    }

    /// <summary>Marks an activity done from its list row and waits for the done styling.</summary>
    public void CompleteActivity(string subject)
    {
        var row = WaitForRow(subject);
        Click(row.FindElement(By.CssSelector("button.check-btn")));
        WaitForText("Activity completed.");

        Wait().Until(d => d.FindElements(By.CssSelector("table.data-table tbody tr"))
            .Any(candidate => candidate.Displayed &&
                              candidate.Text.Contains(subject) &&
                              candidate.FindElements(By.CssSelector("button.check-btn.is-done")).Count > 0));
    }

    /// <summary>
    /// Schedules a follow-up for the customer whose dropdown text contains
    /// <paramref name="customerFragment"/>. Defaults to due tomorrow (the form
    /// default); pass <paramref name="dueDate"/> to choose a day such as today.
    /// </summary>
    public void CreateFollowUp(string customerFragment, string notes, DateTime? dueDate = null)
    {
        Open("/CRM/FollowUps/Create");
        if (dueDate.HasValue)
        {
            FillDate("DueDate", dueDate.Value);
        }

        Fill("Notes", notes);
        SelectContaining("CustomerID", customerFragment);
        Submit();

        WaitForPathEndsWith("/CRM/FollowUps");
        WaitForText("Follow-up scheduled.");
        WaitForRow(notes);
    }

    /// <summary>Sets a native date input (yyyy-MM-dd) and fires its change events.</summary>
    public void FillDate(string id, DateTime date)
    {
        var input = Wait().Until(d => d.FindElement(By.Id(id)));
        var iso = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        ((IJavaScriptExecutor)driver).ExecuteScript(
            "arguments[0].value = arguments[1];"
            + "arguments[0].dispatchEvent(new Event('input', { bubbles: true }));"
            + "arguments[0].dispatchEvent(new Event('change', { bubbles: true }));",
            input,
            iso);
    }

    /// <summary>Waits until the navbar bell shows a badge with the given text.</summary>
    public void WaitForBellBadge(string expectedText) =>
        Wait().Until(d => d.FindElements(By.CssSelector(".erp-bell__badge"))
            .Any(badge => badge.Displayed && badge.Text.Trim() == expectedText));

    /// <summary>Opens the navbar notification dropdown and waits for its menu.</summary>
    public void OpenNotificationsBell()
    {
        Click(driver.FindElement(By.CssSelector(".erp-bell")));
        Wait().Until(d => d.FindElement(By.CssSelector(".erp-bell__menu")).Displayed);
    }

    /// <summary>Marks a pending follow-up done from its list row.</summary>
    public void CompleteFollowUp(string notes)
    {
        var row = WaitForRow(notes);
        Click(row.FindElement(By.CssSelector("button.check-btn")));
        WaitForText("Follow-up completed.");
    }

    /// <summary>Moves a deal with the card's stage dropdown and checks the reloaded card.</summary>
    public void MoveOpportunityToStage(string name, string stage)
    {
        new SelectElement(Card(name).FindElement(By.CssSelector("select[name='stageId']")))
            .SelectByText(stage);

        WaitForText("Opportunity stage updated.");

        var movedCard = Card(name);
        Assert.Equal(
            stage,
            new SelectElement(movedCard.FindElement(By.CssSelector("select[name='stageId']")))
                .SelectedOption.Text);
    }

    private IWebElement Card(string name) =>
        Wait().Until(d => d.FindElements(By.CssSelector(".pipeline__card"))
            .FirstOrDefault(card => card.Displayed && card.Text.Contains(name)));

    // ---------------------------------------------------------------
    // Admin users
    // ---------------------------------------------------------------

    public void CreateAdminUser(string fullName, string email, string role, string password)
    {
        Open("/Admin/Users/Create");
        Fill("FullName", fullName);
        Fill("Email", email);
        new SelectElement(driver.FindElement(By.Id("Role"))).SelectByText(role);
        Fill("Password", password);
        Submit();

        WaitForPathEndsWith("/Admin/Users");
        WaitForText($"{fullName} can now sign in as {role}.");
        WaitForRow(email);
    }

    public void EditAdminUser(
        string email,
        string fullName,
        string role,
        string? newPassword = null,
        DateTime? accessExpiresAtLocal = null)
    {
        var row = WaitForRow(email);
        Click(row.FindElement(By.CssSelector("a[title='Edit']")));
        WaitForUrlContaining("/Admin/Users/Edit/");

        Fill("FullName", fullName);
        new SelectElement(driver.FindElement(By.Id("Role"))).SelectByText(role);
        if (!string.IsNullOrEmpty(newPassword))
        {
            Fill("NewPassword", newPassword);
        }

        if (accessExpiresAtLocal.HasValue)
        {
            var input = Wait().Until(d => d.FindElement(By.Id("AccessExpiresAtLocal")));
            ((IJavaScriptExecutor)driver).ExecuteScript(
                "arguments[0].value = arguments[1];" +
                "arguments[0].dispatchEvent(new Event('input', { bubbles: true }));" +
                "arguments[0].dispatchEvent(new Event('change', { bubbles: true }));",
                input,
                accessExpiresAtLocal.Value.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture));
        }

        Submit();
        WaitForPathEndsWith("/Admin/Users");
        WaitForText($"{fullName} was updated.");
        WaitForRow(email);
    }

    public void WaitForSessionHubConnected() =>
        Wait().Until(d => d.FindElement(By.TagName("body"))
            .GetAttribute("data-session-hub-state") == "connected");

    public void WaitForAdminUserStatus(string email, string status) =>
        WaitForRowStatus(email, status);

    /// <summary>
    /// Attempts to sign in on the current login page when the account is
    /// expected to be rejected, waiting for the generic locked-out message.
    /// </summary>
    public void SignInExpectingFailure(string email, string password, string expectedMessage)
    {
        Fill("Email", email);
        Fill("Password", password);
        Click(driver.FindElement(By.CssSelector("form[data-submit-once] button[type='submit']")));
        Wait().Until(d => d.PageSource.Contains(expectedMessage));
        Assert.True(IsLoginPage(driver));
    }

    public void DeactivateAdminUser(string email)
    {
        var row = WaitForRow(email);
        Click(row.FindElement(By.CssSelector("form[action*='/Admin/Users/Deactivate/'] button[type='submit']")));
        ConfirmAction();

        WaitForPathEndsWith("/Admin/Users");
        WaitForText("User deactivated. They can no longer sign in.");
        WaitForRowStatus(email, "Deactivated");
    }

    public void ReactivateAdminUser(string email)
    {
        var row = WaitForRow(email);
        Click(row.FindElement(By.CssSelector("form[action*='/Admin/Users/Activate/'] button[type='submit']")));
        ConfirmAction();

        WaitForPathEndsWith("/Admin/Users");
        WaitForText("User reactivated.");
        WaitForRowStatus(email, "Active");
    }

    private void WaitForRowStatus(string email, string status) =>
        Wait().Until(d => d.FindElements(By.CssSelector("table.data-table tbody tr"))
            .Any(row => row.Displayed && row.Text.Contains(email) && row.Text.Contains(status)));

    private void WaitForDocumentReady() =>
        Wait().Until(d => ((IJavaScriptExecutor)d)
            .ExecuteScript("return document.readyState")?.ToString() == "complete");

    private bool IsLoginPage() => IsLoginUrl(driver.Url);

    private static bool IsLoginPage(IWebDriver current) => IsLoginUrl(current.Url);

    private static bool IsLoginUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.AbsolutePath.TrimEnd('/').Equals("/Account/Login", StringComparison.OrdinalIgnoreCase);

    /// <summary>Selects the first option whose visible text contains a fragment.</summary>
    private void SelectContaining(string selectId, string fragment)
    {
        var select = new SelectElement(driver.FindElement(By.Id(selectId)));
        var option = select.Options.FirstOrDefault(o => o.Text.Contains(fragment))
            ?? throw new NoSuchElementException(
                $"No option containing \"{fragment}\" in #{selectId}.");

        select.SelectByValue(option.GetAttribute("value"));
    }

    private static string NewToken(int length = 12) => Guid.NewGuid().ToString("N")[..length];

    private WebDriverWait Wait() => new(driver, TimeSpan.FromSeconds(20));
}
