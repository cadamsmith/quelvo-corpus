namespace Fenwick.Assets.Web.Models
{
    public class PagerModel
    {
        public int Page { get; set; }

        public int PageSize { get; set; }

        public int Total { get; set; }

        public string Action { get; set; }

        public string Search { get; set; }

        public int PageCount
        {
            get { return (Total + PageSize - 1) / PageSize; }
        }
    }
}
