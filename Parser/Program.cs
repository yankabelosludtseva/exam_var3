using Common;
using HtmlAgilityPack;
using Newtonsoft.Json;
using System.Data;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Parser
{
    internal class Program
    {
        public static float TimeUpdate = 60;
        public static int Month = 1;
        static string Url = "https://npet.permarea.ru/Novosti/2026/11/";
        public static List<News> News = new List<News>();

        public static string DebugFile = "debug.txt";
        static Stream StreamFile = File.Create(DebugFile);
        static TextWriterTraceListener WriterTraceListener = new TextWriterTraceListener(StreamFile);

        static System.Timers.Timer Timer;

        static async Task Main(string[] args)
        {
            Trace.Listeners.Add(WriterTraceListener);
            Trace.AutoFlush = true;

            Console.Write("Укажите частоту обновления контента: ");
            string timeUpdate = Console.ReadLine();
            if (String.IsNullOrEmpty(timeUpdate) == false)
                TimeUpdate = Convert.ToInt32(timeUpdate);

            Console.Write("Укажите период контента: ");
            string period = Console.ReadLine();
            if (String.IsNullOrEmpty(period) == false)
                Month = Convert.ToInt32(period);

            SyncGetContent();
            Timer = new System.Timers.Timer(TimeUpdate * 1000);
            Timer.Elapsed += TimerTick;
            Timer.Start();

            StartServer();

            Console.Read();
            Trace.Flush();

        }

        public static void StartServer()
        {
            IPEndPoint EndPoint = new IPEndPoint(
                IPAddress.Parse("127.0.0.1"), 5000);
            Socket sListner = new Socket(
                AddressFamily.InterNetwork,
                SocketType.Stream, 
                ProtocolType.Tcp);
            sListner.Bind(EndPoint);
            sListner.Listen(10);
            while (true)
            {
                Socket Handler = sListner.Accept();
                byte[] buffer = new byte[10485760];
                int Bytelenght = Handler.Receive(buffer);
                string Message = Encoding.UTF8.GetString((buffer), 0, Bytelenght);
                Command command = JsonConvert.DeserializeObject<Command>(Message);

                if(command.Message == "start")
                {
                    string Response = JsonConvert.SerializeObject(News);
                    buffer = Encoding.UTF8.GetBytes(Response);
                    Handler.Send(buffer);
                }
            }
        }

        public static void TimerTick(object sender, System.Timers.ElapsedEventArgs e) => SyncGetContent();

        public static async Task SyncGetContent()
        {
            string Content = await GetContent();
            ParseContent(Content);
        }

        public static async Task<string> GetContent()
        {
            Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": выполнение запроса");
            try
            {
                WebRequest Request = WebRequest.Create(Url);
                using(HttpWebResponse Response = (HttpWebResponse)Request.GetResponse())
                {
                    string Content = new StreamReader(Response.GetResponseStream()).ReadToEnd();
                    Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": контент получен");
                    Trace.WriteLine(Content);

                    return Content;
                }
            }
            catch(Exception ex)
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ":  ошибка получения контента" + ex.Message);
                return null;
            }
        }

        public static bool ParseContent(string content)
        {
            try
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": парсинг полученного контента");

                var Html = new HtmlDocument();
                Html.LoadHtml(content);

                var Document = Html.DocumentNode;
                HtmlNodeCollection ContentNews = Document.SelectNodes("//div[contains(@class, 'section')]");

                if (ContentNews == null || ContentNews.Count == 0) return false;

                foreach (var ContentNew in ContentNews)
                {
                    string Title = ContentNew.SelectSingleNode(".//*[@class='titlenews']").InnerText;
                    string Date = ContentNew.SelectSingleNode(".//*[@class='date']").InnerText;
                    string Anons = ContentNew.SelectSingleNode(".//*[@class='anonsnews']").InnerText;
                    string SrcImg = ContentNew.SelectSingleNode(".//img")?.GetAttributeValue("src", "") ?? "";
                    string UrlNew = ContentNew.SelectSingleNode(".//*[@class='titlenews']").GetAttributeValue("href", "");

                    DateTime DateNew = DateTime.Parse(Date);

                    if(DateNew.Year == DateTime.Now.Year && DateNew.Month < Month) return false;
                    if (DateNew.Month != Month) continue;

                    News.Add(new Common.News(
                        Title,
                        DateNew,
                        Anons,
                        SrcImg,
                        UrlNew));
                }
                return true;
            }
            catch (Exception ex)
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ":  ошибка парсинга" + ex.Message);
                return false;
            }
        }
    }
}
