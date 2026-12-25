using MyERP.Application.ReadModels.Crm;
using MyERP.Web.Modules.CRM.ViewModels.Shared;
using MyERP.Web.ViewModels;

namespace MyERP.UnitTests.Modules;

public class NotificationsViewModelTests
{
    [Fact]
    public void EmptyBell_HasZeroBadgeAndNothingMore()
    {
        var model = new NotificationsViewModel();

        Assert.Equal("0", model.BadgeText);
        Assert.Equal(0, model.MoreCount);
    }

    [Fact]
    public void Badge_CapsAtNinePlus_AndMoreCountIsUnlistedRemainder()
    {
        var nine = new NotificationsViewModel
        {
            Count = 9,
            Items = Enumerable.Range(0, 5).Select(index => new NotificationItemViewModel
            {
                FollowUpID = index + 1,
                Title = $"Follow-up {index + 1}"
            }).ToList()
        };

        Assert.Equal("9", nine.BadgeText);
        Assert.Equal(4, nine.MoreCount);

        var ten = new NotificationsViewModel
        {
            Count = 10,
            Items = nine.Items
        };

        Assert.Equal("9+", ten.BadgeText);
        Assert.Equal(5, ten.MoreCount);
    }

    [Fact]
    public void FewerItemsThanCountOrMoreItemsThanCount_NeverGoesNegative()
    {
        var model = new NotificationsViewModel { Count = 2, Items = [new(), new(), new()] };

        Assert.Equal(0, model.MoreCount);
    }
}

public class AssigneeOptionMappingsTests
{
    [Fact]
    public void ToSelectList_StartsWithUnassigned_ThenActiveUsers_ThenRetainedInactiveOwner()
    {
        var options = new AssigneeOptionsReadModel
        {
            Users =
            [
                new AssigneeOptionReadModel { Id = "u1", Name = "Ana Cruz" },
                new AssigneeOptionReadModel { Id = "u2", Name = "Ben Lim" },
                new AssigneeOptionReadModel { Id = "gone-1", Name = "Old Owner", IsActive = false }
            ]
        };

        var items = AssigneeOptionMappings.ToSelectList(options, "gone-1");

        Assert.Collection(
            items,
            item =>
            {
                Assert.Equal("(Unassigned)", item.Text);
                Assert.Equal(string.Empty, item.Value);
                Assert.False(item.Selected);
            },
            item =>
            {
                Assert.Equal("Ana Cruz", item.Text);
                Assert.Equal("u1", item.Value);
                Assert.False(item.Selected);
            },
            item =>
            {
                Assert.Equal("Ben Lim", item.Text);
                Assert.Equal("u2", item.Value);
                Assert.False(item.Selected);
            },
            item =>
            {
                Assert.Equal("Old Owner (no longer active)", item.Text);
                Assert.Equal("gone-1", item.Value);
                Assert.True(item.Selected);
            });
    }

    [Fact]
    public void ToSelectList_BlankSelection_SelectsUnassigned()
    {
        var options = new AssigneeOptionsReadModel
        {
            Users = [new AssigneeOptionReadModel { Id = "u1", Name = "Ana Cruz" }]
        };

        var items = AssigneeOptionMappings.ToSelectList(options, "  ");

        Assert.True(items[0].Selected);
        Assert.False(items[1].Selected);
    }

    [Fact]
    public void ToSelectList_ActiveSelection_SelectsThatUser()
    {
        var options = new AssigneeOptionsReadModel
        {
            Users = [new AssigneeOptionReadModel { Id = "u1", Name = "Ana Cruz" }]
        };

        var items = AssigneeOptionMappings.ToSelectList(options, "u1");

        Assert.False(items[0].Selected);
        Assert.True(items[1].Selected);
    }
}
