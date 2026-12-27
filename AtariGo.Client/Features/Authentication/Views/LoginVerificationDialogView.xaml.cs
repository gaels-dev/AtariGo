using System.Windows.Controls;

namespace AtariGo.Client.Features.Authentication.Views;

public partial class LoginVerificationDialogView : UserControl
{
    public LoginVerificationDialogView()
    {
        InitializeComponent();
        VerificationCodeInput.Attach(CodeTextBox);
    }
}
