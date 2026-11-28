using Teremok.Auth.Application.endpoints.auth;
using Teremok.Auth.Application.endpoints.internal_api;

namespace Teremok.Auth.Application;

public static class EndpointsRegistration
{
    public static void MapServiceEndpoints(this IEndpointRouteBuilder endpoints) {
        endpoints.MapRegister();
        endpoints.MapGetMe();
        endpoints.MapConfirmEmail();
        endpoints.MapResendConfirmation();
        endpoints.MapLogin();
        endpoints.MapRefresh();
        endpoints.MapForgotPassword();
        endpoints.MapResetPassword();
        endpoints.MapLogout();
        endpoints.MapChangePassword();
        endpoints.MapUpdateProfile();
        endpoints.MapGetUserStatistics();
    }
}
