<template>
  <div class="container page-fade">
    <!-- Loading Screen -->
    <div v-if="loading" class="loading-container">
      <div class="spinner"></div>
      <p>Đang tải thông tin truyện...</p>
    </div>

    <!-- Error Screen -->
    <div v-else-if="error" class="error-container">
      <p style="display: flex; align-items: center; gap: 6px; color: var(--color-danger);">
        <span class="material-icons-round">error_outline</span>
        {{ error }}
      </p>
      <button @click="fetchComicDetail" class="btn btn-secondary mt-4">Thử lại</button>
    </div>

    <!-- Main Content -->
    <div v-else class="detail-layout">
      <!-- Comic Banner / Background blur -->
      <div class="detail-backdrop" :style="{ backgroundImage: `url(${imageUrl})` }"></div>

      <!-- Left Column: Poster & Quick Action -->
      <div class="detail-sidebar">
        <div class="detail-poster-wrapper">
          <img :src="imageUrl" :alt="comic.name" class="detail-poster" />
          <div v-if="comic.status === 'completed'" class="sidebar-badge">Full</div>
        </div>
        
        <div class="sidebar-actions">
          <button @click="toggleFollow" class="btn btn-primary btn-flex w-full">
            <span class="material-icons-round">{{ isFollowed ? 'favorite' : 'favorite_border' }}</span>
            <span>{{ isFollowed ? 'Đang theo dõi' : 'Theo dõi truyện' }}</span>
          </button>
          
          <button @click="readFromBeginning" class="btn btn-secondary btn-flex w-full">
            <span class="material-icons-round">menu_book</span>
            <span>Đọc từ đầu</span>
          </button>

          <!-- Continue Reading Button -->
          <button 
            v-if="continueChapter" 
            @click="readContinue" 
            class="btn btn-secondary btn-continue btn-flex w-full"
          >
            <span class="material-icons-round">history</span>
            <span>Đọc tiếp chap {{ continueChapter.chapterName }}</span>
          </button>
        </div>
      </div>

      <!-- Right Column: Info & Tabs -->
      <div class="detail-main">
        <h1 class="comic-title">{{ comic.name }}</h1>
        <p class="comic-origin" v-if="comic.originName">Tên khác: {{ comic.originName }}</p>
        
        <!-- Quick Stats -->
        <div class="comic-meta-grid">
          <div><strong>Tác giả:</strong> {{ comic.author }}</div>
          <div><strong>Trạng thái:</strong> <span class="status-badge">{{ getStatusText(comic.status) }}</span></div>
          <div><strong>Cập nhật:</strong> {{ formattedDate }}</div>
        </div>

        <!-- Categories chips -->
        <div class="comic-genres">
          <span 
            v-for="cat in comic.categories" 
            :key="cat" 
            class="genre-chip-tag"
          >
            {{ cat }}
          </span>
        </div>

        <!-- Description -->
        <div class="comic-desc-box">
          <h3 class="box-title">Giới thiệu</h3>
          <p class="comic-desc" v-html="comic.description || 'Chưa có mô tả chi tiết cho truyện này.'"></p>
        </div>

        <!-- Tabs Navigation -->
        <div class="detail-tabs">
          <button 
            @click="activeTab = 'chapters'" 
            class="tab-btn" 
            :class="{ active: activeTab === 'chapters' }"
          >
            Chapters ({{ comic.chapters?.length || 0 }})
          </button>
          <button 
            @click="activeTab = 'comments'" 
            class="tab-btn" 
            :class="{ active: activeTab === 'comments' }"
          >
            Bình luận
          </button>
        </div>

        <!-- Tab 1: Chapters List -->
        <div v-if="activeTab === 'chapters'" class="tab-content">
          <div class="chapter-search-row">
            <input 
              v-model="chapterSearch" 
              type="text" 
              placeholder="Tìm kiếm chương... (Ví dụ: 100)" 
              class="chapter-search-input"
            />
          </div>

          <div class="chapter-list">
            <div 
              v-for="chap in filteredChapters" 
              :key="chap.chapterApiUrl" 
              class="chapter-item"
              @click="readChapter(chap)"
            >
              <span class="chapter-name">
                Chapter {{ chap.chapterName }} 
                <span v-if="chap.chapterTitle" class="chapter-title">- {{ chap.chapterTitle }}</span>
              </span>
              <div class="chapter-meta">
                <span v-if="isRead(chap.chapterName)" class="read-tick" title="Đã đọc">✓ Đã đọc</span>
                <span class="chapter-btn">Đọc</span>
              </div>
            </div>
            <div v-if="filteredChapters.length === 0" class="no-results">
              Không tìm thấy chương phù hợp.
            </div>
          </div>
        </div>

        <!-- Tab 2: Comments Section -->
        <div v-else-if="activeTab === 'comments'" class="tab-content">
          <!-- Add Comment Input -->
          <div class="comment-input-box" v-if="authStore.isAuthenticated">
            <textarea 
              v-model="newCommentContent" 
              placeholder="Chia sẻ cảm nghĩ của bạn về bộ truyện này..." 
              class="comment-textarea"
              rows="3"
            ></textarea>
            <div class="comment-input-actions">
              <button 
                @click="submitComment" 
                :disabled="!newCommentContent.trim()" 
                class="btn btn-primary"
              >
                Gửi bình luận
              </button>
            </div>
          </div>
          <div class="login-prompt-comment" v-else>
            Vui lòng <router-link to="/login" class="text-primary font-bold">Đăng nhập</router-link> để tham gia bình luận truyện.
          </div>

          <!-- Comments List -->
          <div class="comments-list">
            <div v-for="comment in comments" :key="comment.id" class="comment-node">
              <div class="comment-header">
                <img :src="comment.avatarUrl" class="comment-avatar" alt="avatar" />
                <div class="comment-meta-info">
                  <span class="comment-author">{{ comment.username }}</span>
                  <span class="comment-time">{{ formatCommentTime(comment.createdAt) }}</span>
                </div>
              </div>
              <div class="comment-body">
                <p class="comment-text">{{ comment.content }}</p>
              </div>
              
              <!-- Comment Interactions -->
              <div class="comment-actions">
                <button @click="likeComment(comment)" class="action-btn btn-flex" :class="{ active: comment.isLiked }">
                  <span class="material-icons-round action-icon">thumb_up</span>
                  <span>{{ comment.likesCount }} Thích</span>
                </button>
                <button @click="toggleReplyField(comment.id)" class="action-btn btn-flex" v-if="authStore.isAuthenticated">
                  <span class="material-icons-round action-icon">chat</span>
                  <span>Trả lời</span>
                </button>
                <button @click="promptReport(comment.id)" class="action-btn text-danger-hover btn-flex" v-if="authStore.isAuthenticated">
                  <span class="material-icons-round action-icon">warning</span>
                  <span>Báo cáo</span>
                </button>
              </div>

              <!-- Nested Reply Input Field -->
              <div class="reply-input-box" v-if="activeReplyFieldId === comment.id">
                <input 
                  v-model="newReplyContent" 
                  type="text" 
                  placeholder="Viết câu trả lời..." 
                  class="reply-input"
                  @keyup.enter="submitReply(comment.id)"
                />
                <button 
                  @click="submitReply(comment.id)" 
                  :disabled="!newReplyContent.trim()" 
                  class="btn btn-primary btn-sm"
                >
                  Gửi
                </button>
              </div>

              <!-- Nested Replies List -->
              <div class="replies-container" v-if="comment.replies && comment.replies.length > 0">
                <div v-for="reply in comment.replies" :key="reply.id" class="reply-node">
                  <div class="comment-header">
                    <img :src="reply.avatarUrl" class="reply-avatar" alt="avatar" />
                    <div class="comment-meta-info">
                      <span class="reply-author">{{ reply.username }}</span>
                      <span class="comment-time">{{ formatCommentTime(reply.createdAt) }}</span>
                    </div>
                  </div>
                  <div class="reply-body">
                    <p class="reply-text">{{ reply.content }}</p>
                  </div>
                </div>
              </div>
            </div>
            
            <div v-if="comments.length === 0" class="no-results py-8">
              Chưa có bình luận nào cho bộ truyện này. Hãy là người bình luận đầu tiên!
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, computed, onMounted, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useComicsStore } from '../stores/comics';
import { useAuthStore } from '../stores/auth';
import { useNotificationsStore } from '../stores/notifications';
import { API_BASE_URL } from '../services/api';

export default {
  name: 'ComicDetailView',
  setup() {
    const route = useRoute();
    const router = useRouter();
    const comicsStore = useComicsStore();
    const authStore = useAuthStore();
    const notificationStore = useNotificationsStore();

    const loading = ref(true);
    const error = ref(null);
    const comic = ref({});
    const comments = ref([]);
    const activeTab = ref('chapters');
    const chapterSearch = ref('');
    
    // Comments states
    const newCommentContent = ref('');
    const newReplyContent = ref('');
    const activeReplyFieldId = ref(null);

    const imageUrl = computed(() => {
      if (!comic.value.thumbUrl) return '';
      let url = comic.value.thumbUrl;
      if (!url.startsWith('http')) {
        url = `${comic.value.cdnImageDomain}/uploads/comics/${comic.value.thumbUrl}`;
      }
      return `${API_BASE_URL}/manga/image-proxy?url=${encodeURIComponent(url)}`;
    });

    const formattedDate = computed(() => {
      if (!comic.value.updatedAt) return '';
      const date = new Date(comic.value.updatedAt);
      return date.toLocaleDateString('vi-VN');
    });

    const isFollowed = computed(() => {
      return comicsStore.isFavorited(route.params.slug);
    });

    // Check if the user has read progress to continue
    const continueChapter = computed(() => {
      const slug = route.params.slug;
      const historyRecord = comicsStore.readingHistory.find(h => h.mangaSlug === slug);
      if (!historyRecord || !comic.value.chapters) return null;

      // Find chapter details matching history
      return comic.value.chapters.find(c => c.chapterName === historyRecord.chapterSlug) || null;
    });

    const filteredChapters = computed(() => {
      if (!comic.value.chapters) return [];
      if (!chapterSearch.value.trim()) return [...comic.value.chapters].reverse(); // Newest first

      const search = chapterSearch.value.toLowerCase().trim();
      return comic.value.chapters.filter(c => 
        c.chapterName.toLowerCase().includes(search) || 
        c.chapterTitle.toLowerCase().includes(search)
      ).reverse();
    });

    const fetchComicDetail = async () => {
      loading.value = true;
      error.value = null;
      try {
        const slug = route.params.slug;
        const data = await comicsStore.fetchDetail(slug);
        comic.value = data;
        
        // Load read chapters and history
        if (authStore.isAuthenticated) {
          await comicsStore.fetchChaptersRead(slug);
          await comicsStore.fetchHistory();
        }

        // Fetch comments
        fetchComments();
      } catch (err) {
        error.value = err.message || 'Không thể tải thông tin chi tiết truyện.';
      } finally {
        loading.value = false;
      }
    };

    const fetchComments = async () => {
      try {
        const data = await comicsStore.fetchComments(route.params.slug);
        comments.value = data;
      } catch (err) {
        console.error('Failed to load comments:', err);
      }
    };

    const getStatusText = (status) => {
      switch (status) {
        case 'ongoing': return 'Đang tiến hành';
        case 'completed': return 'Đã hoàn thành';
        case 'coming_soon': return 'Sắp ra mắt';
        default: return 'Đang cập nhật';
      }
    };

    const toggleFollow = async () => {
      if (!authStore.isAuthenticated) {
        router.push('/login');
        return;
      }
      try {
        const followed = await comicsStore.toggleFavorite(route.params.slug);
        if (followed) {
          notificationStore.addToast('Thành công', 'Đã thêm vào danh sách theo dõi.', 'success');
        } else {
          notificationStore.addToast('Thành công', 'Đã bỏ theo dõi truyện này.', 'warn');
        }
      } catch (err) {
        notificationStore.addToast('Lỗi', err.message, 'danger');
      }
    };

    const isRead = (chapterName) => {
      return comicsStore.isChapterRead(route.params.slug, chapterName);
    };

    const readChapter = (chap) => {
      router.push({
        name: 'Reader',
        query: {
          slug: route.params.slug,
          chapter: chap.chapterName
        }
      });
    };

    const readFromBeginning = () => {
      if (!comic.value.chapters || comic.value.chapters.length === 0) return;
      const firstChap = comic.value.chapters[0]; // First in sorted list
      readChapter(firstChap);
    };

    const readContinue = () => {
      if (continueChapter.value) {
        readChapter(continueChapter.value);
      }
    };

    // Comments Actions
    const submitComment = async () => {
      if (!newCommentContent.value.trim()) return;
      try {
        const newComment = await comicsStore.addComment(route.params.slug, newCommentContent.value);
        comments.value.unshift(newComment);
        newCommentContent.value = '';
        notificationStore.addToast('Thành công', 'Đã đăng bình luận.', 'success');
      } catch (err) {
        notificationStore.addToast('Lỗi', err.message, 'danger');
      }
    };

    const toggleReplyField = (commentId) => {
      activeReplyFieldId.value = activeReplyFieldId.value === commentId ? null : commentId;
      newReplyContent.value = '';
    };

    const submitReply = async (commentId) => {
      if (!newReplyContent.value.trim()) return;
      try {
        const newReply = await comicsStore.addReply(commentId, newReplyContent.value);
        const comment = comments.value.find(c => c.id === commentId);
        if (comment) {
          if (!comment.replies) comment.replies = [];
          comment.replies.push(newReply);
        }
        newReplyContent.value = '';
        activeReplyFieldId.value = null;
        notificationStore.addToast('Thành công', 'Đã gửi câu trả lời.', 'success');
      } catch (err) {
        notificationStore.addToast('Lỗi', err.message, 'danger');
      }
    };

    const likeComment = async (comment) => {
      if (!authStore.isAuthenticated) {
        router.push('/login');
        return;
      }
      try {
        const liked = await comicsStore.likeComment(comment.id);
        comment.isLiked = liked;
        comment.likesCount += liked ? 1 : -1;
      } catch (err) {
        notificationStore.addToast('Lỗi', err.message, 'danger');
      }
    };

    const promptReport = async (commentId) => {
      const reason = window.prompt('Lý do báo cáo bình luận xấu (ví dụ: Spaming, thô tục, chửi bới...):');
      if (reason === null) return;
      if (!reason.trim()) {
        notificationStore.addToast('Cảnh báo', 'Lý do báo cáo không được để trống.', 'warn');
        return;
      }

      try {
        await comicsStore.reportComment(commentId, reason);
        notificationStore.addToast('Cảm ơn', 'Báo cáo của bạn đã được gửi. Chúng tôi sẽ xem xét trong thời gian ngắn nhất.', 'success');
        
        // Check if comment was auto-hidden (requires re-fetching comments)
        fetchComments();
      } catch (err) {
        notificationStore.addToast('Báo cáo thất bại', err.message, 'danger');
      }
    };

    const formatCommentTime = (dateString) => {
      const date = new Date(dateString);
      return date.toLocaleString('vi-VN', { hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit' });
    };

    onMounted(() => {
      fetchComicDetail();
    });

    watch(() => route.params.slug, () => {
      fetchComicDetail();
    });

    return {
      authStore,
      loading,
      error,
      comic,
      comments,
      imageUrl,
      formattedDate,
      getStatusText,
      toggleFollow,
      isFollowed,
      continueChapter,
      readFromBeginning,
      readContinue,
      activeTab,
      chapterSearch,
      filteredChapters,
      isRead,
      readChapter,
      submitComment,
      newCommentContent,
      activeReplyFieldId,
      newReplyContent,
      toggleReplyField,
      submitReply,
      likeComment,
      promptReport,
      formatCommentTime,
      fetchComicDetail
    };
  }
};
</script>

<style scoped>
.detail-layout {
  display: grid;
  grid-template-columns: 280px 1fr;
  gap: 2.5rem;
  position: relative;
  z-index: 5;
}

.detail-backdrop {
  position: absolute;
  top: -80px;
  left: -50vw;
  width: 200vw;
  height: 450px;
  background-size: cover;
  background-position: center;
  filter: blur(50px) brightness(0.18);
  opacity: 0.85;
  z-index: -1;
  pointer-events: none;
}

.detail-poster-wrapper {
  position: relative;
  border-radius: var(--radius-lg);
  overflow: hidden;
  box-shadow: var(--shadow-main);
  border: 1px solid var(--border-color);
  background-color: var(--bg-input);
}

.detail-poster {
  width: 100%;
  aspect-ratio: 5 / 7;
  object-fit: cover;
}

.sidebar-badge {
  position: absolute;
  top: 1rem;
  right: 1rem;
  background-color: var(--color-success);
  color: #FFFFFF;
  font-weight: 700;
  font-size: 0.8rem;
  padding: 0.25rem 0.6rem;
  border-radius: var(--radius-sm);
  box-shadow: 0 4px 6px rgba(0, 0, 0, 0.2);
}

.sidebar-actions {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  margin-top: 1.5rem;
}

.btn-continue {
  border: 1.5px solid var(--color-primary);
  color: var(--color-primary);
}
.btn-continue:hover {
  background-color: rgba(139, 92, 246, 0.1);
}

.w-full {
  width: 100%;
}

.mt-4 { margin-top: 1rem; }

.detail-main {
  color: var(--text-main);
}

.comic-title {
  font-size: 2.25rem;
  font-weight: 800;
  line-height: 1.2;
  margin-bottom: 0.25rem;
}

.comic-origin {
  font-size: 0.95rem;
  color: var(--text-muted);
  margin-bottom: 1.5rem;
}

.comic-meta-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 1rem;
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  padding: 1rem;
  border-radius: var(--radius-md);
  margin-bottom: 1.5rem;
  font-size: 0.9rem;
  box-shadow: var(--shadow-main);
}

.status-badge {
  background-color: var(--color-primary);
  color: #FFFFFF;
  padding: 0.1rem 0.4rem;
  border-radius: var(--radius-sm);
  font-weight: 600;
  font-size: 0.8rem;
}

.comic-genres {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  margin-bottom: 2rem;
}

.genre-chip-tag {
  background-color: var(--bg-input);
  color: var(--text-main);
  border: 1px solid var(--border-color);
  padding: 0.35rem 0.85rem;
  border-radius: var(--radius-full);
  font-size: 0.8rem;
  font-weight: 600;
}

.comic-desc-box {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-md);
  padding: 1.5rem;
  margin-bottom: 2rem;
  box-shadow: var(--shadow-main);
}

.box-title {
  font-size: 1.1rem;
  font-weight: 700;
  margin-bottom: 0.75rem;
  color: var(--color-primary);
}

.comic-desc {
  font-size: 0.95rem;
  line-height: 1.6;
  white-space: pre-line;
}

/* Tabs */
.detail-tabs {
  display: flex;
  border-bottom: 1px solid var(--border-color);
  gap: 1.5rem;
  margin-bottom: 1.5rem;
}

.tab-btn {
  font-size: 1.1rem;
  font-weight: 700;
  padding: 0.75rem 0;
  color: var(--text-muted);
  cursor: pointer;
  position: relative;
  transition: var(--transition-fast);
}

.tab-btn:hover, .tab-btn.active {
  color: var(--text-main);
}

.tab-btn.active::after {
  content: '';
  position: absolute;
  bottom: -1px;
  left: 0;
  width: 100%;
  height: 3px;
  background: var(--color-primary);
  border-radius: var(--radius-full);
}

/* Chapter Search & List */
.chapter-search-row {
  margin-bottom: 1.2rem;
}

.chapter-search-input {
  width: 100%;
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-md);
  padding: 0.75rem 1.25rem;
  transition: var(--transition-main);
  box-shadow: var(--shadow-main);
}

.chapter-search-input:focus {
  border-color: var(--color-primary);
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.15);
}

.chapter-list {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-md);
  max-height: 500px;
  overflow-y: auto;
  box-shadow: var(--shadow-main);
}

.chapter-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 1rem 1.25rem;
  border-bottom: 1px solid var(--border-color);
  cursor: pointer;
  transition: var(--transition-fast);
}

.chapter-item:hover {
  background-color: var(--bg-card-hover);
}

.chapter-item:last-child {
  border-bottom: none;
}

.chapter-name {
  font-weight: 600;
  font-size: 0.95rem;
}

.chapter-title {
  color: var(--text-muted);
  font-size: 0.85rem;
  font-weight: 400;
}

.chapter-meta {
  display: flex;
  align-items: center;
  gap: 1.2rem;
}

.chapter-btn {
  font-size: 0.8rem;
  background-color: var(--bg-input);
  color: var(--text-main);
  padding: 0.3rem 0.8rem;
  border-radius: var(--radius-sm);
  font-weight: 600;
  border: 1px solid var(--border-color);
}

.chapter-item:hover .chapter-btn {
  background-color: var(--color-primary);
  color: #FFFFFF;
  border-color: var(--color-primary);
}

.read-tick {
  color: var(--color-success);
  font-size: 0.8rem;
  font-weight: 700;
}

/* Comments Style */
.comment-input-box {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-md);
  padding: 1.25rem;
  margin-bottom: 2rem;
  box-shadow: var(--shadow-main);
}

.comment-textarea {
  width: 100%;
  resize: vertical;
  background-color: var(--bg-input);
  border: 1px solid transparent;
  padding: 0.75rem 1rem;
  border-radius: var(--radius-md);
  transition: var(--transition-main);
}

.comment-textarea:focus {
  background-color: var(--bg-card);
  border-color: var(--color-primary);
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.15);
}

.comment-input-actions {
  display: flex;
  justify-content: flex-end;
  margin-top: 0.75rem;
}

.login-prompt-comment {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  padding: 1.25rem;
  border-radius: var(--radius-md);
  text-align: center;
  font-size: 0.9rem;
  color: var(--text-muted);
  box-shadow: var(--shadow-main);
  margin-bottom: 2rem;
}

.comment-node {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-md);
  padding: 1.25rem;
  margin-bottom: 1rem;
  box-shadow: var(--shadow-main);
}

.comment-header {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  margin-bottom: 0.75rem;
}

.comment-avatar {
  width: 40px;
  height: 40px;
  border-radius: 50%;
  background-color: var(--bg-input);
}

.comment-meta-info {
  display: flex;
  flex-direction: column;
}

.comment-author {
  font-size: 0.95rem;
  font-weight: 700;
}

.comment-time {
  font-size: 0.75rem;
  color: var(--text-muted);
}

.comment-body {
  margin-left: 3rem;
  margin-bottom: 0.75rem;
}

.comment-text {
  font-size: 0.95rem;
  line-height: 1.5;
}

.comment-actions {
  margin-left: 3rem;
  display: flex;
  gap: 1rem;
}

.action-btn {
  font-size: 0.8rem;
  color: var(--text-muted);
  cursor: pointer;
  font-weight: 600;
  transition: var(--transition-fast);
}

.action-btn:hover, .action-btn.active {
  color: var(--color-primary);
}

.btn-flex {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
}

.action-icon {
  font-size: 14px !important;
}

.action-btn.text-danger-hover:hover {
  color: var(--color-danger);
}

/* Replies styles */
.replies-container {
  margin-left: 3rem;
  margin-top: 1rem;
  border-left: 2px solid var(--border-color);
  padding-left: 1rem;
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.reply-node {
  padding-top: 0.5rem;
}

.reply-avatar {
  width: 32px;
  height: 32px;
  border-radius: 50%;
  background-color: var(--bg-input);
}

.reply-author {
  font-size: 0.85rem;
  font-weight: 700;
}

.reply-body {
  margin-left: 2.5rem;
}

.reply-text {
  font-size: 0.9rem;
}

.reply-input-box {
  margin-left: 3rem;
  margin-top: 0.75rem;
  display: flex;
  gap: 0.75rem;
}

.reply-input {
  flex: 1;
  background-color: var(--bg-input);
  padding: 0.4rem 0.8rem;
  border-radius: var(--radius-sm);
  font-size: 0.85rem;
}

/* Spinner and Errors */
.loading-container, .error-container {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  height: 300px;
}

.spinner {
  width: 40px;
  height: 40px;
  border: 4px solid var(--border-color);
  border-top-color: var(--color-primary);
  border-radius: 50%;
  animation: spin 0.8s linear infinite;
  margin-bottom: 1rem;
}

@keyframes spin {
  to { transform: rotate(360deg); }
}

@media (max-width: 768px) {
  .detail-layout {
    grid-template-columns: 1fr;
    gap: 1.5rem;
  }
  .detail-backdrop {
    height: 300px;
  }
  .detail-sidebar {
    display: flex;
    gap: 1rem;
    align-items: flex-start;
  }
  .detail-poster-wrapper {
    width: 130px;
    flex-shrink: 0;
  }
  .sidebar-actions {
    flex-grow: 1;
    margin-top: 0;
  }
  .comic-title {
    font-size: 1.5rem;
  }
  .comic-meta-grid {
    grid-template-columns: 1fr;
    gap: 0.5rem;
    padding: 0.75rem;
  }
  .comment-body, .comment-actions, .reply-input-box, .replies-container {
    margin-left: 0;
  }
  .replies-container {
    border-left: none;
    padding-left: 0.75rem;
    background-color: var(--bg-input);
    border-radius: var(--radius-md);
    padding: 0.75rem;
  }
}
</style>
