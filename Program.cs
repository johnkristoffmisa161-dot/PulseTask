using System;
using System.Collections.Generic;
using System.IO;
using Spectre.Console;

namespace PulseTask
{

    class TaskItem
    {
        public string Title;
        public string Subject;
        public string Category;
        public DateTime DueDate;
        public int Priority;
        public bool IsFinished;
        public bool IsActivity;
        public bool IsMissed;
        public string Period = "";   // students: "1st Semester 2026-2027", workers: "December 2026"


        public static string[] ActivityTypes = { "Academic", "Team Building", "Leisure" };
        public static string[] ActivityColors = { "deepskyblue1", "orange1", "violet" };

        public TaskItem(string title, string subject, string category, DateTime dueDate, int priority)
        {
            Title = title;
            Subject = subject;
            Category = category;
            DueDate = dueDate;
            Priority = priority;
            IsFinished = false;
        }

        public int DaysLeft()
        {
            return (DueDate.Date - DateTime.Today).Days;
        }

        public const int LateDays = 7;

        // Finished     = done
        // Not finished = not done, deadline not passed yet
        // Late         = not done, 1 to 7 days past the deadline
        // Overdue      = not done, more than 7 days past the deadline
        // Tasks:      Finished / Missed / Not finished / Late / Overdue
        // Activities: Done / Upcoming / Missed
        public string GetStatus()
        {
            if (IsActivity)
            {
                if (IsFinished)
                {
                    return "Done";
                }
                if (DaysLeft() >= 0)
                {
                    return "Upcoming";
                }
                return "Missed";
            }

            if (IsFinished)
            {
                return "Finished";
            }
            if (IsMissed)
            {
                return "Missed";
            }
            if (DaysLeft() < -LateDays)
            {
                return "Overdue";
            }
            if (DaysLeft() < 0)
            {
                return "Late";
            }
            return "Not finished";
        }

        // A working student's work task (its subject starts with "Work: ")
        public bool IsWorkTask()
        {
            return !IsActivity && Subject.StartsWith("Work: ");
        }

        public bool IsDueSoon()
        {
            return !IsFinished && !IsMissed && DaysLeft() >= 0 && DaysLeft() <= 3;
        }

        // Turns a period into a number that sorts by time (year * 100 + month):
        //   "1st Semester 2026-2027" -> 202608 (starts in August)
        //   "2nd Semester 2026-2027" -> 202701 (starts in January)
        //   "Summer 2026-2027"       -> 202706 (starts in June)
        //   "December 2026"          -> 202612
        // A task with no period gets 0, so it is listed first.
        public static int PeriodKey(string period)
        {
            try
            {
                string[] w = period.Split(' ');
                if (period.StartsWith("1st") || period.StartsWith("2nd") || period.StartsWith("Summer"))
                {
                    int start = int.Parse(w[w.Length - 1].Split('-')[0]);
                    if (period.StartsWith("1st")) return start * 100 + 8;
                    if (period.StartsWith("2nd")) return (start + 1) * 100 + 1;
                    return (start + 1) * 100 + 6;
                }

                int month = Array.IndexOf(Input.Months, w[0]) + 1;
                if (month > 0) return int.Parse(w[1]) * 100 + month;
            }
            catch (Exception)
            {
                // not a period we know, e.g. an empty one
            }
            return 0;
        }

        // The month and year of a date, e.g. Dec 25, 2026 -> "December 2026"
        public static string MonthPeriod(DateTime date)
        {
            return Input.Months[date.Month - 1] + " " + date.Year;
        }

        // The semester a date falls in: Aug-Dec = 1st, Jan-May = 2nd, Jun-Jul = Summer
        public static string SemesterOf(DateTime date)
        {
            int y = date.Year;
            if (date.Month >= 8) return "1st Semester " + y + "-" + (y + 1);
            if (date.Month <= 5) return "2nd Semester " + (y - 1) + "-" + y;
            return "Summer " + (y - 1) + "-" + y;
        }

        public static bool IsSemester(string period)
        {
            return period.StartsWith("1st Semester") || period.StartsWith("2nd Semester") || period.StartsWith("Summer");
        }

        // The year a period is listed under: "December 2026" -> 2026,
        // "1st Semester 2026-2027" -> 2026 (starts in August), "2nd Semester 2026-2027" -> 2027
        public static string PeriodYear(string period)
        {
            int key = PeriodKey(period);
            if (key == 0) return "No date";
            return (key / 100).ToString();
        }

        // Bubble sort a list of periods by time, oldest first
        public static void SortPeriods(List<string> list)
        {
            for (int i = 0; i < list.Count - 1; i++)
            {
                for (int j = 0; j < list.Count - i - 1; j++)
                {
                    if (PeriodKey(list[j]) > PeriodKey(list[j + 1]))
                    {
                        string temp = list[j];
                        list[j] = list[j + 1];
                        list[j + 1] = temp;
                    }
                }
            }
        }

        // Short name for chart labels: "1st Sem 2026-27", "Summer 2026-27", "Dec 2026"
        public static string ShortPeriod(string period)
        {
            if (period == "") return "No period";

            string[] w = period.Replace("Semester", "Sem").Split(' ');
            string last = w[w.Length - 1];
            if (last.Length == 9 && last[4] == '-') w[w.Length - 1] = last.Substring(0, 5) + last.Substring(7);
            else if (w.Length == 2 && w[0].Length > 3) w[0] = w[0].Substring(0, 3);
            return string.Join(" ", w);
        }
    }

    class TaskManager
    {
        public List<TaskItem> Tasks = new List<TaskItem>();

        bool ShouldSwap(TaskItem a, TaskItem b)
        {

            bool aClosed = a.IsFinished || a.IsMissed;
            bool bClosed = b.IsFinished || b.IsMissed;
            if (aClosed != bClosed)
            {
                return aClosed;
            }
            if (a.Priority != b.Priority)
            {
                return a.Priority > b.Priority;
            }
            return a.DueDate > b.DueDate;
        }

        public void Sort()
        {
            for (int i = 0; i < Tasks.Count - 1; i++)
            {
                for (int j = 0; j < Tasks.Count - i - 1; j++)
                {
                    if (ShouldSwap(Tasks[j], Tasks[j + 1]))
                    {
                        TaskItem temp = Tasks[j];
                        Tasks[j] = Tasks[j + 1];
                        Tasks[j + 1] = temp;
                    }
                }
            }
        }

        static string Paint(string text, string color)
        {
            return "[" + color + "]" + Markup.Escape(text) + "[/]";
        }

        // subjectLabel lets workers see "Project" instead of "Subject",
        // periodLabel is "Semester" for students and "Month" for workers
        public void ViewTaskList(string subjectLabel = "Subject", string periodLabel = "Period", bool showKey = true)
        {
            Console.WriteLine();
            if (Tasks.Count == 0)
            {
                Console.WriteLine("Your list is empty. Add your first task or activity!");
                return;
            }

            Table table = new Table();
            table.Border(TableBorder.Square);

            table.AddColumn("No.");
            table.AddColumn("Priority");
            table.AddColumn("Type");
            table.AddColumn("Title");
            table.AddColumn(Markup.Escape(subjectLabel));
            table.AddColumn(Markup.Escape(periodLabel));
            table.AddColumn("Category");
            table.AddColumn("Date");
            table.AddColumn("Status");

            for (int i = 0; i < Tasks.Count; i++)
            {
                TaskItem t = Tasks[i];
                string status = t.GetStatus();

                string color = "default";
                if (status == "Overdue")
                {
                    color = "red";
                }
                else if (status == "Late")
                {
                    color = "yellow";
                }
                else if (status == "Finished" || status == "Done")
                {
                    color = "green";
                }
                else if (status == "Missed")
                {
                    color = "grey";
                }

                string type = "Task";
                string typeColor = "default";
                if (t.IsActivity)
                {
                    type = "Activity";
                    int k = Array.IndexOf(TaskItem.ActivityTypes, t.Category);
                    if (k != -1) typeColor = TaskItem.ActivityColors[k];
                }

                table.AddRow(
                    Paint((i + 1).ToString(), color),
                    Paint(t.Priority.ToString(), color),
                    Paint(type, typeColor),
                    Paint(t.Title, color),
                    Paint(t.Subject, color),
                    Paint(t.Period == "" ? "-" : t.Period, color),
                    Paint(t.Category, t.IsActivity ? typeColor : color),
                    Paint(t.DueDate.ToString("MMM dd, yyyy"), color),
                    Paint(t.IsDueSoon() ? status + " (due soon)" : status, color)
                );
            }

            AnsiConsole.Write(table);
            if (showKey) ShowKey();
        }

        // What the colours mean
        public static void ShowKey()
        {
            Console.WriteLine("Priority 1 = do first, 10 = do last. Green = finished/done, Yellow = late (1-" + TaskItem.LateDays + " days), Red = overdue, Grey = missed.");
            AnsiConsole.MarkupLine("Activities: [deepskyblue1]Academic[/], [orange1]Team Building[/], [violet]Leisure[/].");
        }

        // ---------- grouped by year and semester / month ----------
        // The semesters / months in this list, oldest first
        public List<string> PeriodsInOrder()
        {
            List<string> list = new List<string>();
            foreach (TaskItem t in Tasks)
            {
                if (!list.Contains(t.Period)) list.Add(t.Period);
            }
            TaskItem.SortPeriods(list);
            return list;
        }

        // Only the tasks of one semester / month
        public TaskManager OnePeriod(string period)
        {
            TaskManager one = new TaskManager();
            foreach (TaskItem t in Tasks)
            {
                if (t.Period == period) one.Tasks.Add(t);
            }
            return one;
        }

        // Heading for a year, e.g. "  2026  "
        public static void YearHeading(string year)
        {
            Console.WriteLine();
            AnsiConsole.MarkupLine("[bold black on aqua]  " + Markup.Escape(year) + "  [/]");
        }

        // The list split into semesters / months, oldest first, under a heading for each year:
        //   2026   November 2026 (table)   December 2026 (table)
        //   2027   January 2027 (table) ...
        public void ViewByPeriod(string subjectLabel = "Subject", string periodColumn = "Period")
        {
            Console.WriteLine();
            if (Tasks.Count == 0)
            {
                Console.WriteLine("Your list is empty. Add your first task or activity!");
                return;
            }

            string lastYear = "";
            foreach (string period in PeriodsInOrder())
            {
                string year = TaskItem.PeriodYear(period);
                if (year != lastYear)
                {
                    YearHeading(year);
                    lastYear = year;
                }

                TaskManager one = OnePeriod(period);
                Console.WriteLine();
                AnsiConsole.MarkupLine("[bold]" + Markup.Escape(period == "" ? "(no period)" : period) + "[/]  [grey](" + one.Tasks.Count + ")[/]");
                one.ViewTaskList(subjectLabel, periodColumn, false);
            }
            ShowKey();
        }

        // ---------- search ----------
        // A task matches when EVERY word typed appears somewhere in it
        // (title, subject, category, task/activity, status, or date like "december 2026").
        static bool Matches(TaskItem t, string[] words)
        {
            string kind = "task";
            if (t.IsActivity) kind = "activity";

            string text = (t.Title + " " + t.Subject + " " + t.Period + " " + t.Category + " " + kind + " " + t.GetStatus() + " " +
                           t.DueDate.ToString("MMMM dd yyyy") + " " + t.DueDate.ToString("MMM") + " " +
                           t.DueDate.ToString("yyyy-MM-dd")).ToLower();

            foreach (string w in words)
            {
                if (!text.Contains(w)) return false;
            }
            return true;
        }

        public void Search(string keyword, string subjectLabel, string periodLabel = "Period")
        {
            string[] words = keyword.ToLower().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            TaskManager results = new TaskManager();
            foreach (TaskItem t in Tasks)
            {
                if (Matches(t, words)) results.Tasks.Add(t);
            }

            Console.WriteLine();
            if (results.Tasks.Count == 0)
            {
                Console.WriteLine("No results for \"" + keyword + "\". Try a shorter or different word.");
                return;
            }

            Console.WriteLine(results.Tasks.Count + " result(s) for \"" + keyword + "\":");
            results.ViewTaskList(subjectLabel, periodLabel);
        }

        // Bar chart of the tasks only: Finished / Not finished / Late / Overdue / Missed
        // ---------- parts of the list ----------
        // which = "tasks" (no activities), "school", "work" or "activities".
        // Working students' work tasks have a subject that starts with "Work: ".
        public TaskManager Part(string which)
        {
            TaskManager part = new TaskManager();
            foreach (TaskItem t in Tasks)
            {
                bool isWork = t.IsWorkTask();
                bool keep;
                if (which == "activities") keep = t.IsActivity;
                else if (which == "school") keep = !t.IsActivity && !isWork;
                else if (which == "work") keep = isWork;
                else keep = !t.IsActivity;

                if (keep) part.Tasks.Add(t);
            }
            return part;
        }

        // heading = title above the chart, xTitle = name under the x-axis (e.g. "1st Semester 2026-2027")
        public void ShowTaskChart(string heading = "Task Progress Bar Chart", string xTitle = "")
        {
            string[] labels = { "Finished", "Not finished", "Late", "Overdue", "Missed" };
            string[] colors = { "green", "dodgerblue1", "yellow", "red", "grey" };
            int[] values = new int[labels.Length];

            foreach (TaskItem t in Tasks)
            {
                if (t.IsActivity) continue;

                string status = t.GetStatus();
                for (int i = 0; i < labels.Length; i++)
                {
                    if (status == labels[i]) values[i]++;
                }
            }

            Console.WriteLine();
            AnsiConsole.Write(new Rule("[yellow]" + Markup.Escape(heading) + "[/]"));
            DrawBarChart(values, labels, colors, "Number of tasks", xTitle);
        }

        // Bar chart of the extracurricular activities only: Academic / Team Building / Leisure
        public void ShowActivityChart(string heading = "Extracurricular Activities by Type", string xTitle = "")
        {
            int[] activityCounts = new int[TaskItem.ActivityTypes.Length];
            int activityTotal = 0;

            foreach (TaskItem t in Tasks)
            {
                if (!t.IsActivity) continue;

                int k = Array.IndexOf(TaskItem.ActivityTypes, t.Category);
                if (k != -1)
                {
                    activityCounts[k]++;
                    activityTotal++;
                }
            }

            Console.WriteLine();
            AnsiConsole.Write(new Rule("[yellow]" + Markup.Escape(heading) + "[/]"));
            if (activityTotal == 0)
            {
                Console.WriteLine("No activities yet.");
            }
            else
            {
                DrawBarChart(activityCounts, TaskItem.ActivityTypes, TaskItem.ActivityColors, "Number of activities", xTitle);
            }
        }

        // Progress per semester (students) or per month (workers), from the Period saved with each task.
        // periodLabel names the column ("Semester", "Month"); who is added to the heading (e.g. "Students").
        // When subjectLabel is given, each period's tasks are listed under the chart.
        public void ShowPeriodChart(string periodLabel = "Period", string who = "", string subjectLabel = "")
        {
            string[] labels = { "Finished", "Not finished", "Late", "Overdue", "Missed" };
            string[] colors = { "green", "dodgerblue1", "yellow", "red", "grey" };

            // 1) Find every period and count the statuses of its tasks
            List<string> periods = new List<string>();
            List<int[]> counts = new List<int[]>();
            List<int> activities = new List<int>();

            foreach (TaskItem t in Tasks)
            {
                int p = periods.IndexOf(t.Period);
                if (p == -1)
                {
                    periods.Add(t.Period);
                    counts.Add(new int[labels.Length]);
                    activities.Add(0);
                    p = periods.Count - 1;
                }

                if (t.IsActivity)
                {
                    activities[p]++;
                    continue;
                }

                int k = Array.IndexOf(labels, t.GetStatus());
                if (k != -1) counts[p][k]++;
            }

            string heading = "Progress per " + periodLabel.ToLower();
            if (who != "") heading = heading + " - " + who;
            Console.WriteLine();
            AnsiConsole.Write(new Rule("[yellow]" + Markup.Escape(heading) + "[/]"));

            if (periods.Count == 0)
            {
                Console.WriteLine("No tasks yet, nothing to show.");
                return;
            }

            // 2) Bubble sort the periods by time, oldest first
            for (int i = 0; i < periods.Count - 1; i++)
            {
                for (int j = 0; j < periods.Count - i - 1; j++)
                {
                    if (TaskItem.PeriodKey(periods[j]) > TaskItem.PeriodKey(periods[j + 1]))
                    {
                        string tp = periods[j]; periods[j] = periods[j + 1]; periods[j + 1] = tp;
                        int[] tc = counts[j]; counts[j] = counts[j + 1]; counts[j + 1] = tc;
                        int ta = activities[j]; activities[j] = activities[j + 1]; activities[j + 1] = ta;
                    }
                }
            }

            // 3) Grouped bar chart of the latest 5 periods (more would not fit the console)
            int first = Math.Max(0, periods.Count - 5);
            int shown = periods.Count - first;
            string[] groups = new string[shown];
            int[,] values = new int[shown, labels.Length];
            for (int g = 0; g < shown; g++)
            {
                groups[g] = TaskItem.ShortPeriod(periods[first + g]);
                for (int k = 0; k < labels.Length; k++) values[g, k] = counts[first + g][k];
            }
            Console.WriteLine();
            string xTitle = "Semester and school year";
            if (periodLabel == "Month") xTitle = "Month and year";
            else if (periodLabel != "Semester") xTitle = "Semester / month and year";
            DrawGroupedBarChart(groups, labels, colors, values, xTitle);
            if (first > 0) Console.WriteLine("The chart shows the latest 5. The table below shows all " + periods.Count + ".");

            // 4) Table of every period
            Table table = new Table();
            table.Border(TableBorder.Square);
            table.AddColumn(Markup.Escape(periodLabel));
            table.AddColumn("Tasks");
            for (int k = 0; k < labels.Length; k++)
            {
                table.AddColumn("[" + colors[k] + "]" + labels[k] + "[/]");
            }
            table.AddColumn("Activities");
            table.AddColumn("Completion");

            for (int p = 0; p < periods.Count; p++)
            {
                int total = 0;
                foreach (int c in counts[p]) total += c;

                string completion = "-";
                if (total > 0) completion = (int)Math.Round(counts[p][0] * 100.0 / total) + "%";

                List<string> cells = new List<string>();
                cells.Add(Markup.Escape(periods[p] == "" ? "(no period)" : periods[p]));
                cells.Add(total.ToString());
                foreach (int c in counts[p]) cells.Add(c.ToString());
                cells.Add(activities[p].ToString());
                cells.Add(completion);
                table.AddRow(cells.ToArray());
            }

            Console.WriteLine();
            AnsiConsole.Write(table);

            // 5) The tasks of each period, oldest first
            if (subjectLabel == "") return;
            for (int p = 0; p < periods.Count; p++)
            {
                TaskManager one = new TaskManager();
                foreach (TaskItem t in Tasks)
                {
                    if (t.Period == periods[p]) one.Tasks.Add(t);
                }

                Console.WriteLine();
                AnsiConsole.MarkupLine("[bold]" + Markup.Escape(periods[p] == "" ? "(no period)" : periods[p]) + "[/]");
                one.ViewTaskList(subjectLabel, periodLabel, false);
            }
        }

        // ---------- chart helpers ----------
        // Charts are at most 10 rows tall. Returns how many rows one task takes.
        static double ChartScale(int maxValue)
        {
            if (maxValue <= 10) return 10 / maxValue;   // whole rows per task (int division)
            return 10.0 / maxValue;                     // big numbers get squeezed
        }

        // Number shown on the Y-axis for a given row (blank if that row gets no number)
        static string YLabel(int row, double scale, int maxValue)
        {
            double value = row / scale;
            bool show;
            if (maxValue <= 10) show = Math.Abs(value - Math.Round(value)) < 0.001;
            else show = row % 2 == 0;

            if (!show) return "   ";
            return ((int)Math.Round(value)).ToString().PadLeft(3);
        }

        static string Center(string text, int width)
        {
            if (text.Length >= width) return text;
            int left = (width - text.Length) / 2;
            return new string(' ', left) + text + new string(' ', width - text.Length - left);
        }

        // yTitle / xTitle are optional names printed on the Y-axis and X-axis
        public static void DrawBarChart(int[] values, string[] labels, string[] colors, string yTitle = "", string xTitle = "")
        {
            int total = 0;
            int maxValue = 0;
            foreach (int v in values)
            {
                total += v;
                if (v > maxValue) maxValue = v;
            }

            if (total == 0)
            {
                Console.WriteLine("No tasks yet, nothing to plot.");
                return;
            }

            double scale = ChartScale(maxValue);
            int height = (int)Math.Round(maxValue * scale);
            int gap = 2;
            int barWidth = 8;
            foreach (string label in labels)
            {
                if (label.Length > barWidth) barWidth = label.Length;   // bars are as wide as the longest label
            }

            if (yTitle != "")
            {
                AnsiConsole.MarkupLine("  [bold]" + Markup.Escape(yTitle) + "[/]");
                Console.WriteLine("    ▲");
            }

            // Top row (height + 1) is only for the numbers above the bars
            for (int row = height + 1; row >= 1; row--)
            {
                string line;
                if (row > height) line = "    │";
                else line = YLabel(row, scale, maxValue) + " │";

                for (int i = 0; i < values.Length; i++)
                {
                    int barRows = (int)Math.Round(values[i] * scale);
                    if (values[i] > 0 && barRows == 0) barRows = 1;

                    line = line + new string(' ', gap);
                    if (row <= barRows)
                    {
                        line = line + "[" + colors[i] + "]" + new string('█', barWidth) + "[/]";
                    }
                    else if (row == barRows + 1)
                    {
                        line = line + "[bold]" + Center(values[i].ToString(), barWidth) + "[/]";
                    }
                    else
                    {
                        line = line + new string(' ', barWidth);
                    }
                }
                AnsiConsole.MarkupLine(line);
            }

            // X-axis and labels
            int axisLength = values.Length * (barWidth + gap) + gap;
            string axis = "  0 └" + new string('─', axisLength);
            if (xTitle != "") axis = axis + "►";
            Console.WriteLine(axis);

            string labelLine = "     ";
            for (int i = 0; i < labels.Length; i++)
            {
                labelLine = labelLine + new string(' ', gap) + Center(labels[i], barWidth);
            }
            Console.WriteLine(labelLine);

            if (xTitle != "")
            {
                AnsiConsole.MarkupLine("     [bold]" + Markup.Escape(Center(xTitle, axisLength)) + "[/]");
            }

            // Percentages
            string summary = "";
            for (int i = 0; i < values.Length; i++)
            {
                int percent = (int)Math.Round(values[i] * 100.0 / total);
                summary = summary + "[" + colors[i] + "]■[/] " + labels[i] + ": " + values[i] + " (" + percent + "%)   ";
            }
            AnsiConsole.MarkupLine(summary);
            Console.WriteLine("Y-axis = number of tasks.");
        }

        // Several bars side by side for each group (e.g. each year).
        // values[group, series]
        public static void DrawGroupedBarChart(string[] groups, string[] series, string[] colors, int[,] values, string xTitle = "")
        {
            int maxValue = 0;
            for (int g = 0; g < groups.Length; g++)
            {
                for (int k = 0; k < series.Length; k++)
                {
                    if (values[g, k] > maxValue) maxValue = values[g, k];
                }
            }

            if (maxValue == 0)
            {
                Console.WriteLine("No data to plot.");
                return;
            }

            double scale = ChartScale(maxValue);
            int height = (int)Math.Round(maxValue * scale);
            int barWidth = 3;
            int gap = 3;
            int groupWidth = series.Length * barWidth + (series.Length - 1);

            for (int row = height + 1; row >= 1; row--)
            {
                string line;
                if (row > height) line = "    │";
                else line = YLabel(row, scale, maxValue) + " │";

                for (int g = 0; g < groups.Length; g++)
                {
                    line = line + new string(' ', gap);
                    for (int k = 0; k < series.Length; k++)
                    {
                        if (k > 0) line = line + " ";

                        int v = values[g, k];
                        int barRows = (int)Math.Round(v * scale);
                        if (v > 0 && barRows == 0) barRows = 1;

                        if (row <= barRows) line = line + "[" + colors[k] + "]" + new string('█', barWidth) + "[/]";
                        else if (row == barRows + 1) line = line + "[bold]" + Center(v.ToString(), barWidth) + "[/]";
                        else line = line + new string(' ', barWidth);
                    }
                }
                AnsiConsole.MarkupLine(line);
            }

            int axisLength = groups.Length * (groupWidth + gap) + gap;
            Console.WriteLine("  0 └" + new string('─', axisLength) + (xTitle != "" ? "►" : ""));
            string labelLine = "     ";
            for (int g = 0; g < groups.Length; g++)
            {
                labelLine = labelLine + new string(' ', gap) + Center(groups[g], groupWidth);
            }
            Console.WriteLine(labelLine);
            if (xTitle != "")
            {
                AnsiConsole.MarkupLine("     [bold]" + Markup.Escape(Center(xTitle, axisLength)) + "[/]");
            }

            string legend = "";
            for (int k = 0; k < series.Length; k++)
            {
                legend = legend + "[" + colors[k] + "]■[/] " + series[k] + "   ";
            }
            AnsiConsole.MarkupLine(legend);
        }

        public void DeadlineReminder()
        {
            bool hasWarning = false;

            for (int i = 0; i < Tasks.Count; i++)
            {
                TaskItem t = Tasks[i];
                string status = t.GetStatus();

                if (t.IsActivity)
                {
                    if (t.IsDueSoon())
                    {
                        string when = "in " + t.DaysLeft() + " day(s)";
                        if (t.DaysLeft() == 0) when = "TODAY";

                        Console.ForegroundColor = ConsoleColor.Magenta;
                        Console.WriteLine("ACTIVITY: " + t.Title + " (" + t.Category + ") is " + when + ".");
                        Console.ResetColor();
                        hasWarning = true;
                    }
                    continue;
                }

                if (status == "Overdue")
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("OVERDUE: " + t.Title + " (" + t.Subject + ") is " + (0 - t.DaysLeft()) + " day(s) past the deadline!");
                    Console.ResetColor();
                    hasWarning = true;
                }
                else if (status == "Late")
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("LATE: " + t.Title + " (" + t.Subject + ") was due " + (0 - t.DaysLeft()) + " day(s) ago. Finish it soon!");
                    Console.ResetColor();
                    hasWarning = true;
                }
                else if (t.IsDueSoon())
                {
                    string when = "due in " + t.DaysLeft() + " day(s)";
                    if (t.DaysLeft() == 0) when = "due TODAY";

                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine("REMINDER: " + t.Title + " (" + t.Subject + ") is " + when + ".");
                    Console.ResetColor();
                    hasWarning = true;
                }
            }

            if (!hasWarning) Console.WriteLine("No late, overdue or upcoming deadlines. Nice work!");
        }
    }
    static class Input
    {
        public static string ReadText(string prompt)
        {
            string text = "";
            while (text == "")
            {
                Console.Write(prompt);
                string line = Console.ReadLine();
                if (line == null) line = "";
                text = line.Trim().Replace("|", "/");
            }
            return text;
        }

        // Shows * instead of the real characters while typing
        public static string ReadPassword(string prompt)
        {
            if (Console.IsInputRedirected) return ReadText(prompt);

            string password = "";
            while (password == "")
            {
                Console.Write(prompt);
                while (true)
                {
                    ConsoleKeyInfo key = Console.ReadKey(true);
                    if (key.Key == ConsoleKey.Enter) break;

                    if (key.Key == ConsoleKey.Backspace)
                    {
                        if (password.Length > 0)
                        {
                            password = password.Substring(0, password.Length - 1);
                            Console.Write("\b \b");
                        }
                    }
                    else if (!char.IsControl(key.KeyChar))
                    {
                        password = password + key.KeyChar;
                        Console.Write("*");
                    }
                }
                Console.WriteLine();
            }
            return password.Replace("|", "/");
        }

        public static bool IsWholeNumber(string text)
        {
            if (text.Length == 0 || text.Length > 9) return false;

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9') return false;
            }

            return true;
        }

        public static int ReadNumber(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string line = Console.ReadLine();
                if (line == null) line = "";
                string input = line.Trim();

                if (IsWholeNumber(input))
                {
                    int number = int.Parse(input);
                    if (number >= min && number <= max) return number;
                }

                Console.WriteLine("Please enter a whole number from " + min + " to " + max + ".");
            }
        }

        // ---------- Arrow-key menus (Spectre.Console SelectionPrompt) ----------
        // Up/Down arrows to move, Enter to choose. Returns the text of the chosen option.
        public static string Choose(string title, params string[] options)
        {
            SelectionPrompt<string> prompt = new SelectionPrompt<string>();
            prompt.Title("[bold yellow]" + Markup.Escape(title) + "[/]");
            prompt.PageSize(15);
            prompt.HighlightStyle(new Style(Color.Black, Color.Yellow));
            prompt.MoreChoicesText("[grey](Move up and down to see more)[/]");
            prompt.UseConverter(text => Markup.Escape(text));
            prompt.AddChoices(options);
            return AnsiConsole.Prompt(prompt);
        }

        // Shows a numbered list plus one extra option (e.g. "Cancel").
        // Returns the index of the chosen item, or -1 if the extra option was chosen.
        public static int ChooseIndex(string title, List<string> items, string extraOption = "Cancel")
        {
            List<string> labels = new List<string>();
            for (int i = 0; i < items.Count; i++)
            {
                labels.Add((i + 1) + ". " + items[i]);
            }
            labels.Add(extraOption);

            string picked = Choose(title, labels.ToArray());
            if (picked == extraOption) return -1;
            return labels.IndexOf(picked);
        }

        public static bool Confirm(string question)
        {
            return Choose(question, "No", "Yes") == "Yes";
        }

        public static int ReadPriority(string title)
        {
            string[] options = new string[10];
            for (int i = 1; i <= 10; i++)
            {
                string label = i.ToString();
                if (i == 1) label = label + " - do first";
                if (i == 10) label = label + " - do last";
                options[i - 1] = label;
            }

            string picked = Choose(title, options);
            int priority = int.Parse(picked.Split(' ')[0]);
            Console.WriteLine("Priority: " + priority);
            return priority;
        }

        public static string[] Months = { "January", "February", "March", "April", "May", "June",
                                          "July", "August", "September", "October", "November", "December" };

        // Year lists start at the current year and count up in order (2026, 2027, 2028 ...),
        // 10 years ahead. Past years, back to 2000, are under "Earlier years...".
        public const int FirstYear = 2000;
        public const int YearsAhead = 10;
        const string EarlierYears = "Earlier years...";
        const string TypeDate = "Type the exact date";

        // Returns the chosen year as text ("2026" or "2026-2027"), or TypeDate if the user wants to type the date
        static string ChooseYear(string title, bool schoolYears, bool allowTyping)
        {
            int first = DateTime.Today.Year;
            if (schoolYears && DateTime.Today.Month < 6) first--;   // a school year starts in June

            List<string> options = new List<string>();
            for (int y = first; y <= first + YearsAhead; y++)
            {
                if (schoolYears) options.Add(y + "-" + (y + 1));    // 2026-2027, 2027-2028 ...
                else options.Add(y.ToString());                       // 2026, 2027 ...
            }
            options.Add(EarlierYears);
            if (allowTyping) options.Add(TypeDate);

            string picked = Choose(title, options.ToArray());
            if (picked != EarlierYears) return picked;

            // Past years, newest first: 2025-2026, 2024-2025 ... back to 2000
            options = new List<string>();
            for (int y = first - 1; y >= FirstYear; y--)
            {
                if (schoolYears) options.Add(y + "-" + (y + 1));
                else options.Add(y.ToString());
            }
            return Choose(title + " (earlier years)", options.ToArray());
        }

        // Students: which semester and school year, e.g. "1st Semester 2026-2027"
        public static string ReadSemester()
        {
            string semester = Choose("Which semester?", "1st Semester", "2nd Semester", "Summer");
            string schoolYear = ChooseYear("School year:", true, false);

            string period = semester + " " + schoolYear;
            Console.WriteLine("Semester: " + period);
            return period;
        }

        // label = word shown in the prompts ("Due", "Activity").
        // Pick the year, month and day with the arrows (each day shows its weekday),
        // or type the exact date.
        public static DateTime ReadDate(string label = "Due")
        {
            string pickedYear = ChooseYear(label + " year:", false, true);
            DateTime date;

            if (pickedYear == TypeDate)
            {
                date = ReadExactDate(label);
            }
            else
            {
                int year = int.Parse(pickedYear);
                int month = Array.IndexOf(Months, Choose(label + " month:", Months)) + 1;

                int lastDay = DateTime.DaysInMonth(year, month);
                string[] days = new string[lastDay];
                for (int d = 1; d <= lastDay; d++)
                {
                    DateTime day = new DateTime(year, month, d);
                    days[d - 1] = d.ToString().PadLeft(2) + "  " + day.ToString("dddd");   // e.g. "25  Friday"
                    if (day == DateTime.Today) days[d - 1] = days[d - 1] + "  (today)";
                }
                string pickedDay = Choose(label + " day:", days).Trim();
                date = new DateTime(year, month, int.Parse(pickedDay.Split(' ')[0]));
            }

            Console.WriteLine(label + " date: " + date.ToString("dddd, MMM dd, yyyy"));
            return date;
        }

        // Typed date, e.g. "2026-12-25", "12/25/2026" or "December 25, 2026"
        static DateTime ReadExactDate(string label)
        {
            string[] formats = { "yyyy-M-d", "M/d/yyyy", "MMMM d yyyy", "MMMM d, yyyy", "MMM d yyyy", "MMM d, yyyy" };
            while (true)
            {
                string typed = ReadText(label + " date (e.g. 2026-12-25 or December 25, 2026): ");
                DateTime date;
                bool ok = DateTime.TryParseExact(typed, formats, System.Globalization.CultureInfo.InvariantCulture,
                                                 System.Globalization.DateTimeStyles.AllowWhiteSpaces, out date);

                if (ok && date.Year >= FirstYear && date.Year <= DateTime.Today.Year + YearsAhead) return date;

                Console.WriteLine("That is not a valid date (" + FirstYear + " to " + (DateTime.Today.Year + YearsAhead) +
                                  "). Example: 2026-12-25");
            }
        }

        // ---------- Screen helpers ----------
        public static void ClearScreen()
        {
            try
            {
                Console.Clear();
            }
            catch (IOException)
            {
                // Console.Clear fails when output isn't a real console window; just skip it
            }
        }

        public static void Banner(string subtitle)
        {
            AnsiConsole.Write(new Rule("[bold yellow]PULSETASK[/] [grey]-[/] [white]" + Markup.Escape(subtitle) + "[/]"));
            Console.WriteLine();
        }

        public static void Pause()
        {
            Console.Write("\nPress any key to continue...");
            if (Console.IsInputRedirected) Console.ReadLine();
            else Console.ReadKey(true);
            Console.WriteLine();
        }
    }

    // =====================================================================
    //  ACCOUNTS
    //  Account (base) -> Student -> WorkingStudent
    //                 -> Worker
    // =====================================================================
    abstract class Account
    {
        public string Username;
        public string Password;
        public TaskManager Tasks = new TaskManager();
        public List<string> Periods = new List<string>();   // semesters (students) or months (workers) the user registered

        protected Account(string username, string password)
        {
            Username = username;
            Password = password;
        }

        // Each type of account answers these differently
        public abstract string Role { get; }
        public abstract string SubjectLabel { get; }
        public abstract string CategoryHint { get; }
        public abstract string PickSubject();
        public abstract string PeriodLabel { get; }   // "Semester" or "Month"
        public virtual string PeriodColumn { get { return PeriodLabel; } }   // column name in the task list

        // ---------- where this account's files are ----------
        // Every account has its own folder, with a folder for each year and
        // one file for each semester / month:
        //   users/juan_dc/semesters.txt
        //   users/juan_dc/2026/1st Semester 2026-2027.txt
        //   users/juan_dc/2027/2nd Semester 2026-2027.txt
        //   users/carlo_r/months.txt
        //   users/carlo_r/2026/December 2026.txt
        public string Folder()
        {
            return Path.Combine("users", Username);
        }

        // The list of the user's semesters (students) or months (workers)
        public string PeriodFile()
        {
            return Path.Combine(Folder(), PeriodLabel.ToLower() + "s.txt");
        }

        // The tasks of one semester / month
        public string PeriodTaskFile(string period)
        {
            string name = period;
            if (name == "") name = "No period";
            return Path.Combine(Folder(), TaskItem.PeriodYear(period), name + ".txt");
        }

        // Files from older versions, kept in the main folder (moved into the user's folder when found)
        public string OldTaskFile()
        {
            return "tasks_" + Username + ".txt";
        }

        public string OldPeriodFile()
        {
            return PeriodLabel.ToLower() + "s_" + Username + ".txt";
        }

        public virtual void ShowProfile()
        {
            Console.WriteLine("\n--- MY PROFILE ---");
            Console.WriteLine("Username     : " + Username);
            Console.WriteLine("Account type : " + Role);
            string periodText = "(none yet)";
            if (Periods.Count > 0) periodText = string.Join(", ", Periods);
            Console.WriteLine((PeriodLabel + "s").PadRight(13) + ": " + periodText);
        }
    }

    class Student : Account
    {
        public string IdNumber;
        public string DegreeProgram;                            // general degree program, e.g. BSIT
        public List<string> Courses = new List<string>();   // managed inside the portal

        public Student(string username, string password, string idNumber, string program, List<string> courses)
            : base(username, password)
        {
            IdNumber = idNumber;
            DegreeProgram = program;
            Courses = courses;
        }
        public void ViewCourses()
        {
            Console.WriteLine();
            if (Courses.Count == 0)
            {
                Console.WriteLine("You have no courses yet. Choose 'Add course' to add one.");
                return;
            }

            Console.WriteLine("Courses under " + DegreeProgram + ":");
            for (int i = 0; i < Courses.Count; i++)
            {
                Console.WriteLine("  " + (i + 1) + ". " + Courses[i]);
            }
        }

        public bool HasCourse(string name)
        {
            foreach (string c in Courses)
            {
                if (c.ToLower() == name.ToLower()) return true;
            }
            return false;
        }

        public void AddCourse()
        {
            string name = Input.ReadText("Course name/code (e.g., IT 101 - Programming 1): ").Replace(";", ",");
            if (HasCourse(name))
            {
                Console.WriteLine("That course is already in your list.");
                return;
            }
            Courses.Add(name);
            Console.WriteLine("Course added!");
        }
        public void EditCourse()
        {
            if (Courses.Count == 0)
            {
                Console.WriteLine("You have no courses yet.");
                return;
            }

            int n = Input.ChooseIndex("Which course do you want to rename?", Courses);
            if (n == -1) return;

            string newName = Input.ReadText("New name for " + Courses[n] + ": ").Replace(";", ",");
            Courses[n] = newName;
            Console.WriteLine("Course updated! (Tasks already saved keep the old name.)");
        }

        public void RemoveCourse()
        {
            if (Courses.Count == 0)
            {
                Console.WriteLine("You have no courses yet.");
                return;
            }

            int n = Input.ChooseIndex("Which course do you want to remove?", Courses);
            if (n == -1) return;

            if (Input.Confirm("Remove " + Courses[n] + "?"))
            {
                Console.WriteLine("Removed " + Courses[n] + ".");
                Courses.RemoveAt(n);
            }
        }

        public override string Role { get { return "Student"; } }
        public override string SubjectLabel { get { return "Subject"; } }
        public override string CategoryHint { get { return "Assignment, Exam, Project, Study"; } }

        public override string PickSubject()
        {
            return PickCourse();
        }

        public override string PeriodLabel { get { return "Semester"; } }

        // Lets the student choose from their enrolled courses
        protected string PickCourse()
        {
            if (Courses.Count == 0)
            {
                Console.WriteLine("You have no courses yet (add them in 'My courses').");
                return Input.ReadText("Type the subject: ");
            }

            int choice = Input.ChooseIndex("Pick the subject:", Courses, "Other (type it in)");
            if (choice == -1) return Input.ReadText("Type the subject: ");

            Console.WriteLine("Subject: " + Courses[choice]);
            return Courses[choice];
        }

        public override void ShowProfile()
        {
            base.ShowProfile();
            Console.WriteLine("ID Number    : " + IdNumber);
            Console.WriteLine("Program      : " + DegreeProgram);
            string courseText = "(none yet)";
            if (Courses.Count > 0) courseText = string.Join(", ", Courses);
            Console.WriteLine("Courses      : " + courseText);
        }
    }

    class Worker : Account
    {
        public string Workplace;
        public string Position;

        public Worker(string username, string password, string workplace, string position)
            : base(username, password)
        {
            Workplace = workplace;
            Position = position;
        }

        public override string Role { get { return "Worker"; } }
        public override string SubjectLabel { get { return "Project"; } }
        public override string CategoryHint { get { return "Report, Meeting, Shift, Deadline"; } }

        public override string PickSubject()
        {
            return Input.ReadText("Project / Department: ");
        }

        public override string PeriodLabel { get { return "Month"; } }

        public override void ShowProfile()
        {
            base.ShowProfile();
            Console.WriteLine("Workplace    : " + Workplace);
            Console.WriteLine("Position     : " + Position);
        }
    }

    // A working student is a Student (ID, courses) who ALSO has a job
    class WorkingStudent : Student
    {
        public string Workplace;
        public string Position;

        public WorkingStudent(string username, string password, string idNumber, string program, List<string> courses,
                              string workplace, string position)
            : base(username, password, idNumber, program, courses)
        {
            Workplace = workplace;
            Position = position;
        }

        public override string Role { get { return "Working Student"; } }
        public override string SubjectLabel { get { return "Subject / Project"; } }
        public override string CategoryHint { get { return "Assignment, Exam, Study, Report, Meeting, Shift"; } }

        // Can add school tasks (like a Student) or work tasks (like a Worker)
        public override string PickSubject()
        {
            string type = Input.Choose("Is this task for school or work?", "School", "Work");
            if (type == "School") return PickCourse();
            return "Work: " + Input.ReadText("Project / Department: ");
        }

        // School tasks are kept per semester (from Student).
        // Work tasks are kept per month and year, listed in users/<username>/months.txt.
        public List<string> WorkMonths = new List<string>();

        public string MonthFile()
        {
            return Path.Combine(Folder(), "months.txt");
        }

        public override string PeriodColumn { get { return "Semester / month"; } }

        public override void ShowProfile()
        {
            base.ShowProfile();
            string monthText = "(none yet)";
            if (WorkMonths.Count > 0) monthText = string.Join(", ", WorkMonths);
            Console.WriteLine("Work months  : " + monthText);
            Console.WriteLine("Workplace    : " + Workplace);
            Console.WriteLine("Position     : " + Position);
        }
    }

    // =====================================================================
    //  FEEDBACK
    // =====================================================================
    class Feedback
    {
        public string Username;
        public string Role;
        public DateTime Date;
        public int Rating;
        public string Message;

        public Feedback(string username, string role, DateTime date, int rating, string message)
        {
            Username = username;
            Role = role;
            Date = date;
            Rating = rating;
            Message = message;
        }
    }

    // A deleted account is kept as a record so the admin can still see it
    class DeletedAccount
    {
        public Account Account;
        public DateTime DeletedOn;
        public string Reason;
        public string TaskFile;   // where the user's tasks were archived

        public DeletedAccount(Account account, DateTime deletedOn, string reason, string taskFile)
        {
            Account = account;
            DeletedOn = deletedOn;
            Reason = reason;
            TaskFile = taskFile;
        }
    }

    // One line of user_history.txt: who used the program, when, and what they did
    class HistoryEntry
    {
        public string Username;
        public string Role;
        public DateTime Date;
        public string Action;      // Created account / Logged in / Logged out / Deleted account

        public HistoryEntry(string username, string role, DateTime date, string action)
        {
            Username = username;
            Role = role;
            Date = date;
            Action = action;
        }
    }


    class FileHandler
    {
        // Shows a file error in red and waits for a key,
        // so the message can't be wiped by the next screen clear.
        static void ShowError(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine();
            Console.WriteLine(message);
            Console.ResetColor();
            Console.Write("Press any key to continue...");
            if (Console.IsInputRedirected) Console.ReadLine();
            else Console.ReadKey(true);
            Console.WriteLine();
        }

        string accountPath = "accounts.txt";
        string feedbackPath = "feedback.txt";
        string deletedPath = "deleted_accounts.txt";
        string adminPath = "admin.txt";
        string historyPath = "user_history.txt";

        // ---------- Tasks and activities (a folder per user, a file per semester / month) ----------
        // Format: title|subject|category|yyyy-M-d|priority|finished|kind (T or A)|missed|period
        List<string> TaskLines(List<TaskItem> tasks)
        {
            List<string> lines = new List<string>();

            for (int i = 0; i < tasks.Count; i++)
            {
                TaskItem t = tasks[i];
                string finished = "0";
                if (t.IsFinished) finished = "1";
                string kind = "T";            // T = task, A = activity
                string missed = "0";
                if (t.IsMissed) missed = "1";
                if (t.IsActivity) kind = "A";

                lines.Add(t.Title + "|" + t.Subject + "|" + t.Category + "|" + t.DueDate.Year + "-" + t.DueDate.Month + "-" + t.DueDate.Day + "|" + t.Priority + "|" + finished + "|" + kind + "|" + missed + "|" + t.Period);
            }
            return lines;
        }

        // Saves a list of tasks into one file (used for the archive of a deleted account)
        public void Save(List<TaskItem> tasks, string path)
        {
            try
            {
                string folder = Path.GetDirectoryName(path);
                if (folder != "") Directory.CreateDirectory(folder);
                File.WriteAllLines(path, TaskLines(tasks));
            }
            catch (IOException ex)
            {
                ShowError("File Error: Could not save tasks to file. (" + ex.Message + ")");
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError("Permission Error: Access denied when saving tasks. (" + ex.Message + ")");
            }
        }

        // semesters.txt and months.txt list the periods; every other .txt in the folder holds tasks
        static bool IsListFile(string path)
        {
            string name = Path.GetFileName(path).ToLower();
            return name == "semesters.txt" || name == "months.txt";
        }

        // Saves a user's tasks: one file for each semester / month, in a folder for its year.
        // Files of semesters / months that no longer have tasks are deleted.
        public void SaveTasks(Account a, List<TaskItem> tasks)
        {
            try
            {
                // 1) Split the tasks by semester / month
                List<string> periods = new List<string>();
                foreach (TaskItem t in tasks)
                {
                    if (!periods.Contains(t.Period)) periods.Add(t.Period);
                }

                // 2) Write one file for each
                List<string> written = new List<string>();
                foreach (string period in periods)
                {
                    List<TaskItem> part = new List<TaskItem>();
                    foreach (TaskItem t in tasks)
                    {
                        if (t.Period == period) part.Add(t);
                    }

                    string file = a.PeriodTaskFile(period);
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    File.WriteAllLines(file, TaskLines(part));
                    written.Add(Path.GetFullPath(file).ToLower());
                }

                // 3) Delete the files (and empty year folders) of semesters / months with no tasks left
                if (!Directory.Exists(a.Folder())) return;
                foreach (string file in Directory.GetFiles(a.Folder(), "*.txt", SearchOption.AllDirectories))
                {
                    if (IsListFile(file)) continue;
                    if (!written.Contains(Path.GetFullPath(file).ToLower())) File.Delete(file);
                }
                foreach (string folder in Directory.GetDirectories(a.Folder()))
                {
                    if (Directory.GetFiles(folder).Length == 0 && Directory.GetDirectories(folder).Length == 0) Directory.Delete(folder);
                }
            }
            catch (IOException ex)
            {
                ShowError("File Error: Could not save the tasks of " + a.Username + ". (" + ex.Message + ")");
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError("Permission Error: Access denied when saving the tasks of " + a.Username + ". (" + ex.Message + ")");
            }
        }

        // Reads every semester / month file in the user's folder
        public List<TaskItem> LoadTasks(Account a)
        {
            List<TaskItem> tasks = new List<TaskItem>();
            try
            {
                if (Directory.Exists(a.Folder()))
                {
                    foreach (string file in Directory.GetFiles(a.Folder(), "*.txt", SearchOption.AllDirectories))
                    {
                        if (IsListFile(file)) continue;
                        tasks.AddRange(Load(file));
                    }
                }
            }
            catch (IOException ex)
            {
                ShowError("File Error: Could not open the folder of " + a.Username + ". (" + ex.Message + ")");
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError("Permission Error: Access denied to the folder of " + a.Username + ". (" + ex.Message + ")");
            }

            // An older version kept all tasks in tasks_<username>.txt: move them into the folder
            if (File.Exists(a.OldTaskFile()))
            {
                tasks.AddRange(Load(a.OldTaskFile()));
                SaveTasks(a, tasks);
                try
                {
                    File.Delete(a.OldTaskFile());
                }
                catch (Exception ex)
                {
                    ShowError("File Error: Could not remove " + a.OldTaskFile() + ". (" + ex.Message + ")");
                }
            }

            return tasks;
        }

        // Reads the tasks of one file
        public List<TaskItem> Load(string path)
        {
            List<TaskItem> tasks = new List<TaskItem>();
            if (!File.Exists(path)) return tasks;

            try
            {
                string[] lines = File.ReadAllLines(path);

                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].Trim() == "") continue;

                    string[] p = lines[i].Split('|');
                    if (p.Length < 6) continue;

                    string[] d = p[3].Split('-');
                    DateTime due = new DateTime(int.Parse(d[0]), int.Parse(d[1]), int.Parse(d[2]));

                    TaskItem t = new TaskItem(p[0], p[1], p[2], due, int.Parse(p[4]));
                    if (int.Parse(p[5]) == 1) t.IsFinished = true;
                    if (p.Length >= 7 && p[6] == "A") t.IsActivity = true;   // older files have no 7th part
                    if (p.Length >= 8 && p[7] == "1") t.IsMissed = true;     // older files have no 8th part
                    if (p.Length >= 9) t.Period = p[8];                       // older files have no 9th part
                    tasks.Add(t);
                }
            }
            catch (IOException ex)
            {
                ShowError("File Error: Could not read task file. (" + ex.Message + ")");
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError("Permission Error: Access denied when reading task file. (" + ex.Message + ")");
            }
            catch (Exception ex)
            {
                ShowError("Data Error: Task file format is invalid or corrupted. (" + ex.Message + ")");
            }

            return tasks;
        }


        string AccountToLine(Account a)
        {
            string type = "";
            string id = "";
            string program = "";
            string courses = "";
            string workplace = "";
            string position = "";

            // WorkingStudent must be checked before Student (it IS a Student too)
            if (a is WorkingStudent ws)
            {
                type = "WorkingStudent";
                id = ws.IdNumber;
                program = ws.DegreeProgram;
                courses = string.Join(";", ws.Courses);
                workplace = ws.Workplace;
                position = ws.Position;
            }
            else if (a is Student s)
            {
                type = "Student";
                id = s.IdNumber;
                program = s.DegreeProgram;
                courses = string.Join(";", s.Courses);
            }
            else if (a is Worker w)
            {
                type = "Worker";
                workplace = w.Workplace;
                position = w.Position;
            }

            return type + "|" + a.Username + "|" + a.Password + "|" + id + "|" + program + "|" + courses + "|" + workplace + "|" + position;
        }

        // Builds an account from 8 parts of a line, starting at p[start]
        // (a 9th part with semesters / months is still read from files made by an earlier version)
        Account LineToAccount(string[] p, int start)
        {
            string type = p[start];
            string username = p[start + 1];
            string password = p[start + 2];
            string id = p[start + 3];
            string program = p[start + 4];
            List<string> courses = new List<string>(p[start + 5].Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
            string workplace = p[start + 6];
            string position = p[start + 7];

            Account a = null;
            if (type == "Student") a = new Student(username, password, id, program, courses);
            else if (type == "Worker") a = new Worker(username, password, workplace, position);
            else if (type == "WorkingStudent") a = new WorkingStudent(username, password, id, program, courses, workplace, position);

            if (a != null && p.Length > start + 8)
            {
                a.Periods = new List<string>(p[start + 8].Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
            }
            return a;
        }

        public void SaveAccounts(List<Account> accounts)
        {
            try
            {
                List<string> lines = new List<string>();
                foreach (Account a in accounts)
                {
                    lines.Add(AccountToLine(a));
                }
                File.WriteAllLines(accountPath, lines);
            }
            catch (IOException ex)
            {
                ShowError("File Error: Could not save accounts. (" + ex.Message + ")");
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError("Permission Error: Access denied when saving accounts. (" + ex.Message + ")");
            }
        }

        public List<Account> LoadAccounts()
        {
            List<Account> accounts = new List<Account>();
            if (!File.Exists(accountPath)) return accounts;

            try
            {
                foreach (string line in File.ReadAllLines(accountPath))
                {
                    if (line.Trim() == "") continue;

                    string[] p = line.Split('|');
                    if (p.Length < 8) continue;

                    Account a = LineToAccount(p, 0);
                    if (a == null) continue;

                    List<string> fromOldLine = a.Periods;   // only filled by accounts.txt of an older version
                    LoadPeriods(a);
                    if (a.Periods.Count == 0 && fromOldLine.Count > 0)
                    {
                        a.Periods = fromOldLine;
                        SavePeriods(a);
                    }
                    accounts.Add(a);
                }
            }
            catch (Exception ex)
            {
                ShowError("Data Error: Could not read accounts file. (" + ex.Message + ")");
            }

            return accounts;
        }


        // Format: yyyy-MM-dd HH:mm|reason|archivedTaskFile|<account line>
        public void AddDeletedAccount(DeletedAccount d)
        {
            try
            {
                string line = d.DeletedOn.ToString("yyyy-MM-dd HH:mm") + "|" + d.Reason + "|" + d.TaskFile + "|" + AccountToLine(d.Account);
                File.AppendAllText(deletedPath, line + Environment.NewLine);
            }
            catch (Exception ex)
            {
                ShowError("File Error: Could not save deleted account record. (" + ex.Message + ")");
            }
        }

        public List<DeletedAccount> LoadDeletedAccounts()
        {
            List<DeletedAccount> list = new List<DeletedAccount>();
            if (!File.Exists(deletedPath)) return list;

            try
            {
                foreach (string line in File.ReadAllLines(deletedPath))
                {
                    if (line.Trim() == "") continue;

                    string[] p = line.Split('|');
                    if (p.Length < 11) continue;

                    Account a = LineToAccount(p, 3);
                    if (a == null) continue;

                    list.Add(new DeletedAccount(a, DateTime.Parse(p[0]), p[1], p[2]));
                }
            }
            catch (Exception ex)
            {
                ShowError("Data Error: Deleted accounts file is invalid or corrupted. (" + ex.Message + ")");
            }

            return list;
        }

        // ---------- User history (who used the program, and when) ----------
        // Format: username|role|yyyy-MM-dd HH:mm|action
        public void AddHistory(HistoryEntry h)
        {
            try
            {
                string line = h.Username + "|" + h.Role + "|" + h.Date.ToString("yyyy-MM-dd HH:mm") + "|" + h.Action;
                File.AppendAllText(historyPath, line + Environment.NewLine);
            }
            catch (Exception ex)
            {
                ShowError("File Error: Could not save user history. (" + ex.Message + ")");
            }
        }

        public List<HistoryEntry> LoadHistory()
        {
            List<HistoryEntry> list = new List<HistoryEntry>();
            if (!File.Exists(historyPath)) return list;

            try
            {
                foreach (string line in File.ReadAllLines(historyPath))
                {
                    if (line.Trim() == "") continue;

                    string[] p = line.Split('|');
                    if (p.Length != 4) continue;   // skips lines in the old sample-data format

                    list.Add(new HistoryEntry(p[0], p[1], DateTime.Parse(p[2]), p[3].Trim()));
                }
            }
            catch (Exception ex)
            {
                ShowError("Data Error: User history file is invalid or corrupted. (" + ex.Message + ")");
            }

            return list;
        }

        // ---------- Semesters (students) / months (workers) ----------
        // One list per user, one period per line, oldest first:
        //   users/<username>/semesters.txt   1st Semester 2026-2027
        //                                    2nd Semester 2026-2027
        //   users/<username>/months.txt      November 2026
        //                                    December 2026
        // A working student has both (semesters for school, months for work).
        public void SavePeriods(Account a)
        {
            SavePeriodList(a.PeriodFile(), a.Periods);
            if (a is WorkingStudent ws) SavePeriodList(ws.MonthFile(), ws.WorkMonths);
        }

        public void LoadPeriods(Account a)
        {
            MoveOldFile(a.OldPeriodFile(), a.PeriodFile());
            a.Periods = LoadPeriodList(a.PeriodFile());

            if (a is WorkingStudent ws)
            {
                MoveOldFile("months_" + a.Username + ".txt", ws.MonthFile());
                ws.WorkMonths = LoadPeriodList(ws.MonthFile());
            }
        }

        // Moves a file made by an older version into the user's folder
        void MoveOldFile(string oldPath, string newPath)
        {
            try
            {
                if (File.Exists(oldPath) && !File.Exists(newPath))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(newPath));
                    File.Move(oldPath, newPath);
                }
            }
            catch (IOException ex)
            {
                ShowError("File Error: Could not move " + oldPath + ". (" + ex.Message + ")");
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError("Permission Error: Access denied when moving " + oldPath + ". (" + ex.Message + ")");
            }
        }

        void SavePeriodList(string path, List<string> list)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path, list);
            }
            catch (IOException ex)
            {
                ShowError("File Error: Could not save " + path + ". (" + ex.Message + ")");
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError("Permission Error: Access denied when saving " + path + ". (" + ex.Message + ")");
            }
        }

        List<string> LoadPeriodList(string path)
        {
            List<string> list = new List<string>();
            if (!File.Exists(path)) return list;

            try
            {
                foreach (string line in File.ReadAllLines(path))
                {
                    string period = line.Trim();
                    if (period != "" && !list.Contains(period)) list.Add(period);
                }
                TaskItem.SortPeriods(list);
            }
            catch (IOException ex)
            {
                ShowError("File Error: Could not read " + path + ". (" + ex.Message + ")");
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowError("Permission Error: Access denied when reading " + path + ". (" + ex.Message + ")");
            }

            return list;
        }

        // ---------- Admin password ----------
        public string LoadAdminPassword(string defaultPassword)
        {
            try
            {
                if (File.Exists(adminPath))
                {
                    string saved = File.ReadAllText(adminPath).Trim();
                    if (saved != "") return saved;
                }
            }
            catch (Exception ex)
            {
                ShowError("File Error: Could not read admin password. (" + ex.Message + ")");
            }
            return defaultPassword;
        }

        public void SaveAdminPassword(string password)
        {
            try
            {
                File.WriteAllText(adminPath, password);
            }
            catch (Exception ex)
            {
                ShowError("File Error: Could not save admin password. (" + ex.Message + ")");
            }
        }

        // ---------- Feedback ----------
        // Format: username|role|yyyy-MM-dd HH:mm|rating|message
        public void AddFeedback(Feedback f)
        {
            try
            {
                string line = f.Username + "|" + f.Role + "|" + f.Date.ToString("yyyy-MM-dd HH:mm") + "|" + f.Rating + "|" + f.Message;
                File.AppendAllText(feedbackPath, line + Environment.NewLine);
            }
            catch (Exception ex)
            {
                ShowError("File Error: Could not save feedback. (" + ex.Message + ")");
            }
        }

        public List<Feedback> LoadFeedback()
        {
            List<Feedback> list = new List<Feedback>();
            if (!File.Exists(feedbackPath)) return list;

            try
            {
                foreach (string line in File.ReadAllLines(feedbackPath))
                {
                    if (line.Trim() == "") continue;

                    string[] p = line.Split('|');
                    if (p.Length < 5) continue;

                    DateTime date = DateTime.Parse(p[2]);
                    list.Add(new Feedback(p[0], p[1], date, int.Parse(p[3]), p[4]));
                }
            }
            catch (Exception ex)
            {
                ShowError("Data Error: Feedback file is invalid or corrupted. (" + ex.Message + ")");
            }

            return list;
        }
    }

    class Program
    {

        static string adminPassword = "admin123";

        static FileHandler files = new FileHandler();
        static List<Account> accounts = new List<Account>();
        static Account current;
        static TaskManager manager;


        static Account FindAccount(string usernameOrId)
        {
            foreach (Account a in accounts)
            {
                if (a.Username.ToLower() == usernameOrId.ToLower())
                {
                    return a;
                }

                if (a is Student s && s.IdNumber == usernameOrId)
                {
                    return a;
                }
            }
            return null;
        }

        static bool IsValidUsername(string name)
        {
            if (name.Length < 3 || name.Length > 20)
            {
                return false;
            }
            foreach (char c in name)
            {
                if (!char.IsLetterOrDigit(c) && c != '_')
                {
                    return false;
                }
            }
            return true;
        }

        static string ReadNewUsername()
        {
            while (true)
            {
                string name = Input.ReadText("Username (3-20 letters, numbers or _): ");

                if (!IsValidUsername(name))
                {
                    Console.WriteLine("Invalid username. Use 3-20 letters, numbers or underscore only.");
                }
                else if (name.ToLower() == "admin" || FindAccount(name) != null)
                {
                    Console.WriteLine("That username is already taken.");
                }
                else
                {
                    return name;
                }
            }
        }

        static string ReadNewIdNumber()
        {
            while (true)
            {
                string id = Input.ReadText("Student ID number (e.g. 2024-00123): ");

                bool valid = true;
                foreach (char c in id)
                {
                    if (!char.IsDigit(c) && c != '-') valid = false;
                }

                if (!valid)
                {
                    Console.WriteLine("ID number can only contain digits and dashes.");
                }
                else if (FindAccount(id) != null)
                {
                    Console.WriteLine("That ID number is already registered.");
                }
                else
                {
                    return id;
                }
            }
        }

        static string ReadDegreeProgram()
        {
            return Input.ReadText("Program (e.g., BSIT, BSCS, BS Accountancy): ");
        }


        // Asks for a new password twice until both match (at least 4 characters)
        static string ReadNewPassword(string prompt)
        {
            while (true)
            {
                string password = Input.ReadPassword(prompt);
                if (password.Length < 4)
                {
                    Console.WriteLine("Password must be at least 4 characters.");
                    continue;
                }

                string confirm = Input.ReadPassword("Confirm password: ");
                if (confirm != password)
                {
                    Console.WriteLine("Passwords do not match. Please try again.");
                    continue;
                }
                return password;
            }
        }

        // Returns the new password, or null if the current password was wrong
        static string ChangePassword(string currentPassword)
        {
            string old = Input.ReadPassword("Current password: ");
            if (old != currentPassword)
            {
                Console.WriteLine("Wrong password. Password not changed.");
                return null;
            }

            string newPassword = ReadNewPassword("New password: ");
            if (newPassword == currentPassword)
            {
                Console.WriteLine("That is the same as your current password. Password not changed.");
                return null;
            }
            return newPassword;
        }

        static void ChangeUserPassword()
        {
            string newPassword = ChangePassword(current.Password);
            if (newPassword == null) return;

            current.Password = newPassword;
            files.SaveAccounts(accounts);
            Console.WriteLine("Password changed! Use your new password next time you log in.");
        }

        static void ChangeAdminPassword()
        {
            string newPassword = ChangePassword(adminPassword);
            if (newPassword == null) return;

            adminPassword = newPassword;
            files.SaveAdminPassword(adminPassword);
            Console.WriteLine("Admin password changed!");
        }

        // Adds one line to user_history.txt, e.g. "juan_dc logged in at 3:51 PM"
        static void LogActivity(Account a, string action)
        {
            files.AddHistory(new HistoryEntry(a.Username, a.Role, DateTime.Now, action));
        }

        // ---------------- semesters / months ----------------
        // Students: their registered semesters (newest first) and "+ Add a new semester".
        // A new one is registered and saved in users/<username>/semesters.txt.
        static string SelectSemester(string question)
        {
            string addNew = "+ Add a new semester";
            string picked = addNew;
            if (current.Periods.Count > 0)
            {
                List<string> options = new List<string>();
                for (int i = current.Periods.Count - 1; i >= 0; i--) options.Add(current.Periods[i]);
                options.Add(addNew);
                picked = Input.Choose(question, options.ToArray());
            }
            if (picked != addNew) return picked;

            string semester = Input.ReadSemester();
            RegisterPeriod(current.Periods, semester, current.PeriodFile());
            return semester;
        }

        // Adds a semester / month to the user's list and saves its .txt file (only if it is new)
        static void RegisterPeriod(List<string> list, string period, string file)
        {
            if (list.Contains(period)) return;
            list.Add(period);
            TaskItem.SortPeriods(list);
            files.SavePeriods(current);
            Console.WriteLine("Registered: " + period + "  (saved in " + file + ")");
        }

        // Workers' tasks and activities, and a working student's work tasks, are sorted by month
        static bool UsesMonth(TaskItem t)
        {
            if (current is Worker) return true;
            return current is WorkingStudent && t.IsWorkTask();
        }

        // Puts a task in the month and year of its date, e.g. Dec 25, 2026 -> "December 2026"
        static void SortIntoMonth(TaskItem t)
        {
            t.Period = TaskItem.MonthPeriod(t.DueDate);
            if (current is WorkingStudent ws) RegisterPeriod(ws.WorkMonths, t.Period, ws.MonthFile());
            else RegisterPeriod(current.Periods, t.Period, current.PeriodFile());
        }

        // At log-in, tasks saved by an older version are sorted too:
        // month-based tasks go into the month of their date, and a student's task
        // without a semester goes into the semester its date falls in.
        static void SortOldTasks()
        {
            bool changed = false;
            foreach (TaskItem t in manager.Tasks)
            {
                if (UsesMonth(t))
                {
                    if (t.Period != TaskItem.MonthPeriod(t.DueDate))
                    {
                        SortIntoMonth(t);
                        changed = true;
                    }
                }
                else if (TaskItem.IsSemester(t.Period))
                {
                    RegisterPeriod(current.Periods, t.Period, current.PeriodFile());
                }
                else
                {
                    t.Period = TaskItem.SemesterOf(t.DueDate);
                    RegisterPeriod(current.Periods, t.Period, current.PeriodFile());
                    changed = true;
                }
            }
            if (changed) Update();
        }

        static void CreateAccount()
        {
            Input.ClearScreen();
            Input.Banner("CREATE ACCOUNT");

            string type = Input.Choose("What type of account?", "Student", "Worker", "Working Student", "Cancel");
            if (type == "Cancel") return;
            Console.WriteLine("Account type: " + type);

            string username = ReadNewUsername();
            string password = ReadNewPassword("Password (at least 4 characters): ");
            Account account;

            if (type == "Student")
            {
                string id = ReadNewIdNumber();
                string program = ReadDegreeProgram();
                account = new Student(username, password, id, program, new List<string>());
            }
            else if (type == "Worker")
            {
                string workplace = Input.ReadText("Workplace / Company: ");
                string position = Input.ReadText("Position / Job title: ");
                account = new Worker(username, password, workplace, position);
            }
            else
            {
                string id = ReadNewIdNumber();
                string program = ReadDegreeProgram();
                string workplace = Input.ReadText("Workplace / Company: ");
                string position = Input.ReadText("Position / Job title: ");
                account = new WorkingStudent(username, password, id, program, new List<string>(), workplace, position);
            }

            accounts.Add(account);
            files.SaveAccounts(accounts);
            LogActivity(account, "Created account");

            Console.WriteLine("\nAccount created successfully! Please log in to continue.");
            Input.Pause();
            Login();
        }

        static void Login()
        {
            Input.ClearScreen();
            Input.Banner("LOG IN");

            if (accounts.Count == 0)
            {
                Console.WriteLine("No accounts yet. Please create an account first.");
                Input.Pause();
                return;
            }

            string name = Input.ReadText("Username (students may use ID number): ");
            Account account = FindAccount(name);
            if (account == null)
            {
                Console.WriteLine("No account found with that username or ID number.");
                Input.Pause();
                return;
            }

            for (int triesLeft = 3; triesLeft > 0; triesLeft--)
            {
                string password = Input.ReadPassword("Password: ");
                if (password == account.Password)
                {
                    OpenPortal(account);
                    return;
                }
                Console.WriteLine("Wrong password. Tries left: " + (triesLeft - 1));
            }
            Console.WriteLine("Too many wrong attempts. Returning to main menu.");
            Input.Pause();
        }

        static void OpenPortal(Account account)
        {
            current = account;
            manager = account.Tasks;
            LogActivity(account, "Logged in");

            Input.ClearScreen();
            Input.Banner(account.Role.ToUpper() + " PORTAL  -  " + account.Username);

            manager.Tasks = files.LoadTasks(account);   // loaded after the clear, so errors stay visible
            manager.Sort();
            SortOldTasks();

            UserMenu();   // the menu shows up right after logging in
            if (accounts.Contains(account)) LogActivity(account, "Logged out");   // a deleted account is logged in DeleteMyAccount

            current = null;
            manager = null;
        }

        // ---------------- task actions (shared by every user type) ----------------
        // Lists every task and activity with its semester / month.
        // Returns the chosen one's index in manager.Tasks, or -1.
        static int PickTask(string action)
        {
            if (manager.Tasks.Count == 0)
            {
                Console.WriteLine("You have no tasks or activities yet.");
                return -1;
            }

            List<string> items = new List<string>();
            foreach (TaskItem t in manager.Tasks)
            {
                string when = "";
                if (t.Period != "") when = t.Period + ", ";

                if (t.IsActivity)
                    items.Add("[Activity] " + t.Title + "  (" + when + t.Category + ", " + t.DueDate.ToString("MMM dd, yyyy") + ", " + t.GetStatus() + ")");
                else
                    items.Add("[Task] " + t.Title + "  (" + when + t.Subject + ", due " + t.DueDate.ToString("MMM dd, yyyy") + ", " + t.GetStatus() + ")");
            }
            return Input.ChooseIndex("Choose one to " + action + ":", items);
        }

        static void Update()
        {
            manager.Sort();
            files.SaveTasks(current, manager.Tasks);
        }

        // Sets the remark of a task: still not done, finished, or missed
        static void AskRemark(TaskItem t, string question)
        {
            string remark = Input.Choose(question,
                "Not done yet  (shows as Not finished / Late / Overdue)",
                "Finished",
                "Missed  (deadline passed and it was never done)");

            t.IsFinished = remark == "Finished";
            t.IsMissed = remark.StartsWith("Missed");
            Console.WriteLine("Remark: " + t.GetStatus());
        }

        // Students: semester first, then the date and the rest.
        // Workers: the date first; the task is sorted into the month and year of that date.
        // Working students: school tasks get a semester, work tasks the month of their date.
        static void AddTask()
        {
            string kind = Input.Choose("What do you want to add?", "Task", "Extracurricular activity", "Cancel");
            if (kind == "Cancel") return;
            if (kind == "Extracurricular activity")
            {
                AddActivity();
                return;
            }

            string semester = "";
            if (current is Student && !(current is WorkingStudent)) semester = SelectSemester("Which semester is this task for?");

            DateTime dueDate = Input.ReadDate("Due");
            if (current is Worker) Console.WriteLine("This task will be saved under " + TaskItem.MonthPeriod(dueDate) + ".");

            string title = Input.ReadText("Title: ");
            string subject = current.PickSubject();
            if (current is WorkingStudent && !subject.StartsWith("Work: ")) semester = SelectSemester("Which semester is this task for?");
            string category = Input.ReadText("Category (e.g., " + current.CategoryHint + "): ");
            int priority = Input.ReadPriority("Priority:");

            TaskItem task = new TaskItem(title, subject, category, dueDate, priority);
            if (UsesMonth(task)) SortIntoMonth(task);
            else task.Period = semester;
            if (dueDate.Date < DateTime.Today) AskRemark(task, "This deadline has already passed. What happened to this task?");

            manager.Tasks.Add(task);
            Console.WriteLine("Task added to " + task.Period + "! Status: " + task.GetStatus());
            Update();
        }

        static void SearchTasks()
        {
            Console.WriteLine("Search by title, subject, " + current.PeriodLabel.ToLower() + ", category, type (task/activity), status or date.");
            Console.WriteLine("Examples:  math   |   overdue   |   1st semester   |   december 2026");
            string keyword = Input.ReadText("Search: ");
            manager.Search(keyword, current.SubjectLabel, current.PeriodColumn);
        }

        // Marks a task as finished (or an activity as done)
        static void MarkAsFinished(TaskItem t)
        {
            if (t.IsFinished)
            {
                Console.WriteLine("That one is already finished.");
                return;
            }

            t.IsFinished = true;
            t.IsMissed = false;
            if (t.IsActivity) Console.WriteLine("Nice! Activity marked as done.");
            else Console.WriteLine("Great job! Task marked as finished.");
            Update();
        }

        // One place to change a task or activity:
        // mark it as finished, set its priority, or edit its details
        // One place to change a task or activity:
        // mark it as finished, set its priority, or edit its details
        static void EditTask()
        {
            int i = PickTask("edit");
            if (i == -1) return;

            TaskItem t = manager.Tasks[i];
            bool byMonth = UsesMonth(t);   // month-based tasks follow their date, so they have no "Semester" option

            if (t.IsActivity)
            {
                List<string> choices = new List<string> { "Mark as done", "Set priority", "Name", "Activity type" };
                if (!byMonth) choices.Add("Semester");
                choices.Add("Date");
                choices.Add("Cancel");

                string what = Input.Choose("What do you want to do with \"" + t.Title + "\"?", choices.ToArray());
                if (what == "Cancel") return;

                if (what == "Mark as done")
                {
                    MarkAsFinished(t);
                    return;
                }

                if (what == "Name") t.Title = Input.ReadText("New name: ");
                else if (what == "Activity type") t.Category = ReadActivityType();
                else if (what == "Semester") t.Period = SelectSemester("Move \"" + t.Title + "\" to which semester?");
                else if (what == "Date")
                {
                    t.DueDate = Input.ReadDate("Activity");
                    if (byMonth) SortIntoMonth(t);
                }
                else t.Priority = Input.ReadPriority("New priority for " + t.Title + ":");

                Console.WriteLine("Activity updated! (" + t.Period + ")");
                Update();
                return;
            }

            List<string> fields = new List<string> { "Mark as finished", "Set priority", "Title", current.SubjectLabel };
            if (!byMonth) fields.Add("Semester");
            fields.Add("Category");
            fields.Add("Due date");
            fields.Add("Remark (finished / missed)");
            fields.Add("Cancel");

            string field = Input.Choose("What do you want to do with \"" + t.Title + "\"?", fields.ToArray());
            if (field == "Cancel") return;

            if (field == "Mark as finished")
            {
                MarkAsFinished(t);
                return;
            }

            if (field == "Title") t.Title = Input.ReadText("New title: ");
            else if (field == "Category") t.Category = Input.ReadText("New category: ");
            else if (field == "Due date")
            {
                t.DueDate = Input.ReadDate("Due");
                if (byMonth) SortIntoMonth(t);   // a new date can mean a new month
            }
            else if (field == "Set priority") t.Priority = Input.ReadPriority("New priority for " + t.Title + ":");
            else if (field.StartsWith("Remark")) AskRemark(t, "Set the remark for \"" + t.Title + "\":");
            else if (field == "Semester") t.Period = SelectSemester("Move \"" + t.Title + "\" to which semester?");
            else
            {
                t.Subject = current.PickSubject();

                // A working student's task that changed between school and work gets the right kind of period
                if (UsesMonth(t)) SortIntoMonth(t);
                else if (!TaskItem.IsSemester(t.Period)) t.Period = SelectSemester("Which semester is this task for?");
            }

            Console.WriteLine("Task updated! (" + t.Period + ")");
            Update();
        }

        static void DeleteTask()
        {
            int i = PickTask("delete");
            if (i == -1) return;

            if (Input.Confirm("Delete \"" + manager.Tasks[i].Title + "\"?"))
            {
                manager.Tasks.RemoveAt(i);
                Console.WriteLine("Deleted.");
                Update();
            }
            else
            {
                Console.WriteLine("Delete cancelled.");
            }
        }

        // ---------------- progress views (My progress and the admin's Users progress) ----------------
        // One chart per semester / month, in time order under a heading for each year.
        // Each chart has the semester / month under its x-axis and its tasks table below.
        // Working students: school tasks (per semester) and work tasks (per month) are shown apart.
        static void ShowTaskProgress(Account a, TaskManager tm)
        {
            if (a is WorkingStudent)
            {
                ShowTasksPerPeriod(a, tm.Part("school"), "School tasks");
                ShowTasksPerPeriod(a, tm.Part("work"), "Work tasks");
            }
            else
            {
                ShowTasksPerPeriod(a, tm.Part("tasks"), "Tasks");
            }
        }

        static void ShowTasksPerPeriod(Account a, TaskManager part, string title)
        {
            if (part.Tasks.Count == 0)
            {
                Console.WriteLine();
                AnsiConsole.Write(new Rule("[yellow]" + Markup.Escape(title) + "[/]"));
                Console.WriteLine("No " + title.ToLower() + " yet.");
                return;
            }

            string lastYear = "";
            foreach (string period in part.PeriodsInOrder())
            {
                string year = TaskItem.PeriodYear(period);
                if (year != lastYear)
                {
                    TaskManager.YearHeading(year);
                    lastYear = year;
                }

                string name = period;
                if (name == "") name = "(no period)";

                TaskManager one = part.OnePeriod(period);
                one.ShowTaskChart(title + "  -  " + name, name);
                Console.WriteLine();
                AnsiConsole.MarkupLine("[bold]" + Markup.Escape(title + "  -  " + name) + "[/]");
                one.ViewTaskList(a.SubjectLabel, a.PeriodColumn, false);
            }
        }

        // Activities: one chart for all of them, then the activities listed per semester / month
        static void ShowActivityProgress(Account a, TaskManager tm)
        {
            TaskManager acts = tm.Part("activities");
            acts.ShowActivityChart("Extracurricular activities", "All " + a.PeriodLabel.ToLower() + "s");
            if (acts.Tasks.Count > 0) acts.ViewByPeriod(a.SubjectLabel, a.PeriodColumn);
        }

        // Every semester / month side by side (bar chart + summary table)
        static void ShowPeriodProgress(Account a, TaskManager tm)
        {
            if (a is WorkingStudent)
            {
                tm.Part("school").ShowPeriodChart("Semester", "School tasks");
                tm.Part("work").ShowPeriodChart("Month", "Work tasks");
            }
            else
            {
                tm.ShowPeriodChart(a.PeriodLabel, "");
            }
        }

        // The user's own progress. Each option shows only that chart on its own screen.
        static void MyProgressMenu()
        {
            while (true)
            {
                Input.ClearScreen();
                Input.Banner("MY PROGRESS  -  " + current.Username);

                string compare = "Compare " + current.PeriodLabel.ToLower() + "s";   // "Compare semesters" / "Compare months"
                string choice = Input.Choose("What do you want to see?",
                    "Task progress", "Extracurricular activities", compare, "Full progress (all charts)", "Back");
                if (choice == "Back") return;

                Input.ClearScreen();
                Input.Banner(choice.ToUpper());

                if (choice == "Task progress") ShowTaskProgress(current, manager);
                else if (choice == "Extracurricular activities") ShowActivityProgress(current, manager);
                else if (choice == compare) ShowPeriodProgress(current, manager);
                else
                {
                    ShowTaskProgress(current, manager);
                    ShowActivityProgress(current, manager);
                    ShowPeriodProgress(current, manager);
                }

                Input.Pause();
            }
        }

        // Only Students and Working Students have courses to manage
        static void ManageCourses()
        {
            Student s = current as Student;
            if (s == null) return;

            while (true)
            {
                Input.ClearScreen();
                Input.Banner("MY COURSES  -  " + s.DegreeProgram);
                s.ViewCourses();
                Console.WriteLine();

                string choice = Input.Choose("Manage courses:", "Add course", "Rename course", "Remove course", "Back");
                if (choice == "Back") return;

                Input.ClearScreen();
                Input.Banner(choice.ToUpper());

                if (choice == "Add course") s.AddCourse();
                else if (choice == "Rename course") s.EditCourse();
                else if (choice == "Remove course") s.RemoveCourse();

                files.SaveAccounts(accounts);
                Input.Pause();
            }
        }

        // ---------------- extracurricular activities ----------------
        // Activities live in the same list as tasks (IsActivity = true, type stored in Category)
        static string ReadActivityType()
        {
            string picked = Input.Choose("What type of activity is it?",
                "Academic       (e.g., org meeting, seminar, quiz bee, research)",
                "Team Building  (e.g., outing, sports fest, company event)",
                "Leisure        (e.g., hobby, gym, travel, concert)");

            foreach (string type in TaskItem.ActivityTypes)
            {
                if (picked.StartsWith(type + " "))
                {
                    Console.WriteLine("Activity type: " + type);
                    return type;
                }
            }
            return TaskItem.ActivityTypes[0];
        }

        // Students say the semester first; workers' activities go into the month of their date
        static void AddActivity()
        {
            string semester = "";
            if (current is Student) semester = SelectSemester("Which semester is this activity for?");

            DateTime date = Input.ReadDate("Activity");
            if (current is Worker) Console.WriteLine("This activity will be saved under " + TaskItem.MonthPeriod(date) + ".");

            string name = Input.ReadText("Activity name: ");
            string type = ReadActivityType();
            int priority = Input.ReadPriority("Priority:");

            TaskItem a = new TaskItem(name, "-", type, date, priority);
            a.IsActivity = true;
            if (UsesMonth(a)) SortIntoMonth(a);
            else a.Period = semester;
            if (date.Date < DateTime.Today) a.IsFinished = Input.Confirm("This date has passed. Did you attend it?");

            manager.Tasks.Add(a);
            Console.WriteLine("Activity added to " + a.Period + "!");
            Update();
        }

        static void GiveFeedback()
        {
            string[] ratings =
            {
                "*****  5 - Excellent",
                "****   4 - Good",
                "***    3 - Okay",
                "**     2 - Poor",
                "*      1 - Very poor"
            };
            string picked = Input.Choose("How would you rate PulseTask?", ratings);
            int rating = 5 - Array.IndexOf(ratings, picked);
            Console.WriteLine("Your rating: " + rating + "/5");

            string message = Input.ReadText("Your feedback / suggestion: ");

            files.AddFeedback(new Feedback(current.Username, current.Role, DateTime.Now, rating, message));
            Console.WriteLine("Thank you! Your feedback was sent to the admin.");
        }

        // Returns true if the account was deleted (the user is then logged out)
        static bool DeleteMyAccount()
        {
            AnsiConsole.MarkupLine("[red]Warning:[/] this will delete your account. You will not be able to log in with it again.");
            if (!Input.Confirm("Are you sure you want to delete your account?"))
            {
                Console.WriteLine("Account not deleted.");
                return false;
            }

            string password = Input.ReadPassword("Enter your password to confirm: ");
            if (password != current.Password)
            {
                Console.WriteLine("Wrong password. Account not deleted.");
                return false;
            }

            string reason = Input.Choose("Why are you deleting your account?",
                "No longer needed", "Graduated / finished school", "Changed jobs",
                "Using another app", "Other (type it in)");
            if (reason == "Other (type it in)") reason = Input.ReadText("Reason: ");

            // Move the user's tasks to an archive file so the admin can still view them,
            // then delete the user's folder (the archived tasks keep their semesters / months)
            string archive = Path.Combine("deleted", "deleted_tasks_" + current.Username + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".txt");
            files.Save(manager.Tasks, archive);
            try
            {
                if (Directory.Exists(current.Folder())) Directory.Delete(current.Folder(), true);
            }
            catch (Exception ex)
            {
                Console.WriteLine("File Error: Could not remove the folder " + current.Folder() + ". (" + ex.Message + ")");
            }

            files.AddDeletedAccount(new DeletedAccount(current, DateTime.Now, reason, archive));
            LogActivity(current, "Deleted account");
            accounts.Remove(current);
            files.SaveAccounts(accounts);

            Console.WriteLine("Your account has been deleted. Thank you for using PulseTask. Goodbye!");
            return true;
        }

        // Same menu for Student, Worker and Working Student.
        // What changes per type (subject vs project, categories, school/work choice)
        // is handled by the account classes themselves.
        static void UserMenu()
        {
            while (true)
            {
                Input.ClearScreen();
                Input.Banner(current.Role.ToUpper() + " PORTAL  -  " + current.Username);

                List<string> options = new List<string>();
                options.Add("Add task / activity");
                options.Add("View my list");
                options.Add("Search");
                options.Add("Edit");
                options.Add("Delete");
                options.Add("My progress");
                options.Add("Deadline reminders");
                if (current is Student) options.Add("My courses");
                options.Add("My profile");
                options.Add("Change password");
                options.Add("Send feedback");
                options.Add("Delete my account");
                options.Add("Log out");

                string choice = Input.Choose("What do you want to do?", options.ToArray());
                if (choice == "Log out") return;

                if (choice == "My courses")
                {
                    ManageCourses();
                    continue;   // the courses screen has its own menu
                }

                if (choice == "My progress")
                {
                    MyProgressMenu();
                    continue;   // the progress screen has its own menu
                }


                // Each option gets its own clean screen: only that option's information is shown
                Input.ClearScreen();
                Input.Banner(choice.ToUpper());

                if (choice == "Add task / activity") AddTask();
                else if (choice == "View my list") manager.ViewByPeriod(current.SubjectLabel, current.PeriodColumn);
                else if (choice == "Search") SearchTasks();
                else if (choice == "Edit") EditTask();
                else if (choice == "Delete") DeleteTask();
                else if (choice == "Deadline reminders") manager.DeadlineReminder();
                else if (choice == "My profile") current.ShowProfile();
                else if (choice == "Change password") ChangeUserPassword();
                else if (choice == "Send feedback") GiveFeedback();
                else if (choice == "Delete my account")
                {
                    if (DeleteMyAccount())
                    {
                        Input.Pause();
                        return;   // account is gone, back to the main menu
                    }
                }

                Input.Pause();
            }
        }

        // ---------------- admin ----------------
        static void AdminLogin()
        {
            Input.ClearScreen();
            Input.Banner("ADMIN LOG IN");

            string password = Input.ReadPassword("Admin password: ");
            if (password != adminPassword)
            {
                Console.WriteLine("Access denied.");
                Input.Pause();
                return;
            }
            AdminMenu();
        }

        static void ShowAllAccounts()
        {
            Console.WriteLine();
            if (accounts.Count == 0)
            {
                Console.WriteLine("No registered users yet.");
                return;
            }

            Table table = new Table();
            table.Border(TableBorder.Square);
            table.AddColumn("No.");
            table.AddColumn("Username");
            table.AddColumn("Type");
            table.AddColumn("ID Number");
            table.AddColumn("Program");
            table.AddColumn("Courses");
            table.AddColumn("Workplace / Position");
            table.AddColumn("Tasks");

            for (int i = 0; i < accounts.Count; i++)
            {
                Account a = accounts[i];
                string id = "-";
                string program = "-";
                string courses = "-";
                string work = "-";

                if (a is Student s)
                {
                    id = s.IdNumber;
                    program = s.DegreeProgram;
                    if (s.Courses.Count > 0) courses = string.Join(", ", s.Courses);
                }
                if (a is Worker w) work = w.Workplace + " / " + w.Position;
                if (a is WorkingStudent ws) work = ws.Workplace + " / " + ws.Position;

                int taskCount = files.LoadTasks(a).Count;

                table.AddRow(
                    (i + 1).ToString(),
                    Markup.Escape(a.Username),
                    Markup.Escape(a.Role),
                    Markup.Escape(id),
                    Markup.Escape(program),
                    Markup.Escape(courses),
                    Markup.Escape(work),
                    taskCount.ToString()
                );
            }

            AnsiConsole.Write(table);
        }

        static Account PickAccount(string action)
        {
            if (accounts.Count == 0)
            {
                Console.WriteLine("No registered users yet.");
                return null;
            }

            List<string> names = new List<string>();
            foreach (Account a in accounts)
            {
                names.Add(a.Username + "  (" + a.Role + ")");
            }

            int n = Input.ChooseIndex("Choose a user to " + action + ":", names);
            if (n == -1) return null;
            return accounts[n];
        }

        static void AdminViewTasks()
        {
            Account a = PickAccount("view tasks of");
            if (a == null) return;

            TaskManager tm = new TaskManager();
            tm.Tasks = files.LoadTasks(a);
            tm.Sort();

            Console.WriteLine("\nTasks of " + a.Username + " (" + a.Role + "):");
            tm.ViewByPeriod(a.SubjectLabel, a.PeriodColumn);
        }

        // ADMIN ONLY: one menu for every progress report.
        // All users / Students / Workers / Working Students = graphs and data of that group.
        // One user = the same charts the user sees in "My progress".
        static void AdminProgressMenu()
        {
            while (true)
            {
                Input.ClearScreen();
                Input.Banner("USERS PROGRESS");

                string choice = Input.Choose("Whose progress do you want to see?",
                    "All users", "Students", "Workers", "Working Students", "One user", "Back to admin menu");
                if (choice == "Back to admin menu") return;

                Input.ClearScreen();
                if (choice == "One user") AdminOneUserProgress();
                else AdminGroupProgress(choice);
            }
        }

        // Pick one user, then see their task and activity charts
        static void AdminOneUserProgress()
        {
            Input.Banner("USERS PROGRESS  -  ONE USER");

            Account a = PickAccount("view progress of");
            if (a == null)
            {
                if (accounts.Count == 0) Input.Pause();   // "No registered users yet." stays on screen
                return;
            }

            ShowUserProgress(a);
        }

        // One user's own charts, on a clean screen
        // The admin picks one of the user's semesters / months (or all of them)
        // and sees the same charts and tables the user sees in My progress.
        static void ShowUserProgress(Account a)
        {
            TaskManager tm = new TaskManager();
            tm.Tasks = files.LoadTasks(a);
            tm.Sort();

            List<string> periods = tm.PeriodsInOrder();
            string all = "All (every " + a.PeriodLabel.ToLower() + ")";
            string picked = all;
            if (periods.Count > 1)
            {
                List<string> options = new List<string>();
                options.Add(all);
                for (int i = periods.Count - 1; i >= 0; i--)
                {
                    if (periods[i] == "") options.Add("(no period)");
                    else options.Add(periods[i]);
                }
                picked = Input.Choose("Which " + a.PeriodLabel.ToLower() + " of " + a.Username + "?", options.ToArray());
            }

            TaskManager shown = tm;
            if (picked != all) shown = tm.OnePeriod(picked == "(no period)" ? "" : picked);

            Input.ClearScreen();
            Input.Banner("PROGRESS OF " + a.Username.ToUpper() + "  (" + a.Role.ToUpper() + ")  -  " + picked);
            ShowTaskProgress(a, shown);
            ShowActivityProgress(a, shown);
            if (picked == all) ShowPeriodProgress(a, tm);
            Input.Pause();
        }

        // Graphs and data of one group: All users, Students, Workers or Working Students.
        // At the end the admin can open one member's own progress chart.
        static void AdminGroupProgress(string group)
        {
            bool allUsers = group == "All users";

            string role = "Student";
            if (group == "Workers") role = "Worker";
            else if (group == "Working Students") role = "Working Student";

            // 1) Find the users of this group (Role keeps Students and Working Students apart)
            //    "All users" takes every registered account.
            List<Account> members = new List<Account>();
            foreach (Account a in accounts)
            {
                if (allUsers || a.Role == role) members.Add(a);
            }

            Input.Banner("USERS PROGRESS  -  " + group.ToUpper());

            if (members.Count == 0)
            {
                if (allUsers) Console.WriteLine("No users are registered yet.");
                else Console.WriteLine("No " + group.ToLower() + " are registered yet.");
                Input.Pause();
                return;
            }

            // 2) Read each member's task file and count the statuses
            string[] labels = { "Finished", "Not finished", "Late", "Overdue", "Missed" };
            string[] colors = { "green", "dodgerblue1", "yellow", "red", "grey" };
            int[] totals = new int[labels.Length];                              // whole group, tasks
            int[] activityCounts = new int[TaskItem.ActivityTypes.Length];      // whole group, activities

            string[] names = new string[members.Count];
            int[] userTotal = new int[members.Count];
            int[] userFinished = new int[members.Count];
            int[] userLateOverdue = new int[members.Count];
            int[] userMissed = new int[members.Count];
            TaskManager everyone = new TaskManager();                           // all members' tasks, for the period chart

            Table table = new Table();
            table.Border(TableBorder.Square);
            table.AddColumn("Username");
            if (allUsers) table.AddColumn("Type");   // mixed groups, so show each user's type
            table.AddColumn("Details");
            table.AddColumn("Tasks");
            for (int k = 0; k < labels.Length; k++)
            {
                table.AddColumn("[" + colors[k] + "]" + labels[k] + "[/]");
            }
            table.AddColumn("Activities");
            table.AddColumn("Completion");

            for (int m = 0; m < members.Count; m++)
            {
                Account a = members[m];
                int[] counts = new int[labels.Length];
                int activities = 0;

                foreach (TaskItem t in files.LoadTasks(a))
                {
                    everyone.Tasks.Add(t);
                    if (t.IsActivity)
                    {
                        activities++;
                        int at = Array.IndexOf(TaskItem.ActivityTypes, t.Category);
                        if (at != -1) activityCounts[at]++;
                        continue;
                    }

                    int k = Array.IndexOf(labels, t.GetStatus());
                    if (k == -1) continue;
                    counts[k]++;
                    totals[k]++;
                }

                int taskCount = counts[0] + counts[1] + counts[2] + counts[3] + counts[4];
                names[m] = a.Username;
                userTotal[m] = taskCount;
                userFinished[m] = counts[0];
                userLateOverdue[m] = counts[2] + counts[3];
                userMissed[m] = counts[4];

                // Details depend on the account type
                string details = "";
                if (a is WorkingStudent ws) details = ws.DegreeProgram + " / " + ws.Position + " at " + ws.Workplace;
                else if (a is Student s) details = s.DegreeProgram + " (" + s.IdNumber + ")";
                else if (a is Worker w) details = w.Position + " at " + w.Workplace;

                string completion = "-";
                if (taskCount > 0) completion = (int)Math.Round(counts[0] * 100.0 / taskCount) + "%";

                List<string> cells = new List<string>();
                cells.Add(Markup.Escape(a.Username));
                if (allUsers) cells.Add(Markup.Escape(a.Role));
                cells.Add(Markup.Escape(details));
                cells.Add(taskCount.ToString());
                foreach (int c in counts) cells.Add(c.ToString());
                cells.Add(activities.ToString());
                cells.Add(completion);
                table.AddRow(cells.ToArray());
            }

            if (allUsers)
            {
                // How many of each type
                int students = 0, workers = 0, workingStudents = 0;
                foreach (Account a in members)
                {
                    if (a.Role == "Student") students++;
                    else if (a.Role == "Worker") workers++;
                    else if (a.Role == "Working Student") workingStudents++;
                }
                Console.WriteLine("All users registered: " + members.Count +
                                  "  (Students: " + students + ", Workers: " + workers +
                                  ", Working Students: " + workingStudents + ")");
            }
            else
            {
                Console.WriteLine(group + " registered: " + members.Count);
            }

            // Students and working students are grouped by semester, workers by month, All users by both
            string periodLabel = "Semester / month";
            string allPeriods = "All semesters and months";
            if (group == "Students" || group == "Working Students")
            {
                periodLabel = "Semester";
                allPeriods = "All semesters";
            }
            else if (group == "Workers")
            {
                periodLabel = "Month";
                allPeriods = "All months";
            }

            // 3) Graphs for the whole group (working students: school and work tasks apart)
            if (group == "Working Students")
            {
                everyone.Part("school").ShowTaskChart("Task Progress - " + group + " - school tasks", allPeriods);
                everyone.Part("work").ShowTaskChart("Task Progress - " + group + " - work tasks", "All months");
            }
            else
            {
                Console.WriteLine();
                AnsiConsole.Write(new Rule("[yellow]Task Progress - " + group + "[/]"));
                TaskManager.DrawBarChart(totals, labels, colors, "Number of tasks", allPeriods);
            }

            Console.WriteLine();
            AnsiConsole.Write(new Rule("[yellow]Extracurricular Activities - " + group + "[/]"));
            if (activityCounts[0] + activityCounts[1] + activityCounts[2] == 0)
            {
                Console.WriteLine("No activities yet.");
            }
            else
            {
                TaskManager.DrawBarChart(activityCounts, TaskItem.ActivityTypes, TaskItem.ActivityColors, "Number of activities", allPeriods);
            }

            if (group == "Working Students")
            {
                everyone.Part("school").ShowPeriodChart(periodLabel, group + " - school tasks");
                everyone.Part("work").ShowPeriodChart("Month", group + " - work tasks");
            }
            else
            {
                everyone.ShowPeriodChart(periodLabel, group);
            }

            // 4) One bar per user (same style as User progress)
            Console.WriteLine();
            AnsiConsole.Write(new Rule("[yellow]Progress per User - " + group + "[/]"));
            Console.WriteLine();
            AnsiConsole.MarkupLine("[gold1]GOLD = TOTAL TASKS[/]    [green]GREEN = FINISHED[/]    [red]RED = LATE / OVERDUE[/]    [grey]GREY = MISSED[/]");
            Console.WriteLine();
            DrawYearBars("Total Tasks", names, userTotal, "gold1");
            DrawYearBars("Finished Tasks", names, userFinished, "green");
            DrawYearBars("Late / Overdue Tasks", names, userLateOverdue, "red");
            DrawYearBars("Missed Tasks", names, userMissed, "grey");

            // 5) The data table
            AnsiConsole.Write(new Rule("[yellow]" + group + " - Data[/]"));
            AnsiConsole.Write(table);
            Console.WriteLine();

            // 6) Optional: open one user's own progress chart
            List<string> choices = new List<string>();
            foreach (Account a in members)
            {
                if (allUsers) choices.Add(a.Username + "  (" + a.Role + ")");
                else choices.Add(a.Username);
            }
            int n = Input.ChooseIndex("See one user's own progress chart?", choices, "Back");
            if (n == -1) return;

            ShowUserProgress(members[n]);
        }

        static void ReadFeedback()
        {
            List<Feedback> list = files.LoadFeedback();
            Console.WriteLine();

            if (list.Count == 0)
            {
                Console.WriteLine("No feedback received yet.");
                return;
            }

            Table table = new Table();
            table.Border(TableBorder.Square);
            table.AddColumn("No.");
            table.AddColumn("Date");
            table.AddColumn("From");
            table.AddColumn("Type");
            table.AddColumn("Rating");
            table.AddColumn("Message");

            int total = 0;
            for (int i = 0; i < list.Count; i++)
            {
                Feedback f = list[i];
                total += f.Rating;

                table.AddRow(
                    (i + 1).ToString(),
                    f.Date.ToString("MMM dd, yyyy HH:mm"),
                    Markup.Escape(f.Username),
                    Markup.Escape(f.Role),
                    new string('*', f.Rating) + " (" + f.Rating + "/5)",
                    Markup.Escape(f.Message)
                );
            }

            AnsiConsole.Write(table);
            double average = (double)total / list.Count;
            Console.WriteLine("Total feedback: " + list.Count + "   Average rating: " + average.ToString("0.0") + " / 5");
        }

        // Horizontal bars, one per year, value written at the end of the bar:
        //   2024 ████████████ 7
        //   2025 ██████████████ 8
        // Used for years (User history) and for usernames (Users progress)
        static void DrawYearBars(string title, string[] years, int[] values, string color)
        {
            int maxBar = 45;
            int max = 0;
            foreach (int v in values)
            {
                if (v > max) max = v;
            }

            // Labels can have different lengths (e.g. usernames), so line them up
            int labelWidth = 0;
            foreach (string label in years)
            {
                if (label.Length > labelWidth) labelWidth = label.Length;
            }

            int padding = labelWidth + 3 + (maxBar - title.Length) / 2;
            if (padding < 0) padding = 0;
            AnsiConsole.MarkupLine(new string(' ', padding) + "[bold]" + Markup.Escape(title) + "[/]");

            for (int i = 0; i < years.Length; i++)
            {
                int length = 0;
                if (max > 0) length = (int)Math.Round(values[i] * (double)maxBar / max);
                if (values[i] > 0 && length == 0) length = 1;

                AnsiConsole.MarkupLine("  " + Markup.Escape(years[i].PadLeft(labelWidth)) + " [" + color + "]" + new string('█', length) + "[/] " + values[i]);
            }
            Console.WriteLine();
        }

        // ADMIN ONLY: who used the program most recently, read from user_history.txt
        static void AdminUserHistory()
        {
            List<HistoryEntry> list = files.LoadHistory();
            if (list.Count == 0)
            {
                Console.WriteLine("No one has used the program yet.");
                Console.WriteLine("A line is added to user_history.txt when a user creates an account, logs in, logs out or deletes their account.");
                return;
            }

            // Bubble sort by date and time (newest first)
            for (int i = 0; i < list.Count - 1; i++)
            {
                for (int j = 0; j < list.Count - i - 1; j++)
                {
                    if (list[j].Date < list[j + 1].Date)
                    {
                        HistoryEntry temp = list[j];
                        list[j] = list[j + 1];
                        list[j + 1] = temp;
                    }
                }
            }

            // ---------- 1) Most recent users: one row per user, newest first ----------
            List<string> names = new List<string>();
            List<HistoryEntry> lastUse = new List<HistoryEntry>();
            List<int> logins = new List<int>();

            foreach (HistoryEntry h in list)
            {
                int who = names.IndexOf(h.Username);
                if (who == -1)
                {
                    names.Add(h.Username);
                    lastUse.Add(h);              // the list is newest first, so this is their latest use
                    logins.Add(0);
                    who = names.Count - 1;
                }
                if (h.Action == "Logged in") logins[who]++;
            }

            Console.WriteLine("From user_history.txt: " + list.Count + " entries, " + names.Count + " user(s).");
            Console.WriteLine();
            AnsiConsole.Write(new Rule("[yellow]Most recent users[/]"));

            Table users = new Table();
            users.Border(TableBorder.Square);
            users.AddColumn("No.");
            users.AddColumn("Username");
            users.AddColumn("Type");
            users.AddColumn("Last used");
            users.AddColumn("Last action");
            users.AddColumn("Log-ins");
            users.AddColumn("Account");

            for (int i = 0; i < names.Count; i++)
            {
                string status = "[green]Active[/]";
                if (FindAccount(names[i]) == null) status = "[grey]Deleted[/]";

                users.AddRow(
                    (i + 1).ToString(),
                    Markup.Escape(names[i]),
                    Markup.Escape(lastUse[i].Role),
                    lastUse[i].Date.ToString("MMM dd, yyyy  hh:mm tt"),
                    Markup.Escape(lastUse[i].Action),
                    logins[i].ToString(),
                    status
                );
            }
            AnsiConsole.Write(users);

            // ---------- 2) Log-ins per user (same bar style as Users progress) ----------
            Console.WriteLine();
            DrawYearBars("Log-ins per User", names.ToArray(), logins.ToArray(), "gold1");

            // ---------- 3) The latest activity, newest first ----------
            int shown = Math.Min(list.Count, 20);
            AnsiConsole.Write(new Rule("[yellow]Latest activity (" + shown + " of " + list.Count + ")[/]"));

            Table activity = new Table();
            activity.Border(TableBorder.Square);
            activity.AddColumn("No.");
            activity.AddColumn("Date and time");
            activity.AddColumn("Username");
            activity.AddColumn("Type");
            activity.AddColumn("Action");

            for (int i = 0; i < shown; i++)
            {
                HistoryEntry h = list[i];
                string color = "default";
                if (h.Action == "Logged in") color = "green";
                else if (h.Action == "Created account") color = "dodgerblue1";
                else if (h.Action == "Deleted account") color = "red";
                else if (h.Action == "Logged out") color = "grey";

                activity.AddRow(
                    (i + 1).ToString(),
                    h.Date.ToString("MMM dd, yyyy  hh:mm tt"),
                    Markup.Escape(h.Username),
                    Markup.Escape(h.Role),
                    "[" + color + "]" + Markup.Escape(h.Action) + "[/]"
                );
            }
            AnsiConsole.Write(activity);
            Console.WriteLine("Only the admin can see this report.");
        }

        static void AdminViewDeletedAccounts()
        {
            List<DeletedAccount> list = files.LoadDeletedAccounts();
            Console.WriteLine();

            if (list.Count == 0)
            {
                Console.WriteLine("No accounts have been deleted.");
                return;
            }

            Table table = new Table();
            table.Border(TableBorder.Square);
            table.AddColumn("No.");
            table.AddColumn("Username");
            table.AddColumn("Type");
            table.AddColumn("ID Number");
            table.AddColumn("Program");
            table.AddColumn("Workplace / Position");
            table.AddColumn("Deleted On");
            table.AddColumn("Reason");
            table.AddColumn("Tasks");

            List<string> names = new List<string>();
            for (int i = 0; i < list.Count; i++)
            {
                DeletedAccount d = list[i];
                Account a = d.Account;
                string id = "-";
                string program = "-";
                string work = "-";

                if (a is Student s)
                {
                    id = s.IdNumber;
                    program = s.DegreeProgram;
                }
                if (a is Worker w) work = w.Workplace + " / " + w.Position;
                if (a is WorkingStudent ws) work = ws.Workplace + " / " + ws.Position;

                int taskCount = files.Load(d.TaskFile).Count;

                table.AddRow(
                    (i + 1).ToString(),
                    Markup.Escape(a.Username),
                    Markup.Escape(a.Role),
                    Markup.Escape(id),
                    Markup.Escape(program),
                    Markup.Escape(work),
                    d.DeletedOn.ToString("MMM dd, yyyy HH:mm"),
                    Markup.Escape(d.Reason),
                    taskCount.ToString()
                );
                names.Add(a.Username + "  (deleted " + d.DeletedOn.ToString("MMM dd, yyyy") + ")");
            }

            AnsiConsole.Write(table);
            Console.WriteLine("Total deleted accounts: " + list.Count);
            Console.WriteLine();

            int n = Input.ChooseIndex("View the archived tasks of a deleted account?", names, "Back");
            if (n == -1) return;

            TaskManager tm = new TaskManager();
            tm.Tasks = files.Load(list[n].TaskFile);
            tm.Sort();
            Console.WriteLine("\nArchived tasks of " + list[n].Account.Username + " (" + list[n].Account.Role + "):");
            tm.ViewByPeriod(list[n].Account.SubjectLabel, list[n].Account.PeriodColumn);
        }

        // ---------------- admin search ----------------
        // True when EVERY word typed appears somewhere in the text (capital letters don't matter)
        static bool HasAllWords(string text, string[] words)
        {
            string lower = text.ToLower();
            foreach (string w in words)
            {
                if (!lower.Contains(w)) return false;
            }
            return true;
        }

        // A date can be found as "december", "dec", "2025" or "2025-12-05"
        static string DateWords(DateTime date)
        {
            return date.ToString("MMMM dd yyyy") + " " + date.ToString("MMM") + " " + date.ToString("yyyy-MM-dd");
        }

        // Same status colors as the other tables
        static string StatusColor(string status)
        {
            if (status == "Finished" || status == "Done") return "green";
            if (status == "Late") return "yellow";
            if (status == "Overdue") return "red";
            if (status == "Missed") return "grey";
            return "dodgerblue1";   // Not finished / Upcoming
        }

        // Short description of an account, e.g. "BSIT (2023-00145)" or "Barista at Bean Street Cafe"
        static string AccountDetails(Account a)
        {
            // WorkingStudent must be checked before Student (it IS a Student too)
            if (a is WorkingStudent ws) return ws.DegreeProgram + " (" + ws.IdNumber + ") / " + ws.Position + " at " + ws.Workplace;
            if (a is Student s) return s.DegreeProgram + " (" + s.IdNumber + ")";
            if (a is Worker w) return w.Position + " at " + w.Workplace;
            return "-";
        }

        // Prints one part of the search results, only when that part found something
        static void ShowSearchTable(string title, Table table, int count)
        {
            if (count == 0) return;

            Console.WriteLine();
            AnsiConsole.Write(new Rule("[yellow]" + Markup.Escape(title) + " (" + count + ")[/]"));
            AnsiConsole.Write(table);
        }

        // ADMIN ONLY: one search box for everything the admin can see.
        // It reads the accounts, every user's task file, deleted_accounts.txt, user_history.txt
        // and feedback.txt, then shows the matches in a separate table for each.
        // A result is shown when EVERY word typed is in it, e.g. "juan overdue" or "worker 2025".
        static void AdminSearch()
        {
            Console.WriteLine("Search registered users, their tasks and activities, deleted accounts, user history and feedback.");
            Console.WriteLine("Examples:  overdue   |   worker 2026   |   bsit   |   logged in   |   deleted");
            string keyword = Input.ReadText("Search: ");
            string[] words = keyword.ToLower().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            // Results get their own clean screen
            Input.ClearScreen();
            Input.Banner("SEARCH RESULTS FOR \"" + keyword + "\"");

            Table userTable = new Table();
            userTable.Border(TableBorder.Square);
            userTable.AddColumn("No.");
            userTable.AddColumn("Username");
            userTable.AddColumn("Type");
            userTable.AddColumn("Details");
            int userCount = 0;

            Table taskTable = new Table();
            taskTable.Border(TableBorder.Square);
            taskTable.AddColumn("No.");
            taskTable.AddColumn("User");
            taskTable.AddColumn("Type");
            taskTable.AddColumn("Title");
            taskTable.AddColumn("Subject / Project");
            taskTable.AddColumn("Semester / Month");
            taskTable.AddColumn("Category");
            taskTable.AddColumn("Date");
            taskTable.AddColumn("Status");
            int taskCount = 0;

            foreach (Account a in accounts)
            {
                string accountText = a.Username + " " + a.Role + " " + AccountDetails(a);
                if (a is Student st) accountText = accountText + " " + string.Join(" ", st.Courses);
                accountText = accountText + " " + string.Join(" ", a.Periods);
                if (a is WorkingStudent wst) accountText = accountText + " " + string.Join(" ", wst.WorkMonths);

                if (HasAllWords(accountText, words))
                {
                    userCount++;
                    userTable.AddRow(
                        userCount.ToString(),
                        Markup.Escape(a.Username),
                        Markup.Escape(a.Role),
                        Markup.Escape(AccountDetails(a))
                    );
                }

                foreach (TaskItem t in files.LoadTasks(a))
                {
                    string kind = "Task";
                    if (t.IsActivity) kind = "Activity";
                    string status = t.GetStatus();
                    string taskText = a.Username + " " + a.Role + " " + kind + " " + t.Title + " " + t.Subject + " " + t.Period + " " +
                                      t.Category + " " + status + " " + DateWords(t.DueDate);
                    if (!HasAllWords(taskText, words)) continue;

                    taskCount++;
                    taskTable.AddRow(
                        taskCount.ToString(),
                        Markup.Escape(a.Username),
                        kind,
                        Markup.Escape(t.Title),
                        Markup.Escape(t.Subject),
                        Markup.Escape(t.Period == "" ? "-" : t.Period),
                        Markup.Escape(t.Category),
                        t.DueDate.ToString("MMM dd, yyyy"),
                        "[" + StatusColor(status) + "]" + Markup.Escape(status) + "[/]"
                    );
                }
            }

            Table deletedTable = new Table();
            deletedTable.Border(TableBorder.Square);
            deletedTable.AddColumn("No.");
            deletedTable.AddColumn("Username");
            deletedTable.AddColumn("Type");
            deletedTable.AddColumn("Details");
            deletedTable.AddColumn("Deleted On");
            deletedTable.AddColumn("Reason");
            int deletedCount = 0;

            foreach (DeletedAccount d in files.LoadDeletedAccounts())
            {
                string deletedText = d.Account.Username + " " + d.Account.Role + " " + AccountDetails(d.Account) + " " +
                                     d.Reason + " deleted " + DateWords(d.DeletedOn);
                if (!HasAllWords(deletedText, words)) continue;

                deletedCount++;
                deletedTable.AddRow(
                    deletedCount.ToString(),
                    Markup.Escape(d.Account.Username),
                    Markup.Escape(d.Account.Role),
                    Markup.Escape(AccountDetails(d.Account)),
                    d.DeletedOn.ToString("MMM dd, yyyy HH:mm"),
                    Markup.Escape(d.Reason)
                );
            }

            // ---------- 4) User history (who used the program) ----------
            Table historyTable = new Table();
            historyTable.Border(TableBorder.Square);
            historyTable.AddColumn("No.");
            historyTable.AddColumn("Date and time");
            historyTable.AddColumn("Username");
            historyTable.AddColumn("Type");
            historyTable.AddColumn("Action");
            int historyCount = 0;

            foreach (HistoryEntry h in files.LoadHistory())
            {
                string historyText = h.Username + " " + h.Role + " " + h.Action + " " + DateWords(h.Date);
                if (!HasAllWords(historyText, words)) continue;

                historyCount++;
                historyTable.AddRow(
                    historyCount.ToString(),
                    h.Date.ToString("MMM dd, yyyy  hh:mm tt"),
                    Markup.Escape(h.Username),
                    Markup.Escape(h.Role),
                    Markup.Escape(h.Action)
                );
            }

            Table feedbackTable = new Table();
            feedbackTable.Border(TableBorder.Square);
            feedbackTable.AddColumn("No.");
            feedbackTable.AddColumn("Date");
            feedbackTable.AddColumn("From");
            feedbackTable.AddColumn("Type");
            feedbackTable.AddColumn("Rating");
            feedbackTable.AddColumn("Message");
            int feedbackCount = 0;

            foreach (Feedback f in files.LoadFeedback())
            {
                string feedbackText = f.Username + " " + f.Role + " " + f.Rating + "/5 " + f.Message + " " + DateWords(f.Date);
                if (!HasAllWords(feedbackText, words)) continue;

                feedbackCount++;
                feedbackTable.AddRow(
                    feedbackCount.ToString(),
                    f.Date.ToString("MMM dd, yyyy HH:mm"),
                    Markup.Escape(f.Username),
                    Markup.Escape(f.Role),
                    new string('*', f.Rating) + " (" + f.Rating + "/5)",
                    Markup.Escape(f.Message)
                );
            }
            int total = userCount + taskCount + deletedCount + historyCount + feedbackCount;
            if (total == 0)
            {
                Console.WriteLine("No results for \"" + keyword + "\". Try a shorter or different word.");
                return;
            }

            Console.WriteLine("Found " + total + " result(s):  Users " + userCount + "  |  Tasks / activities " + taskCount +
                              "  |  Deleted accounts " + deletedCount + "  |  User history " + historyCount +
                              "  |  Feedback " + feedbackCount);

            ShowSearchTable("Registered users", userTable, userCount);
            ShowSearchTable("Tasks and activities", taskTable, taskCount);
            ShowSearchTable("Deleted accounts", deletedTable, deletedCount);
            ShowSearchTable("User history", historyTable, historyCount);
            ShowSearchTable("Feedback", feedbackTable, feedbackCount);
        }

        static void AdminMenu()
        {
            while (true)
            {
                Input.ClearScreen();
                Input.Banner("ADMIN / DEVELOPER PANEL");

                string choice = Input.Choose("Admin options:",
                    "View users tasks", "Search", "Users progress", "Deleted accounts", "User history",
                    "View feedback", "Log out");
                if (choice == "Log out") return;

                if (choice == "Users progress")
                {
                    AdminProgressMenu();
                    continue;   // the progress screen has its own menu
                }

                // Each option gets its own clean screen: only that option's information is shown
                Input.ClearScreen();
                Input.Banner(choice.ToUpper());

                if (choice == "View users tasks") AdminViewTasks();             // pick a user, see their tasks
                else if (choice == "Search") AdminSearch();                     // search users, tasks, deleted accounts, history, feedback
                else if (choice == "Deleted accounts") AdminViewDeletedAccounts();
                else if (choice == "User history") AdminUserHistory();          // most recent users, read from user_history.txt
                else if (choice == "View feedback") ReadFeedback();             // ratings and messages from users

                Input.Pause();
            }
        }
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;   // so █ and ● show properly
            Console.Title = "PulseTask";
            accounts = files.LoadAccounts();
            adminPassword = files.LoadAdminPassword(adminPassword);

            while (true)
            {
                Input.ClearScreen();
                Input.Banner("MAIN MENU  -  use the arrow keys and press Enter");

                string choice = Input.Choose("Select an option:",
                    "Log in", "Create account", "Admin (Program Developer)", "Exit");

                if (choice == "Log in") Login();
                else if (choice == "Create account") CreateAccount();
                else if (choice == "Admin (Program Developer)") AdminLogin();
                else
                {
                    Console.WriteLine("Exiting program. Goodbye!");
                    break;
                }
            }
        }
    }
}




































 