namespace c___Api_Example.Application.Dtos;

public sealed class InternalUserAccessDto
{
    public int Id { get; init; }
    public string Nome { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public bool Active { get; init; }
    public bool AlarmAuth { get; init; }
}
