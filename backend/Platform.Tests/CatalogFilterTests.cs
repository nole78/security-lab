
using NUnit.Framework;
using Platform.Api.Modules.Laboratories.Api;
using Platform.Api.Modules.Laboratories.Application;

namespace Platform.Tests;

[TestFixture]
public class CatalogFilterTests
{
    [Test]
    public void Apply_FiltersLaboratoriesBySearchDifficultyTypeAndTag()
    {
        var laboratories = new[]
        {
            new CatalogLaboratoryResponse(
                Guid.NewGuid(),
                "SQL Injection",
                "Published",
                "Learn SQL injection",
                "Beginner",
                "Web",
                new[] { "security", "sql" }),

            new CatalogLaboratoryResponse(
                Guid.NewGuid(),
                "Network Security",
                "Published",
                "Learn network protection",
                "Advanced",
                "Network",
                new[] { "network" })
        };

        var filter = new CatalogLaboratoryFilter(
            "sql", "beginner", "web", "SECURITY");

        var result = CatalogFilterService.Apply(laboratories, filter);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Has.Count.EqualTo(1));
        Assert.That(result.Value![0].Title, Is.EqualTo("SQL Injection"));
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public void Apply_NullArguments_ReturnInvalidInputWithoutThrowing(bool nullList, bool nullFilter)
    {
        var result = CatalogFilterService.Apply(
            nullList ? null : Array.Empty<CatalogLaboratoryResponse>(),
            nullFilter ? null : new CatalogLaboratoryFilter(null, null, null, null));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Status, Is.EqualTo(CatalogReadStatus.InvalidInput));
            Assert.That(result.Value, Is.Null);
        });
    }

    [Test]
    public void Apply_EmptyList_ReturnsSuccessfulEmptyList()
    {
        var result = CatalogFilterService.Apply(Array.Empty<CatalogLaboratoryResponse>(),
            new CatalogLaboratoryFilter(null, null, null, null));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Empty);
    }
}
