public record Purchase(int Id, bool Pack, int Amount, string State, DateOnly Created,
    int Left=0, DateOnly? Expires=null, DateOnly? Resume=null, string Refund="Нет")
{
    public string Status(DateOnly now) => Refund=="Возвращено" ? "Возвращён" :
        State!="Оплачен" ? "Не выдан" : Left==0 ? "Исчерпан" :
        now>=Expires ? "Истёк" : now<Resume ? "Заморожен" : "Активен";
}
public record Snapshot(DateOnly Today, Purchase[] Rows);

// Один учебный клиент. События платёжного сервиса и смена роли задаются вручную.
public class LessonDemo
{
    readonly object gate=new();
    readonly Dictionary<int, Purchase> orders=new();
    DateOnly today=new(2026,11,20);
    public Snapshot Snapshot() { lock(gate) return new(today,orders.Values.Reverse().ToArray()); }

    public string Change(string operation,int id=0,int days=0)
    {
        lock(gate)
        {
            if (operation=="day") { today=today.AddDays(1); return "Начался новый день."; }
            if (operation=="reset") { orders.Clear(); today=new(2026,11,20); return "Демо начато заново."; }
            if (operation is "single" or "pack")
            {
                bool pack=operation=="pack";
                int number=orders.Count+1;
                orders.Add(number,new(number,pack,pack?160:25,"Создан",today));
                return "Проверьте сумму и подтвердите заказ.";
            }
            if (!orders.TryGetValue(id,out var p)) throw new InvalidOperationException("Заказ не найден.");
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
            orders[id]=next;
            return next==p ? "Повтор сообщения. Данные не изменились." : $"Заказ № {id} обновлён.";
        }
    }
}
