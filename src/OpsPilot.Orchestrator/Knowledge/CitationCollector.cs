using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using OpsPilot.Orchestrator.Chat;

namespace OpsPilot.Orchestrator.Knowledge;

public  record GroundingResult(IReadOnlyList<Citation> Citations, IReadOnlyList<string> UnknownIds);


public  partial class CitationCollector
{
    private readonly ConcurrentDictionary<string, KnowledgeHit> _retrieved = new();

    // Called by KnowledgeSearch after every search.
    public void Register(IEnumerable<KnowledgeHit> hits)
    {
        foreach (var hit in hits)
            _retrieved[hit.Id] = hit;
    }

    // Called once the full answer is done.
    // Real citation   = the model cited a chunk we actually retrieved.
    // Unknown id      = the model cited something we never gave it (likely made up).
    public GroundingResult Resolve(string answer)
    {
        var citations = new List<Citation>();
        var unknownIds = new List<string>();

        foreach (var id in FindCitedIds(answer))
        {
            if (_retrieved.TryGetValue(id, out var hit))
                citations.Add(new Citation(hit.Id, hit.Source, hit.Heading, Snippet(hit.Content)));
            else
                unknownIds.Add(id);
        }

        return new GroundingResult(citations, unknownIds);
    }

    // Every distinct "something.md#number" in the answer text.
    private static IEnumerable<string> FindCitedIds(string answer) =>
        CitationIdPattern().Matches(answer).Select(m => m.Value).Distinct();

    // Short preview for the UI: max 280 characters.
    private static string Snippet(string text) =>
        text.Length <= 280 ? text : text[..277] + "...";

    [GeneratedRegex(@"[A-Za-z0-9._\-]+\.md#\d+")]
    private static partial Regex CitationIdPattern();
}
