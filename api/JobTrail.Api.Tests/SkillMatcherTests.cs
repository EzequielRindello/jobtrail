using JobTrail.Api.Services;

namespace JobTrail.Api.Tests;

public class SkillMatcherTests
{
    [Fact]
    public void Match_SkillNamedInThePost_IsMatched()
    {
        var result = SkillMatcher.Match("We build our services with Docker and Kafka.", ["Docker"]);

        Assert.Equal(["Docker"], result.Matched);
        Assert.Equal(["Kafka"], result.Missing);
        Assert.True(result.HasDescription);
        Assert.True(result.HasSkills);
    }

    [Fact]
    public void Match_IgnoresCase_AndKeepsTheUserSpelling()
    {
        var result = SkillMatcher.Match("Experience with REACT and typescript.", ["React", "TypeScript"]);

        Assert.Equal(["React", "TypeScript"], result.Matched);
    }

    [Theory]
    [InlineData("Strong JavaScript skills.", "Java")]
    [InlineData("We use C# every day.", "C")]
    [InlineData("Modern C++ codebase.", "C")]
    [InlineData("Frontend in React.", "C")]
    [InlineData("Data lives in PostgreSQL and MySQL.", "SQL")]
    [InlineData("Our API runs on Node.js.", "JS")]
    [InlineData("Backend in ASP.NET Core.", ".NET")]
    [InlineData("Ten years of C++ experience.", "C+")]
    public void Match_PartOfAnotherWord_IsNotMatched(string description, string skill)
    {
        var result = SkillMatcher.Match(description, [skill]);

        Assert.Empty(result.Matched);
    }

    [Theory]
    [InlineData("You will write C# and SQL.", "C#")]
    [InlineData("Services built on .NET 10.", ".NET")]
    [InlineData("A small team that works with Node.js.", "Node.js")]
    [InlineData("Game engine in C++, tools in Python.", "C++")]
    [InlineData("Pipelines with CI/CD from day one.", "CI/CD")]
    [InlineData("(React, TypeScript)", "React")]
    [InlineData("Knowledge of React.js is a plus.", "React")]
    [InlineData("SQL Server and SQL", "SQL")]
    public void Match_SkillWithSymbolsOrPunctuation_IsMatched(string description, string skill)
    {
        var result = SkillMatcher.Match(description, [skill]);

        Assert.Equal([skill], result.Matched);
    }

    [Fact]
    public void Match_JavaAndJavaScriptInTheSamePost_AreTwoDifferentSkills()
    {
        var result = SkillMatcher.Match("Backend in Java, frontend in JavaScript.", ["JavaScript"]);

        Assert.Equal(["JavaScript"], result.Matched);
        Assert.Equal(["Java"], result.Missing);
    }

    [Fact]
    public void Match_JavaSkill_MatchesJavaButNotJavaScript()
    {
        var result = SkillMatcher.Match("Backend in Java, frontend in JavaScript.", ["Java"]);

        Assert.Equal(["Java"], result.Matched);
        Assert.Equal(["JavaScript"], result.Missing);
    }

    [Fact]
    public void Match_SkillSavedWithSpaces_IsTrimmedAndNotListedAsMissing()
    {
        var result = SkillMatcher.Match("We use React.", [" React "]);

        Assert.Equal(["React"], result.Matched);
        Assert.Empty(result.Missing);
    }

    [Fact]
    public void Match_UserSkillThatIsAlsoAKeyword_IsOnlyInMatched()
    {
        var result = SkillMatcher.Match("We need Python and Docker.", ["python"]);

        Assert.Equal(["python"], result.Matched);
        Assert.Equal(["Docker"], result.Missing);
    }

    [Fact]
    public void Match_UserSkillNotInTheKeywordList_StillMatches()
    {
        var result = SkillMatcher.Match("Experience with Blazor is a plus.", ["Blazor"]);

        Assert.Equal(["Blazor"], result.Matched);
        Assert.Equal(100, result.Score);
    }

    [Fact]
    public void Match_SkillNamedTwice_IsListedOnce()
    {
        var result = SkillMatcher.Match("Azure Functions, Azure DevOps and more Azure.", []);

        Assert.Equal(["Azure"], result.Missing);
    }

    [Fact]
    public void Match_ListsAreSortedIgnoringCase()
    {
        var result = SkillMatcher.Match("Terraform, AWS, Kubernetes, Docker, Git, gRPC", ["Git", "Docker"]);

        Assert.Equal(["Docker", "Git"], result.Matched);
        Assert.Equal(["AWS", "gRPC", "Kubernetes", "Terraform"], result.Missing);
    }

    [Theory]
    [InlineData("C#, SQL and Docker", 67)]
    [InlineData("C#, SQL, Docker and Azure", 50)]
    [InlineData("C# and SQL", 100)]
    [InlineData("Docker and Azure", 0)]
    public void Match_Score_IsMatchedOverAllSkillsFound(string description, int expectedScore)
    {
        var result = SkillMatcher.Match(description, ["C#", "SQL"]);

        Assert.Equal(expectedScore, result.Score);
    }

    [Fact]
    public void Match_PostWithNoKnownSkills_ScoresZero()
    {
        var result = SkillMatcher.Match("A friendly team and a nice office.", ["C#"]);

        Assert.Empty(result.Matched);
        Assert.Empty(result.Missing);
        Assert.Equal(0, result.Score);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Match_NoDescription_ReturnsEmptyListsNotAnError(string? description)
    {
        var result = SkillMatcher.Match(description, ["C#"]);

        Assert.Empty(result.Matched);
        Assert.Empty(result.Missing);
        Assert.Equal(0, result.Score);
        Assert.False(result.HasDescription);
        Assert.True(result.HasSkills);
    }

    [Fact]
    public void Match_NoSkillsSaved_ListsEverythingAsMissing()
    {
        var result = SkillMatcher.Match("C# and React", []);

        Assert.Empty(result.Matched);
        Assert.Equal(["C#", "React"], result.Missing);
        Assert.Equal(0, result.Score);
        Assert.False(result.HasSkills);
    }
}
