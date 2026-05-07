namespace MhkSurginova.Web.Models.ViewModels;

public sealed record FaqChatbotLanguageViewModel(string Key, string Label);

public sealed record FaqChatbotQuestionViewModel(string Id, string Question, string Answer);

public sealed class FaqChatbotViewModel
{
    public string Title { get; init; } = string.Empty;

    public string Subtitle { get; init; } = string.Empty;

    public string LanguagePrompt { get; init; } = string.Empty;

    public string QuestionsEndpoint { get; init; } = string.Empty;

    public IReadOnlyList<FaqChatbotLanguageViewModel> Languages { get; init; } = Array.Empty<FaqChatbotLanguageViewModel>();
}

public sealed class FaqChatbotQuestionSetViewModel
{
    public string LanguageKey { get; init; } = string.Empty;

    public string LanguageLabel { get; init; } = string.Empty;

    public IReadOnlyList<FaqChatbotQuestionViewModel> Questions { get; init; } = Array.Empty<FaqChatbotQuestionViewModel>();
}
