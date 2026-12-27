using OpenQA.Selenium;
using MyERP.Domain.Common;
using MyERP.SeleniumTests.Infrastructure;

namespace MyERP.SeleniumTests.Journeys;

/// <summary>
/// Session expiry journey: proves with two real browser sessions that an
/// administrator deactivating an account, or an access expiry passing, pushes
/// the signed-in user out to the generic "Session Ended" login page. The
/// expired/deactivated account stays blocked until the administrator
/// reactivates it.
/// </summary>
[Collection("E2E")]
public class SessionExpiryJourneyTests : E2ETestBase
{
    public SessionExpiryJourneyTests(E2EFixture fixture) : base(fixture)
    {
    }

    [E2EWriteFact]
    public void Admin_Deactivation_Pushes_Immediate_Sign_Out_To_The_Users_Browser()
    {
        var email = E2EJourney.NextUserEmail();
        var fullName = E2EJourney.NextUserFullName();
        var password = E2EJourney.NextUserPassword();

        Journey.Open("/Admin/Users");
        Journey.CreateAdminUser(fullName, email, "Cashier", password);

        using var workerDriver = E2EFixture.CreateDriver();
        var workerJourney = new E2EJourney(workerDriver, BaseUrl);
        workerJourney.Open("/Account/Login", autoSignIn: false);
        workerJourney.SignIn(email, password);
        workerJourney.WaitForPathEndsWith("/Modules");
        workerJourney.WaitForSessionHubConnected();

        Journey.DeactivateAdminUser(email);

        // The push lands without the user navigating anywhere.
        workerJourney.WaitForPathEndsWith("/Account/Login");
        workerJourney.WaitForText("Session Ended");

        // The cookie is gone and the deactivated account can't sign back in.
        workerDriver.Navigate().GoToUrl(BaseUrl + "/Modules");
        workerJourney.WaitForPathEndsWith("/Account/Login");
        workerJourney.SignInExpectingFailure(
            email,
            password,
            "This account is locked or deactivated. Try again later, or ask an administrator.");

        // Reactivation lets the same account sign in again.
        Journey.Open("/Admin/Users");
        Journey.ReactivateAdminUser(email);
        workerJourney.SignIn(email, password);
        workerJourney.WaitForPathEndsWith("/Modules");
    }

    [E2EWriteFact]
    public void Access_Expiry_Signs_User_Out_And_Deactivates_Until_Reactivated()
    {
        var email = E2EJourney.NextUserEmail();
        var fullName = E2EJourney.NextUserFullName();
        var password = E2EJourney.NextUserPassword();

        Journey.Open("/Admin/Users");
        Journey.CreateAdminUser(fullName, email, "Cashier", password);

        using var workerDriver = E2EFixture.CreateDriver();
        var workerJourney = new E2EJourney(workerDriver, BaseUrl);
        workerJourney.Open("/Account/Login", autoSignIn: false);
        workerJourney.SignIn(email, password);
        workerJourney.WaitForPathEndsWith("/Modules");
        workerJourney.WaitForSessionHubConnected();

        var expiryLocal = BusinessTime.Now.AddSeconds(20);
        Journey.Open("/Admin/Users");
        Journey.EditAdminUser(email, fullName, "Cashier", accessExpiresAtLocal: expiryLocal);

        // The expiry sweeper deactivates the account and the push signs the
        // worker's browser out using the same generic message as deactivation.
        Wait(workerDriver, 90).Until(d =>
            Uri.TryCreate(d.Url, UriKind.Absolute, out var uri)
            && uri.AbsolutePath.TrimEnd('/').Equals("/Account/Login", StringComparison.OrdinalIgnoreCase));
        workerJourney.WaitForText("Session Ended");

        Journey.Open("/Admin/Users");
        Journey.WaitForAdminUserStatus(email, "Deactivated");

        Journey.Open("/Admin/AuditLog?entityName=User&search=Deactivated%20user%20(access%20expired)");
        Journey.WaitForRow("Deactivated user (access expired)");

        // The account stays locked out until an administrator reactivates it.
        workerJourney.SignInExpectingFailure(
            email,
            password,
            "This account is locked or deactivated. Try again later, or ask an administrator.");

        Journey.Open("/Admin/Users");
        Journey.ReactivateAdminUser(email);
        workerJourney.SignIn(email, password);
        workerJourney.WaitForPathEndsWith("/Modules");
    }
}
