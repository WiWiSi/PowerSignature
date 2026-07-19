namespace PowerSignature.Application.Exceptions;

public sealed class AccountBlockedException : Exception
{
    public AccountBlockedException() : base("Учетная запись заблокирована.")
    {
    }
}
