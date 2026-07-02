namespace TTMaryWebAPI.Model
{
    public class PdfListItemPuzzle
    {
            public int Id { get; set; }
            public string Title { get; set; }

            public string? Description { get; set; }
            public string? ImageUrl { get; set; }
            public int AnswerCount { get; set; }
            public DateTime CreatedDate { get; set; }

         public List<PsychoAnswerViewModel> AnswerGroups { get; set; } = new List<PsychoAnswerViewModel>();
    }

    public class PagedResultPuzzle<T>
    {
        public List<T> Items { get; set; } = new();
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
    }

    //public class AnswerGroupViewModel
    //{
    //  //  public string Description { get; set; }
    //    public List<PsychoAnswerViewModel> Answers { get; set; }
    //}

    public class PsychoAnswerViewModel
    {
        public string Title { get; set; }
        public string Description { get; set; }
    }

}
