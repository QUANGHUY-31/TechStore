using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TechStoreWebApi.DTOs.Chat;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Hubs;

[Authorize(Roles = ChatActor.AllowedRoles)]
public sealed class ChatHub(IChatService service) : Hub
{
    public const string Route = "/hubs/chat";
    private ChatActor Actor => ChatActor.FromPrincipal(Context.User);
    private CancellationToken Cancellation => Context.ConnectionAborted;

    public override async Task OnConnectedAsync()
    {
        await service.ValidateActorAsync(Actor, Cancellation);
        await base.OnConnectedAsync();
    }

    public Task<ConversationResponse> CreateConversation() => service.CreateAsync(Actor, Cancellation);
    public Task<ConversationResponse> GetConversation(Guid conversationId) => service.GetAsync(conversationId, Actor, Cancellation);
    public Task<PagedResult<ConversationResponse>> ListConversations(PagedQuery query) => service.ListAsync(Actor, query, Cancellation);
    public Task<PagedResult<ChatMessageResponse>> GetMessages(Guid conversationId, PagedQuery query) => service.GetMessagesAsync(conversationId, Actor, query, Cancellation);
    public Task<ChatUpdate> SendMessage(Guid conversationId, SendChatMessageRequest request) => service.SendAsync(conversationId, Actor, request, Cancellation);
    public Task<ChatUpdate> RequestHuman(Guid conversationId) => service.RequestHumanAsync(conversationId, Actor, Cancellation);

    [Authorize(Roles = ChatActor.SupportRoles)]
    public Task<ChatUpdate> BeginHumanSupport(Guid conversationId) => service.BeginHumanSupportAsync(conversationId, Actor, Cancellation);

    [Authorize(Roles = ChatActor.SupportRoles)]
    public Task<ChatUpdate> EndHumanSupport(Guid conversationId) => service.EndHumanSupportAsync(conversationId, Actor, Cancellation);

    [Authorize(Roles = ChatActor.SupportRoles)]
    public Task<ChatUpdate> MarkRead(Guid conversationId) => service.MarkReadAsync(conversationId, Actor, Cancellation);
}
