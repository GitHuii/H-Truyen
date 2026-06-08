<script setup>
import { onMounted } from 'vue';
import { useAuthStore } from './stores/auth';
import { useNotificationsStore } from './stores/notifications';
import Header from './components/Header.vue';
import BottomNav from './components/BottomNav.vue';
import Footer from './components/Footer.vue';
import ToastNotification from './components/ToastNotification.vue';

const authStore = useAuthStore();
const notificationsStore = useNotificationsStore();

onMounted(() => {
  // Initialize light/dark theme from local storage
  authStore.initTheme();

  // If user is logged in, connect to SignalR and load notifications
  if (authStore.isAuthenticated) {
    notificationsStore.connectSignalR(authStore.token);
    notificationsStore.fetchNotifications();
  }

  // Listen for session expiration events and clean up SignalR
  window.addEventListener('auth-expired', () => {
    notificationsStore.disconnectSignalR();
  });
});
</script>

<template>
  <div class="layout-main">
    <Header />
    <main class="content-area">
      <router-view />
    </main>
    <Footer />
    <BottomNav />
    <ToastNotification />
  </div>
</template>

<style>
/* Smooth global page fade-in animation */
.page-fade {
  animation: pageFadeIn 0.35s cubic-bezier(0.4, 0, 0.2, 1);
}

@keyframes pageFadeIn {
  from {
    opacity: 0;
    transform: translateY(8px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}
</style>
