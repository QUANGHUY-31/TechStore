using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Payment;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Route("api/v1/payments")]
public sealed class PaymentsController(IPaymentService paymentService) : ControllerBase
{
    [HttpPost("initiate")]
    [Authorize]
    [ProducesResponseType(typeof(PaymentInitiationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status501NotImplemented)]
    public async Task<ActionResult<PaymentInitiationResponse>> Initiate(
        [FromBody] InitiatePaymentRequest request, CancellationToken cancellationToken)
    {
        var result = await paymentService.InitiateAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetForOrder),
            new { orderId = result.Payment.OrderId },
            result);
    }

    [HttpGet("order/{orderId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<PaymentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PaymentResponse>>> GetForOrder(
        Guid orderId, CancellationToken cancellationToken) =>
        Ok(await paymentService.GetForOrderAsync(orderId, cancellationToken));

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "OWNER,ADMIN")]
    [ProducesResponseType(typeof(PaymentDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentDetailResponse>> GetById(
        Guid id, CancellationToken cancellationToken)
    {
        var payment = await paymentService.GetByIdAsync(id, cancellationToken);
        return payment is null ? NotFound() : Ok(payment);
    }

    [HttpPost("{id:guid}/cod/confirm-collected")]
    [Authorize(Roles = "OWNER,ADMIN,SHIPPER")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PaymentResponse>> ConfirmCodCollected(
        Guid id,
        [FromBody] ConfirmCodPaymentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await paymentService.ConfirmCodCollectedAsync(id, request, cancellationToken));

    [HttpPost("webhook/{provider}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PaymentWebhookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PaymentWebhookResponse>> Webhook(
        string provider,
        [FromBody] JsonElement payload,
        CancellationToken cancellationToken)
    {
        var result = await paymentService.ProcessWebhookAsync(
            provider, payload, cancellationToken);
        if (result.Accepted)
        {
            return Ok(result);
        }

        var unauthorized = result.ProcessingStatus == "INVALID_SIGNATURE";
        var statusCode = unauthorized
            ? StatusCodes.Status401Unauthorized
            : StatusCodes.Status409Conflict;
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = unauthorized ? "Invalid payment webhook signature" : "Payment webhook rejected",
            Detail = result.Message,
            Instance = Request.Path
        };
        return unauthorized
            ? Unauthorized(problem)
            : Conflict(problem);
    }

    [HttpGet("~/api/payment/vnpay-ipn")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(VnPayIpnResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<VnPayIpnResponse>> VnPayIpn(
        CancellationToken cancellationToken) =>
        Ok(await paymentService.ProcessVnPayIpnAsync(
            Request.Query, cancellationToken));

    [HttpGet("~/api/payment/vnpay-return")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(VnPayReturnResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<VnPayReturnResponse>> VnPayReturn(
        CancellationToken cancellationToken) =>
        Ok(await paymentService.GetVnPayReturnResultAsync(
            Request.Query, cancellationToken));
}
