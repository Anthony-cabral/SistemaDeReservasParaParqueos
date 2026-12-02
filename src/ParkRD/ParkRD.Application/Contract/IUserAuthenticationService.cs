using ParkRD.Application.Core;
using ParkRD.Application.Dtos;

namespace ParkRD.Application.Contract
{
    public interface IUserAuthenticationService
    {
        ServiceResult<(SessionDto Session, Guid SecurityStamp)> Login(LoginDto request);

        bool IsSessionValid(int id, Guid securityStamp);

        ServiceResult<bool> SetCredentials(int id, string password, string role);
    }
}
