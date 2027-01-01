using AtariGo.Server.Features.Authentication.Application;

namespace AtariGo.Server.Tests.Features.Authentication.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class RegistrationValidatorTests
{
    [TestMethod]
    public void IsValid_ValidAccount_AcceptsRegistration()
    {
        RegisterAccountCommand command = ValidCommand();

        bool valid = new RegistrationValidator().IsValid(command);

        Assert.IsTrue(valid);
    }

    [TestMethod]
    [DataRow("plain text")]
    [DataRow("")]
    public void IsValid_InvalidEmail_RejectsRegistration(string email)
    {
        RegisterAccountCommand command = ValidCommand() with { Email = email };

        bool valid = new RegistrationValidator().IsValid(command);

        Assert.IsFalse(valid);
    }

    [TestMethod]
    [DataRow("Guest")]
    [DataRow("Player One")]
    public void IsValid_InvalidUserName_RejectsRegistration(string userName)
    {
        RegisterAccountCommand command = ValidCommand() with { UserName = userName };

        bool valid = new RegistrationValidator().IsValid(command);

        Assert.IsFalse(valid);
    }

    [TestMethod]
    [DataRow("lowercase", "lowercase")]
    [DataRow("ValidPassword", "validPassword")]
    [DataRow(" ValidPassword ", "ValidPassword")]
    public void IsValid_InvalidPasswordOrConfirmation_RejectsRegistration(
        string password, string confirmation)
    {
        RegisterAccountCommand command = ValidCommand() with
        {
            Password = password,
            PasswordConfirmation = confirmation
        };

        bool valid = new RegistrationValidator().IsValid(command);

        Assert.IsFalse(valid);
    }

    private static RegisterAccountCommand ValidCommand()
    {
        return new RegisterAccountCommand
        {
            UserName = "Player",
            Email = "player@example.com",
            Password = "ValidPassword",
            PasswordConfirmation = "ValidPassword"
        };
    }
}
