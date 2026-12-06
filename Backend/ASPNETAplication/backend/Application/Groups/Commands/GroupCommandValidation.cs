using Backend.Application.Exceptions;
using Backend.Domain.Enums;

namespace Backend.Application.Groups.Commands;

internal static class GroupCommandValidation
{
    internal static void ValidateDetails(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new RequestException(RequestError.Validation, "Имя группы не может быть пустым");

        if (name.Length > 100)
            throw new RequestException(RequestError.Validation, "Имя группы не может быть длиннее 100 символов");

        if (description is null)
            throw new RequestException(RequestError.Validation, "Описание группы должно быть указано");

        if (description.Length > 1000)
            throw new RequestException(RequestError.Validation, "Описание группы не может быть длиннее 1000 символов");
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