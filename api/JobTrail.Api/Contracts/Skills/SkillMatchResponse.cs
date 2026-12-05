namespace JobTrail.Api.Contracts.Skills;

// Score is a percentage (0-100). HasDescription and HasSkills tell the screen which empty state to show.
public record SkillMatchResponse(
    IReadOnlyList<string> Matched,
    IReadOnlyList<string> Missing,
    int Score,
    bool HasDescription,
    bool HasSkills);
