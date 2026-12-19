using System.CommandLine;
using WinAdmin.Core.Abstractions;
using WinAdmin.Core.Models;
using WinAdmin.Core.Security;

namespace WinAdmin.Api.Cli;

public static class UserCommands
{
    public static void Register(Command userCommand, IServiceProvider provider)
    {
        userCommand.AddCommand(ListCommand(provider));
        userCommand.AddCommand(AddCommand(provider));
        userCommand.AddCommand(PasswordCommand(provider));
        userCommand.AddCommand(ScopesCommand(provider));
        userCommand.AddCommand(DeactivateCommand(provider));
        userCommand.AddCommand(ActivateCommand(provider));
        userCommand.AddCommand(DeleteCommand(provider));
        userCommand.AddCommand(MfaSetupCommand(provider));
        userCommand.AddCommand(MfaEnableCommand(provider));
        userCommand.AddCommand(MfaDisableCommand(provider));
    }

    private static IUserService GetService(IServiceProvider provider)
        => provider.CreateScope().ServiceProvider.GetRequiredService<IUserService>();

    // ── list ─────────────────────────────────────────────────────
    private static Command ListCommand(IServiceProvider provider)
    {
        var cmd = new Command("list", "List users");
        cmd.SetHandler(async () =>
        {
            var users = await GetService(provider).ListAsync();
            if (!users.Any())
            {
                Console.WriteLine("No users found.");
                return;
            }
            Console.WriteLine($"{"LOGIN",-20} {"SCOPES",-40} {"CREATED",-12} ACTIVE");
            Console.WriteLine(new string('─', 80));
            foreach (var u in users)
            {
                Console.WriteLine($"{u.Login,-20} {string.Join(',', u.Scopes),-40} {u.CreatedAt.ToString("yyyy-MM-dd"),-12} {(u.IsActive ? "yes" : "no")}");
            }
        });
        return cmd;
    }

    // ── add ──────────────────────────────────────────────────────
    private static Command AddCommand(IServiceProvider provider)
    {
        var loginOpt = new Option<string>("--login", "Login") { IsRequired = true };
        var passwordOpt = new Option<string>("--password", "Password") { IsRequired = true };
        var scopesOpt = new Option<string>("--scopes", () => "", "Comma-separated scopes (for example: admin or system.read,disks.read)");
        var cmd = new Command("add", "Create user") { loginOpt, passwordOpt, scopesOpt };
        cmd.SetHandler(async (login, password, scopesRaw) =>
        {
            try
            {
                var scopes = scopesRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
                var dto = await GetService(provider).CreateAsync(new CreateUserRequest
                {
                    Login = login,
                    Password = password,
                    Scopes = scopes,
                });
                Console.WriteLine($"Created user: {dto.Login} (scopes: {string.Join(',', dto.Scopes)})");
            }
            catch (PasswordTooWeakException ex)
            {
                Console.Error.WriteLine(ex.Message);
            }
        }, loginOpt, passwordOpt, scopesOpt);
        return cmd;
    }

    // ── password ─────────────────────────────────────────────────
    private static Command PasswordCommand(IServiceProvider provider)
    {
        var loginArg = new Argument<string>("login", "User login");
        var passwordArg = new Argument<string>("password", "New password");
        var cmd = new Command("password", "Change password") { loginArg, passwordArg };
        cmd.SetHandler(async (login, password) =>
        {
            var users = await GetService(provider).ListAsync();
            var user = users.FirstOrDefault(u => u.Login == login);
            if (user is null) { Console.Error.WriteLine($"User '{login}' was not found."); return; }
            await GetService(provider).ChangePasswordAsync(user.Id, password);
            Console.WriteLine($"Password for user '{login}' changed.");
        }, loginArg, passwordArg);
        return cmd;
    }

    // ── scopes ───────────────────────────────────────────────────
    private static Command ScopesCommand(IServiceProvider provider)
    {
        var loginArg = new Argument<string>("login", "User login");
        var scopesArg = new Argument<string>("scopes", "Comma-separated scopes");
        var cmd = new Command("scopes", "Update scopes") { loginArg, scopesArg };
        cmd.SetHandler(async (login, scopesRaw) =>
        {
            var scopes = scopesRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var users = await GetService(provider).ListAsync();
            var user = users.FirstOrDefault(u => u.Login == login);
            if (user is null) { Console.Error.WriteLine($"User '{login}' was not found."); return; }
            await GetService(provider).UpdateScopesAsync(user.Id, scopes);
            Console.WriteLine($"Scopes for user '{login}' updated.");
        }, loginArg, scopesArg);
        return cmd;
    }

    // ── deactivate / activate ────────────────────────────────────
    private static Command DeactivateCommand(IServiceProvider provider) =>
        SetActiveCommand(provider, "deactivate", "Deactivate user", false);

    private static Command ActivateCommand(IServiceProvider provider) =>
        SetActiveCommand(provider, "activate", "Activate user", true);

    private static Command SetActiveCommand(IServiceProvider provider, string name, string desc, bool active)
    {
        var loginArg = new Argument<string>("login", "User login");
        var cmd = new Command(name, desc) { loginArg };
        cmd.SetHandler(async (login) =>
        {
            var users = await GetService(provider).ListAsync();
            var user = users.FirstOrDefault(u => u.Login == login);
            if (user is null) { Console.Error.WriteLine($"User '{login}' was not found."); return; }
            await GetService(provider).SetActiveAsync(user.Id, active);
            Console.WriteLine($"User '{login}' {(active ? "activated" : "deactivated")}.");
        }, loginArg);
        return cmd;
    }

    // ── delete ───────────────────────────────────────────────────
    private static Command DeleteCommand(IServiceProvider provider)
    {
        var loginArg = new Argument<string>("login", "User login");
        var cmd = new Command("delete", "Delete user") { loginArg };
        cmd.SetHandler(async (login) =>
        {
            var users = await GetService(provider).ListAsync();
            var user = users.FirstOrDefault(u => u.Login == login);
            if (user is null) { Console.Error.WriteLine($"User '{login}' was not found."); return; }
            await GetService(provider).DeleteAsync(user.Id);
            Console.WriteLine($"User '{login}' deleted.");
        }, loginArg);
        return cmd;
    }

    private static Command MfaSetupCommand(IServiceProvider provider)
    {
        var loginArg = new Argument<string>("login", "User login");
        var cmd = new Command("mfa-setup", "Begin TOTP MFA setup and print shared key") { loginArg };
        cmd.SetHandler(async (login) =>
        {
            var users = await GetService(provider).ListAsync();
            var user = users.FirstOrDefault(u => u.Login == login);
            if (user is null) { Console.Error.WriteLine($"User '{login}' was not found."); return; }
            var setup = await GetService(provider).BeginTotpSetupAsync(user.Id);
            Console.WriteLine($"Shared key: {setup.SharedKey}");
            Console.WriteLine($"URI: {setup.AuthenticatorUri}");
            Console.WriteLine("Then run: WinAdmin.exe user mfa-enable <login> <code>");
        }, loginArg);
        return cmd;
    }

    private static Command MfaEnableCommand(IServiceProvider provider)
    {
        var loginArg = new Argument<string>("login", "User login");
        var codeArg = new Argument<string>("code", "6-digit TOTP code");
        var cmd = new Command("mfa-enable", "Confirm and enable TOTP MFA") { loginArg, codeArg };
        cmd.SetHandler(async (login, code) =>
        {
            var users = await GetService(provider).ListAsync();
            var user = users.FirstOrDefault(u => u.Login == login);
            if (user is null) { Console.Error.WriteLine($"User '{login}' was not found."); return; }
            bool ok = await GetService(provider).EnableTotpAsync(user.Id, code);
            Console.WriteLine(ok ? "MFA enabled." : "Invalid code or setup not started.");
        }, loginArg, codeArg);
        return cmd;
    }

    private static Command MfaDisableCommand(IServiceProvider provider)
    {
        var loginArg = new Argument<string>("login", "User login");
        var cmd = new Command("mfa-disable", "Disable TOTP MFA") { loginArg };
        cmd.SetHandler(async (login) =>
        {
            var users = await GetService(provider).ListAsync();
            var user = users.FirstOrDefault(u => u.Login == login);
            if (user is null) { Console.Error.WriteLine($"User '{login}' was not found."); return; }
            await GetService(provider).DisableTotpAsync(user.Id);
            Console.WriteLine("MFA disabled.");
        }, loginArg);
        return cmd;
    }
}
