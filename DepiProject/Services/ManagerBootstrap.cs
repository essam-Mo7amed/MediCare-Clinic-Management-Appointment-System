using System.Data;
using DepiProject.Data;
using DepiProject.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DepiProject.Services;

public static class ManagerBootstrap
{
    public static async Task CreateInitialAsync(IServiceProvider services, IConfiguration configuration)
    {
        var db = services.GetRequiredService<DepiDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.Users.AnyAsync()) return;

        var email = configuration["InitialManager:Email"];
        var password = configuration["InitialManager:Password"];
        var name = configuration["InitialManager:FullName"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Initial Manager configuration is incomplete.");
        var users = services.GetRequiredService<UserManager<User>>();
        var manager = new User { Email = email, UserName = email, FullName = name, EmailConfirmed = true };
        if (!(await users.CreateAsync(manager, password)).Succeeded ||
            !(await users.AddToRoleAsync(manager, "Manager")).Succeeded)
            throw new InvalidOperationException("Initial Manager provisioning failed.");
        await transaction.CommitAsync();
    }
}
