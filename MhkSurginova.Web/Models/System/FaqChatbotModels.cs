namespace MhkSurginova.Web.Models.System;

public sealed class FaqChatbotContentModel
{
    public string Title { get; init; } = string.Empty;

    public string Subtitle { get; init; } = string.Empty;

    public string LanguagePrompt { get; init; } = string.Empty;

    public IReadOnlyList<FaqChatbotLanguageModel> Languages { get; init; } = Array.Empty<FaqChatbotLanguageModel>();

    public IReadOnlyList<FaqChatbotEntryModel> Entries { get; init; } = Array.Empty<FaqChatbotEntryModel>();
}

public sealed class FaqChatbotLanguageModel
{
    public string Key { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;
}

public sealed class FaqChatbotEntryModel
{
    public string Id { get; init; } = string.Empty;

    public FaqLocalizedTextModel Question { get; init; } = new();

    public FaqLocalizedTextModel Answer { get; init; } = new();
}

public sealed class FaqLocalizedTextModel
{
    public string En { get; init; } = string.Empty;

    public string Ur { get; init; } = string.Empty;

    public string RomanUrdu { get; init; } = string.Empty;

    public string Resolve(string languageKey) =>
        languageKey switch
        {
            "ur" => string.IsNullOrWhiteSpace(Ur) ? En : Ur,
            "roman-urdu" => string.IsNullOrWhiteSpace(RomanUrdu) ? En : RomanUrdu,
            _ => En
        };
}
