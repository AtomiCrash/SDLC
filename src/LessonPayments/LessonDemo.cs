public record Purchase(int Id, bool Pack, int Amount, string State, DateOnly Created,
    int Left=0, DateOnly? Expires=null, DateOnly? Resume=null, string Refund="Нет", string Client="Анна")
{
    public string Status(DateOnly now) => Refund=="Возвращено" ? "Возвращён" :
        State!="Оплачен" ? "Не выдан" : Left==0 ? "Исчерпан" :
        now>=Expires ? "Истёк" : now<Resume ? "Заморожен" : "Активен";
}

public sealed class LessonDemo
{
    readonly object gate = new();
    readonly IStateStore store;
    Snapshot current;
    static Snapshot Empty() => new(new(2026,11,20), [], []);

    public LessonDemo(IStateStore? storage = null)
    {
        store = storage ?? new MemoryStore();
        current = store.Load() ?? Empty();
    }

    public Snapshot Snapshot(HistoryFilter? filter = null)
    {
        lock (gate)
        {
            var rows = current.Rows.Where(p => filter?.Matches(p) ?? true).ToArray();
            var ids = rows.Select(p => p.Id).ToHashSet();
            return new(current.Today, rows, current.Notices.Where(n => ids.Contains(n.OrderId)).ToArray());
        }
    }

    public string Change(string operation, int id=0, int days=0, string client="Анна")
    {
        lock (gate)
        {
            var before = current;
            var today = before.Today;
            var rows = before.Rows.ToList();
            var notices = before.Notices.ToList();
            string message;
            void Register(Purchase p, string kind, DateOnly target)
            {
                if (!notices.Any(n => n.OrderId==p.Id && n.Kind==kind && n.Target==target))
                    notices.Insert(0,new(p.Id,kind,target,today));
            }
            if (operation=="reset")
            {
                rows.Clear();
                notices.Clear();
                today = Empty().Today;
                message = "Демо начато заново.";
            }
            else if (operation=="day")
            {
                today = today.AddDays(1);
                foreach(var row in rows)
                {
                    if (!row.Pack || row.State!="Оплачен" || row.Refund=="Возвращено" ||
                        row.Left<=0 || row.Expires is not DateOnly end) continue;
                    if ((today==end.AddDays(-3) && row.Status(today)=="Активен") || (today==row.Resume && today>end.AddDays(-3) && today<end))
                        Register(row,"Окончание через три дня или раньше",end);
                    if (today==end) Register(row,"Срок истёк",end);
                }
                message = "Начался новый день.";
            }
            else if (operation is "single" or "pack")
            {
                if (client is not ("Анна" or "Иван")) throw new InvalidOperationException("Выберите клиента.");
                bool pack = operation=="pack";
                rows.Insert(0,new(rows.Count+1,pack,pack?160:25,"Создан",today,Client:client));
                message = "Проверьте сумму и подтвердите заказ.";
            }
            else
            {
                int index = rows.FindIndex(x => x.Id==id);
                if(index<0) throw new InvalidOperationException("Заказ не найден.");
                var p = rows[index];
                var next=operation switch
                {
                    "send" when p.State=="Создан" => p with { State="Ожидает" },
                    "success" when p.State=="Ожидает" => p with {
                        State="Оплачен",Left=p.Pack?8:1,Expires=today.AddDays(p.Pack?30:7) },
                    "success" when p.State=="Оплачен" => p,
                    "cancel" when p.State=="Ожидает" => p with {State="Отменён"},
                    "decline" when p.State=="Ожидает" => p with {State="Отклонён"},
                    "spend" when p.Status(today)=="Активен" => p with {Left=p.Left-1},
                    "freeze" when p.Pack && p.Status(today)=="Активен" && p.Resume==null && days is >=1 and <=14
                        => p with {Resume=today.AddDays(days),Expires=p.Expires!.Value.AddDays(days)},
                    "request" when p.State=="Оплачен" && p.Refund=="Нет" => p with {Refund="Заявка"},
                    "approve" when p.Refund=="Заявка" => p with {Refund="Одобрен"},
                    "return" when p.Refund=="Одобрен" => p with {Refund="Возвращено"},
                    "return" when p.Refund=="Возвращено" => p,
                    _ => throw new InvalidOperationException("Действие недоступно. Проверьте статус, срок и остаток.")
                };
                if (next==p) return "Повтор сообщения. Данные не изменились.";
                rows[index] = next;
                if (p.State=="Ожидает" && next.State!=p.State) Register(next,next.State,today);
                message = $"Заказ № {id} обновлён.";
            }
            var updated = new Snapshot(today,rows.ToArray(),notices.ToArray());
            store.Save(updated);
            current = updated;
            return message;
        }
    }
}
