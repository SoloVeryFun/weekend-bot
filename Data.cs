using Commands;
using Newtonsoft.Json;
using System.Text;

namespace UserData
{   
    public class ScheduleStorage
    {
        private const string FilePath = "data.json";

        private Dictionary<DateTime, List<string>> schedule;

        public ScheduleStorage()
        {
            var emptySchedule = new Dictionary<DateTime, List<string>>();

            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                schedule = JsonConvert.DeserializeObject<Dictionary<DateTime, List<string>>>(json) ?? emptySchedule;
            }
            else
            {
                schedule = emptySchedule;
            }
        }

        public (bool HasInappropriateDate, bool LimitedOut) Add(ResponseType response)
        {
            string name = response.Name;
            bool hasInappropriateDate = false;
            bool limitedOut = false;

            DateTime today = DateTime.Today;

            foreach (var date in response.Dates)
            {
                if (date < today || date > today.AddDays(30))
                {
                    hasInappropriateDate = true;
                    continue;
                }

                if (!schedule.TryGetValue(date, out var namelist))
                {
                    namelist = new List<string>();
                    schedule[date] = namelist;
                }

                int limit = date.DayOfWeek switch
                {
                    DayOfWeek.Saturday or DayOfWeek.Sunday => 3,
                    _ => 2
                };

                if (namelist.Count < limit)
                {
                    namelist.Add(name);
                }
                else
                {
                    limitedOut = true;
                }
            }

            return (hasInappropriateDate, limitedOut);
        }

        public void Remove(ResponseType response)
        {
            string name = response.Name;

            foreach (var date in response.Dates)
            {
                if (schedule.TryGetValue(date, out var namelist))
                {
                    namelist.Remove(name);
                    if (namelist.Count == 0)
                    {
                        schedule.Remove(date);
                    }
                }
            }
        }
        public void RemoveAll(ResponseType response)
        {
            string name = response.Name;

            foreach (var key in schedule.Keys.ToList())
            {
                schedule[key].Remove(name);

                if (schedule[key].Count == 0)
                {
                    schedule.Remove(key);
                }
            }
        }

        public string ShowWeekend(ResponseType response)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Вот список ваших выходны на ближайшие 30 дня 😍");

            DateTime today = DateTime.Today;

            var pastDates = schedule.Keys.Where(date => date < today).ToList();
            foreach (var date in pastDates)
            {
                schedule.Remove(date);
            }

            for (int i = 0; i < 30; i++)
            {
                DateTime date = DateTime.Today.AddDays(i);

                var namesList = schedule.ContainsKey(date) ? schedule[date] : new List<string>();

                string dateStr = date.ToString("dddd dd.MM.yyyy");
                string names = namesList.Count > 0 ? string.Join(", ", namesList) : "Никто";

                int limit = date.DayOfWeek switch
                {
                    DayOfWeek.Saturday or DayOfWeek.Sunday => 3,
                    _ => 2
                };

                string check = namesList.Count >= limit ? "❌" : "✅";

                sb.AppendLine($"{dateStr} — {names} {check}");
            }

            return sb.ToString();
        }

        public bool SaveToFile()
        {
            try
            {
                string json = JsonConvert.SerializeObject(schedule, Formatting.Indented);
                File.WriteAllText(FilePath, json);

                return true;
            }
            catch
            {
                return false; 
            }
        }
    }
}
