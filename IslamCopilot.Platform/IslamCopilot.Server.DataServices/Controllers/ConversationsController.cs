using IslamCopilot.Core.Data;
using IslamCopilot.Core.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.DataServices.Controllers;

[ApiController]
[Route("api/conversations")]
public class ConversationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ConversationsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<ConversationSummary>>> GetConversations(
        [FromQuery] string? userId,
        CancellationToken cancellationToken)
    {
        var query = _db.Conversations
            .OrderByDescending(c => c.UpdatedAt)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(userId))
            query = query.Where(c => c.UserId == userId);

        var conversations = await query
            .Select(c => new ConversationSummary
            {
                Id = c.Id,
                Title = c.Title,
                Topic = c.Topic,
                MessageCount = c.MessageCount,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                IsArchived = c.IsArchived
            })
            .Take(50)
            .ToListAsync(cancellationToken);

        return Ok(conversations);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConversationDetail>> GetConversation(
        Guid id,
        CancellationToken cancellationToken)
    {
        var conversation = await _db.Conversations
            .Include(c => c.Messages.OrderBy(m => m.CreatedAt))
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (conversation is null)
            return NotFound();

        return Ok(new ConversationDetail
        {
            Id = conversation.Id,
            Title = conversation.Title,
            Topic = conversation.Topic,
            Messages = conversation.Messages.Select(m => new MessageDto
            {
                Id = m.Id,
                Role = m.Role,
                Content = m.Content,
                CreatedAt = m.CreatedAt
            }).ToList(),
            CreatedAt = conversation.CreatedAt,
            UpdatedAt = conversation.UpdatedAt
        });
    }

    [HttpPost]
    public async Task<ActionResult<ConversationSummary>> CreateConversation(
        [FromBody] CreateConversationRequest request,
        CancellationToken cancellationToken)
    {
        var conversation = new Conversation
        {
            UserId = request.UserId,
            Title = request.Title ?? "New Conversation",
            Topic = request.Topic
        };

        _db.Conversations.Add(conversation);
        await _db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetConversation), new { id = conversation.Id }, new ConversationSummary
        {
            Id = conversation.Id,
            Title = conversation.Title,
            Topic = conversation.Topic,
            CreatedAt = conversation.CreatedAt,
            UpdatedAt = conversation.UpdatedAt
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteConversation(Guid id, CancellationToken cancellationToken)
    {
        var conversation = await _db.Conversations.FindAsync([id], cancellationToken);
        if (conversation is null)
            return NotFound();

        _db.Conversations.Remove(conversation);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

public class ConversationSummary
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Topic { get; set; }
    public int MessageCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsArchived { get; set; }
}

public class ConversationDetail
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Topic { get; set; }
    public List<MessageDto> Messages { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class MessageDto
{
    public Guid Id { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CreateConversationRequest
{
    public string UserId { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Topic { get; set; }
}