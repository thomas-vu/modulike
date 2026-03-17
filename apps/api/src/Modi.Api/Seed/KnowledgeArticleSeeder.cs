using Microsoft.EntityFrameworkCore;
using Modi.Api.Domain;
using Modi.Api.Persistence;

namespace Modi.Api.Seed;

internal static class KnowledgeArticleSeeder
{
    public static async Task SeedAsync(ModiDbContext db, CancellationToken cancellationToken)
    {
        if (await db.KnowledgeArticles.AnyAsync(cancellationToken))
        {
            return;
        }

        var articles = new[]
        {
            new KnowledgeArticle
            {
                Title = "Commercial Quote Intake Minimum Fields",
                TagsCsv = "quote,insured,broker,email,effective date,risk address,requested limit",
                Content = "Quote submissions must include insured name, broker email, effective date, risk address, coverage type, and requested limit before a draft can be generated.",
            },
            new KnowledgeArticle
            {
                Title = "Property and General Liability Coverage Guidance",
                TagsCsv = "coverage type,property,general liability,limit,deductible",
                Content = "Coverage type, requested limit, and deductible should be normalized before syncing to the client record so underwriting staff can review the draft cleanly.",
            },
            new KnowledgeArticle
            {
                Title = "Prior Losses Review Reminder",
                TagsCsv = "prior losses,loss history,manual review",
                Content = "If prior losses are declared, the submission can still progress in a demo workflow, but the operator should call out the underwriting review step.",
            },
        };

        db.KnowledgeArticles.AddRange(articles);
        await db.SaveChangesAsync(cancellationToken);
    }
}
