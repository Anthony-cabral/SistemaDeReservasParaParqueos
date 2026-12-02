using Microsoft.AspNetCore.Identity;
using ParkRD.Application.Contract;
using ParkRD.Application.Core;
using ParkRD.Application.Dtos;
using ParkRD.Domain.Entities;
using ParkRD.Infrastructure.Interfaces;

namespace ParkRD.Application.Services
{
    public class UserAuthenticationService : IUserAuthenticationService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher<Users> _passwordHasher;

        public UserAuthenticationService(IUserRepository userRepository, IPasswordHasher<Users> passwordHasher)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
        }

        public ServiceResult<(SessionDto Session, Guid SecurityStamp)> Login(LoginDto request)
        {
            var user = _userRepository.GetByLoginEmail(request.Email.Trim().ToUpperInvariant());
            var verification = user?.PasswordHash is string hash
                ? _passwordHasher.VerifyHashedPassword(user, hash, request.Password)
                : PasswordVerificationResult.Failed;

            if (user == null || verification == PasswordVerificationResult.Failed)
            {
                return new ServiceResult<(SessionDto, Guid)>
                {
                    Success = false,
                    Message = "El correo electrónico o la contraseña son incorrectos."
                };
            }

            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
                _userRepository.SaveChanges();
            }

            var session = new SessionDto
            {
                Id = user.Id,
                Name = $"{user.FirstName} {user.LastName}",
                Role = user.Role
            };

            return new ServiceResult<(SessionDto, Guid)>
            {
                Success = true,
                Data = (session, user.SecurityStamp)
            };
        }

        public bool IsSessionValid(int id, Guid securityStamp)
        {
            var user = _userRepository.GetById(id);
            return user is { IsActive: true, PasswordHash: not null } && user.SecurityStamp == securityStamp;
        }

        public ServiceResult<bool> SetCredentials(int id, string password, string role)
        {
            var user = _userRepository.GetById(id);
            if (user is not { IsActive: true } || password.Length < 12 || password.Length > 128 ||
                string.IsNullOrWhiteSpace(password) || role is not (UserRoles.Admin or UserRoles.User))
            {
                return new ServiceResult<bool>
                {
                    Success = false,
                    Message = "Se requiere un usuario activo, un rol válido y una contraseña de 12 a 128 caracteres."
                };
            }

            var otherAccount = _userRepository.GetByLoginEmail(user.Email.Trim().ToUpperInvariant());
            if (otherAccount != null && otherAccount.Id != user.Id)
            {
                return new ServiceResult<bool>
                {
                    Success = false,
                    Message = "Ya existe una cuenta activa con ese correo electrónico."
                };
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            user.SecurityStamp = Guid.NewGuid();
            user.Role = role;
            _userRepository.SaveChanges();

            return new ServiceResult<bool> { Success = true, Data = true };
        }
    }
}
