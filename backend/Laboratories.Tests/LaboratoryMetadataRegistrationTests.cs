using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Platform.Api.Modules.Laboratories.Api;

namespace Laboratories.Tests;

public class LaboratoryMetadataRegistrationTests
{
    [Test]
    public async Task MissingStorage_LeavesRoutesUnmapped()
    {
        await using var app = WebApplication.CreateBuilder().Build();

        var result = app.MapLaboratoryMetadataEndpoints();

        Assert.That(result, Is.SameAs(app));
        Assert.That(((Microsoft.AspNetCore.Routing.IEndpointRouteBuilder)app).DataSources,
            Is.Empty);
    }

    [Test]
    public void CanceledSubjectLookup_RemainsCanceled()
    {
        var result = new TestMetadataSubjectProvider().GetSubjectAsync(
            new DefaultHttpContext(), new CancellationToken(true));

        Assert.That(result.IsCanceled, Is.True);
    }
}
