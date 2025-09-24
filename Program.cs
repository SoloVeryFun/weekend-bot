using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

using UserData;
using Commands;

var schedule = new UserData.ScheduleStorage();
var command = new Commands.BotCommandsOrchestrator();

var ActionsAndText = new Dictionary<ScheduleAction, Func<ResponseType, string>>
{
    [ScheduleAction.ShowWeekend] = r => schedule.ShowWeekend(r),
    [ScheduleAction.Add] = r => {
        var(HasInappropriateDate, LimitedOut) = schedule.Add(r);
        return LimitedOut ?
            "Выбранный(е) день(дни) уже забронирован(ы), но я тебя добавил туда, где было свободное место 😋"
            : HasInappropriateDate
                ? "Отмеченные выходные добавлены в списка😊, но там было неподходящие даты, я их пропустил)"
                : "Отмеченные выходные добавлены в списка 😊";
    },
    [ScheduleAction.Remove] = r => { schedule.Remove(r); return "Отмеченные выходные удалены из списка 😁"; },
    [ScheduleAction.RemoveAll] = r => { schedule.RemoveAll(r); return "Все выходные удалены из списка 😉"; },
    [ScheduleAction.Undefined] = r => "У вас отпечаток и я не могу понять команду(😥"
};

using var cts = new CancellationTokenSource();
var bot = new TelegramBotClient("YOUT_TELEGRAM_BOT_API", cancellationToken: cts.Token);
var me = await bot.GetMe();
bot.OnMessage += OnMessage;

Console.WriteLine($"@{me.Username} is running... Press Enter to terminate");
Console.ReadLine();
cts.Cancel();

async Task OnMessage(Message message, UpdateType type)
{
    if (message.Text is not null && message.From is not null)
    {
        string messagetext = message.Text;
        ChatId chatId = message.Chat.Id;
        int messageId = message.MessageId;
        long userId = message.From.Id;

        var chatType = message.Chat.Type;

        if (chatType != ChatType.Group && chatType != ChatType.Supergroup)
            return;

        var chatMember = await bot.GetChatMember(chatId, userId);

        if(chatMember.IsAdmin) Console.WriteLine(userId);

        if (messagetext == "/start")
        {
            await sendMessageToChat(chatId, "Приветствую, Я в рабочем состояние!!", messageId);
            return;
        }

        var response = command.ResponseForBot(messagetext);
        string responseMessage = "";

        if (response.hasInvalid)
        {
            responseMessage = "Ты чего😅, таких дней в год ведь нету";
            return;
        }

        responseMessage = ActionsAndText[response.Action](response);

        if (!string.IsNullOrEmpty(responseMessage))
        {
            if (!schedule.SaveToFile())
                responseMessage = "Не получилось сохранить файл🥺, попробуйте еще раз";
        }

        await sendMessageToChat(chatId, responseMessage, messageId);
    }
}

async Task sendMessageToChat(ChatId chatId, string text, int meassageId)
{
    await bot.SendMessage(chatId, text,
                replyParameters: meassageId
            );
}
