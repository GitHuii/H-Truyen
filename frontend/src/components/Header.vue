<template>
  <header class="header">
    <div class="header-container">
      <router-link to="/" class="logo">
        <span class="material-icons-round logo-icon">auto_stories</span> H-Truyen
      </router-link>

      <!-- Desktop Nav -->
      <nav class="nav-menu">
        <router-link to="/" class="nav-link" :class="{ active: $route.path === '/' }">Trang chủ</router-link>
        <router-link to="/search" class="nav-link" :class="{ active: $route.path === '/search' }">Tìm kiếm</router-link>
        <template v-if="authStore.isAuthenticated">
          <router-link to="/favorites" class="nav-link" :class="{ active: $route.path === '/favorites' }">Theo dõi</router-link>
          <router-link to="/history" class="nav-link" :class="{ active: $route.path === '/history' }">Lịch sử</router-link>
          <router-link v-if="authStore.isModerator" to="/admin" class="nav-link" :class="{ active: $route.path === '/admin' }">Quản trị</router-link>
        </template>
      </nav>

      <!-- Search in Header (Desktop Only) -->
      <form @submit.prevent="handleSearch" class="search-container">
        <input 
          v-model="searchKeyword" 
          type="text" 
          placeholder="Tìm truyện..." 
          class="search-input"
        />
        <span class="material-icons-round search-icon">search</span>
      </form>

      <!-- Header Actions -->
      <div class="header-actions">
        <!-- Theme Toggle -->
        <button @click="authStore.toggleTheme" class="theme-btn" title="Đổi giao diện">
          <span class="material-icons-round">{{ authStore.theme === 'dark' ? 'light_mode' : 'dark_mode' }}</span>
        </button>

        <!-- Notifications Indicator -->
        <router-link v-if="authStore.isAuthenticated" to="/notifications" class="theme-btn" style="position: relative;" title="Thông báo">
          <span class="material-icons-round">notifications</span>
          <span v-if="notificationStore.unreadCount > 0" class="unread-badge">
            {{ notificationStore.unreadCount }}
          </span>
        </router-link>

        <!-- User Dropdown / Auth Links -->
        <template v-if="authStore.isAuthenticated">
          <div class="user-profile" @click="toggleUserMenu" v-click-outside="closeUserMenu">
            <img :src="authStore.user.avatarUrl" alt="avatar" class="avatar" />
            <span class="username">{{ authStore.user.displayName || authStore.user.username }}</span>
            <div class="dropdown-menu" v-if="userMenuOpen">
              <div class="dropdown-info">
                <strong>{{ authStore.user.displayName || authStore.user.username }}</strong>
                <span class="role-badge">{{ authStore.user.role }}</span>
              </div>
              <hr />
              <router-link to="/profile" class="dropdown-item">
                <span class="material-icons-round dropdown-icon">account_circle</span> Hồ sơ cá nhân
              </router-link>
              <router-link to="/favorites" class="dropdown-item">
                <span class="material-icons-round dropdown-icon">favorite</span> Truyện theo dõi
              </router-link>
              <router-link to="/history" class="dropdown-item">
                <span class="material-icons-round dropdown-icon">history</span> Lịch sử đọc
              </router-link>
              <button @click="handleLogout" class="dropdown-item text-danger">
                <span class="material-icons-round dropdown-icon">logout</span> Đăng xuất
              </button>
            </div>
          </div>
        </template>
          <router-link v-else to="/login" class="btn btn-primary">
            Đăng nhập
          </router-link>
      </div>
    </div>
  </header>
</template>

<script>
import { ref, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { useAuthStore } from '../stores/auth';
import { useNotificationsStore } from '../stores/notifications';

export default {
  name: 'Header',
  setup() {
    const authStore = useAuthStore();
    const notificationStore = useNotificationsStore();
    const router = useRouter();
    
    const searchKeyword = ref('');
    const userMenuOpen = ref(false);

    const handleSearch = () => {
      if (!searchKeyword.value.trim()) return;
      router.push({ name: 'Search', query: { keyword: searchKeyword.value } });
      searchKeyword.value = '';
    };

    const toggleUserMenu = () => {
      userMenuOpen.value = !userMenuOpen.value;
    };

    const closeUserMenu = () => {
      userMenuOpen.value = false;
    };

    const handleLogout = async () => {
      await authStore.logout();
      notificationStore.disconnectSignalR();
      router.push('/');
    };

    onMounted(() => {
      if (authStore.isAuthenticated) {
        notificationStore.connectSignalR(authStore.token);
        notificationStore.fetchNotifications();
      }
    });

    return {
      authStore,
      notificationStore,
      searchKeyword,
      userMenuOpen,
      handleSearch,
      toggleUserMenu,
      closeUserMenu,
      handleLogout
    };
  },
  directives: {
    // Custom directive to close dropdown when clicking outside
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
.avatar {
  width: 32px;
  height: 32px;
  border-radius: 50%;
  object-fit: cover;
  border: 1.5px solid var(--color-primary);
}

.user-profile {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  cursor: pointer;
  position: relative;
  padding: 0.25rem 0.5rem;
  border-radius: var(--radius-md);
  transition: var(--transition-fast);
}

.user-profile:hover {
  background-color: var(--bg-input);
}

.username {
  font-size: 0.9rem;
  font-weight: 600;
  max-width: 100px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.dropdown-menu {
  position: absolute;
  top: 110%;
  right: 0;
  background-color: var(--bg-card);
  border: 1px solid var(--border-color);
  border-radius: var(--radius-md);
  box-shadow: var(--shadow-main);
  width: 200px;
  z-index: 10;
  overflow: hidden;
  animation: fade-in 0.2s ease;
}

.dropdown-info {
  padding: 0.75rem 1rem;
  display: flex;
  flex-direction: column;
}

.role-badge {
  font-size: 0.7rem;
  background-color: var(--bg-input);
  color: var(--color-primary);
  font-weight: 700;
  padding: 0.1rem 0.4rem;
  border-radius: var(--radius-sm);
  width: fit-content;
  margin-top: 0.25rem;
}

.dropdown-item {
  display: flex;
  align-items: center;
  width: 100%;
  text-align: left;
  padding: 0.6rem 1rem;
  font-size: 0.85rem;
  font-weight: 500;
  transition: var(--transition-fast);
}

.dropdown-item:hover {
  background-color: var(--bg-input);
}

.dropdown-icon {
  font-size: 1.1rem !important;
  margin-right: 0.5rem;
  vertical-align: middle;
}

.logo-icon {
  margin-right: 0.25rem;
  font-size: 1.75rem !important;
  vertical-align: middle;
  background: linear-gradient(135deg, var(--color-primary), var(--color-secondary));
  -webkit-background-clip: text;
  -webkit-text-fill-color: transparent;
  display: inline-block;
}

.unread-badge {
  position: absolute;
  top: -4px;
  right: -4px;
  background-color: var(--color-danger);
  color: #FFFFFF;
  font-size: 0.65rem;
  font-weight: 700;
  width: 16px;
  height: 16px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
}

hr {
  border: 0;
  border-top: 1px solid var(--border-color);
}

@keyframes fade-in {
  from { opacity: 0; transform: translateY(5px); }
  to { opacity: 1; transform: translateY(0); }
}

@media (max-width: 768px) {
  .username {
    display: none;
  }
  .user-profile {
    padding: 0;
  }
}
</style>
