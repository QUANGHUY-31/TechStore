using Microsoft.AspNetCore.Http;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Interfaces;

public interface IVnPayPaymentProvider : IPaymentGatewayProvider
{
    VnPayCallbackData VerifyIpn(IQueryCollection query);

    VnPayCallbackData VerifyReturn(IQueryCollection query);
}
