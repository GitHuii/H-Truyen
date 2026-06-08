import { defineStore } from 'pinia';
import { request } from '../services/api';

export const useComicsStore = defineStore('comics', {
  state: () => ({
    latestList: [],
    completedList: [],
    categories: [],
    categoryComics: {},
    mangaDetails: {}, // Cache details: { [slug]: detailObject }
    favorites: [],
    readingHistory: [],
    readChapters: {}, // Cache read chapters: { [mangaSlug]: [chapSlug1, chapSlug2, ...] }
  }),

  actions: {
    async fetchLatest(page = 1) {
      const data = await request(`/manga/latest?page=${page}`);
      if (page === 1) {
        this.latestList = data.items;
      }
      return data;
    },

    async fetchCompleted(page = 1) {
      const data = await request(`/manga/completed?page=${page}`);
      if (page === 1) {
        this.completedList = data.items;
      }
      return data;
    },

    async fetchByList(listType, page = 1) {
      return await request(`/manga/list/${listType}?page=${page}`);
    },

    async fetchCategories() {
      if (this.categories.length > 0) return this.categories;
      const data = await request('/manga/categories');
      this.categories = data;
      return data;
    },

    async fetchByCategory(slug, page = 1) {
      const data = await request(`/manga/category/${slug}?page=${page}`);
      if (page === 1) {
        this.categoryComics[slug] = data.items;
      }
      return data;
    },

    async search(keyword, page = 1) {
      return await request(`/manga/search?keyword=${encodeURIComponent(keyword)}&page=${page}`);
    },

    async fetchDetail(slug) {
      // Check cache first to prevent redundant calls
      if (this.mangaDetails[slug]) return this.mangaDetails[slug];

      const data = await request(`/manga/detail/${slug}`);
      this.mangaDetails[slug] = data;
      return data;
    },

    async fetchChapter(url) {
      return await request(`/manga/chapter?url=${encodeURIComponent(url)}`);
    },

    async fetchFavorites() {
      const data = await request('/favorite');
      this.favorites = data;
      return data;
    },

    async toggleFavorite(slug) {
      const data = await request('/favorite/toggle', {
        method: 'POST',
        body: JSON.stringify({ mangaSlug: slug }),
      });
      // Refresh favorites list
      await this.fetchFavorites();
      return data.isFavorited;
    },

    isFavorited(slug) {
      return this.favorites.some(f => f.mangaSlug === slug);
    },

    async fetchHistory() {
      const data = await request('/history');
      this.readingHistory = data;
      return data;
    },

    async saveHistory(slug, chapterSlug, scrollPosition = 0) {
      await request('/history/save', {
        method: 'POST',
        body: JSON.stringify({
          mangaSlug: slug,
          chapterSlug: chapterSlug,
          scrollPosition: scrollPosition
        })
      });
      // Local updates for performance
      const idx = this.readingHistory.findIndex(h => h.mangaSlug === slug);
      if (idx !== -1) {
        this.readingHistory[idx].chapterSlug = chapterSlug;
        this.readingHistory[idx].scrollPosition = scrollPosition;
        this.readingHistory[idx].readAt = new Date().toISOString();
      } else {
        await this.fetchHistory();
      }
    },

    async fetchChaptersRead(slug) {
      const data = await request(`/history/chapters-read/${slug}`);
      this.readChapters[slug] = data;
      return data;
    },

    async markChapterRead(slug, chapterSlug) {
      await request('/history/mark-read', {
        method: 'POST',
        body: JSON.stringify({
          mangaSlug: slug,
          chapterSlug: chapterSlug
        })
      });
      if (!this.readChapters[slug]) {
        this.readChapters[slug] = [];
      }
      if (!this.readChapters[slug].includes(chapterSlug)) {
        this.readChapters[slug].push(chapterSlug);
      }
    },

    isChapterRead(slug, chapterSlug) {
      const list = this.readChapters[slug];
      return list ? list.includes(chapterSlug) : false;
    },

    // Comments Actions
    async fetchComments(slug) {
      return await request(`/comment/${slug}`);
    },

    async addComment(slug, content) {
      return await request('/comment/add', {
        method: 'POST',
        body: JSON.stringify({ mangaSlug: slug, content })
      });
    },

    async addReply(commentId, content) {
      return await request(`/comment/${commentId}/reply`, {
        method: 'POST',
        body: JSON.stringify({ content })
      });
    },

    async likeComment(commentId) {
      return await request(`/comment/${commentId}/like`, {
        method: 'POST'
      });
    },

    async reportComment(commentId, reason) {
      return await request(`/comment/${commentId}/report`, {
        method: 'POST',
        body: JSON.stringify({ reason })
      });
    }
  }
});
