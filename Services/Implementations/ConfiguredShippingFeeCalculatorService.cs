using Microsoft.Extensions.Options;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations;

public sealed class ConfiguredShippingFeeCalculatorService(
    IOptions<ShippingFeeSettings> options) : IShippingFeeCalculatorService
{
    public Task<decimal> CalculateAsync(
        ShippingFeeCalculationRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fee = options.Value.FlatFee;
        if (fee < 0)
        {
            throw new InvalidOperationException(
                "ShippingFee:FlatFee phải lớn hơn hoặc bằng 0.");
        }

        return Task.FromResult(fee);
    }
}
