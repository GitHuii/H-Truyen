<template>
  <div class="comic-card" @click="goToDetail">
    <div class="comic-card-img-wrapper">
      <div v-if="comic.status === 'completed'" class="comic-card-badge">Full</div>
      <img 
        :src="imageUrl" 
        :alt="comic.name" 
        class="comic-card-img" 
        loading="lazy"
        @error="handleImageError"
      />
    </div>
    <div class="comic-card-info">
      <h3 class="comic-card-title" :title="comic.name">{{ comic.name }}</h3>
      <div class="comic-card-chap">
        <span class="chap-badge" :title="displayChapter">{{ displayChapter }}</span>
        <span class="comic-card-date" v-if="formattedDate" title="Ngày cập nhật gần nhất">
          <span class="material-icons-round card-clock-icon">schedule</span>
          Cập nhật: {{ formattedDate }}
        </span>
      </div>
    </div>
  </div>
</template>

<script>
import { computed } from 'vue';
import { useRouter } from 'vue-router';
import { API_BASE_URL } from '../services/api';

export default {
  name: 'ComicCard',
  props: {
    comic: {
      type: Object,
      required: true
    },
    cdnDomain: {
      type: String,
      default: 'https://img.otruyenapi.com'
    }
  },
  setup(props) {
    const router = useRouter();

    const imageUrl = computed(() => {
      if (!props.comic.thumbUrl) return 'https://placehold.co/150x210/1e293b/f3f4f6?text=No+Cover';
      
      // Construct full CDN URL
      let fullUrl = props.comic.thumbUrl;
      if (!fullUrl.startsWith('http')) {
        fullUrl = `${props.cdnDomain}/uploads/comics/${props.comic.thumbUrl}`;
      }

      // Route through our Backend Image Proxy to bypass hotlinking or CORS blocks
      return `${API_BASE_URL}/manga/image-proxy?url=${encodeURIComponent(fullUrl)}`;
    });

    const displayChapter = computed(() => {
      const name = props.comic.latestChapterName || '';
      if (!name) return 'Chương mới';
      const cleanName = name.trim();
      if (/^chương/i.test(cleanName)) return cleanName;
      return `Chương ${cleanName}`;
    });

    const formattedDate = computed(() => {
      if (!props.comic.updatedAt) return '';
      const date = new Date(props.comic.updatedAt);
      const day = String(date.getDate()).padStart(2, '0');
      const month = String(date.getMonth() + 1).padStart(2, '0');
      return `${day}/${month}`;
    });

    const goToDetail = () => {
      router.push({ name: 'Detail', params: { slug: props.comic.slug } });
    };

    const handleImageError = (e) => {
      e.target.src = 'https://placehold.co/150x210/151c2c/8b5cf6?text=HTruyen';
    };

    return {
      imageUrl,
      displayChapter,
      formattedDate,
      goToDetail,
      handleImageError
    };
  }
};
</script>

<style scoped>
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
