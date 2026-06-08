<template>
  <div class="reader-layout" :class="{ 'zen-mode': zenMode }">
    <!-- Floating Reader Header -->
    <header class="reader-header" :class="{ 'header-hidden': zenMode }">
      <button @click="goBack" class="header-btn-icon" title="Quay lại">
        <span class="material-icons-round">arrow_back</span>
      </button>
      <div class="header-info">
        <h2 class="manga-title">{{ chapter.comicName }}</h2>
        <span class="chap-title">Chương {{ chapter.chapterName }} {{ chapter.chapterTitle ? '- ' + chapter.chapterTitle : '' }}</span>
      </div>
      <button @click="authStore.toggleTheme" class="header-btn-icon" title="Đổi giao diện">
        <span class="material-icons-round">{{ authStore.theme === 'dark' ? 'light_mode' : 'dark_mode' }}</span>
      </button>
    </header>

    <!-- Reading Progress Bar -->
    <div class="reading-progress-bar" :class="{ 'progress-zen': zenMode }" :style="{ width: `${scrollPercent * 100}%` }"></div>

    <!-- Clickable Container for Zen Mode Toggle -->
    <div class="reader-viewport" @click="handleViewportClick">
      <!-- Loading Spinner -->
      <div v-if="loading" class="reader-loader">
        <div class="spinner"></div>
        <p>Đang tải hình ảnh chương truyện...</p>
      </div>

      <!-- Error Screen -->
      <div class="reader-error" v-else-if="error">
        <p style="display: flex; align-items: center; gap: 6px; color: var(--color-danger);">
          <span class="material-icons-round">error_outline</span>
          {{ error }}
        </p>
        <button @click="fetchChapterDetail" class="btn btn-secondary mt-4">Thử lại</button>
      </div>

      <!-- Images Stack (Webtoon/Lật trang layout) -->
      <div v-else class="images-container" :class="{ 'horizontal-layout': isHorizontal }">
        <div 
          v-for="(img, idx) in chapter.images" 
          :key="img.pageNumber" 
          class="image-wrapper"
        >
          <!-- Page Number Indicator -->
          <span class="page-indicator-badge">Trang {{ img.pageNumber + 1 }}</span>
          
          <img 
            :src="getImageUrl(img)" 
            :alt="'Trang ' + img.pageNumber"
            class="reader-img"
            loading="lazy"
            @load="onImageLoad(idx)"
            @error="handleImageError($event, img)"
          />
        </div>
      </div>
    </div>

    <!-- Floating Navigation Bar (Chapter Switcher) -->
    <div class="reader-navigation-bar" :class="{ 'nav-hidden': zenMode }">
      <button 
        @click="goToPrevChapter" 
        :disabled="!prevChapter" 
        class="nav-btn btn-flex"
        :class="{ disabled: !prevChapter }"
      >
        <span class="material-icons-round">arrow_left</span>
        Chương trước
      </button>
      
      <select v-model="selectedChapterName" @change="onChapterSelect" class="chapter-selector">
        <option 
          v-for="c in reversedChaptersList" 
          :key="c.chapterName" 
          :value="c.chapterName"
        >
          Chương {{ c.chapterName }}
        </option>
      </select>

      <button 
        @click="goToNextChapter" 
        :disabled="!nextChapter" 
        class="nav-btn btn-flex"
        :class="{ disabled: !nextChapter }"
      >
        Chương sau
        <span class="material-icons-round">arrow_right</span>
      </button>
    </div>
  </div>
</template>

<script>
import { ref, computed, onMounted, onUnmounted, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useComicsStore } from '../stores/comics';
import { useAuthStore } from '../stores/auth';
import { API_BASE_URL } from '../services/api';

export default {
  name: 'ReaderView',
  setup() {
    const route = useRoute();
    const router = useRouter();
    const comicsStore = useComicsStore();
    const authStore = useAuthStore();

    const loading = ref(true);
    const error = ref(null);
    const chapter = ref({});
    const zenMode = ref(false); // Controls floating bars visibility
    const scrollPercent = ref(0);
    const selectedChapterName = ref('');

    const isHorizontal = computed(() => {
      return authStore.user?.readerOrientation === 'horizontal';
    });
    
    // Track loaded images for prefetching next
    const loadedImagesCount = ref(0);

    const mangaSlug = computed(() => route.query.slug);
    const currentChapterName = computed(() => route.query.chapter);
    const currentChapterApiUrl = computed(() => {
      const name = currentChapterName.value;
      const ch = chaptersList.value.find(c => c.chapterName === name);
      return ch ? ch.chapterApiUrl : '';
    });

    // List of chapters for the current manga (from cache detail)
    const chaptersList = computed(() => {
      const slug = mangaSlug.value;
      const detail = comicsStore.mangaDetails[slug];
      return detail?.chapters || [];
    });

    const reversedChaptersList = computed(() => {
      return [...chaptersList.value].reverse(); // Show newest first in select dropdown
    });

    const currentChapterIndex = computed(() => {
      return chaptersList.value.findIndex(c => c.chapterName === currentChapterName.value);
    });

    const prevChapter = computed(() => {
      const idx = currentChapterIndex.value;
      if (idx <= 0) return null; // First chapter has no prev
      return chaptersList.value[idx - 1];
    });

    const nextChapter = computed(() => {
      const idx = currentChapterIndex.value;
      if (idx === -1 || idx >= chaptersList.value.length - 1) return null; // Last chapter has no next
      return chaptersList.value[idx + 1];
    });

    const getImageUrl = (img) => {
      const fullUrl = `${chapter.value.domainCdn}/${chapter.value.chapterPath}/${img.fileName}`;
      // Proxy through backend to avoid CORS/hotlinking
      return `${API_BASE_URL}/manga/image-proxy?url=${encodeURIComponent(fullUrl)}`;
    };

    const fetchChapterDetail = async () => {
      loading.value = true;
      error.value = null;
      loadedImagesCount.value = 0;

      try {
        const slug = mangaSlug.value;
        if (!slug) throw new Error('Không tìm thấy thông tin truyện.');

        // If details are not cached (F5 refresh), fetch them first
        if (!comicsStore.mangaDetails[slug] || chaptersList.value.length === 0) {
          await comicsStore.fetchDetail(slug);
        }

        const apiUrl = currentChapterApiUrl.value;
        if (!apiUrl) {
          throw new Error(`Không tìm thấy chương ${currentChapterName.value} của bộ truyện này.`);
        }

        selectedChapterName.value = currentChapterName.value;

        const data = await comicsStore.fetchChapter(apiUrl);
        chapter.value = data;

        // Auto mark chapter as read in DB if authenticated
        if (authStore.isAuthenticated) {
          comicsStore.markChapterRead(slug, currentChapterName.value);
        }

        // Restore scroll position after image rendering
        restoreScrollPosition();
      } catch (err) {
        error.value = err.message || 'Không thể tải hình ảnh chương truyện.';
      } finally {
        loading.value = false;
      }
    };

    const restoreScrollPosition = () => {
      setTimeout(() => {
        const key = `scroll:${mangaSlug.value}:${currentChapterName.value}`;
        const savedPercent = parseFloat(localStorage.getItem(key) || '0');
        if (savedPercent > 0.05 && savedPercent < 0.98) {
          const scrollTarget = savedPercent * (document.documentElement.scrollHeight - window.innerHeight);
          window.scrollTo({ top: scrollTarget, behavior: 'instant' });
        }
      }, 300); // Small delay for images layout mapping
    };

    const handleViewportClick = (e) => {
      // If clicking inside image wrappers but not selecting buttons, toggle Zen Mode
      if (e.target.tagName !== 'BUTTON' && e.target.tagName !== 'SELECT') {
        zenMode.value = !zenMode.value;
      }
    };

    // Prefetching images helper (Loads images into browser cache)
    const prefetchImage = (url) => {
      const img = new Image();
      img.src = url;
    };

    const onImageLoad = (index) => {
      loadedImagesCount.value++;
      
      // When current page loaded past 3 images, prefetch the remaining pages and next chapter!
      if (index === 3 && nextChapter.value) {
        // Prefetch first 3 images of next chapter
        prefetchNextChapterImages();
      }
    };

    const prefetchNextChapterImages = async () => {
      try {
        const nextUrl = nextChapter.value.chapterApiUrl;
        const nextChap = await comicsStore.fetchChapter(nextUrl); // hits cache if fetched before
        if (nextChap?.images) {
          // Prefetch first 3 pages
          nextChap.images.slice(0, 3).forEach(img => {
            const fullUrl = `${nextChap.domainCdn}/${nextChap.chapterPath}/${img.fileName}`;
            const proxyUrl = `${API_BASE_URL}/manga/image-proxy?url=${encodeURIComponent(fullUrl)}`;
            prefetchImage(proxyUrl);
          });
        }
      } catch (err) {
        console.warn('Next chapter prefetching failed:', err);
      }
    };

    const handleImageError = (e, img) => {
      // Try reloading or fallback placeholder
      e.target.src = 'https://placehold.co/800x1200/151c2c/8b5cf6?text=HTruyen+Loading+Error';
    };

    const goBack = () => {
      router.push({ name: 'Detail', params: { slug: mangaSlug.value } });
    };

    const navigateToChapter = (chap) => {
      router.push({
        name: 'Reader',
        query: {
          slug: mangaSlug.value,
          chapter: chap.chapterName
        }
      });
    };

    const goToPrevChapter = () => {
      if (prevChapter.value) navigateToChapter(prevChapter.value);
    };

    const goToNextChapter = () => {
      if (nextChapter.value) navigateToChapter(nextChapter.value);
    };

    const onChapterSelect = () => {
      const chap = chaptersList.value.find(c => c.chapterName === selectedChapterName.value);
      if (chap) navigateToChapter(chap);
    };

    // Scroll Position Tracking & Progress Bar
    let lastSaveTime = 0;
    const handleScroll = () => {
      const scrollHeight = document.documentElement.scrollHeight - window.innerHeight;
      if (scrollHeight <= 0) return;

      const percent = window.scrollY / scrollHeight;
      scrollPercent.value = Math.min(1, Math.max(0, percent));

      // Throttling: Save scroll progress to LocalStorage and database every 2 seconds
      const now = Date.now();
      if (now - lastSaveTime > 2000) {
        lastSaveTime = now;
        
        // Save scroll position for this chapter
        const scrollKey = `scroll:${mangaSlug.value}:${currentChapterName.value}`;
        localStorage.setItem(scrollKey, percent.toString());

        // Save reading progress to database
        if (authStore.isAuthenticated) {
          comicsStore.saveHistory(mangaSlug.value, currentChapterName.value, percent);
        }
      }
    };

    onMounted(() => {
      fetchChapterDetail();
      window.addEventListener('scroll', handleScroll, { passive: true });
      
      // Force hide main layout header/footer
      document.body.classList.add('in-reader');
      
      // Auto-hide toolbar based on Zen Mode setting
      if (authStore.user?.zenModeDefault) {
        zenMode.value = true;
      } else {
        setTimeout(() => {
          zenMode.value = true;
        }, 3000);
      }
    });

    onUnmounted(() => {
      window.removeEventListener('scroll', handleScroll);
      document.body.classList.remove('in-reader');
    });

    watch(() => route.query.chapter, () => {
      fetchChapterDetail();
    });

    return {
      authStore,
      loading,
      error,
      chapter,
      zenMode,
      scrollPercent,
      selectedChapterName,
      reversedChaptersList,
      prevChapter,
      nextChapter,
      getImageUrl,
      handleViewportClick,
      onImageLoad,
      handleImageError,
      goBack,
      goToPrevChapter,
      goToNextChapter,
      onChapterSelect,
      fetchChapterDetail,
      isHorizontal
    };
  }
};
</script>

<style scoped>
.reader-layout {
  min-height: 100vh;
  background-color: #000000; /* Force pure black for cinema/reading mode */
  color: #FFFFFF;
  padding-top: 70px;
  padding-bottom: 70px;
  position: absolute;
  top: 0;
  left: 0;
  width: 100%;
  z-index: 999; /* Overlay entire app */
}

/* Zen mode styling */
.reader-layout.zen-mode {
  cursor: none;
}

/* Floating header */
.reader-header {
  position: fixed;
  top: 0;
  left: 0;
  width: 100%;
  height: 65px;
  background-color: rgba(15, 23, 42, 0.95);
  backdrop-filter: blur(12px);
  -webkit-backdrop-filter: blur(12px);
  border-bottom: 1px solid rgba(255,255,255,0.06);
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 1.5rem;
  z-index: 1010;
  transition: transform 0.3s cubic-bezier(0.4, 0, 0.2, 1);
}

.reader-header.header-hidden {
  transform: translateY(-100%);
}

.header-info {
  text-align: center;
}

.manga-title {
  font-size: 1.1rem;
  font-weight: 800;
  max-width: 300px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.chap-title {
  font-size: 0.8rem;
  opacity: 0.75;
}

.header-btn-icon {
  font-size: 1.25rem;
  cursor: pointer;
  width: 40px;
  height: 40px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: background-color 0.2s;
}

.header-btn-icon:hover {
  background-color: rgba(255, 255, 255, 0.1);
}

/* Progress bar top */
.reading-progress-bar {
  position: fixed;
  top: 65px; /* Right below header when visible */
  left: 0;
  height: 3px;
  background: linear-gradient(90deg, var(--color-primary), var(--color-secondary));
  z-index: 1015;
  transition: width 0.1s ease-out, top 0.3s cubic-bezier(0.4, 0, 0.2, 1);
}

.reading-progress-bar.progress-zen {
  top: 0;
}

/* Viewport and Stack */
.reader-viewport {
  width: 100%;
  max-width: 800px; /* Standard reading width */
  margin: 0 auto;
}

.images-container {
  display: flex;
  flex-direction: column;
  align-items: center;
  width: 100%;
}

.image-wrapper {
  position: relative;
  width: 100%;
  background-color: #0b0b0e;
}

.reader-img {
  width: 100%;
  height: auto;
  display: block;
}

.page-indicator-badge {
  position: absolute;
  bottom: 10px;
  right: 15px;
  background-color: rgba(0, 0, 0, 0.6);
  color: rgba(255, 255, 255, 0.7);
  font-size: 0.7rem;
  font-weight: 600;
  padding: 0.15rem 0.4rem;
  border-radius: var(--radius-sm);
  pointer-events: none;
  z-index: 5;
}

/* Floating Navigation Bottom */
.reader-navigation-bar {
  position: fixed;
  bottom: 0;
  left: 0;
  width: 100%;
  height: 65px;
  background-color: rgba(15, 23, 42, 0.95);
  backdrop-filter: blur(12px);
  -webkit-backdrop-filter: blur(12px);
  border-top: 1px solid rgba(255,255,255,0.06);
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 1.5rem;
  z-index: 1010;
  transition: transform 0.3s cubic-bezier(0.4, 0, 0.2, 1);
}

.reader-navigation-bar.nav-hidden {
  transform: translateY(100%);
}

.nav-btn {
  background-color: rgba(255, 255, 255, 0.08);
  border: 1px solid rgba(255,255,255,0.15);
  color: #FFFFFF;
  padding: 0.5rem 1rem;
  border-radius: var(--radius-md);
  font-size: 0.85rem;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.2s;
}

.nav-btn:hover:not(.disabled) {
  background-color: var(--color-primary);
  border-color: var(--color-primary);
}

.nav-btn.disabled {
  opacity: 0.4;
  cursor: not-allowed;
}

.btn-flex {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 4px;
}

.chapter-selector {
  background-color: rgba(255,255,255,0.08);
  border: 1px solid rgba(255,255,255,0.15);
  color: #FFFFFF;
  padding: 0.5rem 1rem;
  border-radius: var(--radius-md);
  font-size: 0.85rem;
  font-weight: 600;
  outline: none;
  cursor: pointer;
}

.chapter-selector option {
  background-color: #0f172a;
  color: #FFFFFF;
}

/* Spinner and errors */
.reader-loader, .reader-error {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  height: 400px;
}

.spinner {
  width: 40px;
  height: 40px;
  border: 4px solid rgba(255,255,255,0.1);
  border-top-color: var(--color-primary);
  border-radius: 50%;
  animation: spin 0.8s linear infinite;
  margin-bottom: 1rem;
}

@keyframes spin {
  to { transform: rotate(360deg); }
}

@media (max-width: 768px) {
  .manga-title {
    max-width: 150px;
  }
  .nav-btn {
    padding: 0.4rem 0.6rem;
    font-size: 0.75rem;
  }
  .chapter-selector {
    padding: 0.4rem 0.6rem;
    font-size: 0.75rem;
  }
}

/* Horizontal reading styles */
.images-container.horizontal-layout {
  display: flex;
  flex-direction: row;
  overflow-x: auto;
  scroll-snap-type: x mandatory;
  width: 100%;
}
.images-container.horizontal-layout .image-wrapper {
  flex-shrink: 0;
  width: 100%;
  scroll-snap-align: start;
  display: flex;
  justify-content: center;
  align-items: center;
  background-color: #000000;
}
.images-container.horizontal-layout .reader-img {
  max-height: 90vh;
  width: auto;
  object-fit: contain;
}
</style>
