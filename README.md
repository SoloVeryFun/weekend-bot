Weekend Bot

A Telegram bot for managing time-off / days off in group chats. The bot allows group members to add, remove, and view days off easily.

⚠️ Important: The bot works only in group chats (except admins).

Features

Add days off for yourself or others

Remove days off

View scheduled days off

Automatic validation of dates and limits

Built With NuGet

Telegram.Bot
Newtonsoft.Json

Usage

🟢 Adding Days Off

You can add days off using different formats:

'выходной завтра Ivan' — single day off tomorrow

'выходной с 16.08 по 25.08 Ivan' or 'выходные с 16.08 по 25.08 Ivan' — range of dates

'16.08 17.08 Ivan' — list of dates

You can also omit the word 'выходной' and just write the dates and name — e.g., '16.08 17.08 Ivan'

🔴 Removing Days Off

'отмена 16.08 Ivan' — remove a single date

'отмена выходных 16.08 17.08 Ivan' — remove multiple dates

'отмена выходных с 16.08 по 25.08 Ivan' — remove a range

'отмена всех выходных Ivan' — remove all days off for the person

📄 Viewing Days Off

'показать выходные' — show all scheduled days off

ℹ️ Limitations

Weekdays: maximum 2 people per day

Weekends: maximum 3 people per day

Days off can only be taken in the current year

Only the next 30 days are available for scheduling

Bot works only in group chats