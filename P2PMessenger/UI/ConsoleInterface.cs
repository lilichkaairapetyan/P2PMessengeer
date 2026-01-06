using P2PMessenger.Core.Events;
using P2PMessenger.Core.Models;
using P2PMessenger.Managers;
using System.Net;

namespace P2PMessenger.UI;

public class ConsoleInterface : IConsoleInterface
{
    private readonly IPeerManager _peerManager;
    private readonly CommandParser _commandParser;
    private bool _isRunning;

    public ConsoleInterface(IPeerManager peerManager)
    {
        _peerManager = peerManager;
        _commandParser = new CommandParser();
        _isRunning = true;

        _peerManager.MessageReceived += HandleMessageReceived;
        _peerManager.PeerDiscovered += HandlePeerDiscovered;
    }

    public async Task RunAsync()
    {
        ShowHelpInfo();

        while (_isRunning)
        {
            try
            {
                Console.Write("> ");
                string? userInput = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(userInput))
                    continue;

                await HandleUserInputAsync(userInput);
            }
            catch (Exception exception)
            {
                ShowErrorMessage($"Произошла ошибка: {exception.Message}");
            }
        }
    }

    private async Task HandleSendCommandAsync(ParsedCommand parsedCmd)
    {
        if (parsedCmd.Arguments.Length >= 2)
        {
            string[] addrComponents = parsedCmd.Arguments[0].Split(':');
            if (addrComponents.Length == 2 &&
                IPAddress.TryParse(addrComponents[0], out IPAddress? parsedIp) &&
                int.TryParse(addrComponents[1], out int parsedPort))
            {
                string fullMessage = string.Join(" ", parsedCmd.Arguments.Skip(1));
                IPEndPoint targetEndpoint = new IPEndPoint(parsedIp, parsedPort);
                await _peerManager.SendMessageToPeerAsync(fullMessage, targetEndpoint);
                ShowMessage($"Отправлено сообщение на {targetEndpoint}");
            }
            else
            {
                ShowErrorMessage("Формат адреса неверен. Требуется: IP:Port");
            }
        }
        else
        {
            ShowErrorMessage("Неправильный синтаксис. Пример: /send IP:Port текст_сообщения");
        }
    }

    private void HandleMessageReceived(object? sender, MessageReceivedEventArgs eventArgs)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(eventArgs.Message);
        Console.ResetColor();
        Console.Write("> ");
    }

    private void HandlePeerDiscovered(object? sender, PeerDiscoveredEventArgs eventArgs)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"Найден новый участник: {eventArgs.Peer.EndPoint}");
        Console.ResetColor();
        Console.Write("> ");
    }

    public void ShowMessage(string msg)
    {
        Console.WriteLine(msg);
    }

    public void ShowErrorMessage(string errMsg)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(errMsg);
        Console.ResetColor();
    }

    public void ShowPeersList(List<PeerInfo> peerList)
    {
        Console.WriteLine($"Доступные участники ({peerList.Count}):");
        foreach (PeerInfo currentPeer in peerList)
        {
            Console.WriteLine($"  {currentPeer.EndPoint} - {currentPeer.Status} (активен: {currentPeer.LastSeen:HH:mm:ss})");
        }
    }

    private void ShowHelpInfo()
    {
        Console.WriteLine("=== P2P Messenger ===");
        Console.WriteLine("Доступные команды:");
        Console.WriteLine("  /list          - показать список участников");
        Console.WriteLine("  /send IP:Port  - передать сообщение указанному участнику");
        Console.WriteLine("  /clear         - очистить консоль");
        Console.WriteLine("  /help          - отобразить помощь");
        Console.WriteLine("  /exit          - завершить работу");
        Console.WriteLine("Обычный текст отправляется всем участникам");
        Console.WriteLine();
    }

    private async Task HandleUserInputAsync(string userInput)
    {
        ParsedCommand parsedCommand = _commandParser.Parse(userInput);

        switch (parsedCommand.Name.ToLower())
        {
            case "/exit":
                _isRunning = false;
                break;

            case "/list":
                List<PeerInfo> currentPeers = _peerManager.GetKnownPeers();
                ShowPeersList(currentPeers);
                break;

            case "/clear":
                Console.Clear();
                ShowHelpInfo();
                break;

            case "/send":
                await HandleSendCommandAsync(parsedCommand);
                break;

            case "/discover":
                Console.WriteLine("Запуск поиска участников...");
                Console.WriteLine();
                break;

            case "/help":
                ShowHelpInfo();
                break;

            default:
                await _peerManager.SendMessageToAllAsync(userInput);
                break;
        }
    }
}

