using Backend.Application.Exceptions;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;

namespace Backend.Application.Groups.Commands;

internal static class GroupCommandValidation
{
    internal static void ValidateDetails(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new RequestException(RequestError.Validation, "Имя группы не может быть пустым");

        if (name.Length > Group.MaxNameLength)
            throw new RequestException(RequestError.Validation, 
                $"Имя группы не может быть длиннее {Group.MaxNameLength} символов");

        if (description is null)
            throw new RequestException(RequestError.Validation, "Описание группы должно быть указано");

        if (description.Length > Group.MaxDescriptionLength)
            throw new RequestException(RequestError.Validation, 
                $"Описание группы не может быть длиннее {Group.MaxDescriptionLength} символов");
    }

    internal static GroupRoleType ParseRole(string role)
    {
        return role switch
        {
            "student" => GroupRoleType.Student,
            "manager" => GroupRoleType.Manager,

            _ => throw new RequestException(RequestError.Validation, "Допустимые роли: student, manager")
        };
    }
}