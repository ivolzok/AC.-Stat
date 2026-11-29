using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

internal class User
{
    public int Id { get; private set; }
    public string Email { get; private set; }
    public bool IsVerified { get; private set; }
    public string? Name { get; private set; }
    public string? Organization { get; private set; }
    public UserStatusType Status { get; private set; }
    public string PasswordHash { get; private set; }
    public DateTime LastActivityDate { get; private set; }

    private const int _maxLength = 150;

    internal User(string email, string pwdHash)
    {
        CheckNullOrEmpty(email, nameof(Email));
        CheckNullOrEmpty(pwdHash, nameof(PasswordHash));
        
        Email = email;
        PasswordHash = pwdHash;
    }

    private User() { }

    internal void Verify()
        => IsVerified = true;

    internal void UpdateActivityDate(DateTime newActivityDate)
    {
        if (LastActivityDate > newActivityDate)
            throw new ArgumentException("New activity date cannot be in the past");
        
        LastActivityDate = newActivityDate;
    }

    internal void ChangeName(string newName)
    {
        CheckNullOrEmpty(newName, nameof(Name));
        CheckLength(newName, nameof(Name));

        Name = newName;
    }

    internal void ChangeOrganization(string newOrganization)
    {
        CheckNullOrEmpty(newOrganization, nameof(Organization));
        CheckLength(newOrganization, nameof(Organization));

        Organization = newOrganization;
    }

    internal void ChangeStatus(UserStatusType newStatus)
    {
        if (newStatus != UserStatusType.Student && newStatus != UserStatusType.Teacher)
            throw new ArgumentException("Unrecognized user status");

        Status = newStatus;
    }

    private static void CheckLength(string field, string fieldName)
    {
        if (field.Length > _maxLength)
            throw new ArgumentException($"{fieldName} cannot be longer than 150 characters");
    }

    private static void CheckNullOrEmpty(string field, string fieldName)
    {
        if (string.IsNullOrWhiteSpace((field)))
            throw new ArgumentException($"{fieldName} cannot be null or empty");
    }
}