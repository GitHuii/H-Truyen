<template>
  <div class="container page-fade">
    <h1 class="section-title" style="margin-top: 1rem;">
      <span class="title-left-flex">
        <span class="material-icons-round section-title-icon">search</span>
        Tìm kiếm & Khám phá
      </span>
    </h1>

    <!-- Search Input Area -->
    <div class="search-box-container">
      <form @submit.prevent="handleSearchSubmit" class="search-form-row">
        <input 
          v-model="keyword" 
          type="text" 
          placeholder="Nhập tên truyện cần tìm..." 
          class="search-view-input"
        />
        <button type="submit" class="btn btn-primary search-view-btn btn-flex">
          <span class="material-icons-round">search</span>
          Tìm kiếm
        </button>
      </form>
    </div>

    <!-- Catalog & Category Filters -->
    <div class="category-filters-container">
      <h3 class="box-title" style="margin-bottom: 0.75rem; font-size: 0.95rem; display: flex; align-items: center;">
        <span class="material-icons-round filter-icon">list_alt</span>
        Lọc theo danh mục truyện:
      </h3>
      <div class="genres-grid" style="margin-bottom: 1.5rem;">
        <button 
          v-for="list in catalogLists" 
          :key="list.slug"
          @click="toggleListType(list.slug)"
          class="genre-filter-chip"
          :class="{ active: selectedListType === list.slug }"
        >
          {{ list.name }}
        </button>
      </div>

      <h3 class="box-title" style="margin-bottom: 0.75rem; font-size: 0.95rem; display: flex; align-items: center;">
        <span class="material-icons-round filter-icon">category</span>
        Lọc theo thể loại truyện (chọn nhiều):
      </h3>
      <div class="genres-grid">
        <button 
          v-for="cat in comicsStore.categories" 
          :key="cat.slug"
          @click="toggleCategory(cat.slug)"
          class="genre-filter-chip"
          :class="{ active: selectedCategorySlugs.includes(cat.slug) }"
        >
          {{ cat.name }}
        </button>
      </div>
    </div>

    <!-- Results Status -->
    <div class="results-header" v-if="searchTitle">
      <h3>{{ searchTitle }}</h3>
      <button 
        v-if="selectedCategorySlugs.length > 0 || selectedListType || lastSearchKeyword" 
        @click="clearFilters" 
        class="btn btn-secondary btn-sm btn-flex"
      >
        <span class="material-icons-round btn-icon">close</span>
        Xóa bộ lọc
      </button>
    </div>

    <!-- Results Area -->
    <div v-if="loading" class="loading-container">
      <div class="spinner"></div>
      <p>Đang tải kết quả...</p>
    </div>
    
    <div v-else-if="comics.length === 0" class="no-results py-12">
      <p style="font-size: 1.1rem; color: var(--text-muted);">Không tìm thấy kết quả nào phù hợp.</p>
    </div>

    <div v-else>
      <div class="results-note" v-if="selectedCategorySlugs.length > 1">
        <span class="material-icons-round note-icon">info</span>
        <span>Lưu ý: Đang lọc nâng cao kết quả theo nhiều thể loại cùng lúc.</span>
      </div>

      <div class="comic-grid">
        <ComicCard 
          v-for="comic in comics" 
          :key="comic.slug" 
          :comic="comic"
          :cdnDomain="cdnDomain"
        />
      </div>

      <!-- Pagination -->
      <div class="pagination-container" v-if="totalPages > 1">
        <button 
          @click="changePage(currentPage - 1)" 
          :disabled="currentPage === 1" 
          class="btn btn-secondary"
        >
          Trước
        </button>
        <span class="page-indicator">Trang {{ currentPage }} / {{ totalPages }}</span>
        <button 
          @click="changePage(currentPage + 1)" 
          :disabled="currentPage === totalPages" 
          class="btn btn-secondary"
        >
          Sau
        </button>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, onMounted, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useComicsStore } from '../stores/comics';
import ComicCard from '../components/ComicCard.vue';

export default {
  name: 'SearchView',
  components: { ComicCard },
  setup() {
    const route = useRoute();
    const router = useRouter();
    const comicsStore = useComicsStore();

    const loading = ref(false);
    const keyword = ref('');
    const lastSearchKeyword = ref('');
    const selectedListType = ref('');
    const selectedCategorySlugs = ref([]);
    const comics = ref([]);
    const cdnDomain = ref('https://img.otruyenapi.com');
    const searchTitle = ref('');

    // Pagination
    const currentPage = ref(1);
    const totalPages = ref(1);

    const catalogLists = [
      { name: 'Mới Cập Nhật', slug: 'truyen-moi' },
      { name: 'Hoàn Thành (Full)', slug: 'hoan-thanh' },
      { name: 'Đang Phát Hành', slug: 'dang-phat-hanh' },
      { name: 'Sắp Ra Mắt', slug: 'sap-ra-mat' }
    ];

    const toggleListType = (slug) => {
      if (selectedListType.value === slug) {
        selectedListType.value = '';
      } else {
        selectedListType.value = slug;
      }
      currentPage.value = 1;
      fetchResults();
    };

    const toggleCategory = (slug) => {
      const index = selectedCategorySlugs.value.indexOf(slug);
      if (index > -1) {
        selectedCategorySlugs.value.splice(index, 1);
      } else {
        selectedCategorySlugs.value.push(slug);
      }
      currentPage.value = 1;
      fetchResults();
    };

    const handleSearchSubmit = () => {
      selectedListType.value = '';
      selectedCategorySlugs.value = [];
      lastSearchKeyword.value = keyword.value;
      currentPage.value = 1;
      fetchResults();
    };

    const fetchResults = async () => {
      loading.value = true;
      try {
        let data;
        
        // Define query type priorities
        if (lastSearchKeyword.value) {
          searchTitle.value = `Kết quả tìm kiếm cho: "${lastSearchKeyword.value}"`;
          data = await comicsStore.search(lastSearchKeyword.value, currentPage.value);
        } else if (selectedListType.value) {
          const listName = catalogLists.find(l => l.slug === selectedListType.value)?.name;
          searchTitle.value = `Danh mục: ${listName}`;
          data = await comicsStore.fetchByList(selectedListType.value, currentPage.value);
        } else if (selectedCategorySlugs.value.length > 0) {
          const primarySlug = selectedCategorySlugs.value[0];
          const cat = comicsStore.categories.find(c => c.slug === primarySlug);
          searchTitle.value = `Thể loại: ${cat?.name || primarySlug}`;
          data = await comicsStore.fetchByCategory(primarySlug, currentPage.value);
        } else {
          searchTitle.value = '';
          comics.value = [];
          totalPages.value = 1;
          loading.value = false;
          return;
        }

        cdnDomain.value = data.cdnImageDomain || 'https://img.otruyenapi.com';
        totalPages.value = Math.ceil(data.totalItems / data.totalItemsPerPage) || 1;

        // Apply client side multi-genre filter
        let items = data.items || [];
        if (selectedCategorySlugs.value.length > 0) {
          // If category was primary query, we skip filtering the first genre
          const filterSlugs = (lastSearchKeyword.value || selectedListType.value)
            ? selectedCategorySlugs.value
            : selectedCategorySlugs.value.slice(1);

          if (filterSlugs.length > 0) {
            items = items.filter(comic => {
              return filterSlugs.every(slug => {
                const categoryObj = comicsStore.categories.find(c => c.slug === slug);
                if (!categoryObj) return false;
                return comic.categories.some(catName => 
                  catName.toLowerCase() === categoryObj.name.toLowerCase()
                );
              });
            });
          }
        }
        comics.value = items;
      } catch (err) {
        console.error(err);
        comics.value = [];
      } finally {
        loading.value = false;
      }
    };

    const changePage = (page) => {
      if (page < 1 || page > totalPages.value) return;
      currentPage.value = page;
      fetchResults();
      window.scrollTo({ top: 0, behavior: 'smooth' });
    };

    const clearFilters = () => {
      selectedListType.value = '';
      selectedCategorySlugs.value = [];
      lastSearchKeyword.value = '';
      keyword.value = '';
      comics.value = [];
      searchTitle.value = '';
      currentPage.value = 1;
      totalPages.value = 1;
    };

    onMounted(async () => {
      await comicsStore.fetchCategories();
      
      // Handle initial query params (e.g. from header search)
      if (route.query.keyword) {
        keyword.value = route.query.keyword;
        lastSearchKeyword.value = route.query.keyword;
        fetchResults();
      }
    });

    watch(() => route.query.keyword, (newKeyword) => {
      if (newKeyword) {
        keyword.value = newKeyword;
        lastSearchKeyword.value = newKeyword;
        selectedListType.value = '';
        selectedCategorySlugs.value = [];
        fetchResults();
      }
    });

    return {
      comicsStore,
      loading,
      keyword,
      lastSearchKeyword,
      selectedListType,
      selectedCategorySlugs,
      comics,
      cdnDomain,
      searchTitle,
      currentPage,
      totalPages,
      catalogLists,
      toggleListType,
      toggleCategory,
      handleSearchSubmit,
      changePage,
      clearFilters
    };
  }
};
</script>

<style scoped>
.search-box-container {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  padding: 1.5rem;
  border-radius: var(--radius-lg);
  box-shadow: var(--shadow-main);
  margin-bottom: 1.5rem;
}

.search-form-row {
  display: flex;
  gap: 1rem;
}

.search-view-input {
  flex: 1;
  background-color: var(--bg-input);
  padding: 0.8rem 1.25rem;
  border-radius: var(--radius-md);
  border: 1px solid transparent;
  color: var(--text-main);
  transition: var(--transition-main);
}

.search-view-input:focus {
  background-color: var(--bg-card);
  border-color: var(--color-primary);
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.15);
}

.search-view-btn {
  padding: 0 2rem;
}

.category-filters-container {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  padding: 1.5rem;
  border-radius: var(--radius-lg);
  box-shadow: var(--shadow-main);
  margin-bottom: 2rem;
}

.genres-grid {
  display: flex;
  flex-wrap: wrap;
  gap: 0.6rem;
}

.genre-filter-chip {
  background-color: var(--bg-input);
  color: var(--text-main);
  border: 1px solid var(--border-color);
  padding: 0.4rem 0.9rem;
  border-radius: var(--radius-full);
  font-size: 0.8rem;
  font-weight: 600;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  transition: var(--transition-fast);
}

.genre-filter-chip:hover, .genre-filter-chip.active {
  background-color: var(--color-primary);
  border-color: var(--color-primary);
  color: #FFFFFF;
}

.results-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 1.5rem;
  border-bottom: 1px solid var(--border-color);
  padding-bottom: 0.75rem;
}

.btn-sm {
  padding: 0.4rem 0.8rem;
  font-size: 0.8rem;
}

.py-12 {
  padding: 3rem 0;
  text-align: center;
}

.pagination-container {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 1.5rem;
  margin-top: 2.5rem;
}

.btn-flex {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.btn-icon {
  font-size: 16px !important;
}

.filter-icon {
  font-size: 18px !important;
  margin-right: 0.25rem;
  color: var(--color-primary);
}

.section-title-icon {
  font-size: 28px !important;
  color: var(--color-primary);
  margin-right: 0.5rem;
}

.title-left-flex {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
}

.results-note {
  background-color: rgba(59, 130, 246, 0.05);
  border: 1px solid rgba(59, 130, 246, 0.2);
  color: #3b82f6;
  padding: 0.75rem 1rem;
  border-radius: var(--radius-md);
  margin-bottom: 1.5rem;
  display: flex;
  align-items: center;
  gap: 0.5rem;
  font-size: 0.85rem;
  font-weight: 500;
}

.note-icon {
  font-size: 18px !important;
}

@media (max-width: 768px) {
  .search-form-row {
    flex-direction: column;
  }
  .search-view-btn {
    width: 100%;
    padding: 0.8rem;
    justify-content: center;
  }
}
</style>
