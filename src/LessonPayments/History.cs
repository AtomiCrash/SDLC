public record HistoryFilter(DateOnly? From = null, DateOnly? To = null,
    string? Client = null, string? State = null)
{
    public bool Matches(Purchase p) =>
        (From == null || p.Created >= From) && (To == null || p.Created <= To) &&
        (string.IsNullOrEmpty(Client) || p.Client == Client) &&
        (string.IsNullOrEmpty(State) || p.State == State);
}

public record Notice(int OrderId, string Kind, DateOnly Target, DateOnly Day);
public record Snapshot(DateOnly Today, Purchase[] Rows, Notice[] Notices);
public record HistoryPage(Snapshot Data, HistoryFilter Filter);
