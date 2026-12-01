using System.Collections.ObjectModel;
using DotAndGame.Services;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpChatClient _client = new();

    public ObservableCollection<string> Messages { get; }
        = new();

    public MainPage()
    {
        InitializeComponent();

        MessagesCollectionView.ItemsSource = Messages;

        _client.MessageReceived += OnMessageReceived;
        _client.ConnectionLost += OnConnectionLost;
    }

    private async void ConnectButton_Clicked(
        object sender,
        EventArgs e)
    {
        string userName =
            UserNameEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(userName))
        {
            await DisplayAlertAsync(
                "Ошибка",
                "Введите имя пользователя.",
                "ОК");

            return;
        }

        ConnectButton.IsEnabled = false;

        try
        {
            await _client.ConnectAsync(
                "127.0.0.1",
                8888,
                userName);

            UserNameLabel.Text =
                $"Пользователь: {userName}";

            Messages.Clear();

            LoginLayout.IsVisible = false;
            ChatLayout.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Ошибка подключения",
                "Не удалось подключиться к серверу.\n" + ex.Message,
                "ОК");
        }
        finally
        {
            ConnectButton.IsEnabled = true;
        }
    }

    private async void SendButton_Clicked(
        object sender,
        EventArgs e)
    {
        string message =
            MessageEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(message))
            return;

        try
        {
            await _client.SendMessageAsync(message);

            Messages.Add($"Вы: {message}");

            MessagesCollectionView.ScrollTo(
                Messages.Count - 1,
                position: ScrollToPosition.End,
                animate: true);

            MessageEntry.Text = string.Empty;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Ошибка отправки",
                "Не удалось отправить сообщение.\n" + ex.Message,
                "ОК");
        }
    }

    private void OnMessageReceived(string message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Messages.Add(message);

            if (Messages.Count > 0)
            {
                MessagesCollectionView.ScrollTo(
                    Messages.Count - 1,
                    position: ScrollToPosition.End,
                    animate: true);
            }
        });
    }

    private void OnConnectionLost()
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            ChatLayout.IsVisible = false;
            LoginLayout.IsVisible = true;

            await DisplayAlertAsync(
                "Соединение потеряно",
                "Связь с сервером была прервана.",
                "ОК");
        });
    }

    private async void DisconnectButton_Clicked(
        object sender,
        EventArgs e)
    {
        _client.Dispose();

        ChatLayout.IsVisible = false;
        LoginLayout.IsVisible = true;

        UserNameEntry.Text = string.Empty;
        MessageEntry.Text = string.Empty;

        Messages.Clear();

        await DisplayAlertAsync(
            "Отключение",
            "Вы отключились от чата.",
            "ОК");
    }
}
