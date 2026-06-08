<template>
  <div class="container page-fade">
    <h1 class="section-title" style="margin-top: 1rem;">
      <span class="title-left-flex">
        <span class="material-icons-round section-title-icon">notifications</span>
        Hộp Thư Thông Báo
      </span>
    </h1>

    <div v-if="loading" class="loading-container">
      <div class="spinner"></div>
      <p>Đang tải thông báo...</p>
    </div>

    <div v-else-if="notificationStore.notifications.length === 0" class="no-favorites-container">
      <div class="empty-icon">
        <span class="material-icons-round empty-state-icon">mail_outline</span>
      </div>
      <p class="empty-text">Hộp thư của bạn trống.</p>
      <p class="empty-subtext">Khi truyện bạn đang theo dõi cập nhật chương mới, thông báo chi tiết sẽ xuất hiện ngay tại đây!</p>
      <router-link to="/favorites" class="btn btn-primary mt-4">Quản lý theo dõi</router-link>
    </div>

    <div v-else class="notifications-list">
      <div 
        v-for="notif in notificationStore.notifications" 
        :key="notif.id" 
        class="notification-item"
        :class="{ unread: !notif.isRead }"
        @click="handleNotificationClick(notif)"
      >
        <span class="notif-dot" v-if="!notif.isRead"></span>
        <div class="notif-content-box">
          <h4 class="notif-title">{{ notif.title }}</h4>
          <p class="notif-desc">{{ notif.content }}</p>
          <span class="notif-time">{{ formatTime(notif.createdAt) }}</span>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { useNotificationsStore } from '../stores/notifications';

export default {
  name: 'NotificationsView',
  setup() {
    const notificationStore = useNotificationsStore();
    const router = useRouter();
    const loading = ref(true);

    const loadNotifications = async () => {
      loading.value = true;
      try {
        await notificationStore.fetchNotifications();
      } catch (err) {
        console.error(err);
      } finally {
        loading.value = false;
      }
    };

    const handleNotificationClick = async (notif) => {
      if (!notif.isRead) {
        await notificationStore.markAsRead(notif.id);
      }
      
      // Attempt to parse comic slug from notification or prompt redirect
      // Content format: "Truyện 'Ten Truyen' bạn theo dõi vừa cập nhật Chương XX."
      router.push('/favorites');
    };

    const formatTime = (dateString) => {
      const date = new Date(dateString);
      return date.toLocaleString('vi-VN');
    };

    onMounted(() => {
      loadNotifications();
    });

    return {
      notificationStore,
      loading,
      handleNotificationClick,
      formatTime
    };
  }
};
</script>

<style scoped>
.notifications-list {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  margin-top: 1.5rem;
}

.notification-item {
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  padding: 1.25rem;
  border-radius: var(--radius-md);
  display: flex;
  align-items: flex-start;
  gap: 1rem;
  box-shadow: var(--shadow-main);
  cursor: pointer;
  position: relative;
  transition: var(--transition-fast);
}

.notification-item:hover {
  transform: translateY(-2px);
  border-color: var(--color-primary);
}

.notification-item.unread {
  background-color: rgba(139, 92, 246, 0.03);
  border-left: 4px solid var(--color-primary);
}

.notif-dot {
  width: 10px;
  height: 10px;
  border-radius: 50%;
  background-color: var(--color-primary);
  margin-top: 0.4rem;
  flex-shrink: 0;
}

.notif-content-box {
  flex-grow: 1;
}

.notif-title {
  font-size: 0.95rem;
  font-weight: 700;
  margin-bottom: 0.2rem;
}

.notif-desc {
  font-size: 0.9rem;
  opacity: 0.9;
  margin-bottom: 0.4rem;
}

.notif-time {
  font-size: 0.75rem;
  color: var(--text-muted);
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
</style>
