<template>
  <div class="container page-fade">
    <!-- Genres Dropdown (Desktop Only) / Scroll Row (Mobile Only) -->
    <div class="genres-section">
      <!-- Desktop Dropdown -->
      <div class="desktop-genres-dropdown" v-click-outside="closeGenresDropdown">
        <button @click="toggleGenresDropdown" class="btn btn-secondary genres-dropdown-btn">
          <span class="material-icons-round">category</span>
          <span>Tìm theo thể loại</span>
          <span class="material-icons-round dropdown-arrow-icon" :class="{ rotated: genresDropdownOpen }">expand_more</span>
        </button>
        <div v-if="genresDropdownOpen" class="genres-dropdown-content">
          <div class="genres-grid-dropdown">
            <router-link 
              v-for="cat in comicsStore.categories" 
              :key="cat.slug" 
              :to="'/category/' + cat.slug"
              class="genre-chip-item"
              @click="closeGenresDropdown"
            >
              {{ cat.name }}
            </router-link>
          </div>
        </div>
      </div>

      <!-- Mobile Scroll View -->
      <div class="genres-scroll-container mobile-only">
        <router-link 
          v-for="cat in comicsStore.categories" 
          :key="cat.slug" 
          :to="'/category/' + cat.slug"
          class="genre-chip"
        >
          {{ cat.name }}
        </router-link>
      </div>
    </div>

    <!-- Hero Banner (Featured Comic) -->
    <div v-if="featuredComic" class="hero-banner" @click="goToDetail(featuredComic.slug)">
      <div class="hero-background" :style="{ backgroundImage: `url(${getHeroImage(featuredComic)})` }"></div>
      <div class="hero-content">
        <span class="hero-tag">
          <span class="material-icons-round hero-tag-icon">local_fire_department</span>
          TRUYỆN ĐANG HOT
        </span>
        <h1 class="hero-title">{{ featuredComic.name }}</h1>
        <p class="hero-desc">
          Theo dõi hành trình phiêu lưu đầy thú vị trong truyện tranh {{ featuredComic.name }}. Cập nhật nhanh nhất chương {{ featuredComic.latestChapterName || 'mới' }} đầy kịch tính!
        </p>
        <div class="hero-actions">
          <button class="btn btn-primary" @click.stop="goToDetail(featuredComic.slug)">Đọc Ngay</button>
          <button class="btn btn-secondary btn-flex" v-if="authStore.isAuthenticated" @click.stop="toggleFollow(featuredComic.slug)">
            <span class="material-icons-round btn-icon">{{ isFollowed(featuredComic.slug) ? 'favorite' : 'favorite_border' }}</span>
            {{ isFollowed(featuredComic.slug) ? 'Đã theo dõi' : 'Theo dõi' }}
          </button>
        </div>
      </div>
    </div>

    <!-- Latest Updates Grid -->
    <section class="section-container">
      <h2 class="section-title">
        <span class="title-flex">
          <span class="material-icons-round title-icon">fiber_new</span>
          Truyện mới cập nhật
        </span>
      </h2>
      
      <!-- Loading Skeleton -->
      <div v-if="loadingLatest" class="comic-grid">
        <div v-for="n in 12" :key="n" class="skeleton-card">
          <div class="skeleton img-skeleton"></div>
          <div class="skeleton title-skeleton"></div>
          <div class="skeleton text-skeleton"></div>
        </div>
      </div>

      <!-- Comic Card Grid -->
      <div v-else class="comic-grid">
        <ComicCard 
          v-for="comic in latestComics" 
          :key="comic.slug" 
          :comic="comic" 
          :cdnDomain="cdnDomain"
        />
      </div>

      <!-- Pagination -->
      <div class="pagination-container">
        <button 
          @click="changeLatestPage(currentPage - 1)" 
          :disabled="currentPage === 1" 
          class="btn btn-secondary"
        >
          Trước
        </button>
        <span class="page-indicator">Trang {{ currentPage }} / {{ totalPages }}</span>
        <button 
          @click="changeLatestPage(currentPage + 1)" 
          :disabled="currentPage === totalPages" 
          class="btn btn-secondary"
        >
          Sau
        </button>
      </div>
    </section>

    <!-- Explore Lists Tab Section -->
    <section class="section-container">
      <div class="section-header-tabs">
        <div class="tabs-list">
          <button 
            v-for="tab in tabs" 
            :key="tab.slug"
            @click="activeTab = tab.slug"
            class="tab-btn"
            :class="{ active: activeTab === tab.slug }"
          >
            <span class="material-icons-round tab-icon">{{ tab.icon }}</span>
            {{ tab.name }}
          </button>
        </div>
        <router-link :to="'/list/' + activeTab" class="btn btn-secondary btn-sm btn-flex">
          Xem thêm
          <span class="material-icons-round btn-icon">arrow_forward</span>
        </router-link>
      </div>

      <!-- Loading Tab Content -->
      <div v-if="loadingTab" class="comic-grid">
        <div v-for="n in 6" :key="n" class="skeleton-card">
          <div class="skeleton img-skeleton"></div>
          <div class="skeleton title-skeleton"></div>
        </div>
      </div>

      <!-- Tab Comic Card Grid -->
      <div v-else-if="tabComics.length > 0" class="comic-grid">
        <ComicCard 
          v-for="comic in tabComics" 
          :key="comic.slug" 
          :comic="comic" 
          :cdnDomain="cdnDomain"
        />
      </div>
      <div v-else class="no-results py-6">
        Không có truyện nào trong danh mục này.
      </div>
    </section>
  </div>
</template>

<script>
import { ref, computed, onMounted, watch } from 'vue';
import { useRouter } from 'vue-router';
import { useComicsStore } from '../stores/comics';
import { useAuthStore } from '../stores/auth';
import { useNotificationsStore } from '../stores/notifications';
import { API_BASE_URL } from '../services/api';
import ComicCard from '../components/ComicCard.vue';

export default {
  name: 'HomeView',
  components: { ComicCard },
  setup() {
    const comicsStore = useComicsStore();
    const authStore = useAuthStore();
    const notificationStore = useNotificationsStore();
    const router = useRouter();

    const loadingLatest = ref(true);
    const loadingTab = ref(true);
    const cdnDomain = ref('https://img.otruyenapi.com');

    // Pagination states
    const currentPage = ref(1);
    const totalPages = ref(100); // Will update dynamically
    const latestComics = ref([]);
    const tabComics = ref([]);
    const activeTab = ref('hoan-thanh');

    // Genres dropdown state
    const genresDropdownOpen = ref(false);

    const tabs = [
      { name: 'Hoàn Thành', slug: 'hoan-thanh', icon: 'emoji_events' },
      { name: 'Đang Phát Hành', slug: 'dang-phat-hanh', icon: 'chrome_reader_mode' },
      { name: 'Sắp Ra Mắt', slug: 'sap-ra-mat', icon: 'upcoming' }
    ];

    const featuredComic = computed(() => {
      return latestComics.value[0] || null;
    });

    const getHeroImage = (comic) => {
      if (!comic.thumbUrl) return '';
      let url = comic.thumbUrl;
      if (!url.startsWith('http')) {
        url = `${cdnDomain.value}/uploads/comics/${comic.thumbUrl}`;
      }
      return `${API_BASE_URL}/manga/image-proxy?url=${encodeURIComponent(url)}`;
    };

    const fetchLatestPage = async (page) => {
      loadingLatest.value = true;
      try {
        const data = await comicsStore.fetchLatest(page);
        latestComics.value = data.items;
        cdnDomain.value = data.cdnImageDomain || 'https://img.otruyenapi.com';
        currentPage.value = data.currentPage;
        totalPages.value = Math.ceil(data.totalItems / data.totalItemsPerPage) || 100;
      } catch (err) {
        console.error(err);
      } finally {
        loadingLatest.value = false;
      }
    };

    const fetchTabComics = async (listType) => {
      loadingTab.value = true;
      try {
        const data = await comicsStore.fetchByList(listType, 1);
        tabComics.value = data.items.slice(0, 6); // Just show top 6
      } catch (err) {
        console.error(err);
        tabComics.value = [];
      } finally {
        loadingTab.value = false;
      }
    };

    const changeLatestPage = (page) => {
      if (page < 1 || page > totalPages.value) return;
      fetchLatestPage(page);
      window.scrollTo({ top: 300, behavior: 'smooth' });
    };

    const goToDetail = (slug) => {
      router.push({ name: 'Detail', params: { slug } });
    };

    const isFollowed = (slug) => {
      return comicsStore.isFavorited(slug);
    };

    const toggleFollow = async (slug) => {
      try {
        const favorited = await comicsStore.toggleFavorite(slug);
        if (favorited) {
          notificationStore.addToast('Thành công', 'Đã thêm truyện vào danh sách theo dõi.', 'success');
        } else {
          notificationStore.addToast('Thành công', 'Đã bỏ theo dõi truyện này.', 'warn');
        }
      } catch (err) {
        notificationStore.addToast('Lỗi', err.message, 'danger');
      }
    };

    const toggleGenresDropdown = () => {
      genresDropdownOpen.value = !genresDropdownOpen.value;
    };

    const closeGenresDropdown = () => {
      genresDropdownOpen.value = false;
    };

    watch(activeTab, (newTab) => {
      fetchTabComics(newTab);
    });

    onMounted(() => {
      comicsStore.fetchCategories();
      fetchLatestPage(1);
      fetchTabComics(activeTab.value);
      if (authStore.isAuthenticated) {
        comicsStore.fetchFavorites();
      }
    });

    return {
      comicsStore,
      authStore,
      loadingLatest,
      loadingTab,
      latestComics,
      tabComics,
      tabs,
      activeTab,
      cdnDomain,
      currentPage,
      totalPages,
      featuredComic,
      getHeroImage,
      changeLatestPage,
      goToDetail,
      isFollowed,
      toggleFollow,
      genresDropdownOpen,
      toggleGenresDropdown,
      closeGenresDropdown
    };
  },
  directives: {
    'click-outside': {
      beforeMount(el, binding) {
        el.clickOutsideEvent = (event) => {
          if (!(el === event.target || el.contains(event.target))) {
            binding.value(event);
          }
        };
        document.body.addEventListener('click', el.clickOutsideEvent);
      },
      unmounted(el) {
        document.body.removeEventListener('click', el.clickOutsideEvent);
      }
    }
  }
};
</script>

<style scoped>
.genres-section {
  margin-bottom: 1.5rem;
}

.genres-scroll-container {
  display: flex;
  gap: 0.75rem;
  overflow-x: auto;
  padding: 0.5rem 0;
  scrollbar-width: none; /* Hide standard Firefox scroll */
}

.genres-scroll-container::-webkit-scrollbar {
  display: none; /* Hide Chrome/Safari scroll */
}

.genre-chip {
  background-color: var(--bg-card);
  color: var(--text-main);
  border: 1px solid var(--border-color);
  padding: 0.4rem 1rem;
  border-radius: var(--radius-full);
  font-size: 0.85rem;
  font-weight: 500;
  white-space: nowrap;
  transition: var(--transition-fast);
}

.genre-chip:hover {
  border-color: var(--color-primary);
  background-color: var(--bg-card-hover);
  color: var(--color-primary);
  transform: translateY(-2px);
}

/* Desktop Dropdown styles */
.desktop-genres-dropdown {
  position: relative;
  display: none;
}

.genres-dropdown-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-weight: 600;
  border-radius: var(--radius-md);
  padding: 0.6rem 1.25rem;
  cursor: pointer;
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
}

.dropdown-arrow-icon {
  transition: var(--transition-fast);
}

.dropdown-arrow-icon.rotated {
  transform: rotate(180deg);
}

.genres-dropdown-content {
  position: absolute;
  top: 110%;
  left: 0;
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-lg);
  padding: 1.25rem;
  box-shadow: var(--shadow-main);
  z-index: 50;
  width: 100%;
  max-width: 600px;
  animation: fade-in 0.2s ease;
}

.genres-grid-dropdown {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 0.5rem;
}

.genre-chip-item {
  background-color: var(--bg-input);
  color: var(--text-main);
  padding: 0.4rem 0.75rem;
  border-radius: var(--radius-sm);
  font-size: 0.8rem;
  font-weight: 600;
  text-align: center;
  transition: var(--transition-fast);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.genre-chip-item:hover {
  background-color: var(--color-primary);
  color: #FFFFFF;
}

/* Featured Hero Banner */
.hero-banner {
  position: relative;
  width: 100%;
  height: 380px;
  border-radius: var(--radius-lg);
  overflow: hidden;
  margin-bottom: 2.5rem;
  box-shadow: var(--shadow-main);
  border: 1px solid var(--border-color);
  cursor: pointer;
}

.hero-background {
  position: absolute;
  top: 0;
  left: 0;
  width: 100%;
  height: 100%;
  background-size: cover;
  background-position: center;
  filter: brightness(0.4) blur(2px);
  transition: var(--transition-main);
}

.hero-banner:hover .hero-background {
  transform: scale(1.02);
  filter: brightness(0.5);
}

.hero-content {
  position: relative;
  z-index: 5;
  height: 100%;
  padding: 2.5rem;
  display: flex;
  flex-direction: column;
  justify-content: center;
  max-width: 600px;
  color: #FFFFFF;
}

.hero-tag {
  background-color: var(--color-primary);
  color: #FFFFFF;
  font-size: 0.7rem;
  font-weight: 800;
  padding: 0.2rem 0.6rem;
  border-radius: var(--radius-sm);
  width: fit-content;
  margin-bottom: 1rem;
  display: inline-flex;
  align-items: center;
  gap: 4px;
}

.hero-tag-icon {
  font-size: 14px !important;
}

.hero-title {
  font-size: 2.25rem;
  font-weight: 800;
  margin-bottom: 0.75rem;
  text-shadow: 0 4px 10px rgba(0,0,0,0.3);
  line-height: 1.2;
}

.hero-desc {
  font-size: 0.95rem;
  opacity: 0.9;
  margin-bottom: 1.5rem;
  text-shadow: 0 2px 4px rgba(0,0,0,0.3);
}

.hero-actions {
  display: flex;
  gap: 1rem;
}

.section-container {
  margin-bottom: 3rem;
}

.pagination-container {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 1.5rem;
  margin-top: 2rem;
}

.page-indicator {
  font-weight: 600;
  font-size: 0.9rem;
}

/* Skeletons */
.skeleton-card {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.img-skeleton {
  width: 100%;
  padding-top: 140%;
  border-radius: var(--radius-md);
}

.title-skeleton {
  height: 20px;
  width: 80%;
  border-radius: var(--radius-sm);
}

.text-skeleton {
  height: 15px;
  width: 40%;
  border-radius: var(--radius-sm);
}

/* Tabs styles */
.section-header-tabs {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1.5rem;
  border-bottom: 1px solid var(--border-color);
  padding-bottom: 0.5rem;
  flex-wrap: wrap;
  gap: 1rem;
}

.tabs-list {
  display: flex;
  gap: 0.5rem;
  overflow-x: auto;
  scrollbar-width: none;
}

.tabs-list::-webkit-scrollbar {
  display: none;
}

.tab-btn {
  background: transparent;
  border: none;
  color: var(--text-muted);
  padding: 0.5rem 1rem;
  font-size: 0.95rem;
  font-weight: 700;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  position: relative;
  transition: var(--transition-fast);
  white-space: nowrap;
}

.tab-btn:hover {
  color: var(--text-main);
}

.tab-btn.active {
  color: var(--color-primary);
}

.tab-btn.active::after {
  content: '';
  position: absolute;
  bottom: -9px;
  left: 0;
  width: 100%;
  height: 2px;
  background-color: var(--color-primary);
}

.tab-icon {
  font-size: 18px !important;
}

.btn-flex {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.btn-icon {
  font-size: 16px !important;
}

.title-flex {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.title-icon {
  font-size: 24px !important;
  color: var(--color-primary);
}

.py-6 {
  padding: 1.5rem 0;
}

@keyframes fade-in {
  from { opacity: 0; transform: translateY(5px); }
  to { opacity: 1; transform: translateY(0); }
}

@media (min-width: 769px) {
  .desktop-genres-dropdown {
    display: block;
  }
  .mobile-only {
    display: none !important;
  }
}

@media (max-width: 768px) {
  .hero-banner {
    height: 250px;
    margin-bottom: 1.5rem;
  }
  .hero-content {
    padding: 1.25rem;
  }
  .hero-title {
    font-size: 1.5rem;
    margin-bottom: 0.5rem;
  }
  .hero-desc {
    display: none; /* Hide description on mobile to save vertical space */
  }
  .genres-grid-dropdown {
    grid-template-columns: repeat(2, 1fr);
  }
}
</style>
