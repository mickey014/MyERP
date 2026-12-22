using OpenQA.Selenium;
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

        // The seeded super admin is protected: no activate/deactivate controls.
        var superAdminRow = Wait(Driver).Until(d =>
            d.FindElements(By.CssSelector("table.data-table tbody tr"))
                .FirstOrDefault(row => row.Displayed && row.Text.Contains("Super Admin", StringComparison.Ordinal)));
        Assert.NotNull(superAdminRow);
        Assert.Empty(superAdminRow!.FindElements(By.CssSelector(
            "form[action*='/Admin/Users/Deactivate/'], form[action*='/Admin/Users/Activate/']")));

        Journey.CreateAdminUser(fullName, email, "Cashier", password);

        Journey.EditAdminUser(email, updatedName, "Manager", updatedPassword);

        Journey.DeactivateAdminUser(email);
        Journey.ReactivateAdminUser(email);

        // The Admin Audit log records the create/edit/reset/deactivate/reactivate actions.
        Journey.Open("/Admin/AuditLog?entityName=User&search=Created%20user");
        Journey.WaitForText("Audit log");
        Journey.WaitForText(email);
        Journey.WaitForRow("Created user");

        Journey.Open("/Admin/AuditLog?entityName=User&search=Updated%20user");
        Journey.WaitForText(updatedName);
        Journey.WaitForRow("Updated user");

        Journey.Open("/Admin/AuditLog?entityName=User&search=Reset%20user%20password");
        Journey.WaitForRow("Reset user password");

        Journey.Open("/Admin/AuditLog?entityName=User&search=Deactivated%20user");
        Journey.WaitForRow("Deactivated user");

        Journey.Open("/Admin/AuditLog?entityName=User&search=Reactivated%20user");
        Journey.WaitForRow("Reactivated user");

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
