using EventFlow.Api.DTOs;
using EventFlow.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace EventFlow.Api.Services;

public class AuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        JwtTokenService jwtTokenService,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        _userManager = userManager;
        _jwtTokenService = jwtTokenService;
        _configuration = configuration;
        _environment = environment;
    }

    public async Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existing = await _userManager.FindByEmailAsync(normalizedEmail);
        if (existing is not null)
        {
            return ServiceResult<AuthResponse>.Fail(
                StatusCodes.Status409Conflict,
                "An account with this email address already exists.");
        }

        // Public registration always assigns the Participant role (FR-UM-01).
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Email = normalizedEmail,
            UserName = normalizedEmail,
            EmailConfirmed = true,
            Role = UserRole.Participant,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return ServiceResult<AuthResponse>.Fail(StatusCodes.Status400BadRequest, errors);
        }

        await _userManager.AddToRoleAsync(user, UserRole.Participant.ToString());

        return ServiceResult<AuthResponse>.Created(BuildAuthResponse(user));
    }

    public async Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            return ServiceResult<AuthResponse>.Fail(
                StatusCodes.Status401Unauthorized,
                "Invalid email or password.");
        }

        return ServiceResult<AuthResponse>.Ok(BuildAuthResponse(user));
    }

    public async Task<ServiceResult<ForgotPasswordResponse>> ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);

        if (user is null)
        {
            return ServiceResult<ForgotPasswordResponse>.Ok(new ForgotPasswordResponse
            {
                Message = "If an account exists for that email, a password reset token has been generated."
            });
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var exposeToken = _environment.IsDevelopment()
            || _configuration.GetValue("Auth:ExposeResetTokenInResponse", false);

        return ServiceResult<ForgotPasswordResponse>.Ok(new ForgotPasswordResponse
        {
            Message = exposeToken
                ? "Password reset token generated for controlled demo/development reset flow."
                : "If an account exists for that email, a password reset token has been generated.",
            ResetToken = exposeToken ? token : null
        });
    }

    public async Task<ServiceResult<object>> ResetPasswordAsync(ResetPasswordRequest request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user is null)
        {
            return ServiceResult<object>.Fail(
                StatusCodes.Status400BadRequest,
                "Invalid password reset request.");
        }

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            return ServiceResult<object>.Fail(StatusCodes.Status400BadRequest, errors);
        }

        return ServiceResult<object>.Ok(new { message = "Password has been reset successfully." });
    }

    public async Task<ServiceResult<UserSummaryDto>> GetProfileAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ServiceResult<UserSummaryDto>.Fail(StatusCodes.Status404NotFound, "User not found.");
        }

        return ServiceResult<UserSummaryDto>.Ok(ToSummary(user));
    }

    public async Task<ServiceResult<UserSummaryDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return ServiceResult<UserSummaryDto>.Fail(StatusCodes.Status404NotFound, "User not found.");
        }

        user.Name = request.Name.Trim();
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            return ServiceResult<UserSummaryDto>.Fail(StatusCodes.Status400BadRequest, errors);
        }

        return ServiceResult<UserSummaryDto>.Ok(ToSummary(user));
    }

    private AuthResponse BuildAuthResponse(ApplicationUser user)
    {
        var (token, expiresAt) = _jwtTokenService.GenerateToken(user);
        return new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = ToSummary(user)
        };
    }

    public static UserSummaryDto ToSummary(ApplicationUser user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email ?? string.Empty,
        Role = user.Role.ToString(),
        CreatedAt = user.CreatedAt
    };
}
