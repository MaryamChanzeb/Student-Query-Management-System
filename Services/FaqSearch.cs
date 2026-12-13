using System.Text.RegularExpressions;
using SqmsApp.Models;

namespace SqmsApp.Services;

/// <summary>
/// Bonus feature: finds the FAQ entries that best match what the student is typing.
/// The FAQ table is small, so the ranking is done in memory: simple, and it needs no special SQL features.
/// </summary>
public static class FaqSearch
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "and", "for", "not", "with", "from", "that", "this", "how", "what", "when", "where", "why",
        "can", "does", "did", "are", "was", "were", "has", "have", "had", "you", "your", "our", "any", "all",
        "but", "who", "its", "into", "about", "please", "need", "want", "get", "got", "still", "yet", "very"
    };

    /// <summary>Splits the text into lower-case search words (short and common words are dropped).</summary>
    public static List<string> Words(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new List<string>();
        }

        return Regex.Split(text.ToLowerInvariant(), @"[^\p{L}\p{N}]+")
            .Where(w => w.Length >= 3 && !StopWords.Contains(w))
            .Select(Stem)
            .Distinct()
            .Take(8)
            .ToList();
    }

    // A very small "stemmer" so that "generated" also finds "generate" and "results" finds "result".
    private static string Stem(string word)
    {
        if (word.Length > 6 && word.EndsWith("ing")) return word[..^3];
        if (word.Length > 5 && word.EndsWith("ed")) return word[..^2];
        if (word.Length > 5 && word.EndsWith("es")) return word[..^2];
        if (word.Length > 4 && word.EndsWith("s")) return word[..^1];
        return word;
    }

    /// <summary>Returns the best matches first. Nothing is returned when no word matches.</summary>
    public static List<Faq> Rank(IEnumerable<Faq> faqs, string? text, int take)
    {
        var words = Words(text);
        if (words.Count == 0)
        {
            return new List<Faq>();
        }

        return faqs
            .Select(f => new { Faq = f, Score = Score(f, words) })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score).ThenBy(x => x.Faq.Id)
            .Take(take)
            .Select(x => x.Faq)
            .ToList();
    }

    // A word in the question counts most, then the keywords, then the answer text.
    private static int Score(Faq faq, List<string> words)
    {
        var question = faq.Question.ToLowerInvariant();
        var keywords = (faq.Keywords ?? string.Empty).ToLowerInvariant();
        var answer = faq.Answer.ToLowerInvariant();

        var score = 0;
        foreach (var word in words)
        {
            if (question.Contains(word)) score += 3;
            if (keywords.Contains(word)) score += 2;
            if (answer.Contains(word)) score += 1;
        }
        return score;
    }
}
