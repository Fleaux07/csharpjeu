namespace csharpjeu;

public partial class IntroPage : ContentPage
{
    private bool _finished;

    public IntroPage()
    {
        InitializeComponent();
    }

    private void OnIntroEnded(object? sender, EventArgs e) => GoToApp();

    private void OnIntroFailed(object? sender, EventArgs e) => GoToApp();

    private void OnSkipClicked(object? sender, EventArgs e) => GoToApp();

    private void GoToApp()
    {
        if (_finished)
            return;
        _finished = true;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            IntroVideo.Stop();
            IntroVideo.Handler?.DisconnectHandler();
            if (Window is not null)
                Window.Page = new AppShell();
        });
    }
}
