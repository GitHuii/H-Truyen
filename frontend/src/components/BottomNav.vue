<template>
  <div class="bottom-nav">
    <router-link to="/" class="bottom-nav-item" :class="{ active: $route.path === '/' }">
      <span class="material-icons-round bottom-nav-icon">home</span>
      <span>Trang chủ</span>
    </router-link>
    
    <router-link to="/search" class="bottom-nav-item" :class="{ active: $route.path === '/search' }">
      <span class="material-icons-round bottom-nav-icon">search</span>
      <span>Tìm kiếm</span>
    </router-link>

    <router-link to="/favorites" class="bottom-nav-item" :class="{ active: $route.path === '/favorites' }">
      <span class="material-icons-round bottom-nav-icon">favorite</span>
      <span>Theo dõi</span>
    </router-link>

    <router-link to="/history" class="bottom-nav-item" :class="{ active: $route.path === '/history' }">
      <span class="material-icons-round bottom-nav-icon">history</span>
      <span>Lịch sử</span>
    </router-link>

    <router-link v-if="authStore.isAuthenticated" to="/profile" class="bottom-nav-item" :class="{ active: $route.path === '/profile' }">
      <span class="material-icons-round bottom-nav-icon">account_circle</span>
      <span>Cá nhân</span>
    </router-link>
  </div>
</template>

<script>
import { useAuthStore } from '../stores/auth';

export default {
  name: 'BottomNav',
  setup() {
    const authStore = useAuthStore();
    return { authStore };
  }
};
</script>

<style scoped>
/* Bottom navigation overrides if any, mostly styled in style.css */
</style>
