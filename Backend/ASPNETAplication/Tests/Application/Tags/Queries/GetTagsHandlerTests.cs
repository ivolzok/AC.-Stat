using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Tags.DTOs;
using Backend.Application.Tags.Queries.GetTags;
using Backend.Domain.Entities.Tags;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Tags.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetTagsHandlerTests : HandlerTestBase
{
    private readonly Mock<ITagRepository> _tagRepository = new(MockBehavior.Strict);

    private GetTagsHandler CreateHandler() => new(_tagRepository.Object);

    [Test]
    public async Task HandleMapsAllTags()
    {
        var request = new GetTagsQuery();
        var tags = new[] { TestEntities.WithId(new Tag("dp"), 1), TestEntities.WithId(new Tag("graphs"), 2) };

        _tagRepository.Setup(x => x.GetAllAsync(Ct)).ReturnsAsync(tags);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(new[]
        {
            new TagDto(1, "dp"),
            new TagDto(2, "graphs")
        }));
    }

}
