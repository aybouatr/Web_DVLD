using System.Reflection;
using DVLD.API.Controllers;
using DVLD.Business.DTOs;
using Microsoft.AspNetCore.Authorization;

namespace DVLD.API.Tests;

public class AuthorizationTests
{
    [Fact]
    public void UserManagementAndHistory_AreAdminOnly()
    {
        Assert.Equal(
            nameof(StaffRole.Admin),
            typeof(UsersController).GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        Assert.Equal(
            nameof(StaffRole.Admin),
            typeof(ActivityHistoryController).GetCustomAttribute<AuthorizeAttribute>()?.Roles);
    }

    [Fact]
    public void PeopleEndpoints_RequireAdminOrEmployee()
    {
        Assert.Equal(
            $"{nameof(StaffRole.Admin)},{nameof(StaffRole.Employee)}",
            typeof(PeopleController).GetCustomAttribute<AuthorizeAttribute>()?.Roles);
    }
}
