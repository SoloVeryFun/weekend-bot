using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using static System.Collections.Specialized.BitVector32;

namespace Commands
{
    // Represents possible actions for schedule commands
    public enum ScheduleAction
    {
        Undefined,
        ShowWeekend,
        Add,
        Remove,
        RemoveAll
    }

    // Response returned by command handlers
    public class ResponseType
    {
        public bool hasInvalid = false;
        public ScheduleAction Action { get; set; } //Action type
        public string Name { get; set; } = string.Empty; // Targget name
        public List<DateTime> Dates { get; set; } = new(); //Relevent dates
    }

    public static class RegexPatterns
    {
        public static readonly Regex ShowWeekend = new Regex(@"посмотреть(?:\s+выходн(ой|ые|ых))?", RegexOptions.IgnoreCase);

        public static readonly Regex AddOneDayRegex = new Regex(@"^(выходн(ой|ые)?\s+)?завтра\s+(?<name>\w+)$", RegexOptions.IgnoreCase);
        public static readonly Regex AddDaysRangeRegex = new Regex(@"^(выходн(ой|ые)?\s+)?с\s+(?<start>\d{1,2}\.\d{1,2})\s+по\s+(?<end>\d{1,2}\.\d{1,2}) (?<name>\w+)$", RegexOptions.IgnoreCase);
        public static readonly Regex AddDaysListRegex = new Regex(@"^(выходн(ой|ые)?\s+)?(?<dates>(\d{1,2}\.\d{1,2}\s+)+)(?<name>\w+)$", RegexOptions.IgnoreCase);

        public static readonly Regex CancelOneDayRegex = new Regex(@"^отмена\s+(выходн(ой|ые|ых)?\s+)?(?<date>\d{1,2}\.\d{1,2})\s+(?<name>\w+)$", RegexOptions.IgnoreCase);
        public static readonly Regex CancelDaysRangeRegex = new Regex(@"^отмена\s+(выходн(ой|ые|ых)?\s+)?с\s+(?<start>\d{1,2}\.\d{1,2})\s+по\s+(?<end>\d{1,2}\.\d{1,2})\s+(?<name>[\w-]+)$", RegexOptions.IgnoreCase);
        public static readonly Regex CancelDaysListRegex = new Regex(@"^отмена\s+(выходн(ой|ые|ых)?\s+)?(?<dates>(\d{1,2}\.\d{1,2})(\s+\d{1,2}\.\d{1,2})*)\s+(?<name>[\w-]+)$", RegexOptions.IgnoreCase);
        public static readonly Regex CancelAllDaysRegex = new Regex(@"^отмена\s+всех\s+(выходн(ых|ые)?\s+)?(?<name>[\w-]+)$", RegexOptions.IgnoreCase);
    }

    public interface ICommandHandler
    {
        public bool CanHandle(string input);
        public ResponseType Handle(string input);
    }

    public class BotCommandsOrchestrator
    {
        private readonly Commands commands = new Commands();
        private readonly List<ICommandHandler> _handlers;

        public BotCommandsOrchestrator()
        {
            // Initialize handlers for add/cancel commands
            _handlers = new List<ICommandHandler>()
            {
                new BaseCommandHandler(RegexPatterns.AddOneDayRegex, commands.AddOneDay),
                new BaseCommandHandler(RegexPatterns.AddDaysRangeRegex, commands.AddDaysRange),
                new BaseCommandHandler(RegexPatterns.AddDaysListRegex, commands.AddDaysList),

                new BaseCommandHandler(RegexPatterns.CancelOneDayRegex, commands.CancelOneDay),
                new BaseCommandHandler(RegexPatterns.CancelDaysRangeRegex, commands.CancelDaysRange),
                new BaseCommandHandler(RegexPatterns.CancelDaysListRegex, commands.CancelDaysList),
                new BaseCommandHandler(RegexPatterns.CancelAllDaysRegex, commands.CancelAllDays),

                new BaseCommandHandler(RegexPatterns.ShowWeekend, commands.ShowWeekend)
            };
        }

        // Returns the appropriate response for a given input string
        public ResponseType ResponseForBot(string input) 
        {
            foreach (var handler in _handlers) 
            {
                if (handler.CanHandle(input)) 
                {
                    return handler.Handle(input);
                }   
            }
            return new ResponseType();
        }
    }

    // Handler for commdans
    public class BaseCommandHandler: ICommandHandler
    {
        private readonly Regex _regex;
        private readonly Func<Match,ResponseType> _action;

        public BaseCommandHandler(Regex regex, Func<Match,ResponseType> action) 
        {
            _regex = regex;
            _action = action;
        }

        public bool CanHandle(string input)
        {
            return _regex.IsMatch(input);
        }

        public ResponseType Handle(string input)
        {
            var match = _regex.Match(input);
            return _action(match);
        }
    }

    //Commands class with methods for each command type
    public class Commands
    {
        public ResponseType ShowWeekend(Match match)
        {
            return new ResponseType
            {
                hasInvalid = false,
                Action = ScheduleAction.ShowWeekend,
                Name = "",
                Dates = new List<DateTime>(),
            };
        }

        public ResponseType AddOneDay(Match match) 
        {
            return CreateResponse(ScheduleAction.Add, match, m => (false, new List<DateTime> { DateTime.Today.AddDays(1) }));
        }

        public ResponseType AddDaysRange(Match match) 
        {

            return CreateResponse(ScheduleAction.Add, match, RangeCreator);
        }

        public ResponseType AddDaysList(Match match) 
        {
            return CreateResponse(ScheduleAction.Add, match, ListCreator);
        }

        public ResponseType CancelOneDay(Match match) 
        {
            return CreateResponse(ScheduleAction.Remove, match, m =>
            {
                var date = DateTime.ParseExact(m.Groups["date"].Value + "." + DateTime.Today.Year, "dd.MM.yyyy", CultureInfo.InvariantCulture);
                return (false, new List<DateTime> { date });
            });
        }

        public ResponseType CancelDaysRange(Match match) 
        {
            return CreateResponse(ScheduleAction.Remove, match, RangeCreator);
        }
        public ResponseType CancelDaysList(Match match) 
        {
            return CreateResponse(ScheduleAction.Remove, match, ListCreator);
        }
        public ResponseType CancelAllDays(Match match) 
        {
            return CreateResponse(ScheduleAction.RemoveAll, match, m => (false, new List<DateTime>()));
        }

        private ResponseType CreateResponse(ScheduleAction action, Match match, Func<Match, (bool hasInvalid, List<DateTime> Dates)> dateExtractor)
        {
            string name = match.Groups["name"].Value;
            var dates = dateExtractor(match);

            return new ResponseType
            {
                hasInvalid = dates.hasInvalid,
                Action = action,
                Name = name,
                Dates = dates.Dates,
            };
        }

        //Creators
        private (bool hasInvalid, List<DateTime> Dates) ListCreator(Match match) 
        {
            bool hasInvalid = false;

            string datesString = match.Groups["dates"].Value;

            var dateStrings = datesString.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            List<DateTime> dates = new List<DateTime>();
            foreach (var dateStr in dateStrings)
            {
                var fullDate = dateStr + "." + DateTime.Today.Year;
                if (DateTime.TryParseExact(fullDate, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                {
                    dates.Add(date);
                }
                else
                {
                    hasInvalid = true;
                    break;
                }
            }
            return (hasInvalid, dates);
        }

        private (bool hasInvalid, List<DateTime> Dates) RangeCreator(Match match) 
        {
            bool hasInvalid = false;
            var dates = new List<DateTime>();

            string startStr = match.Groups["start"].Value;
            string endStr = match.Groups["end"].Value;

            if (DateTime.TryParseExact(startStr + "." + DateTime.Today.Year, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start) &&
            DateTime.TryParseExact(endStr + "." + DateTime.Today.Year, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var end))
            {
                if (start > end)
                {
                    var temp = start;
                    start = end;
                    end = temp;
                }
                for (DateTime date = start; date <= end; date = date.AddDays(1))
                {
                    dates.Add(date);
                }
            }
            else
            {
                hasInvalid = true;
            }

            return (hasInvalid, dates);
        }
    }   
}
