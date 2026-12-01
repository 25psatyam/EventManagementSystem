using EventManagementSystem.Common;
using EventManagementSystem.Data;
using EventManagementSystem.DTOs;
using EventManagementSystem.Models;
using EventManagementSystem.Services.Implementations;
using EventManagementSystem.Services.Interfaces;
using EventManagementSystem.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EventManagementSystem.Tests
{
    public class AuthServiceTests
    {
        private static ServiceProvider BuildIdentityProvider(string dbName)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(TestHelper.CreateJwtConfiguration());
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(dbName));
            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

            services.AddScoped<IJwtTokenService, JwtTokenService>();
            services.AddScoped<IAuthService, AuthService>();

            return services.BuildServiceProvider();
        }

        [Fact]
        public async Task RegisterAndLogin_AssignsParticipantRoleAndIssuesJwt()
        {
            using var provider = BuildIdentityProvider(Guid.NewGuid().ToString());
            using var scope = provider.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in AppRoles.All)
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }

            var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();

            var registerResult = await authService.RegisterAsync(new RegisterRequestDto
            {
                FullName = "Priya Sharma",
                Email = "priya@xyzevents.com",
                Password = "Password1",
                Department = "Product"
            });

            Assert.True(registerResult.Succeeded);
            Assert.NotNull(registerResult.Data);
            Assert.False(string.IsNullOrWhiteSpace(registerResult.Data!.Token));
            Assert.Contains(AppRoles.Participant, registerResult.Data.User.Roles);

            var loginResult = await authService.LoginAsync(new LoginRequestDto
            {
                Email = "priya@xyzevents.com",
                Password = "Password1"
            });

            Assert.True(loginResult.Succeeded);
            Assert.Equal("Priya Sharma", loginResult.Data!.User.FullName);
        }

        [Fact]
        public async Task UpdateUserRole_ByAdmin_ReplacesRoleWithOrganiser()
        {
            using var provider = BuildIdentityProvider(Guid.NewGuid().ToString());
            using var scope = provider.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in AppRoles.All)
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }

            var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
            var registered = (await authService.RegisterAsync(new RegisterRequestDto
            {
                FullName = "Rahul Verma",
                Email = "rahul@xyzevents.com",
                Password = "Password1"
            })).Data!;

            var roleUpdate = await authService.UpdateUserRoleAsync(registered.User.Id, AppRoles.Organiser);

            Assert.True(roleUpdate.Succeeded);
            Assert.Single(roleUpdate.Data!.Roles);
            Assert.Contains(AppRoles.Organiser, roleUpdate.Data.Roles);
        }

        [Fact]
        public async Task ForgotAndResetPassword_UpdatesPasswordSuccessfully()
        {
            using var provider = BuildIdentityProvider(Guid.NewGuid().ToString());
            using var scope = provider.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in AppRoles.All)
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }

            var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
            await authService.RegisterAsync(new RegisterRequestDto
            {
                FullName = "Ananya Iyer",
                Email = "ananya@xyzevents.com",
                Password = "Password1"
            });

            var forgot = await authService.ForgotPasswordAsync(
                new ForgotPasswordRequestDto { Email = "ananya@xyzevents.com" },
                includeTokenInResponse: true);

            Assert.True(forgot.Succeeded);
            Assert.False(string.IsNullOrWhiteSpace(forgot.Data!.ResetToken));

            var reset = await authService.ResetPasswordAsync(new ResetPasswordRequestDto
            {
                Email = "ananya@xyzevents.com",
                Token = forgot.Data.ResetToken!,
                NewPassword = "NewPassword1"
            });
            Assert.True(reset.Succeeded);

            var oldLogin = await authService.LoginAsync(new LoginRequestDto
            {
                Email = "ananya@xyzevents.com",
                Password = "Password1"
            });
            Assert.False(oldLogin.Succeeded);
            Assert.Equal(ServiceErrorType.Unauthorized, oldLogin.ErrorType);

            var newLogin = await authService.LoginAsync(new LoginRequestDto
            {
                Email = "ananya@xyzevents.com",
                Password = "NewPassword1"
            });
            Assert.True(newLogin.Succeeded);
        }

        [Fact]
        public async Task SeedRolesAndAdminAsync_CreatesAllBuiltInRolesAndSeededAdmin()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["SeedAdmin:Email"] = "superadmin@xyzevents.com",
                    ["SeedAdmin:Password"] = "AdminPass1",
                    ["SeedAdmin:FullName"] = "Super Admin"
                })
                .Build());

            var dbName = Guid.NewGuid().ToString();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(dbName));
            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            await DbSeeder.SeedRolesAndAdminAsync(scope.ServiceProvider);

            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            foreach (var role in AppRoles.All)
            {
                Assert.True(await roleManager.RoleExistsAsync(role));
            }

            var admin = await userManager.FindByEmailAsync("superadmin@xyzevents.com");
            Assert.NotNull(admin);
            Assert.True(await userManager.IsInRoleAsync(admin!, AppRoles.Admin));
        }
    }
}
