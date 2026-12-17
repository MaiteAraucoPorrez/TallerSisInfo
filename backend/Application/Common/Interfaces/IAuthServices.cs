namespace Breaku.Application.Common.Interfaces;
using Breaku.Application.DTOs.Auth;
public interface IAuthService
{
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request);

    Task<AuthResponseDto> LoginConGoogleAsync(string? credencial, CancellationToken ct = default);
}