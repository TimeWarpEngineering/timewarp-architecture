#region Purpose
// Render with the recipient's explicit preferences independently of the calling thread or UI.
#endregion

namespace TimeWarp.Mail;

public sealed record RecipientPreferences(string Language, string Culture, string TimeZoneId, string CalendarId);

public delegate EmailMessage EmailTemplate<in TModel>(TModel model, RecipientPreferences recipientPreferences);
