namespace Common
{
    public class News
    {
        public string Title { get; set; }
        public DateOnly Date { get; set; }
        public string Anons { get; set; }
        public string SrcImg { get; set; }
        public string UrlNew { get; set; }

        public News(string title, DateOnly date, string anons, string srcImg, string urlNew)
        {
            Title = title;
            Date = date;
            Anons = anons;
            SrcImg = srcImg;
            UrlNew = urlNew;
            
        }
    }
}
