namespace PayLink.Domain.Catalog;

/// <summary>Defines a biller service, the accepted amount range, and required customer fields.</summary>
public sealed class BillerService
{
    private readonly List<BillerServiceField> _requiredFields = [];

    private BillerService() { }

    /// <summary>Creates an active service after validating its identity and amount range.</summary>
    /// <param name="id">Stable service identifier.</param>
    /// <param name="code">Unique service code within its biller.</param>
    /// <param name="name">Customer-facing name.</param>
    /// <param name="category">Service category.</param>
    /// <param name="amountMode">How the payable principal is determined.</param>
    /// <param name="minimumAmount">Minimum payable principal in EGP.</param>
    /// <param name="maximumAmount">Maximum payable principal in EGP.</param>
    /// <param name="requiredFields">Required customer input field definitions.</param>
    /// <returns>The service definition.</returns>
    public BillerService(Guid id, string code, string name, string category, string amountMode, decimal minimumAmount, decimal maximumAmount, IEnumerable<BillerServiceField> requiredFields)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Service id is required.", nameof(id));
        }

        Id = id;
        Code = Required(code, nameof(code), 40).ToUpperInvariant();
        Name = Required(name, nameof(name), 100);
        Category = Required(category, nameof(category), 15);
        AmountMode = Required(amountMode, nameof(amountMode), 15);
        ValidateRange(minimumAmount, maximumAmount);
        MinimumAmount = minimumAmount;
        MaximumAmount = maximumAmount;
        IsActive = true;
        foreach (var field in requiredFields ?? throw new ArgumentNullException(nameof(requiredFields)))
        {
            field.AssignService(Id);
            AddRequiredField(field);
        }
    }

    /// <summary>Gets the stable service identifier.</summary>
    public Guid Id { get; private set; }
    /// <summary>Gets the owning biller's stable identifier.</summary>
    public Guid BillerId { get; private set; }
    /// <summary>Gets the biller-scoped service code.</summary>
    public string Code { get; private set; } = string.Empty;
    /// <summary>Gets the customer-facing name.</summary>
    public string Name { get; private set; } = string.Empty;
    /// <summary>Gets the service category.</summary>
    public string Category { get; private set; } = string.Empty;
    /// <summary>Gets how the bill amount is selected.</summary>
    public string AmountMode { get; private set; } = string.Empty;
    /// <summary>Gets the minimum principal in EGP.</summary>
    public decimal MinimumAmount { get; private set; }
    /// <summary>Gets the maximum principal in EGP.</summary>
    public decimal MaximumAmount { get; private set; }
    /// <summary>Gets whether customers can start new operations for this service.</summary>
    public bool IsActive { get; private set; }
    /// <summary>Gets the service's required input definitions.</summary>
    public IReadOnlyCollection<BillerServiceField> RequiredFields => _requiredFields.AsReadOnly();

    /// <summary>Updates service details while preserving identity and code.</summary>
    /// <param name="name">New display name.</param>
    /// <param name="category">New category.</param>
    /// <param name="amountMode">New amount mode.</param>
    /// <param name="minimumAmount">New minimum EGP amount.</param>
    /// <param name="maximumAmount">New maximum EGP amount.</param>
    public void Update(string name, string category, string amountMode, decimal minimumAmount, decimal maximumAmount)
    {
        ValidateRange(minimumAmount, maximumAmount);
        Name = Required(name, nameof(name), 100);
        Category = Required(category, nameof(category), 15);
        AmountMode = Required(amountMode, nameof(amountMode), 15);
        MinimumAmount = minimumAmount;
        MaximumAmount = maximumAmount;
    }

    /// <summary>Replaces the required input definitions.</summary>
    /// <param name="fields">New field definitions.</param>
    public void ReplaceRequiredFields(IEnumerable<BillerServiceField> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        _requiredFields.Clear();
        foreach (var field in fields)
        {
            AddRequiredField(field);
        }
    }

    /// <summary>Disables the service for new inquiries and payments.</summary>
    public void Disable() => IsActive = false;
    /// <summary>Re-enables the service for new inquiries and payments.</summary>
    public void Enable() => IsActive = true;

    internal void AssignBiller(Guid billerId)
    {
        if (billerId == Guid.Empty)
        {
            throw new ArgumentException("Owning biller id is required.", nameof(billerId));
        }

        if (BillerId != Guid.Empty && BillerId != billerId)
        {
            throw new InvalidOperationException("A service cannot be moved to another biller.");
        }

        BillerId = billerId;
    }

    /// <summary>Checks required values and configured field validation patterns.</summary>
    /// <param name="values">Customer supplied values keyed by field key.</param>
    /// <returns>The first validation reason, or null when valid.</returns>
    public string? ValidateCustomerInputs(IReadOnlyDictionary<string, string?> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        foreach (var field in _requiredFields)
        {
            if (!values.TryGetValue(field.Key, out var value) || string.IsNullOrWhiteSpace(value))
            {
                if (!field.IsRequired)
                {
                    continue;
                }

                return $"Missing required field: {field.DisplayName}.";
            }
            if (!field.IsValid(value))
            {
                return $"Invalid value for field: {field.DisplayName}.";
            }
        }
        return null;
    }

    private void AddRequiredField(BillerServiceField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (_requiredFields.Any(x => string.Equals(x.Key, field.Key, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("Required field keys must be unique within a service.", nameof(field));
        }

        field.AssignService(Id);
        _requiredFields.Add(field);
    }

    private static void ValidateRange(decimal minimumAmount, decimal maximumAmount)
    {
        if (minimumAmount < 0m || decimal.Round(minimumAmount, 2) != minimumAmount)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumAmount), "Minimum amount must be a non-negative EGP amount with at most two decimal places.");
        }

        if (maximumAmount <= minimumAmount || decimal.Round(maximumAmount, 2) != maximumAmount)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumAmount), "Maximum amount must exceed the minimum and have at most two decimal places.");
        }
    }

    private static string Required(string value, string parameter, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maxLength)
        {
            throw new ArgumentException($"{parameter} is required and must not exceed {maxLength} characters.", parameter);
        }

        return value.Trim();
    }
}

/// <summary>Describes one customer input accepted by a biller service.</summary>
public sealed class BillerServiceField
{
    private static readonly TimeSpan PatternValidationTimeout = TimeSpan.FromSeconds(1);
    private BillerServiceField() { }

    /// <summary>Creates a validated input definition.</summary>
    /// <param name="id">Stable field identifier.</param>
    /// <param name="key">Request key used by integration adapters.</param>
    /// <param name="displayName">Customer-facing field label.</param>
    /// <param name="dataType">Expected input data type.</param>
    /// <param name="isRequired">Whether a value must be supplied.</param>
    /// <param name="validationPattern">Optional regular expression for value validation.</param>
    /// <param name="sortOrder">Display order.</param>
    public BillerServiceField(Guid id, string key, string displayName, string dataType, bool isRequired = true, string? validationPattern = null, int sortOrder = 0)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Field id is required.", nameof(id));
        }

        Id = id;
        Key = Required(key, nameof(key), 40);
        DisplayName = Required(displayName, nameof(displayName), 100);
        DataType = Required(dataType, nameof(dataType), 15);
        if (validationPattern is { Length: > 200 })
        {
            throw new ArgumentOutOfRangeException(nameof(validationPattern));
        }

        if (validationPattern is not null)
        {
            try
            {
                _ = System.Text.RegularExpressions.Regex.IsMatch(
                    string.Empty,
                    validationPattern,
                    System.Text.RegularExpressions.RegexOptions.CultureInvariant,
                    PatternValidationTimeout);
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException(
                    "Field validation pattern must be a valid regular expression.",
                    nameof(validationPattern),
                    exception);
            }
        }
        if (sortOrder is < 0 or > 255)
        {
            throw new ArgumentOutOfRangeException(nameof(sortOrder));
        }

        IsRequired = isRequired;
        ValidationPattern = validationPattern;
        SortOrder = sortOrder;
    }

    /// <summary>Gets the stable field identifier.</summary>
    public Guid Id { get; private set; }
    /// <summary>Gets the owning service's stable identifier.</summary>
    public Guid ServiceId { get; private set; }
    /// <summary>Gets the key expected in service input.</summary>
    public string Key { get; private set; } = string.Empty;
    /// <summary>Gets the customer-facing label.</summary>
    public string DisplayName { get; private set; } = string.Empty;
    /// <summary>Gets the expected data type.</summary>
    public string DataType { get; private set; } = string.Empty;
    /// <summary>Gets whether a value is mandatory.</summary>
    public bool IsRequired { get; private set; }
    /// <summary>Gets an optional validation regular expression.</summary>
    public string? ValidationPattern { get; private set; }
    /// <summary>Gets the field order in the customer form.</summary>
    public int SortOrder { get; private set; }

    /// <summary>Validates a non-empty field value against its configured pattern.</summary>
    /// <param name="value">Customer supplied value.</param>
    /// <returns>True if the value satisfies this field definition.</returns>
    public bool IsValid(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return !IsRequired;
        }

        if (ValidationPattern is null)
        {
            return true;
        }

        try
        {
            return System.Text.RegularExpressions.Regex.IsMatch(
                value,
                ValidationPattern,
                System.Text.RegularExpressions.RegexOptions.CultureInvariant,
                PatternValidationTimeout);
        }
        catch (System.Text.RegularExpressions.RegexMatchTimeoutException)
        {
            return false;
        }
    }

    internal void AssignService(Guid serviceId)
    {
        if (serviceId == Guid.Empty)
        {
            throw new ArgumentException("Owning service id is required.", nameof(serviceId));
        }

        if (ServiceId != Guid.Empty && ServiceId != serviceId)
        {
            throw new InvalidOperationException("A field cannot be moved to another service.");
        }

        ServiceId = serviceId;
    }

    private static string Required(string value, string parameter, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maxLength)
        {
            throw new ArgumentException($"{parameter} is required and must not exceed {maxLength} characters.", parameter);
        }

        return value.Trim();
    }
}
