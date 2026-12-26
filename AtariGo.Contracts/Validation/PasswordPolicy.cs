using System.Text;

namespace AtariGo.Contracts.Validation;

public static class PasswordPolicy
{
    public const int MinimumPasswordLength = 8;
    public const int MaximumPasswordLength = 64;

    public static bool IsValid(string? password)
    {
        return !string.IsNullOrWhiteSpace(password)
            && password.Length >= MinimumPasswordLength
            && password.Length <= MaximumPasswordLength
            && password.Any(char.IsUpper)
            && HasValidUnicode(password);
    }

    public static bool HasValidUnicode(string? password)
    {
        if (password is null)
        {
            return false;
        }
        for (int index = 0; index < password.Length;)
        {
            if (!Rune.TryGetRuneAt(password, index, out Rune character))
            {
                return false;
            }
            index += character.Utf16SequenceLength;
        }
        return true;
    }
}
