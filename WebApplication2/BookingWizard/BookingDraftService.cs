using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace WebApplication2.BookingWizard;

public sealed class BookingDraftService
{
    public const string SessionKey = "BookingDraft";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly IHttpContextAccessor _httpContextAccessor;

    public BookingDraftService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<BookingDraft> GetDraftAsync()
    {
        return Task.FromResult(GetDraft());
    }

    public Task SaveDraftAsync(BookingDraft draft)
    {
        SaveDraft(draft);
        return Task.CompletedTask;
    }

    public Task ClearDraftAsync()
    {
        ClearDraft();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Returns a draft from session. If session is missing/expired/unavailable, returns a new empty draft.
    /// </summary>
    public BookingDraft GetDraft()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session is null || !session.IsAvailable)
        {
            return new BookingDraft();
        }

        var json = session.GetString(SessionKey);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new BookingDraft();
        }

        try
        {
            return JsonSerializer.Deserialize<BookingDraft>(json, SerializerOptions) ?? new BookingDraft();
        }
        catch (JsonException)
        {
            // If the stored value is corrupted or schema changed, fail gracefully.
            return new BookingDraft();
        }
    }

    /// <summary>
    /// Saves the draft to session. If session is missing/expired/unavailable, this is a no-op.
    /// </summary>
    public void SaveDraft(BookingDraft draft)
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session is null || !session.IsAvailable)
        {
            return;
        }

        var json = JsonSerializer.Serialize(draft ?? new BookingDraft(), SerializerOptions);
        session.SetString(SessionKey, json);
    }

    /// <summary>
    /// Clears the draft from session. If session is missing/expired/unavailable, this is a no-op.
    /// </summary>
    public void ClearDraft()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session is null || !session.IsAvailable)
        {
            return;
        }

        session.Remove(SessionKey);
    }
}
