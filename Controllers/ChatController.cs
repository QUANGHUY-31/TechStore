using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Chat;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Route("api/v1/chat/conversations")]
[Authorize(Roles = ChatActor.AllowedRoles)]
public sealed class ChatController(IChatService service) : ControllerBase
{
    private ChatActor Actor => ChatActor.FromPrincipal(User);

    [HttpPost]
    public async Task<ActionResult<ConversationResponse>> Create(CancellationToken ct)
    {
        var result = await service.CreateAsync(Actor, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ConversationResponse>>> List([FromQuery] PagedQuery query, CancellationToken ct) =>
        Ok(await service.ListAsync(Actor, query, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConversationResponse>> Get(Guid id, CancellationToken ct) => Ok(await service.GetAsync(id, Actor, ct));

    [HttpGet("{id:guid}/messages")]
    public async Task<ActionResult<PagedResult<ChatMessageResponse>>> Messages(Guid id, [FromQuery] PagedQuery query, CancellationToken ct) =>
        Ok(await service.GetMessagesAsync(id, Actor, query, ct));

    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult<ChatUpdate>> Send(Guid id, SendChatMessageRequest request, CancellationToken ct) =>
        Ok(await service.SendAsync(id, Actor, request, ct));

    [HttpPost("{id:guid}/request-human")]
    public async Task<ActionResult<ChatUpdate>> RequestHuman(Guid id, CancellationToken ct) =>
        Ok(await service.RequestHumanAsync(id, Actor, ct));

    [HttpPost("{id:guid}/begin-human-support")]
    [Authorize(Roles = ChatActor.SupportRoles)]
    public async Task<ActionResult<ChatUpdate>> BeginHumanSupport(Guid id, CancellationToken ct) =>
        Ok(await service.BeginHumanSupportAsync(id, Actor, ct));

    [HttpPost("{id:guid}/end-human-support")]
    [Authorize(Roles = ChatActor.SupportRoles)]
    public async Task<ActionResult<ChatUpdate>> EndHumanSupport(Guid id, CancellationToken ct) =>
        Ok(await service.EndHumanSupportAsync(id, Actor, ct));

    [HttpPost("{id:guid}/read")]
    [Authorize(Roles = ChatActor.SupportRoles)]
    public async Task<ActionResult<ChatUpdate>> MarkRead(Guid id, CancellationToken ct) =>
        Ok(await service.MarkReadAsync(id, Actor, ct));
}
