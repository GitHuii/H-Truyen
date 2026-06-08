<template>
  <div class="toast-container">
    <div 
      v-for="toast in notificationStore.toasts" 
      :key="toast.id" 
      class="toast"
      :class="{
        'toast-success': toast.type === 'success',
        'toast-danger': toast.type === 'danger',
        'toast-warn': toast.type === 'warn'
      }"
    >
      <div class="toast-content">
        <h4 class="toast-title">{{ toast.title }}</h4>
        <p class="toast-desc">{{ toast.content }}</p>
      </div>
      <button @click="notificationStore.removeToast(toast.id)" class="toast-close">✕</button>
    </div>
  </div>
</template>

<script>
import { useNotificationsStore } from '../stores/notifications';

export default {
  name: 'ToastNotification',
  setup() {
    const notificationStore = useNotificationsStore();
    return { notificationStore };
  }
};
</script>

<style scoped>
.toast-content {
  flex-grow: 1;
}

.toast-title {
  font-size: 0.9rem;
  font-weight: 700;
  margin-bottom: 0.2rem;
}

.toast-desc {
  font-size: 0.8rem;
  opacity: 0.9;
}

.toast-close {
  cursor: pointer;
  opacity: 0.6;
  font-size: 0.8rem;
  padding: 0.2rem;
  line-height: 1;
}

.toast-close:hover {
  opacity: 1;
}
</style>
