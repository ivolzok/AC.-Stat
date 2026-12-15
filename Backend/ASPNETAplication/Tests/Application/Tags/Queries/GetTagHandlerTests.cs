using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Tags.DTOs;
using Backend.Application.Tags.Queries.GetTag;
using Backend.Domain.Entities.Tags;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Tags.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetTagHandlerTests : HandlerTestBase
{
    private readonly Mock<ITagRepository> _tagRepository = new(MockBehavior.Strict);

    private GetTagHandler CreateHandler() => new(_tagRepository.Object);

    [Test]
    public void HandleRejectsMissingTag()
    {
        var request = new GetTagQuery(22);

        _tagRepository.Setup(x => x.GetByIdAsync(request.TagId, Ct)).ReturnsAsync((Tag?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public async Task HandleMapsTag()
    {
        var request = new GetTagQuery(22);
        var tag = TestEntities.WithId(new Tag("graphs"), 22);

        _tagRepository.Setup(x => x.GetByIdAsync(request.TagId, Ct)).ReturnsAsync(tag);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(new TagDto(22, "graphs")));
    }
}
