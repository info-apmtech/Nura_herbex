namespace Nuraherbex.Shared.Models;

// ---------------------------------------------------------------------------
// Follow-ups (tasks), journey plan, notifications and reports
// ---------------------------------------------------------------------------
public enum FollowUpStatus
{
    Pending = 1,
    Done = 2,
    Skipped = 3,
}

public static class FollowUpStatuses
{
    public const string Pending = "pending";
    public const string Done = "done";
    public const string Skipped = "skipped";
    public static readonly string[] All = [Pending, Done, Skipped];

    public static string ToCode(this FollowUpStatus status) => status switch
    {
        FollowUpStatus.Pending => Pending,
        FollowUpStatus.Done => Done,
        FollowUpStatus.Skipped => Skipped,
        _ => Pending,
    };

    public static bool TryParse(string? value, out FollowUpStatus status)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case Pending: status = FollowUpStatus.Pending; return true;
            case Done: status = FollowUpStatus.Done; return true;
            case Skipped: status = FollowUpStatus.Skipped; return true;
            default: status = default; return false;
        }
    }
}

public enum FollowUpSource
{
    Manual = 1,
    Journey = 2,
    System = 3,
}

public static class FollowUpSources
{
    public const string Manual = "manual";
    public const string Journey = "journey";
    public const string System = "system";
    public static readonly string[] All = [Manual, Journey, System];

    public static string ToCode(this FollowUpSource source) => source switch
    {
        FollowUpSource.Manual => Manual,
        FollowUpSource.Journey => Journey,
        FollowUpSource.System => System,
        _ => Manual,
    };

    public static bool TryParse(string? value, out FollowUpSource source)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case Manual: source = FollowUpSource.Manual; return true;
            case Journey: source = FollowUpSource.Journey; return true;
            case System: source = FollowUpSource.System; return true;
            default: source = default; return false;
        }
    }
}

public static class FollowUpTypes
{
    public const string Call = "call";
    public const string WhatsApp = "whatsapp";
    public const string Review = "review";
    public const string Reorder = "reorder";
    public const string Order = "order";
    public const string Other = "other";
    public static readonly string[] All = [Call, WhatsApp, Review, Reorder, Order, Other];
}

/// <summary>What happened when a follow-up was completed. Some outcomes also update the lead.</summary>
public static class FollowUpOutcomes
{
    public const string Done = "done";
    public const string Interested = "interested";
    public const string NotInterested = "not-interested";
    public const string Converted = "converted";
    public const string NoAnswer = "no-answer";
    public const string Callback = "callback";
    public static readonly string[] All = [Done, Interested, NotInterested, Converted, NoAnswer, Callback];
}

public class FollowUpDto
{
    public long Id { get; set; }
    public long LeadId { get; set; }
    public string LeadName { get; set; } = "";
    public string LeadPhone { get; set; } = "";
    public string? OrderId { get; set; }
    public long? AssignedToEmployeeId { get; set; }
    public string? AssignedToName { get; set; }
    public string Type { get; set; } = FollowUpTypes.Call;
    public string Title { get; set; } = "";
    public string? Notes { get; set; }
    public string? LeadNotes { get; set; }
    public string Priority { get; set; } = LeadPriorities.Normal;
    public string? SuggestedMessage { get; set; }
    public DateTime DueAt { get; set; }
    /// <summary>pending | done | skipped</summary>
    public string Status { get; set; } = "pending";
    public bool IsOverdue { get; set; }
    public string? Outcome { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CompletedBy { get; set; }
    public string? CreatedBy { get; set; }
    /// <summary>manual | journey | system</summary>
    public string Source { get; set; } = "manual";
    public string? StepKey { get; set; }
    public DateTime? RemindAt { get; set; }
    /// <summary>The task carries a WhatsApp message that can be sent from the app.</summary>
    public bool CanMessage { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class FollowUpCounts
{
    public int Overdue { get; set; }
    public int Today { get; set; }
    /// <summary>Pending, due tomorrow (Indian calendar day).</summary>
    public int Tomorrow { get; set; }
    /// <summary>Pending, due the day after tomorrow or later.</summary>
    public int Later { get; set; }
    /// <summary>Tomorrow and later together.</summary>
    public int Upcoming { get; set; }
    public int Done { get; set; }
    /// <summary>Pending WhatsApp messages due today or earlier that can be sent straight from the list.</summary>
    public int Messages { get; set; }
    /// <summary>Messages sent from follow-ups in the last 30 days.</summary>
    public int Sent { get; set; }
}

public class FollowUpListResponse : ApiResult
{
    public List<FollowUpDto> Items { get; set; } = new();
    public FollowUpCounts Counts { get; set; } = new();
}

public class FollowUpCreateRequest
{
    public long LeadId { get; set; }
    public string Type { get; set; } = FollowUpTypes.Call;
    public string? Title { get; set; }
    public string? Notes { get; set; }
    public DateTime DueAt { get; set; }
    /// <summary>Admin only: who should do it. Defaults to the lead owner.</summary>
    public long? AssignedToEmployeeId { get; set; }
}

public class FollowUpCompleteRequest
{
    public string Outcome { get; set; } = FollowUpOutcomes.Done;
    public string? Note { get; set; }
    /// <summary>Required for "callback"; optional otherwise (a "no-answer" defaults to tomorrow).</summary>
    public DateTime? NextDueAt { get; set; }
}

public class FollowUpRescheduleRequest
{
    public DateTime DueAt { get; set; }
    public long? AssignedToEmployeeId { get; set; }
}

public class FollowUpSettingsDto : ApiResult
{
    /// <summary>Start the 15-day journey for every delivered order.</summary>
    public bool JourneyEnabled { get; set; } = true;
    /// <summary>Send journey messages by WhatsApp template without waiting for an employee (needs approved templates and customer opt-in).</summary>
    public bool AutoSend { get; set; }
    public int ReminderDays { get; set; } = 2;
    public List<JourneyStepDto> Steps { get; set; } = new();
}

public class FollowUpSettingsRequest
{
    public bool JourneyEnabled { get; set; } = true;
    public bool AutoSend { get; set; }
    public int ReminderDays { get; set; } = 2;
}

public class JourneyStepDto
{
    public string Key { get; set; } = "";
    public int Day { get; set; }
    public string Type { get; set; } = FollowUpTypes.WhatsApp;
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    /// <summary>True when a WhatsApp template is configured for automatic sending.</summary>
    public bool HasTemplate { get; set; }
}

public static class NotificationCategories
{
    public const string All = "all";
    public const string FollowUps = "followups";
    public const string Leads = "leads";
    public const string Orders = "orders";
    public const string Tasks = "tasks";

    public static string FromKind(string? kind) => (kind ?? "").ToLowerInvariant() switch
    {
        "overdue" or "due" or "reminder" => FollowUps,
        "lead" or "transfer" => Leads,
        "order" => Orders,
        _ => Tasks,
    };

    public static bool MatchesCategory(string? kind, string? category)
    {
        if (string.IsNullOrEmpty(category) || string.Equals(category, All, StringComparison.OrdinalIgnoreCase))
            return true;
        return string.Equals(FromKind(kind), category, StringComparison.OrdinalIgnoreCase);
    }
}

public class NotificationDto
{
    public long Id { get; set; }
    public string Kind { get; set; } = "info";
    public string Category { get; set; } = NotificationCategories.Tasks;
    public string Title { get; set; } = "";
    public string? Body { get; set; }
    public string? Link { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
}

public class WhatsAppActiveRequest { public bool Active { get; set; } }
public class WhatsAppActiveResponse : ApiResult { public bool Active { get; set; } }

public class NotificationListResponse : ApiResult
{
    public List<NotificationDto> Items { get; set; } = new();
    public int Unread { get; set; }
    public Dictionary<string, int> CategoryCounts { get; set; } = new();
}

// ---- Reports ----

public class FollowUpReportResponse : ApiResult
{
    public int Days { get; set; }
    public DateTime From { get; set; }
    public DateTime? To { get; set; }
    public int Due { get; set; }
    public int Done { get; set; }
    public int DoneOnTime { get; set; }
    public int Overdue { get; set; }
    public int Pending { get; set; }
    /// <summary>Done divided by due, 0-100.</summary>
    public int CompletionRate { get; set; }
    public int OnTimeRate { get; set; }
    public int AutoSent { get; set; }
    public int NewLeads { get; set; }
    public int ConvertedLeads { get; set; }
    public int ReviewRequests { get; set; }
    public int ReviewsReceived { get; set; }
    public int JourneysStarted { get; set; }
    public int Reorders { get; set; }
    public List<FollowUpReportRow> ByEmployee { get; set; } = new();
    public List<FollowUpReportRow> ByType { get; set; } = new();
    public List<JourneyReportRow> Journey { get; set; } = new();
    public List<FollowUpTrendPoint> Trend { get; set; } = new();
}

public class FollowUpReportRow
{
    public string Label { get; set; } = "";
    public long? EmployeeId { get; set; }
    public int Due { get; set; }
    public int Done { get; set; }
    public int Overdue { get; set; }
    public int OnTimePercent { get; set; }
    public int OpenLeads { get; set; }
    public int ConvertedLeads { get; set; }
}

public class JourneyReportRow
{
    public string StepKey { get; set; } = "";
    public string Title { get; set; } = "";
    public int Day { get; set; }
    public int Total { get; set; }
    public int Done { get; set; }
    public int AutoSent { get; set; }
    public int Pending { get; set; }
    public int Overdue { get; set; }
    public int Skipped { get; set; }
}

public class FollowUpTrendPoint
{
    public string Day { get; set; } = "";
    public int Due { get; set; }
    public int Done { get; set; }
}

/// <summary>Monthly WhatsApp sending allowance and how much of it has been used (Indian calendar month).</summary>
public class WhatsAppLimitDto : ApiResult
{
    /// <summary>Messages allowed per month; 0 means no limit.</summary>
    public int Limit { get; set; }
    public int Used { get; set; }
    public int Remaining { get; set; }
    public int Percent { get; set; }
    /// <summary>Admins are warned when usage passes this percentage.</summary>
    public int WarnPercent { get; set; } = 80;
    public string Month { get; set; } = "";
    public bool Reached { get; set; }
    public bool Warning { get; set; }
    /// <summary>Estimated cost in rupees of one approved-template message.</summary>
    public decimal CostTemplate { get; set; }
    /// <summary>Estimated cost in rupees of one free-form message (usually 0 inside the 24-hour reply window).</summary>
    public decimal CostText { get; set; }
    /// <summary>Monthly spend cap in rupees; 0 means no budget.</summary>
    public decimal Budget { get; set; }
    public decimal Spent { get; set; }
    public decimal BudgetRemaining { get; set; }
    public int SpentPercent { get; set; }
    public int TemplateCount { get; set; }
    public int TextCount { get; set; }
    public int DeliveredCount { get; set; }
    public int ReadCount { get; set; }
    public int FailedCount { get; set; }
    /// <summary>True when the message count limit is what stopped sending.</summary>
    public bool LimitHit { get; set; }
    /// <summary>True when the rupee budget is what stopped sending.</summary>
    public bool BudgetHit { get; set; }
}

public class WhatsAppLimitRequest
{
    public int Limit { get; set; }
    public int WarnPercent { get; set; } = 80;
    public decimal CostTemplate { get; set; }
    public decimal CostText { get; set; }
    public decimal Budget { get; set; }
}

// ---------------------------------------------------------------------------
// Reports (one generic shape so every report is a data table that can be exported)
// ---------------------------------------------------------------------------
public class ReportStat
{
    public string Label { get; set; } = "";
    public string Value { get; set; } = "";
    public string? Hint { get; set; }
    /// <summary>neutral | good | warn | bad</summary>
    public string Tone { get; set; } = "neutral";
}

public class ReportInfo
{
    public string Key { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
}

public class ReportListResponse : ApiResult
{
    public List<ReportInfo> Reports { get; set; } = new();
}

public class ReportResponse : ApiResult
{
    public string Key { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Period { get; set; } = "";
    public List<string> Columns { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
    public List<ReportStat> Summary { get; set; } = new();
    /// <summary>True when more records matched than are shown; narrow the dates for the rest.</summary>
    public bool Truncated { get; set; }
    /// <summary>Set when the report is limited to the signed-in person's own records.</summary>
    public string? ScopeNote { get; set; }
    /// <summary>Optional per-row detail shown when a row is expanded (the task audit trail), keyed by the first column of the row.</summary>
    public Dictionary<string, List<ReportDetailLine>> Details { get; set; } = new();
}

public class ReportDetailLine
{
    public string When { get; set; } = "";
    public string Actor { get; set; } = "";
    public string Text { get; set; } = "";
    /// <summary>activity | comment</summary>
    public string Kind { get; set; } = "activity";
}

public class EmployeePerformanceDto
{
    public long EmployeeId { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
    public string Designation { get; set; } = "";
    public int TotalLeads { get; set; }
    public int ProductionCount => LeadsConverted + FollowUpsDone + InterestedCount + NotInterestedCount;
    public int LeadsConverted { get; set; } // Orders Booked (Leads won)
    public int FollowUpsDone { get; set; }  // Follow-ups / Callback (1-2 days time / rescheduled)
    public int NoAnswerCount { get; set; }  // No answer follow-up (Excluded from Production)
    public int InterestedCount { get; set; } // Hot Leads / Interested
    public int NotInterestedCount { get; set; } // Not Interested
    public int PendingFollowUps { get; set; }
    public int OverdueFollowUps { get; set; }
    public decimal WinRatePercent { get; set; }
}

public class EmployeeDailyPerformanceDto
{
    public string Date { get; set; } = ""; // yyyy-MM-dd
    public long? EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public int ProductionCount => LeadsConverted + FollowUpsDone + InterestedCount + NotInterestedCount;
    public int LeadsConverted { get; set; } // Orders Booked
    public int FollowUpsDone { get; set; }  // Follow-ups / Callback
    public int NoAnswerCount { get; set; }  // No answer (Excluded from Production)
    public int InterestedCount { get; set; } // Hot Leads / Interested
    public int NotInterestedCount { get; set; } // Not Interested
}

public class EmployeePerformanceReportResponse : ApiResult
{
    public string Period { get; set; } = "";
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
    public int TotalProductionCount => TotalLeadsConverted + TotalFollowUpsDone + TotalInterestedCount + TotalNotInterestedCount;
    public int TotalLeadsConverted { get; set; } // Orders Booked
    public int TotalFollowUpsDone { get; set; }  // Follow-ups / Callback
    public int TotalNoAnswerCount { get; set; }  // No Answer (Excluded from Production)
    public int TotalInterestedCount { get; set; } // Hot Leads / Interested
    public int TotalNotInterestedCount { get; set; } // Not Interested
    public List<EmployeePerformanceDto> ByEmployee { get; set; } = new();
    public List<EmployeeDailyPerformanceDto> DailyBreakdown { get; set; } = new();
}

public class EmployeePerformanceDetailItemDto
{
    public long Id { get; set; }
    public long LeadId { get; set; }
    public string LeadName { get; set; } = "";
    public string LeadPhone { get; set; } = "";
    public string EmployeeName { get; set; } = "";
    public string Date { get; set; } = "";
    public string Time { get; set; } = "";
    public string Outcome { get; set; } = "";
    public string Notes { get; set; } = "";
    public string? Source { get; set; }
    public string? OrderId { get; set; }
    public decimal? OrderTotal { get; set; }
}

public class EmployeePerformanceDetailResponse : ApiResult
{
    public string Type { get; set; } = "";
    public string Title { get; set; } = "";
    public string Period { get; set; } = "";
    public string? EmployeeName { get; set; }
    public int TotalCount { get; set; }
    public List<EmployeePerformanceDetailItemDto> Items { get; set; } = new();
}


