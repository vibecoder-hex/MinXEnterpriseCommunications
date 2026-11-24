using MinXEnterpriseCommunications.Domain.Models;

namespace MinXEnterpriseCommunications.Application.Interfaces;

public interface ITokenProvider
{
    string GetToken(User user);
}