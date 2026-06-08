<template>
  <div class="container page-fade">
    <h1 class="section-title" style="margin-top: 1rem;">
      <span class="title-left-flex">
        <span class="material-icons-round section-title-icon">history</span>
        Lịch Sử Đọc Gần Đây
      </span>
    </h1>

    <div v-if="loading" class="loading-container">
      <div class="spinner"></div>
      <p>Đang tải lịch sử đọc...</p>
    </div>

    <div v-else-if="history.length === 0" class="no-favorites-container">
      <div class="empty-icon">
        <span class="material-icons-round empty-state-icon">menu_book</span>
      </div>
      <p class="empty-text">Bạn chưa đọc bộ truyện nào.</p>
      <p class="empty-subtext">Lịch sử đọc của bạn sẽ được lưu giữ tự động tại đây để bạn tiện "Đọc tiếp" chương dở dang lần sau!</p>
      <router-link to="/" class="btn btn-primary mt-4">Tìm đọc ngay</router-link>
    </div>

    <div v-else class="history-list-container">
      <div 
        v-for="item in history" 
        :key="item.id" 
        class="history-row-item"
        @click="goToDetail(item.mangaSlug)"
      >
        <img 
          :src="getImageUrl(item)" 
          :alt="item.mangaName" 
          class="history-thumb"
          @error="handleImageError"
        />
        
        <div class="history-details">
          <h3 class="history-manga-title">{{ item.mangaName }}</h3>
          <p class="history-manga-chap">Đang đọc dở: <strong>Chương {{ item.chapterSlug }}</strong></p>
          <span class="history-date">Đọc lúc: {{ formatHistoryTime(item.readAt) }}</span>
        </div>

        <button @click.stop="continueReading(item)" class="btn btn-primary history-read-btn btn-flex">
          <span class="material-icons-round" style="font-size: 16px;">play_arrow</span>
          Đọc tiếp
        </button>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { useComicsStore } from '../stores/comics';
import { API_BASE_URL } from '../services/api';

export default {
  name: 'HistoryView',
  setup() {
    const comicsStore = useComicsStore();
    const router = useRouter();

    const loading = ref(true);
    const history = ref([]);

    const fetchHistory = async () => {
      loading.value = true;
      try {
        const data = await comicsStore.fetchHistory();
        history.value = data;
      } catch (err) {
        console.error(err);
      } finally {
        loading.value = false;
      }
    };

    const getImageUrl = (item) => {
      if (!item.thumbUrl) return 'https://placehold.co/150x210/151c2c/8b5cf6?text=HTruyen';
      
      let url = item.thumbUrl;
      if (!url.startsWith('http')) {
        url = `https://img.otruyenapi.com/uploads/comics/${item.thumbUrl}`;
      }
      return `${API_BASE_URL}/manga/image-proxy?url=${encodeURIComponent(url)}`;
    };

    const formatHistoryTime = (dateString) => {
      const date = new Date(dateString);
      return date.toLocaleString('vi-VN', { hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit' });
    };

    const goToDetail = (slug) => {
      router.push({ name: 'Detail', params: { slug } });
    };

    const continueReading = async (item) => {
      // Need chapter API URL to load reader
      // Fetch details first to map chapter slug to API URL
      loading.value = true;
      try {
        const detail = await comicsStore.fetchDetail(item.mangaSlug);
        const chap = detail.chapters.find(c => c.chapterName === item.chapterSlug);
        if (chap) {
          router.push({
            name: 'Reader',
            query: {
              slug: item.mangaSlug,
              chapter: item.chapterSlug
            }
          });
        } else {
          // Fallback to detail if chapter not found
          goToDetail(item.mangaSlug);
        }
      } catch (err) {
        console.error(err);
        goToDetail(item.mangaSlug);
      } finally {
        loading.value = false;
      }
    };

    const handleImageError = (e) => {
      e.target.src = 'https://placehold.co/150x210/151c2c/8b5cf6?text=HTruyen';
    };

    onMounted(() => {
      fetchHistory();
    });

    return {
      loading,
      history,
      getImageUrl,
      formatHistoryTime,
      goToDetail,
      continueReading,
      handleImageError
    };
  }
};
</script>

<style scoped>
.history-list-container {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  margin-top: 1.5rem;
}

.history-row-item {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  padding: 1rem;
  border-radius: var(--radius-md);
  display: flex;
  align-items: center;
  gap: 1.25rem;
  box-shadow: var(--shadow-main);
  cursor: pointer;
  transition: var(--transition-fast);
}

.history-row-item:hover {
  transform: translateX(4px);
  border-color: var(--color-primary);
}

.history-thumb {
  width: 60px;
  height: 84px;
  object-fit: cover;
  border-radius: var(--radius-sm);
  background-color: var(--bg-input);
  flex-shrink: 0;
  border: 1px solid var(--border-color);
}

.history-details {
  flex-grow: 1;
}

.history-manga-title {
  font-size: 1.05rem;
  font-weight: 700;
  margin-bottom: 0.2rem;
}

.history-manga-chap {
  font-size: 0.9rem;
  margin-bottom: 0.2rem;
}

.history-date {
  font-size: 0.75rem;
  color: var(--text-muted);
}

.history-read-btn {
  padding: 0.5rem 1.25rem;
  font-size: 0.85rem;
  flex-shrink: 0;
}

.no-favorites-container {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  text-align: center;
  padding: 4rem 1rem;
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-lg);
  box-shadow: var(--shadow-main);
  max-width: 600px;
  margin: 2rem auto;
}

.empty-icon {
  margin-bottom: 1rem;
  display: flex;
  justify-content: center;
  align-items: center;
}

.empty-state-icon {
  font-size: 4.5rem !important;
  color: var(--text-muted);
}

.empty-text {
  font-size: 1.25rem;
  font-weight: 700;
  margin-bottom: 0.5rem;
}

.empty-subtext {
  font-size: 0.9rem;
  color: var(--text-muted);
  max-width: 400px;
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

.btn-flex {
  display: inline-flex;
  align-items: center;
  gap: 4px;
}

@media (max-width: 768px) {
  .history-row-item {
    gap: 0.75rem;
    padding: 0.75rem;
  }
  .history-thumb {
    width: 50px;
    height: 70px;
  }
  .history-manga-title {
    font-size: 0.9rem;
  }
  .history-manga-chap {
    font-size: 0.8rem;
  }
  .history-read-btn {
    padding: 0.4rem 0.8rem;
  }
}
</style>
