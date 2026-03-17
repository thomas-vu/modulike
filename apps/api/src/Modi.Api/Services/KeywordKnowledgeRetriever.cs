using Microsoft.EntityFrameworkCore;
using Modi.Api.Persistence;

namespace Modi.Api.Services;

internal sealed class KeywordKnowledgeRetriever(ModiDbContext db) : IKnowledgeRetriever
{
    public async Task<IReadOnlyCollection<KnowledgeArticleMatch>> RetrieveAsync(
        string extractedText,
        IReadOnlyDictionary<string, string?> fields,
        CancellationToken cancellationToken)
    {
        var searchableText = string.Join(
                ' ',
                extractedText,
                string.Join(
                    ' ',
                    fields
                        .Where(entry => !string.IsNullOrWhiteSpace(entry.Value))
                        .Select(entry => $"{entry.Key} {entry.Value}")))
            .ToLowerInvariant();

        var articles = await db.KnowledgeArticles
            .AsNoTracking()
            .Where(article => article.AppliesTo == "quote")
            .ToListAsync(cancellationToken);

        var matches = articles
            .Select(article =>
            {
                var tags = article.TagsCsv
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(tag => tag.ToLowerInvariant())
                    .ToArray();

                var score = tags.Count(searchableText.Contains);
                return new KnowledgeArticleMatch(article.Id, article.Title, article.Content, tags, score);
            })
            .Where(match => match.Score > 0)
            .OrderByDescending(match => match.Score)
            .Take(5)
            .ToArray();

        return matches;
    }
}
