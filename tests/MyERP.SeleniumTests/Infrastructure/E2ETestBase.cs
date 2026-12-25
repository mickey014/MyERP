using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace MyERP.SeleniumTests.Infrastructure;

/// <summary>Shared navigation/assert helpers for the browser journeys.</summary>
public abstract class E2ETestBase : IClassFixture<E2EFixture>
{
    protected E2ETestBase(E2EFixture fixture)
    {
        Fixture = fixture;
        Journey = new E2EJourney(fixture.Driver, E2EEnvironment.BaseUrl);
    }

    protected E2EFixture Fixture { get; }

    protected IWebDriver Driver => Fixture.Driver;

    protected string BaseUrl => E2EEnvironment.BaseUrl;

    /// <summary>Drives the UI to write records and read them back (or to check read-only reports).</summary>
    protected E2EJourney Journey { get; }

    /// <summary>Loads a path and waits for the document to finish loading.</summary>
    protected void Open(string path)
    {
        Driver.Navigate().GoToUrl(BaseUrl + path);

        new WebDriverWait(Driver, TimeSpan.FromSeconds(20))
            .Until(d => ((IJavaScriptExecutor)d)
                .ExecuteScript("return document.readyState")?.ToString() == "complete");
    }

    protected static WebDriverWait Wait(IWebDriver driver, int seconds = 20) =>
        new(driver, TimeSpan.FromSeconds(seconds));

    protected void WaitForUrl(string fragment)
    {
        Wait(Driver).Until(d => d.Url.Contains(fragment));
    }

    protected void WaitForText(string text)
    {
        Wait(Driver).Until(d => d.PageSource.Contains(text));
    }
}
