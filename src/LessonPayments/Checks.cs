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
        var day = new DateOnly(2026,11,20);
        NewPack();
        m.Change("success",1);
        Verify("Одно уведомление об оплате",m.Snapshot().Notices.Length==1);
        m.Change("single",client:"Иван");
        m.Change("send",2);
        m.Change("decline",2);
        m.Change("day");
        m.Change("pack");
        m.Change("send",3);
        m.Change("success",3);
        var page=m.Snapshot(new(day,day,"Анна","Оплачен"));
        Verify("Совместный фильтр и границы",page.Rows.Length==1 && page.Rows[0].Id==1);
        Verify("Уведомления выбранного заказа",page.Notices.Length==1 && page.Notices[0].OrderId==1);
        Verify("Отказ второго клиента",m.Snapshot(new(Client:"Иван",State:"Отклонён")).Notices.Single().Kind=="Отклонён");
        Verify("Пустая выборка",m.Snapshot(new(Client:"Иван",State:"Оплачен")).Rows.Length==0);
        Verify("Все записи после сброса фильтра",m.Snapshot().Rows.Length==3);
        NewPack();
        for(int i=0;i<15;i++)m.Change("day");
        m.Change("freeze",1,7);
        for(int i=0;i<15;i++)m.Change("day");
        Verify("Старые даты писем отменены",m.Snapshot().Notices.Length==1);
        for(int i=0;i<4;i++)m.Change("day");
        var reminder=m.Snapshot().Notices.First();
        Verify("Письмо за три дня",reminder.Day==new DateOnly(2026,12,24) && reminder.Target==new DateOnly(2026,12,27));
        for(int i=0;i<3;i++)m.Change("day");
        Verify("Истечение и письмо в дату окончания",Row().Status(m.Snapshot().Today)=="Истёк" &&
               m.Snapshot().Notices.Length==3 && m.Snapshot().Notices[0].Kind=="Срок истёк");
        NewPack();
        m.Change("request",1);m.Change("approve",1);m.Change("return",1);
        for(int i=0;i<30;i++)m.Change("day");
        Verify("После возврата напоминаний нет",m.Snapshot().Notices.Length==1);
        var dir=Directory.CreateTempSubdirectory("SDLC-");
        try
        {
            string path=Path.Combine(dir.FullName,"test.json");
            var first=new LessonDemo(new JsonStateStore(path));
            first.Change("pack");first.Change("send",1);first.Change("success",1);
            first.Change("spend",1);first.Change("freeze",1,7);
            var second=new LessonDemo(new JsonStateStore(path));
            Verify("Восстановление истории из JSON",second.Snapshot().Rows.Single().Left==7 &&
                   second.Snapshot().Notices.Length==1 && Blocked(()=>second.Change("spend",1)));
            second.Change("reset");
            Verify("Сброс учебных записей",new LessonDemo(new JsonStateStore(path)).Snapshot().Rows.Length==0);
        }
        finally {dir.Delete(true);}
        var failed=new LessonDemo(new FailingStore());
        try {failed.Change("pack");throw new Exception("Пропущена ошибка сохранения");}
        catch(IOException){Verify("При сбое записи старые данные сохранены",failed.Snapshot().Rows.Length==0);}
        Console.WriteLine($"Пройдено проверок: {count}");
    }
}

internal sealed class FailingStore : IStateStore
{
    public Snapshot? Load() => null;
    public void Save(Snapshot value) => throw new IOException("Ожидаемый отказ тестового хранилища");
}
