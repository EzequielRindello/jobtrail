using System.Text.RegularExpressions;
using JobTrail.Api.Contracts.Skills;

namespace JobTrail.Api.Services;

// Skills Matching: compares the user's skills with the words of a saved job description.
// Plain keyword matching, no AI. Kept apart from SkillService so the rules can be tested without a database.
//
// Rules:
// - Case-insensitive: "react" in the post matches the skill "React".
// - Whole words only: the characters right before and right after the skill must not continue the word.
//   Before it, a letter, digit, '+', '#' or '.' continues it; after it, a letter, digit, '+' or '#'.
//   So "Java" does not match "JavaScript", "C" does not match "C#", "C++" or "React", "SQL" does not match
//   "PostgreSQL", and ".NET" does not match inside "ASP.NET". A '.' after the skill is allowed, so a skill
//   at the end of a sentence ("... with Node.js.") still matches.
// - Matched: the user's own skills (with the user's spelling) found in the post.
// - Missing: words from SkillKeywords found in the post that the user does not have.
// - Score: matched / (matched + missing) as a whole percentage, 0 when the post names no known skill.
public static class SkillMatcher
{
    #region Consts

    // Common skills searched for in every post to build the "missing" list. Add new ones here.
    // Left out on purpose because they are also everyday English words and would match by mistake:
    // "Go", "REST", "Express", "Swift", "Spring" (alone) and single letters such as "C" or "R".
    public static readonly string[] SkillKeywords =
    [
        ".NET", "Agile", "Angular", "ASP.NET Core", "AWS", "Azure", "C#", "C++", "CI/CD", "CSS",
        "Cypress", "Django", "Docker", "Elasticsearch", "Entity Framework", "FastAPI", "Figma", "Flask", "GCP", "Git",
        "GitHub Actions", "GraphQL", "gRPC", "HTML", "Java", "JavaScript", "Jenkins", "Jest", "Kafka", "Kotlin",
        "Kubernetes", "Linux", "Microservices", "MongoDB", "MySQL", "Next.js", "Node.js", "PHP", "Playwright", "PostgreSQL",
        "Python", "RabbitMQ", "React", "Redis", "Ruby on Rails", "Rust", "Sass", "Scrum", "Selenium", "Spring Boot",
        "SQL", "SQL Server", "Tailwind", "Terraform", "TypeScript", "Vue", "xUnit",
    ];

    // The characters that continue a word, before and after the skill (see the rules above).
    private const string NoWordCharBefore = "(?<![A-Za-z0-9+#.])";
    private const string NoWordCharAfter = "(?![A-Za-z0-9+#])";

    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);

    #endregion

    #region Setup

    public static SkillMatchResponse Match(string? description, IReadOnlyCollection<string> userSkills)
    {
        // Trimmed once, so a skill saved with extra spaces is compared and returned the same way everywhere.
        var skills = userSkills.Select(skill => skill.Trim()).Where(skill => skill.Length > 0).ToList();
        var hasSkills = skills.Count > 0;
        if (string.IsNullOrWhiteSpace(description))
        {
            return new SkillMatchResponse([], [], 0, false, hasSkills);
        }

        var matched = skills
            .Where(skill => IsInText(description, skill))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(skill => skill, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var missing = SkillKeywords
            .Where(keyword => !skills.Contains(keyword, StringComparer.OrdinalIgnoreCase))
            .Where(keyword => IsInText(description, keyword))
            .OrderBy(keyword => keyword, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new SkillMatchResponse(matched, missing, CalculateScore(matched.Count, missing.Count), true, hasSkills);
    }

    #endregion

    #region Private Helpers

    private static bool IsInText(string text, string skill)
    {
        // Regex.Escape makes symbols such as '+', '#' and '.' plain characters, not regex syntax.
        var pattern = NoWordCharBefore + Regex.Escape(skill) + NoWordCharAfter;
        return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeout);
    }

    private static int CalculateScore(int matchedCount, int missingCount)
    {
        var total = matchedCount + missingCount;
        if (total == 0)
        {
            return 0;
        }

        return (int)Math.Round(matchedCount * 100.0 / total, MidpointRounding.AwayFromZero);
    }

    #endregion
}
