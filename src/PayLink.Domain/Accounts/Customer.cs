namespace PayLink.Domain.Accounts;

public sealed class Customer
{
    private Customer() { }

    public Customer(Guid id, string contactIdentifier, string displayName, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Customer ID is required.", nameof(id));
        }

        ContactIdentifier = NormalizeContact(contactIdentifier);
        DisplayName = Required(displayName, nameof(displayName), 120);
        Id = id;
        CreatedAt = createdAt;
        VerificationLevel = VerificationLevel.Basic;
        Status = AccountStatus.Active;
    }

    public Guid Id { get; private set; }
    public string ContactIdentifier { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string? PasswordHash { get; private set; }
    public string? EmailAddress { get; private set; }
    public string? PhoneNumber { get; private set; }
    public VerificationLevel VerificationLevel { get; private set; }
    public AccountStatus Status { get; private set; }
    public bool IsAgent { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? VerifiedAt { get; private set; }
    public Guid? VerifiedBy { get; private set; }
    public Wallet.Wallet? Wallet { get; private set; }

    public void UpgradeToVerified(Guid approverId, DateTimeOffset approvedAt)
    {
        if (approverId == Guid.Empty)
        {
            throw new ArgumentException("An approving administrator is required.", nameof(approverId));
        }

        if (Status != AccountStatus.Active)
        {
            throw new InvalidOperationException("A disabled account cannot be verified.");
        }

        if (VerificationLevel == VerificationLevel.Verified)
        {
            return;
        }

        VerificationLevel = VerificationLevel.Verified;
        VerifiedAt = approvedAt;
        VerifiedBy = approverId;
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash) || passwordHash.Length > 500)
        {
            throw new ArgumentException("A valid password hash is required.", nameof(passwordHash));
        }

        PasswordHash = passwordHash;
    }

    public void ChangePasswordHash(string passwordHash) => SetPasswordHash(passwordHash);

    public void SetContactDetails(string? emailAddress, string? phoneNumber)
    {
        EmailAddress = NormalizeOptional(emailAddress, 254, nameof(emailAddress));
        PhoneNumber = NormalizeOptional(phoneNumber, 32, nameof(phoneNumber));
    }

    public void SetStatus(AccountStatus status)
    {
        if (status is not (AccountStatus.Active or AccountStatus.Disabled))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        Status = status;
    }

    public void SetAgentStatus(bool isAgent)
    {
        if (Status != AccountStatus.Active && isAgent)
        {
            throw new InvalidOperationException("A disabled account cannot be assigned as an agent.");
        }

        IsAgent = isAgent;
    }

    public void UpdateProfile(string displayName, string? emailAddress, string? phoneNumber)
    {
        DisplayName = Required(displayName, nameof(displayName), 120);
        SetContactDetails(emailAddress, phoneNumber);
    }

    private static string NormalizeContact(string value)
    {
        var normalized = Required(value, nameof(value), 200).Trim().ToUpperInvariant();
        if (!normalized.Contains('@') && normalized.Length < 7)
        {
            throw new ArgumentException("Contact must be an email address or a phone number of at least 7 characters.", nameof(value));
        }

        return normalized;
    }

    private static string Required(string value, string name, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maxLength)
        {
            throw new ArgumentException($"{name} is required and must be at most {maxLength} characters.", name);
        }

        return value.Trim();
    }

    private static string? NormalizeOptional(string? value, int maxLength, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"{name} must be at most {maxLength} characters.", name);
        }

        return normalized;
    }
}
