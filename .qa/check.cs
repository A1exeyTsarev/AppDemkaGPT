using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using AppDemkaGPT;
using AppDemkaGPT.AppData;
using AppDemkaGPT.Pages;
public class Check {
 static MainWindow w;
 static Page page => (Page)AppFrame.MainFrame.Content;
 static T Get<T>(string name) where T:class => (T)page.FindName(name);
 static ListView ProductsList=>Get<ListView>("ListProduct");
 static ListView Lines=>Get<ListView>("ListItems");
 static ListView OrdersList=>Get<ListView>("ListOrders");
 static void Pump(){w.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.ApplicationIdle);}
 static IEnumerable<Button> Buttons(DependencyObject d){
  if(d is Button b) yield return b;
  foreach(var x in LogicalTreeHelper.GetChildren(d).OfType<DependencyObject>())
    foreach(var a in Buttons(x)) yield return a;
 }
 static void Layout(){
 Pump();w.UpdateLayout();
 foreach(var b in Buttons(page).Where(x=>x.IsVisible)){
 var r=b.TranslatePoint(new Point(b.ActualWidth,b.ActualHeight),w);
 if(r.X>w.ActualWidth || r.Y>w.ActualHeight)throw new Exception("outside "+b.Content);
 }
 }
 static bool yes;
 static string msg="";
 public static MessageBoxResult Show(string s,string t,MessageBoxButton buttons,MessageBoxImage icon,MessageBoxResult def=MessageBoxResult.OK){
  msg=s;
  if(buttons==MessageBoxButton.YesNo && def!=MessageBoxResult.No)throw new Exception("default");
  return buttons==MessageBoxButton.OK?MessageBoxResult.OK:yes?MessageBoxResult.Yes:MessageBoxResult.No;
 }
 static void Click(string caption,bool accept=false){
  msg="";yes=accept;
  var b=Buttons(page).Single(x=>x.Content.ToString()==caption);
  if(!b.IsVisible || !b.IsEnabled)throw new Exception("hidden "+caption);
  b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();Layout();
 }
 static void Assert(bool ok,string s){if(!ok)throw new Exception(s+" "+msg); Console.WriteLine("OK "+s);}
 static void Login(string name,int id){
  Get<TextBox>("TbLogin").Text=name;
  Click("Войти");
  Assert(page is ObuvPage && LoginPage.CurrentUserId==id && ((TextBlock)w.FindName("TbName")).Text==LoginPage.CurrentUserName,name);
 }
 static void Open(int id){
  ProductsList.SelectedItem=ProductsList.Items.Cast<Products>().Single(x=>x.Id==id);Pump();
 }
 static void Add(string q){Get<TextBox>("TbQuantity").Text=q;Click("В корзину");}
 static int Count(){using(var db=new ChudoObuvEntities())return db.Orders.Count();}
 static int Qty(){using(var db=new ChudoObuvEntities())return db.StockItems.Sum(x=>x.Quantity);}
 static void Select(int id){OrdersList.SelectedItem=OrdersList.Items.Cast<Orders>().Single(x=>x.Id==id);}
 [STAThread] public static int Main(){
 try{
 using(var db=new ChudoObuvEntities()){
 if(db.Database.Connection.Database!="ChudoObuvQA_01a2")throw new Exception("DB");
 }
 var app=new App();app.InitializeComponent();
 app.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
 w=(MainWindow)app.MainWindow; w.Width=930;w.Height=600;Pump();
 int count=Count(),qty=Qty();
 foreach(var s in new[]{"","  ","missing-user"}){Get<TextBox>("TbLogin").Text=s;Click("Войти");Assert(msg!=""&&page is LoginPage,"invalid login "+s);}
 Click("Войти как гость");Open(1);
 Assert(page is ObuvPage && !Get<Button>("BtnCart").IsVisible && !Get<Button>("BtnOrders").IsVisible && !Get<DockPanel>("Tools").IsVisible,"guest");
 Click("Выйти");Login("asidorova",3);
 Assert(!Get<Button>("BtnOrders").IsVisible,"client rights");
 foreach(var i in new[]{1,2}){
 Get<ComboBox>("SortBox").SelectedIndex=i;Get<ComboBox>("FilterBox").SelectedIndex=1;Get<TextBox>("SearchBox").Text="кроСС";
 var a=ProductsList.Items.Cast<Products>().Select(x=>x.SalePrice).ToArray();
 Assert(a.Length>1 && a.SequenceEqual(i==1?a.OrderBy(x=>x):a.OrderByDescending(x=>x)),"filter sort "+i);
 Get<ComboBox>("FilterBox").SelectedIndex=0;Get<TextBox>("SearchBox").Text="";
 }
 Open(1);
 foreach(var q in new[]{"","0","-1","1,5","abc","999"}){Add(q);Assert(page is ProductInfoPage && msg.Contains("целое"),"bad quantity "+q);}
 Add("1");Assert(!Get<StackPanel>("CustomerPanel").IsVisible,"customer hidden");
 Click("+");Assert(msg.Contains("Выберите"),"no selection");
 Lines.SelectedIndex=0;Click("−");Assert(msg!=""&&CartPage.Items[0].Quantity==1,"minimum");
 Lines.SelectedIndex=0;Click("+");Assert(CartPage.Items[0].Quantity==2,"plus");
 Lines.SelectedIndex=0;Click("−");Assert(CartPage.Items[0].Quantity==1,"minus");
 Click("Назад в каталог");Open(1);Add("20");Assert(msg.Contains("19"),"limit");Add("1");
 Assert(CartPage.Items.Count==1 && CartPage.Items[0].Quantity==2,"merge");
 Lines.SelectedIndex=0;Click("Удалить позицию");Click("Подтвердить заказ");Assert(msg.Contains("Добавьте"),"empty");
 Click("Назад в каталог");Open(1);Add("1");Click("Отказаться от заказа");Assert(page is CartPage && CartPage.Items.Count==1,"decline cancel");
 Click("Отказаться от заказа",true);Assert(CartPage.Items.Count==0&&Qty()==qty,"cancel");
 Open(14);Add("3");Click("Подтвердить заказ");Assert(Count()==count&&CartPage.Items.Count==1,"decline save");
 Click("Подтвердить заказ",true);Assert(page is ObuvPage && Count()==count+1&&Qty()==qty-3,"buy last");
 Open(14);Assert(!Get<WrapPanel>("BuyPanel").IsVisible && Get<ComboBox>("SizeBox").Items.Count==0,"sold out");
 Click("Назад в каталог");Click("Выйти");
 Login("papetrov",2);Click("Заказы");
 int last=OrdersList.Items.Cast<Orders>().Max(x=>x.Id);Select(last);Click("Состав заказа");
 Assert(!Get<WrapPanel>("EditPanel").IsVisible && Lines.Items.Count==1,"manager view");
 Click("Назад к заказам");Select(last);Click("Удалить заказ");Assert(Count()==count+1,"decline delete");
 Click("Удалить заказ",true);Assert(Qty()==qty && OrdersList.Items.Count==count,"manager delete");
 Click("Добавить заказ");Open(1);Add("2");Get<ComboBox>("CustomerBox").SelectedValue=3;
 Click("Назад в каталог");Open(2);Add("1");
 Assert((int)Get<ComboBox>("CustomerBox").SelectedValue==3,"customer retained");
 Click("Подтвердить заказ");Assert(msg.Contains("Сидорова"),"confirm customer");Click("Подтвердить заказ",true);
 Assert(page is OrdersPage && OrdersList.Items.Count==count+1 && Qty()==qty-3,"staff checkout");
 var order=OrdersList.Items.Cast<Orders>().OrderByDescending(x=>x.Id).First();
 Assert(order.UserId==3,"customer");
 Click("Назад в каталог");Click("Корзина");Assert((int)Get<ComboBox>("CustomerBox").SelectedValue==2,"reset after save");Click("Назад в каталог");Click("Выйти");Login("isivanov",1);Click("Заказы");Select(order.Id);Click("Состав заказа");
 Assert(Get<WrapPanel>("EditPanel").IsVisible && Lines.Items.Count==2,"admin view");
 var date=Get<DatePicker>("OrderDate");
 date.SelectedDate=new DateTime(2026,1,2);date.Text="31.02.2026";Pump();Assert(msg.Contains("дату"),"invalid date");
 Click("Сохранить дату");
 using(var db=new ChudoObuvEntities())Assert(db.Orders.Find(order.Id).OrderDate==order.OrderDate,"invalid date kept timestamp");
 date.SelectedDate=null;Click("Сохранить дату");Assert(msg.Contains("дату"),"empty date");
 date.SelectedDate=new DateTime(1700,1,1);Click("Сохранить дату");Assert(msg.Contains("1753"),"underflow");
 date.SelectedDate=new DateTime(2026,1,1);Click("Сохранить дату");
 using(var db=new ChudoObuvEntities())Assert(db.Orders.Find(order.Id).OrderDate.Year==2026 && db.Orders.Find(order.Id).OrderDate.Month==1 && db.Orders.Find(order.Id).OrderDate.TimeOfDay==order.OrderDate.TimeOfDay,"date and time");
 Lines.SelectedIndex=0;var line=(OrderItems)Lines.SelectedItem;
 Click("Удалить позицию");Assert(Lines.Items.Count==2 && Qty()==qty-3,"decline line");
 Click("Удалить позицию",true);Assert(Lines.Items.Count==1 && Qty()==qty-3+line.Quantity,"delete line");
 Lines.SelectedIndex=0;Click("Удалить позицию",true);Assert(msg.Contains("последней")&&Lines.Items.Count==1,"last line");
 Click("Назад к заказам");Select(order.Id);Click("Удалить заказ",true);
 Assert(Count()==count && Qty()==qty && OrdersList.Items.Count==count,"restored");
 Click("Назад в каталог");Click("Выйти");Assert(!AppFrame.MainFrame.CanGoBack,"logout");
 Login("asidorova",3);Open(14);Add("3");
 using(var other=new ChudoObuvEntities()){
 var stock=other.StockItems.Single(x=>x.ProductId==14);stock.Quantity=2;other.SaveChanges();
 Click("Подтвердить заказ",true);Assert(msg.Contains("Остаток")&&Count()==count,"concurrent stock rejected");
 Click("Назад в каталог");Click("Корзина");Lines.SelectedIndex=0;Click("−");Assert(CartPage.Items[0].Quantity==2,"adjust after conflict");Lines.SelectedIndex=0;Click("+");Assert(CartPage.Items[0].Quantity==2 && msg!="","no oversell");
 Click("Отказаться от заказа",true);
 Assert(ProductsList.Items.Cast<Products>().Single(x=>x.Id==14).Total==2,"refreshed after conflict");
 stock.Quantity=3;other.SaveChanges();
 }
 Click("Выйти");Login("papetrov",2);Open(1);Add("1");Get<ComboBox>("CustomerBox").SelectedValue=3;Click("Назад в каталог");Click("Выйти");Assert(CartPage.Items.Count==1 && page is ObuvPage,"cancel exit");Click("Выйти",true);Login("isivanov",1);Click("Корзина");Assert((int)Get<ComboBox>("CustomerBox").SelectedValue==1 && CartPage.Items.Count==0,"session isolation");w.Width=1240;w.Height=820;Click("Назад в каталог");Click("Заказы");Click("Состав заказа");Assert(msg.Contains("Выберите"),"missing order");Click("Удалить заказ");Assert(msg.Contains("Выберите"),"no selection delete");
 w.Close();return 0;
 }catch(Exception e){Console.WriteLine(e);Console.WriteLine(msg);return 1;}
 }
}
