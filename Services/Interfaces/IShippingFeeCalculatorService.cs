using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Interfaces;

public interface IShippingFeeCalculatorService
{
    Task<decimal> CalculateAsync(
        ShippingFeeCalculationRequest request, CancellationToken cancellationToken);
}
