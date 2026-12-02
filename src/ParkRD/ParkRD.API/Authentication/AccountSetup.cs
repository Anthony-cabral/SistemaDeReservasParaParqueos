using ParkRD.Application.Contract;
using ParkRD.Domain.Entities;
using ParkRD.Infrastructure.Interfaces;

namespace ParkRD.API.Authentication
{
    public static class AccountSetup
    {
        public static void ConfigureTestAccounts(IServiceProvider services, IConfiguration configuration)
        {
            var accounts = configuration.GetSection("TestAccounts");
            if (!accounts.Exists())
            {
                return;
            }

            using var scope = services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            var authenticationService = scope.ServiceProvider.GetRequiredService<IUserAuthenticationService>();

            foreach (var role in new[] { UserRoles.Admin, UserRoles.User })
            {
                var email = $"selenium-{role.ToLowerInvariant()}@parkrd.example";
                var password = accounts[$"{role}Password"] ?? string.Empty;
                if (password.Length < 12 || password.Length > 128 || string.IsNullOrWhiteSpace(password))
                {
                    throw new InvalidOperationException($"Configura TestAccounts:{role}Password con 12 a 128 caracteres.");
                }

                var user = repository.GetAll().SingleOrDefault(user => user.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
                if (user == null)
                {
                    user = new Users
                    {
                        FirstName = "Pruebas",
                        LastName = role == UserRoles.Admin ? "Administración" : "Usuario",
                        Email = email,
                        NationalId = $"sel-{role.ToLowerInvariant()}",
                        PhoneNumber = "0000000000",
                        CreatedAt = DateTime.UtcNow
                    };
                    repository.Create(user);
                    repository.SaveChanges();
                }

                var login = authenticationService.Login(new() { Email = email, Password = password });
                if (!login.Success || login.Data.Session.Role != role)
                {
                    var result = authenticationService.SetCredentials(user.Id, password, role);
                    if (!result.Success)
                    {
                        throw new InvalidOperationException(result.Message);
                    }
                }
            }
        }

        public static void ProvisionUser(IServiceProvider services, IConfiguration configuration)
        {
            using var scope = services.CreateScope();
            var id = configuration.GetValue<int>("ProvisionUser:Id");
            var password = configuration["ProvisionUser:Password"] ?? string.Empty;
            var role = configuration["ProvisionUser:Role"] ?? UserRoles.User;
            var authenticationService = scope.ServiceProvider.GetRequiredService<IUserAuthenticationService>();
            var result = authenticationService.SetCredentials(id, password, role);
            if (!result.Success)
            {
                throw new InvalidOperationException(result.Message);
            }

            Console.WriteLine("Credenciales guardadas.");
        }
    }
}
