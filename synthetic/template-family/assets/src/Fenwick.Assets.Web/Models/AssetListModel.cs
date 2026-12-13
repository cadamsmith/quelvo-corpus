using System.Collections.Generic;
using Fenwick.Assets.Data;

namespace Fenwick.Assets.Web.Models
{
    public class AssetListModel
    {
        public string Search { get; set; }

        public IList<Asset> Items { get; set; }

        public PagerModel Pager { get; set; }
    }
}
