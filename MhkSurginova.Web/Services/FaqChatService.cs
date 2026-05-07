using System.Text.Json;
using MhkSurginova.Web.Models.System;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class FaqChatService : IFaqChatService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly FaqChatbotViewModel viewModel;
    private readonly IReadOnlyDictionary<string, FaqChatbotQuestionSetViewModel> questionSets;

    public FaqChatService(IWebHostEnvironment environment)
    {
        // === CHATBOT_START ===
        var content = LoadContent(environment.ContentRootPath);
        ValidateContent(content);

        // === CHATBOT_LANGUAGE_SWITCH ===
        var languages = content.Languages
            .Select(language => new FaqChatbotLanguageViewModel(language.Key, language.Label))
            .ToArray();

        viewModel = new FaqChatbotViewModel
        {
            Title = content.Title,
            Subtitle = content.Subtitle,
            LanguagePrompt = content.LanguagePrompt,
            QuestionsEndpoint = "/faq/chatbot/questions",
            Languages = languages
        };

        // === CHATBOT_QUESTIONS ===
        // === CHATBOT_ANSWERS ===
        questionSets = languages.ToDictionary(
            language => language.Key,
            language => new FaqChatbotQuestionSetViewModel
            {
                LanguageKey = language.Key,
                LanguageLabel = language.Label,
                Questions = content.Entries
                    .Select(entry => new FaqChatbotQuestionViewModel(
                        entry.Id,
                        entry.Question.Resolve(language.Key),
                        entry.Answer.Resolve(language.Key)))
                    .ToArray()
            },
            StringComparer.OrdinalIgnoreCase);
        // === CHATBOT_END ===
    }

    public Task<FaqChatbotViewModel> GetViewModelAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(viewModel);

    public Task<FaqChatbotQuestionSetViewModel?> GetQuestionSetAsync(string languageKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(languageKey))
        {
            return Task.FromResult<FaqChatbotQuestionSetViewModel?>(null);
        }

        questionSets.TryGetValue(languageKey.Trim(), out var questionSet);
        return Task.FromResult(questionSet);
    }

    private static FaqChatbotContentModel LoadContent(string contentRootPath)
    {
        var path = Path.Combine(contentRootPath, "Content", "Faq", "chatbot.json");

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("FAQ chatbot content file was not found.", path);
        }

        using var stream = File.OpenRead(path);
        var content = JsonSerializer.Deserialize<FaqChatbotContentModel>(stream, JsonOptions);

        return content ?? throw new InvalidOperationException("FAQ chatbot content could not be deserialized.");
    }

    private static void ValidateContent(FaqChatbotContentModel content)
    {
        if (string.IsNullOrWhiteSpace(content.Title) ||
            string.IsNullOrWhiteSpace(content.Subtitle) ||
            string.IsNullOrWhiteSpace(content.LanguagePrompt))
        {
            throw new InvalidOperationException("FAQ chatbot content is missing required header values.");
        }

        if (content.Languages.Count == 0)
        {
            throw new InvalidOperationException("FAQ chatbot content must define at least one language.");
        }

        if (content.Entries.Count < 15)
        {
            throw new InvalidOperationException("FAQ chatbot content must define at least fifteen entries.");
        }

        var languageKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var language in content.Languages)
        {
            if (string.IsNullOrWhiteSpace(language.Key) || string.IsNullOrWhiteSpace(language.Label))
            {
                throw new InvalidOperationException("FAQ chatbot languages contain an empty key or label.");
            }

            if (!languageKeys.Add(language.Key))
            {
                throw new InvalidOperationException($"Duplicate FAQ chatbot language key detected: {language.Key}");
            }
        }

        var entryIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in content.Entries)
        {
            if (string.IsNullOrWhiteSpace(entry.Id))
            {
                throw new InvalidOperationException("FAQ chatbot entries contain an empty id.");
            }

            if (!entryIds.Add(entry.Id))
            {
                throw new InvalidOperationException($"Duplicate FAQ chatbot entry id detected: {entry.Id}");
            }

            ValidateLocalizedCopy(entry.Question, entry.Id, "question");
            ValidateLocalizedCopy(entry.Answer, entry.Id, "answer");
        }
    }

    private static void ValidateLocalizedCopy(FaqLocalizedTextModel localizedText, string entryId, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(localizedText.En) ||
            string.IsNullOrWhiteSpace(localizedText.Ur) ||
            string.IsNullOrWhiteSpace(localizedText.RomanUrdu))
        {
            throw new InvalidOperationException($"FAQ chatbot entry '{entryId}' is missing localized {fieldName} text.");
        }
    }
}
