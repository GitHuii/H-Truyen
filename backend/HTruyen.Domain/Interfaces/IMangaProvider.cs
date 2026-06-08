using System.Collections.Generic;
using System.Threading.Tasks;
using HTruyen.Domain.Models;

namespace HTruyen.Domain.Interfaces
{
    public interface IMangaProvider
    {
        Task<MangaListResponse> GetLatestComicsAsync(int page);
        Task<MangaListResponse> GetCompletedComicsAsync(int page);
        Task<MangaDetail> GetComicDetailAsync(string slug);
        Task<MangaListResponse> SearchComicsAsync(string keyword, int page);
        Task<ChapterDetail> GetChapterDetailAsync(string chapterApiUrl);
        Task<List<CategoryItem>> GetCategoriesAsync();
        Task<MangaListResponse> GetComicsByCategoryAsync(string categorySlug, int page);
        Task<MangaListResponse> GetComicsByListTypeAsync(string listType, int page);
    }
}
