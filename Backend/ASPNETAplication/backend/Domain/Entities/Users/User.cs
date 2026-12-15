using Backend.Domain.Enums;

namespace Backend.Domain.Entities.Users;

internal class User
{
    internal const int MaxLength = 150;
    
    public int Id { get; private set; }
    public string Email { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Organization { get; private set; } = string.Empty;
    public UserStatusType Status { get; private set; } = UserStatusType.Student;
    public string PasswordHash { get; private set; }
    public DateTime LastActivityDate { get; private set; }

    internal User(string email, string pwdHash)
    {
        CheckNullOrEmpty(email, nameof(Email));
        CheckNullOrEmpty(pwdHash, nameof(PasswordHash));
        
        Email = email;
        PasswordHash = pwdHash;
        LastActivityDate = DateTime.UtcNow;
    }

    private User() { }

    internal void UpdateActivityDate(DateTime newActivityDate)
    {
        if (LastActivityDate > newActivityDate)
            throw new ArgumentException("New activity date cannot be in the past");
        
        LastActivityDate = newActivityDate;
    }

    internal void ChangeName(string newName)
    {
        CheckNullOrEmpty(newName, nameof(Name));
        
        newName = newName.Trim();
        
        CheckLength(newName, nameof(Name));

        Name = newName;
    }

    internal void ChangeOrganization(string newOrganization)
    {
        if (newOrganization == null)
            throw new ArgumentException("Organization cannot be null");
        
        newOrganization = newOrganization.Trim();
        
        CheckLength(newOrganization, nameof(Organization));

        Organization = newOrganization;
    }

    internal void ChangeStatus(UserStatusType newStatus)
    {
        if (!Enum.IsDefined(newStatus))
            throw new ArgumentException("Unrecognized user status");

        Status = newStatus;
    }

    private static void CheckLength(string field, string fieldName)
    {
        if (field.Length > MaxLength)
            throw new ArgumentException($"{fieldName} cannot be longer than 150 characters");
    }

    private static void CheckNullOrEmpty(string field, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(field))
            throw new ArgumentException($"{fieldName} cannot be null or empty");
    }
}