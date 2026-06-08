<template>
  <div class="container page-fade">
    <div class="header-breadcrumbs">
      <router-link to="/" class="breadcrumb-link">Trang chủ</router-link> 
      <span class="divider">/</span> 
      <span class="current-crumb">Danh sách: {{ listName }}</span>
    </div>

    <h1 class="section-title">Danh sách: {{ listName }}</h1>

    <div v-if="loading" class="loading-container">
      <div class="spinner"></div>
      <p>Đang tải danh sách truyện...</p>
    </div>

    <div v-else-if="comics.length === 0" class="no-results py-12">
      Không tìm thấy truyện nào trong danh mục này.
    </div>

    <div v-else>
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
import { ref, computed, onMounted, watch } from 'vue';
import { useRoute } from 'vue-router';
import { useComicsStore } from '../stores/comics';
import ComicCard from '../components/ComicCard.vue';

export default {
  name: 'ListComicsView',
  components: { ComicCard },
  setup() {
    const route = useRoute();
    const comicsStore = useComicsStore();

    const loading = ref(true);
    const comics = ref([]);
    const cdnDomain = ref('https://img.otruyenapi.com');
    
    // Pagination
    const currentPage = ref(1);
    const totalPages = ref(1);

    const listTypes = {
      'hoan-thanh': 'Truyện Hoàn Thành (Full)',
      'dang-phat-hanh': 'Truyện Đang Phát Hành',
      'sap-ra-mat': 'Truyện Sắp Ra Mắt',
      'truyen-moi': 'Truyện Mới Cập Nhật'
    };

    const listName = computed(() => {
      const slug = route.params.slug;
      return listTypes[slug] || slug;
    });

    const fetchComics = async (page) => {
      loading.value = true;
      try {
        const slug = route.params.slug;
        const data = await comicsStore.fetchByList(slug, page);
        comics.value = data.items || [];
        cdnDomain.value = data.cdnImageDomain || 'https://img.otruyenapi.com';
        currentPage.value = data.currentPage || 1;
        totalPages.value = Math.ceil((data.totalItems || 0) / (data.totalItemsPerPage || 24)) || 1;
      } catch (err) {
        console.error(err);
      } finally {
        loading.value = false;
      }
    };

    const changePage = (page) => {
      if (page < 1 || page > totalPages.value) return;
      fetchComics(page);
      window.scrollTo({ top: 0, behavior: 'smooth' });
    };

    onMounted(() => {
      fetchComics(1);
    });

    watch(() => route.params.slug, () => {
      fetchComics(1);
    });

    return {
      loading,
      comics,
      cdnDomain,
      listName,
      currentPage,
      totalPages,
      changePage
    };
  }
};
</script>

<style scoped>
.header-breadcrumbs {
  font-size: 0.85rem;
  color: var(--text-muted);
  margin-top: 1rem;
  margin-bottom: 1rem;
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.breadcrumb-link:hover {
  color: var(--color-primary);
}

.current-crumb {
  color: var(--text-main);
  font-weight: 500;
}

.pagination-container {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 1.5rem;
  margin-top: 2.5rem;
}

.py-12 {
  padding: 3rem 0;
  text-align: center;
}
</style>
