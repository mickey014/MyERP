using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;

namespace MyERP.SeleniumTests.Infrastructure;

/// <summary>
/// Lazily creates one headless browser per test class. Selenium Manager
/// downloads/uses the matching driver automatically, so no driver path is
/// configured here. Disposing the fixture closes the browser.
/// </summary>
public sealed class E2EFixture : IDisposable
{
    private IWebDriver? driver;

    public IWebDriver Driver => driver ??= CreateDriver();

    public void Dispose()
    {
        driver?.Quit();
        driver?.Dispose();
        driver = null;
    }

    private static IWebDriver CreateDriver()
    {
        IWebDriver created = E2EEnvironment.Browser == "edge"
            ? new EdgeDriver(EdgeOptions())
            : new ChromeDriver(ChromeOptions());

        created.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(60);
        created.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(0); // explicit waits only
        return created;
    }

    private static ChromeOptions ChromeOptions()
    {
        var options = new ChromeOptions();
        options.AddArgument("--headless=new");
        options.AddArgument("--window-size=1440,1000");
        options.AddArgument("--disable-gpu");
        options.AddArgument("--disable-dev-shm-usage");
        return options;
    }

    private static EdgeOptions EdgeOptions()
    {
        var options = new EdgeOptions();
        options.AddArgument("--headless=new");
        options.AddArgument("--window-size=1440,1000");
        options.AddArgument("--disable-gpu");
        options.AddArgument("--disable-dev-shm-usage");
        return options;
    }
}
