using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Tags.DTOs;
using MediatR;

namespace Backend.Application.Tags.Queries.GetTags;

internal sealed class GetTagsHandler : IRequestHandler<GetTagsQuery, IReadOnlyList<TagDto>>
{
    private readonly ITagRepository _tagRepository;

    public GetTagsHandler(ITagRepository tagRepository)
    {
        _tagRepository = tagRepository;
    }

    public async Task<IReadOnlyList<TagDto>> Handle(GetTagsQuery request, CancellationToken ct)
    {
        var tags = await _tagRepository.GetAllAsync(ct);

        return tags.Select(tag => new TagDto(tag.Id, tag.Name))
            .ToList();
    }
}