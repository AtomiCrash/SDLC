public static class Checks
{
    public static void Run()
    {
        int count=0;
        void Verify(string name, bool ok)
        {
            if (!ok) throw new Exception(name);
            Console.WriteLine($"OK {++count}. {name}");
        }
        bool Blocked(Action action)
        {
            try { action(); return false; }
            catch (InvalidOperationException) { return true; }
        }
        var m=new LessonDemo();
        Purchase Row()=>m.Snapshot().Rows[0];
        void NewPack(){ m.Change("reset"); m.Change("pack"); m.Change("send",1); m.Change("success",1); }
        m.Change("pack");
        Verify("Создание и цена",Row().Amount==160 && Row().State=="Создан");
        m.Change("send",1);
        Verify("Ожидание без начисления",Row().Left==0 && Blocked(()=>m.Change("spend",1)));
        foreach(string op in new[]{"decline","cancel"})
        {
            m.Change("reset");m.Change("pack");m.Change("send",1);m.Change(op,1);
            Verify(op,Row().Left==0 && Row().State==(op=="decline"?"Отклонён":"Отменён"));
        }
        NewPack();
        for(int i=0;i<3;i++)m.Change("spend",1);
        m.Change("success",1);
        Verify("Повтор результата",Row().Left==5);
        for(int i=0;i<15;i++)m.Change("day");
        Verify("Границы срока",Blocked(()=>m.Change("freeze",1,0)) && Blocked(()=>m.Change("freeze",1,15)));
        m.Change("freeze",1,7);
        Verify("Семь дней",Row().Resume==new DateOnly(2026,12,12) && Row().Expires==new DateOnly(2026,12,27)
            && Row().Expires?.AddDays(-3)==new DateOnly(2026,12,24) && Row().Left==5 && Blocked(()=>m.Change("spend",1)));
        for(int i=0;i<7;i++)m.Change("day");
        Verify("Возобновление",Row().Status(m.Snapshot().Today)=="Активен" && Blocked(()=>m.Change("freeze",1,1)));
        foreach(int n in new[]{1,14}){NewPack();m.Change("freeze",1,n);Verify($"Допустимый срок {n}",Row().Status(m.Snapshot().Today)=="Заморожен");}
        Verify("Возврат без одобрения запрещён",Blocked(()=>m.Change("return",1)));
        m.Change("request",1);m.Change("approve",1);m.Change("return",1);m.Change("return",1);
        Verify("Повтор возврата",Row().Refund=="Возвращено" && Blocked(()=>m.Change("spend",1)));
        m.Change("single");m.Change("send",2);m.Change("success",2);m.Change("spend",2);
        Verify("Разовое занятие",Row().Left==0 && Blocked(()=>m.Change("spend",2)));
        Console.WriteLine($"Пройдено проверок: {count}");
    }
}
