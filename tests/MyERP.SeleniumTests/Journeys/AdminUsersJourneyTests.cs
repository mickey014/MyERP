using MyERP.SeleniumTests.Infrastructure;

namespace MyERP.SeleniumTests.Journeys;

/// <summary>
/// Admin user journey: creates a unique account through the UI, edits its name,
/// role and password, deactivates and reactivates it, then signs in as that
/// user with the reset password.
/// </summary>
[Collection("E2E")]
public class AdminUsersJourneyTests : E2ETestBase
{
    public AdminUsersJourneyTests(E2EFixture fixture) : base(fixture)
    {
    }

    [E2EWriteFact]
    public void Admin_User_Journey_Creates_Edits_Deactivates_Reactivates_And_Signs_In()
    {
        var email = E2EJourney.NextUserEmail();
        var fullName = E2EJourney.NextUserFullName();
        var password = E2EJourney.NextUserPassword();
        var updatedName = E2EJourney.NextUserFullName();
        var updatedPassword = E2EJourney.NextUserPassword();

        Journey.Open("/Admin/Users");
        Journey.CreateAdminUser(fullName, email, "Cashier", password);

        Journey.EditAdminUser(email, updatedName, "Manager", updatedPassword);

        Journey.DeactivateAdminUser(email);
        Journey.ReactivateAdminUser(email);

        // Prove the reactivated account can sign in with the password reset on edit.
        Journey.SignOut();
        Journey.SignIn(email, updatedPassword);
        Journey.WaitForPathEndsWith("/Modules");
        Journey.WaitForText("Select a module to continue.");

        // Restore the seeded administrator session for the rest of the class.
        Journey.SignOut();
        Journey.SignIn(E2EEnvironment.Email, E2EEnvironment.Password);
        Journey.WaitForPathEndsWith("/Modules");
    }
}
