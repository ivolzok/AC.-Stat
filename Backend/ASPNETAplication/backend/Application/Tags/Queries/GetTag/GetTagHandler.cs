using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Tags.DTOs;
using MediatR;

namespace Backend.Application.Tags.Queries.GetTag;

internal sealed class GetTagHandler : IRequestHandler<GetTagQuery, TagDto>
{
    private readonly ITagRepository _tagRepository;

    public GetTagHandler(ITagRepository tagRepository)
    {
        _tagRepository = tagRepository;
    }

    public async Task<TagDto> Handle(GetTagQuery request, CancellationToken ct)
    {
        var tag = await _tagRepository.GetByIdAsync(request.TagId, ct);

        if (tag is null)
            throw new RequestException(RequestError.NotFound, "Тэг не найден");

        return new TagDto(tag.Id, tag.Name);
    }
}