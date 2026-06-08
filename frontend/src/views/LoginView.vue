<template>
  <div class="container auth-page">
    <div class="auth-card">
      <h2 class="auth-title">Đăng Nhập</h2>
      <p class="auth-subtitle">Chào mừng bạn quay trở lại với H-Truyen</p>

      <form @submit.prevent="handleLogin" class="auth-form">
        <!-- Error Message -->
        <div v-if="error" class="auth-error-banner btn-flex">
          <span class="material-icons-round" style="font-size: 18px;">error_outline</span>
          <span>{{ error }}</span>
        </div>

        <div class="form-group">
          <label class="form-label">Tài khoản hoặc Email</label>
          <input 
            v-model="usernameOrEmail" 
            type="text" 
            placeholder="Nhập tên đăng nhập hoặc email..." 
            class="form-input" 
            required
          />
        </div>

        <div class="form-group">
          <label class="form-label">Mật khẩu</label>
          <input 
            v-model="password" 
            type="password" 
            placeholder="Nhập mật khẩu..." 
            class="form-input" 
            required
          />
        </div>

        <button type="submit" :disabled="loading" class="btn btn-primary auth-submit-btn">
          {{ loading ? 'Đang đăng nhập...' : 'Đăng Nhập' }}
        </button>
      </form>

      <div class="auth-footer">
        Chưa có tài khoản? 
        <router-link to="/register" class="text-primary font-bold">Đăng ký ngay</router-link>
      </div>
    </div>
  </div>
</template>

<script>
import { ref } from 'vue';
import { useRouter } from 'vue-router';
import { useAuthStore } from '../stores/auth';
import { useNotificationsStore } from '../stores/notifications';

export default {
  name: 'LoginView',
  setup() {
    const authStore = useAuthStore();
    const notificationStore = useNotificationsStore();
    const router = useRouter();

    const usernameOrEmail = ref('');
    const password = ref('');
    const loading = ref(false);
    const error = ref(null);

    const handleLogin = async () => {
      loading.value = true;
      error.value = null;

      try {
        const user = await authStore.login(usernameOrEmail.value, password.value);
        
        // Establish SignalR hub connection on login
        notificationStore.connectSignalR(authStore.token);
        notificationStore.addToast('Thành công', `Chào mừng ${user.username} quay trở lại!`, 'success');
        
        // Redirect to dashboard if Admin, else Home
        if (user.role === 'Admin' || user.role === 'Moderator') {
          router.push({ name: 'Admin' });
        } else {
          router.push({ name: 'Home' });
        }
      } catch (err) {
        error.value = err.message || 'Đăng nhập không thành công.';
      } finally {
        loading.value = false;
      }
    };

    return {
      usernameOrEmail,
      password,
      loading,
      error,
      handleLogin
    };
  }
};
</script>

<style>
/* CSS styles for authentication views, shared by Login & Register */
.auth-page {
  display: flex;
  align-items: center;
  justify-content: center;
  min-height: calc(100vh - 120px);
  padding: 2rem 0;
}

.auth-card {
  background: var(--glass-bg);
  backdrop-filter: blur(16px);
  -webkit-backdrop-filter: blur(16px);
  border: 1px solid var(--glass-border);
  box-shadow: var(--glass-shadow);
  border-radius: var(--radius-lg);
  padding: 2.5rem;
  width: 100%;
  max-width: 420px;
  animation: fade-in 0.3s ease;
}

.auth-title {
  font-size: 1.75rem;
  font-weight: 800;
  text-align: center;
  margin-bottom: 0.25rem;
  background: linear-gradient(135deg, var(--color-primary), var(--color-secondary));
  -webkit-background-clip: text;
  -webkit-text-fill-color: transparent;
}

.auth-subtitle {
  font-size: 0.85rem;
  color: var(--text-muted);
  text-align: center;
  margin-bottom: 1.5rem;
}

.auth-form {
  display: flex;
  flex-direction: column;
  gap: 1.2rem;
}

.form-group {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
}

.form-label {
  font-size: 0.85rem;
  font-weight: 600;
  color: var(--text-main);
}

.form-input {
  background-color: var(--bg-input);
  border: 1px solid transparent;
  padding: 0.75rem 1rem;
  border-radius: var(--radius-md);
  color: var(--text-main);
  transition: var(--transition-main);
}

.form-input:focus {
  background-color: var(--bg-card);
  border-color: var(--color-primary);
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.15);
}

.auth-submit-btn {
  width: 100%;
  padding: 0.75rem;
  font-size: 0.95rem;
  margin-top: 0.5rem;
}

.auth-error-banner {
  background-color: rgba(239, 68, 68, 0.1);
  color: var(--color-danger);
  border: 1px solid rgba(239, 68, 68, 0.2);
  padding: 0.75rem;
  border-radius: var(--radius-md);
  font-size: 0.85rem;
  font-weight: 600;
}

.btn-flex {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.auth-footer {
  margin-top: 1.5rem;
  text-align: center;
  font-size: 0.85rem;
  color: var(--text-muted);
}

.text-primary {
  color: var(--color-primary);
}

.font-bold {
  font-weight: 700;
}
</style>
