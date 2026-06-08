<template>
  <div class="container page-fade">
    <h1 class="section-title" style="margin-top: 1rem;">
      <span class="title-left-flex">
        <span class="material-icons-round section-title-icon">favorite</span>
        Truyện Đang Theo Dõi
      </span>
    </h1>

    <div v-if="loading" class="loading-container">
      <div class="spinner"></div>
      <p>Đang tải danh sách theo dõi...</p>
    </div>

    <div v-else-if="favorites.length === 0" class="no-favorites-container">
      <div class="empty-icon">
        <span class="material-icons-round empty-state-icon">folder_open</span>
      </div>
      <p class="empty-text">Bạn chưa theo dõi bộ truyện nào.</p>
      <p class="empty-subtext">Hãy bấm nút "Theo dõi" ở trang chi tiết truyện để cập nhật nhanh nhất khi có chương mới!</p>
      <router-link to="/" class="btn btn-primary mt-4">Khám phá ngay</router-link>
    </div>

    <div v-else class="comic-grid">
      <!-- We map the favorite items structure to the ComicCard structure -->
      <div 
        v-for="fav in favorites" 
        :key="fav.id" 
        class="comic-card"
        @click="goToDetail(fav.mangaSlug)"
      >
        <div class="comic-card-img-wrapper">
          <img 
            :src="getImageUrl(fav)" 
            :alt="fav.name" 
            class="comic-card-img" 
            loading="lazy"
            @error="handleImageError"
          />
          <button @click.stop="unfollow(fav.mangaSlug)" class="unfollow-btn" title="Bỏ theo dõi">
            <span class="material-icons-round" style="font-size: 14px;">close</span>
          </button>
        </div>
        <div class="comic-card-info">
          <h3 class="comic-card-title">{{ fav.name }}</h3>
          <div class="comic-card-chap">
            <span class="chap-badge" :title="formatChapter(fav.latestChapter)">{{ formatChapter(fav.latestChapter) }}</span>
            <span class="comic-card-date" title="Ngày bắt đầu theo dõi">
              <span class="material-icons-round card-clock-icon">schedule</span>
              Theo dõi: {{ formatFollowDate(fav.createdAt) }}
            </span>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { useComicsStore } from '../stores/comics';
import { useNotificationsStore } from '../stores/notifications';
import { API_BASE_URL } from '../services/api';

export default {
  name: 'FavoritesView',
  setup() {
    const comicsStore = useComicsStore();
    const notificationStore = useNotificationsStore();
    const router = useRouter();

    const loading = ref(true);
    const favorites = ref([]);

    const fetchFavorites = async () => {
      loading.value = true;
      try {
        const data = await comicsStore.fetchFavorites();
        favorites.value = data;
      } catch (err) {
        console.error(err);
      } finally {
        loading.value = false;
      }
    };

    const getImageUrl = (fav) => {
      if (!fav.thumbUrl) return 'https://placehold.co/150x210/151c2c/8b5cf6?text=HTruyen';
      
      let url = fav.thumbUrl;
      if (!url.startsWith('http')) {
        url = `https://img.otruyenapi.com/uploads/comics/${fav.thumbUrl}`;
      }
      return `${API_BASE_URL}/manga/image-proxy?url=${encodeURIComponent(url)}`;
    };

    const formatFollowDate = (dateString) => {
      const date = new Date(dateString);
      const day = String(date.getDate()).padStart(2, '0');
      const month = String(date.getMonth() + 1).padStart(2, '0');
      const year = date.getFullYear();
      return `${day}/${month}/${year}`;
    };

    const formatChapter = (name) => {
      if (!name) return 'Chương mới';
      const cleanName = name.trim();
      if (/^chương/i.test(cleanName)) return cleanName;
      return `Chương ${cleanName}`;
    };

    const goToDetail = (slug) => {
      router.push({ name: 'Detail', params: { slug } });
    };

    const unfollow = async (slug) => {
      if (confirm('Bạn có chắc muốn bỏ theo dõi truyện này?')) {
        try {
          await comicsStore.toggleFavorite(slug);
          notificationStore.addToast('Thành công', 'Đã bỏ theo dõi truyện.', 'warn');
          favorites.value = favorites.value.filter(f => f.mangaSlug !== slug);
        } catch (err) {
          notificationStore.addToast('Lỗi', err.message, 'danger');
        }
      }
    };

    const handleImageError = (e) => {
      e.target.src = 'https://placehold.co/150x210/151c2c/8b5cf6?text=HTruyen';
    };

    onMounted(() => {
      fetchFavorites();
    });

    return {
      loading,
      favorites,
      getImageUrl,
      formatFollowDate,
      formatChapter,
      goToDetail,
      unfollow,
      handleImageError
    };
  }
};
</script>

<style scoped>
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

.unfollow-btn {
  position: absolute;
  top: 0.5rem;
  right: 0.5rem;
  background-color: rgba(239, 68, 68, 0.9);
  color: #FFFFFF;
  border: none;
  font-size: 0.8rem;
  width: 24px;
  height: 24px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  z-index: 10;
  box-shadow: 0 2px 4px rgba(0,0,0,0.2);
  opacity: 0;
  transition: var(--transition-fast);
}

.comic-card:hover .unfollow-btn {
  opacity: 1;
}

.unfollow-btn:hover {
  background-color: #EF4444;
  transform: scale(1.1);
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

.comic-card-chap {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  margin-top: auto;
  gap: 4px;
  width: 100%;
}

.chap-badge {
  font-size: 0.8rem;
  font-weight: 700;
  color: var(--color-primary);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  width: 100%;
}

.comic-card-date {
  font-size: 0.72rem;
  color: var(--text-muted);
  display: inline-flex;
  align-items: center;
  gap: 2px;
  width: 100%;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.card-clock-icon {
  font-size: 12px !important;
}
</style>
